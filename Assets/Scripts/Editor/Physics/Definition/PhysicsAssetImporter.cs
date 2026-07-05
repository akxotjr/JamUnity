using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using JamUnity.Core.Data;
using JamUnity.Editor.Core;
using JamUnity.Actor.Runtime;
using JamUnity.Physics.Definition;
using SharedGen = JamUnity.SharedData.Generated;

namespace JamUnity.Editor.Physics.Definition
{
    public static class PhysicsAssetImporter
    {
        private sealed class Importer : AssetImporterBase
        {
            public override bool TryImport(out string message)
            {
                if (!TryResolveDatabase(out PhysicsAssetDatabase database, out message))
                    return false;

                return TryImportDatabase(database, out message);
            }

            internal static bool TryImportDatabase(PhysicsAssetDatabase database, out string message)
            {
                message = string.Empty;

                if (database == null)
                {
                    message = "Physics asset database is null.";
                    return false;
                }

                string inputPath = database.ResolvedSharedDataPath;
                if (string.IsNullOrWhiteSpace(inputPath))
                {
                    message = "Physics asset path is empty.";
                    return false;
                }

                if (!File.Exists(inputPath))
                {
                    message = $"Physics asset json not found: {inputPath}";
                    return false;
                }

                SharedGen.PhysicsAssetRootDto root;
                try
                {
                    JsonSerializerSettings settings = new JsonSerializerSettings
                    {
                        MissingMemberHandling = MissingMemberHandling.Ignore,
                        NullValueHandling = NullValueHandling.Include,
                    };

                    root = JsonConvert.DeserializeObject<SharedGen.PhysicsAssetRootDto>(File.ReadAllText(inputPath), settings);
                }
                catch (Exception ex)
                {
                    message = $"Failed to parse physics asset json '{inputPath}': {ex.Message}";
                    return false;
                }

                if (root == null)
                {
                    message = $"Physics asset json is empty or invalid: {inputPath}";
                    return false;
                }

                ImportContext ctx = new();
                EnsureFolders();

                Dictionary<string, MaterialData> existingMaterials = LoadExistingAssets<MaterialData>(PhysicsDataEditorUtil.MaterialsFolder);
                Dictionary<string, MeshData> existingMeshes = LoadExistingAssets<MeshData>(PhysicsDataEditorUtil.MeshesFolder);
                Dictionary<string, ShapeData> existingShapes = LoadExistingAssets<ShapeData>(PhysicsDataEditorUtil.ShapesFolder);
                Dictionary<string, DynamicBodyData> existingDynamicBodies = LoadExistingAssets<DynamicBodyData>(PhysicsDataEditorUtil.BodiesFolder);
                Dictionary<string, CctBodyData> existingCctBodies = LoadExistingAssets<CctBodyData>(PhysicsDataEditorUtil.BodiesFolder);
                Dictionary<string, CharacterMoveConfigData> existingMoveConfigs = LoadExistingAssets<CharacterMoveConfigData>(PhysicsDataEditorUtil.MoveConfigsFolder);
                Dictionary<string, KinematicDriverConfigData> existingKinematicConfigs = LoadExistingAssets<KinematicDriverConfigData>(PhysicsDataEditorUtil.BehaviorsFolder);
                Dictionary<string, ProjectileConfigData> existingProjectileConfigs = LoadExistingAssets<ProjectileConfigData>(PhysicsDataEditorUtil.BehaviorsFolder);
                Dictionary<string, ActorTemplateData> existingTemplates = LoadExistingAssets<ActorTemplateData>(PhysicsDataEditorUtil.TemplatesFolder);

                UpsertNamedAssets(root.materials, ctx.materials, name => LoadOrCreatePhysicsAsset(PhysicsDataEditorUtil.MaterialsFolder, name, existingMaterials), static (asset, name, dto) => { asset.AssetName = name; asset.FromDto(dto); });
                UpsertNamedAssets(root.meshes, ctx.meshes, name => LoadOrCreatePhysicsAsset(PhysicsDataEditorUtil.MeshesFolder, name, existingMeshes), static (asset, name, dto) => { asset.AssetName = name; asset.FromDto(dto); });
                UpsertNamedAssets(root.dynBodies, ctx.dynamicBodies, name => LoadOrCreatePhysicsAsset(PhysicsDataEditorUtil.BodiesFolder, name, existingDynamicBodies), static (asset, name, dto) => { asset.AssetName = name; asset.FromDto(dto); });
                UpsertNamedAssets(root.cctBodies, ctx.cctBodies, name => LoadOrCreatePhysicsAsset(PhysicsDataEditorUtil.BodiesFolder, name, existingCctBodies), static (asset, name, dto) => { asset.AssetName = name; asset.FromDto(dto); });
                UpsertNamedAssets(root.charMoveConfigs, ctx.moveConfigs, name => LoadOrCreatePhysicsAsset(PhysicsDataEditorUtil.MoveConfigsFolder, name, existingMoveConfigs), static (asset, name, dto) => { asset.AssetName = name; asset.FromDto(dto); });
                UpsertNamedAssets(root.kinematicDriverConfigs, ctx.kinematicConfigs, name => LoadOrCreatePhysicsAsset(PhysicsDataEditorUtil.BehaviorsFolder, name, existingKinematicConfigs), static (asset, name, dto) => { asset.AssetName = name; asset.FromDto(dto); });
                UpsertNamedAssets(root.projectileConfigs, ctx.projectileConfigs, name => LoadOrCreatePhysicsAsset(PhysicsDataEditorUtil.BehaviorsFolder, name, existingProjectileConfigs), static (asset, name, dto) => { asset.AssetName = name; asset.FromDto(dto); });
                UpsertNamedAssets(root.shapes, ctx.shapes, name => LoadOrCreatePhysicsAsset(PhysicsDataEditorUtil.ShapesFolder, name, existingShapes), static (asset, name, dto) => { asset.AssetName = name; asset.FromDto(dto); });
                UpsertNamedAssets(root.archetypes, ctx.templates, name => LoadOrCreatePhysicsAsset(PhysicsDataEditorUtil.TemplatesFolder, name, existingTemplates), static (asset, name, dto) => { asset.AssetName = name; asset.FromDto(dto); });

                ResolveShapeRefs(root.shapes, ctx);
                ResolveCctRefs(root.cctBodies, ctx);
                ResolveArchetypeRefs(root.archetypes, ctx);

                database.SetVersion(root.version);
                database.SetSharedAssets(ctx.materials.Values, ctx.meshes.Values, ctx.shapes.Values, ctx.dynamicBodies.Values, ctx.cctBodies.Values, ctx.moveConfigs.Values, ctx.kinematicConfigs.Values, ctx.projectileConfigs.Values, ctx.templates.Values);
                EditorUtility.SetDirty(database);

                AssignTemplateBindings(ctx.templates);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                int importedCount = ctx.materials.Count + ctx.meshes.Count + ctx.shapes.Count + ctx.dynamicBodies.Count + ctx.cctBodies.Count + ctx.moveConfigs.Count + ctx.kinematicConfigs.Count + ctx.projectileConfigs.Count + ctx.templates.Count;
                message = $"Imported physics shared cache from {inputPath} ({importedCount} assets)";
                if (ctx.warnings.Count > 0)
                    message += "\n- " + string.Join("\n- ", ctx.warnings);
                return true;
            }

            private static bool TryResolveDatabase(out PhysicsAssetDatabase database, out string message)
            {
                database = Selection.activeObject as PhysicsAssetDatabase;
                if (database != null)
                {
                    message = string.Empty;
                    return true;
                }

                string[] guids = AssetDatabase.FindAssets("t:PhysicsAssetDatabase", new[] { PhysicsAssetDatabase.PhysicsDataRoot });
                if (guids.Length != 1)
                {
                    message = guids.Length == 0
                        ? $"No PhysicsAssetDatabase found under '{PhysicsAssetDatabase.PhysicsDataRoot}'."
                        : $"Multiple PhysicsAssetDatabase assets found under '{PhysicsAssetDatabase.PhysicsDataRoot}'. Select one explicitly.";
                    return false;
                }

                string assetPath = AssetDatabase.GUIDToAssetPath(guids[0]);
                database = AssetDatabase.LoadAssetAtPath<PhysicsAssetDatabase>(assetPath);
                message = database != null ? string.Empty : $"Failed to load PhysicsAssetDatabase at '{assetPath}'.";
                return database != null;
            }

            private static TAsset LoadOrCreatePhysicsAsset<TAsset>(string folderPath, string assetName, Dictionary<string, TAsset> existing)
                where TAsset : ScriptableObject, IAssetData
            {
                TAsset asset = PhysicsDataEditorUtil.LoadOrRepairNamedAsset<TAsset>(folderPath, assetName);
                if (asset == null && (existing == null || !existing.TryGetValue(assetName, out asset) || asset == null))
                    asset = PhysicsDataEditorUtil.CreateDataAsset<TAsset>(folderPath, assetName);

                return asset;
            }
        }

        private sealed class ImportContext
        {
            public readonly List<string> warnings = new();
            public readonly Dictionary<string, MaterialData> materials = new(StringComparer.Ordinal);
            public readonly Dictionary<string, MeshData> meshes = new(StringComparer.Ordinal);
            public readonly Dictionary<string, ShapeData> shapes = new(StringComparer.Ordinal);
            public readonly Dictionary<string, DynamicBodyData> dynamicBodies = new(StringComparer.Ordinal);
            public readonly Dictionary<string, CctBodyData> cctBodies = new(StringComparer.Ordinal);
            public readonly Dictionary<string, CharacterMoveConfigData> moveConfigs = new(StringComparer.Ordinal);
            public readonly Dictionary<string, KinematicDriverConfigData> kinematicConfigs = new(StringComparer.Ordinal);
            public readonly Dictionary<string, ProjectileConfigData> projectileConfigs = new(StringComparer.Ordinal);
            public readonly Dictionary<string, ActorTemplateData> templates = new(StringComparer.Ordinal);
        }

        public static bool TryImport(PhysicsAssetDatabase database, out string message)
        {
            return Importer.TryImportDatabase(database, out message);
        }

        private static void EnsureFolders()
        {
            EnsureFolder(PhysicsDataEditorUtil.PhysicsDataRoot);
            EnsureFolder(PhysicsDataEditorUtil.MaterialsFolder);
            EnsureFolder(PhysicsDataEditorUtil.MeshesFolder);
            EnsureFolder(PhysicsDataEditorUtil.ShapesFolder);
            EnsureFolder(PhysicsDataEditorUtil.BodiesFolder);
            EnsureFolder(PhysicsDataEditorUtil.MoveConfigsFolder);
            EnsureFolder(PhysicsDataEditorUtil.BehaviorsFolder);
            EnsureFolder(PhysicsDataEditorUtil.TemplatesFolder);
        }

        private static void EnsureFolder(string folderPath)
        {
            AssetEditorUtil.EnsureFolderHierarchy(folderPath);
        }

        private static void ResolveShapeRefs(Dictionary<string, SharedGen.ShapeDto> source, ImportContext ctx)
        {
            if (source == null)
                return;

            foreach (KeyValuePair<string, SharedGen.ShapeDto> pair in source)
            {
                if (!ctx.shapes.TryGetValue(pair.Key, out ShapeData asset) || asset == null || pair.Value == null)
                    continue;

                MaterialData material = ResolveNamedRef(pair.Value.material, ctx.materials);
                MeshData mesh = ResolveNamedRef(pair.Value.mesh, ctx.meshes);
                SetObjectField(asset, "material", material);
                SetObjectField(asset, "mesh", mesh);
                EditorUtility.SetDirty(asset);

                if (!string.IsNullOrWhiteSpace(pair.Value.material) && material == null)
                    ctx.warnings.Add($"shape '{pair.Key}' material ref could not be resolved.");

                bool requiresMesh = pair.Value.type == SharedGen.eShapeDtoType.TriangleMesh || pair.Value.type == SharedGen.eShapeDtoType.ConvexMesh;
                if (requiresMesh && mesh == null)
                    ctx.warnings.Add($"shape '{pair.Key}' mesh ref could not be resolved.");
            }
        }

        private static void ResolveCctRefs(Dictionary<string, SharedGen.CctBodyDto> source, ImportContext ctx)
        {
            if (source == null)
                return;

            foreach (KeyValuePair<string, SharedGen.CctBodyDto> pair in source)
            {
                if (!ctx.cctBodies.TryGetValue(pair.Key, out CctBodyData asset) || asset == null || pair.Value == null)
                    continue;

                MaterialData material = ResolveNamedRef(pair.Value.material, ctx.materials);
                SetObjectField(asset, "material", material);
                EditorUtility.SetDirty(asset);

                if (!string.IsNullOrWhiteSpace(pair.Value.material) && material == null)
                    ctx.warnings.Add($"cct_body '{pair.Key}' material ref could not be resolved.");
            }
        }

        private static void ResolveArchetypeRefs(Dictionary<string, SharedGen.PhysicsArchetypeDto> source, ImportContext ctx)
        {
            if (source == null)
                return;

            foreach (KeyValuePair<string, SharedGen.PhysicsArchetypeDto> pair in source)
            {
                if (!ctx.templates.TryGetValue(pair.Key, out ActorTemplateData asset) || asset == null || pair.Value == null)
                    continue;

                switch (pair.Value)
                {
                    case SharedGen.RigidPhysicsArchetypeDto rigid:
                        SetObjectField(asset, "rigidShapes", ResolveNamedRefList(rigid.body?.shapes, ctx.shapes));
                        SetObjectField(asset, "dynamicBody", ResolveNamedRef(rigid.body?.dynamic, ctx.dynamicBodies));
                        SetObjectField(asset, "kinematicBehavior", ResolveBehaviorRef(rigid.body?.behavior, SharedGen.eRigidBehaviorDtoKind.KinematicDriver, ctx.kinematicConfigs));
                        SetObjectField(asset, "projectileBehavior", ResolveBehaviorRef(rigid.body?.behavior, SharedGen.eRigidBehaviorDtoKind.Projectile, ctx.projectileConfigs));
                        break;

                    case SharedGen.CharacterPhysicsArchetypeDto character:
                        SetObjectField(asset, "cctBody", ResolveNamedRef(character.body?.cct, ctx.cctBodies));
                        SetObjectField(asset, "hitboxes", ResolveNamedRefList(character.body?.hitboxes, ctx.shapes));
                        SetObjectField(asset, "moveConfig", ResolveNamedRef(character.body?.moveConfig, ctx.moveConfigs));
                        break;
                }

                EditorUtility.SetDirty(asset);
            }
        }

        private static void AssignTemplateBindings(Dictionary<string, ActorTemplateData> templates)
        {
            if (templates == null || templates.Count == 0)
                return;

            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
            for (int i = 0; i < prefabGuids.Length; ++i)
                AssignTemplateBindingsForPath(AssetDatabase.GUIDToAssetPath(prefabGuids[i]), templates);

            foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root != null)
                    AssignTemplateBindingsRecursive(root.transform, templates);
            }
        }

        private static void AssignTemplateBindingsForPath(string assetPath, Dictionary<string, ActorTemplateData> templates)
        {
            GameObject root = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (root == null)
                return;

            PhysicsPrefabAuthoring[] authorings = root.GetComponentsInChildren<PhysicsPrefabAuthoring>(true);
            bool changed = false;
            for (int i = 0; i < authorings.Length; ++i)
                changed |= AssignTemplateBinding(authorings[i], templates);

            if (changed)
                EditorUtility.SetDirty(root);
        }

        private static void AssignTemplateBindingsRecursive(Transform current, Dictionary<string, ActorTemplateData> templates)
        {
            if (current == null)
                return;

            PhysicsPrefabAuthoring authoring = current.GetComponent<PhysicsPrefabAuthoring>();
            if (authoring != null)
                AssignTemplateBinding(authoring, templates);

            for (int i = 0; i < current.childCount; ++i)
                AssignTemplateBindingsRecursive(current.GetChild(i), templates);
        }

        private static bool AssignTemplateBinding(PhysicsPrefabAuthoring authoring, Dictionary<string, ActorTemplateData> templates)
        {
            if (authoring == null)
                return false;

            string templateName = authoring.TemplateName?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(templateName))
                return false;
            if (!templates.TryGetValue(templateName, out ActorTemplateData template) || template == null)
                return false;
            if (authoring.Template == template)
                return false;

            authoring.SetTemplate(template);
            EditorUtility.SetDirty(authoring);
            return true;
        }

        private static TAsset ResolveNamedRef<TAsset>(string name, Dictionary<string, TAsset> map) where TAsset : UnityEngine.Object
        {
            string trimmed = name?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(trimmed) || map == null)
                return null;

            return map.TryGetValue(trimmed, out TAsset asset) ? asset : null;
        }

        private static List<TAsset> ResolveNamedRefList<TAsset>(IReadOnlyList<string> refs, Dictionary<string, TAsset> map) where TAsset : UnityEngine.Object
        {
            var result = new List<TAsset>();
            if (refs == null || map == null)
                return result;

            for (int i = 0; i < refs.Count; ++i)
            {
                TAsset asset = ResolveNamedRef(refs[i], map);
                if (asset != null)
                    result.Add(asset);
            }

            return result;
        }

        private static TAsset ResolveBehaviorRef<TAsset>(SharedGen.RigidBehaviorDto behavior, SharedGen.eRigidBehaviorDtoKind expectedKind, Dictionary<string, TAsset> map) where TAsset : UnityEngine.Object
        {
            if (behavior == null || behavior.kind != expectedKind)
                return null;

            return ResolveNamedRef(behavior.config, map);
        }

        private static void SetObjectField(UnityEngine.Object target, string fieldName, object value)
        {
            if (target == null)
                return;

            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            field?.SetValue(target, value);
        }
    }
} // namespace JamUnity.Editor.Physics.Definition