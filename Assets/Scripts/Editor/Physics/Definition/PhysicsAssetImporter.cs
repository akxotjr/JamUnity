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

                string inputPath = database.ResolveExportPath();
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

                PhysicsAssetDto root;
                try
                {
                    JsonSerializerSettings settings = new JsonSerializerSettings
                    {
                        MissingMemberHandling = MissingMemberHandling.Ignore,
                        NullValueHandling = NullValueHandling.Include,
                    };

                    root = JsonConvert.DeserializeObject<PhysicsAssetDto>(File.ReadAllText(inputPath), settings);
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
                NormalizeHandleRefs(root, ctx.warnings);
                EnsureFolders();

                Dictionary<string, MaterialData>              existingMaterials         = LoadExistingAssets<MaterialData>(PhysicsDataEditorUtil.MaterialsFolder);
                Dictionary<string, MeshData>                  existingMeshes            = LoadExistingAssets<MeshData>(PhysicsDataEditorUtil.MeshesFolder);
                Dictionary<string, ShapeData>                 existingShapes            = LoadExistingAssets<ShapeData>(PhysicsDataEditorUtil.ShapesFolder);
                Dictionary<string, DynamicBodyData>           existingDynamicBodies     = LoadExistingAssets<DynamicBodyData>(PhysicsDataEditorUtil.BodiesFolder);
                Dictionary<string, CctBodyData>               existingCctBodies         = LoadExistingAssets<CctBodyData>(PhysicsDataEditorUtil.BodiesFolder);
                Dictionary<string, CharacterMoveConfigData>   existingMoveConfigs       = LoadExistingAssets<CharacterMoveConfigData>(PhysicsDataEditorUtil.MoveConfigsFolder);
                Dictionary<string, KinematicDriverConfigData> existingKinematicConfigs  = LoadExistingAssets<KinematicDriverConfigData>(PhysicsDataEditorUtil.BehaviorsFolder);
                Dictionary<string, ProjectileConfigData>      existingProjectileConfigs = LoadExistingAssets<ProjectileConfigData>(PhysicsDataEditorUtil.BehaviorsFolder);
                Dictionary<string, ActorTemplateData>         existingTemplates         = LoadExistingAssets<ActorTemplateData>(PhysicsDataEditorUtil.TemplatesFolder);

                UpsertNamedAssets(root.materials, ctx.materials, name => LoadOrCreatePhysicsAsset(PhysicsDataEditorUtil.MaterialsFolder, name, existingMaterials), static (asset, name, dto) =>
                {
                    asset.AssetName = name;
                    asset.FromDto(dto);
                });

                UpsertNamedAssets(root.meshes, ctx.meshes, name => LoadOrCreatePhysicsAsset(PhysicsDataEditorUtil.MeshesFolder, name, existingMeshes), static (asset, name, dto) =>
                {
                    asset.AssetName = name;
                    asset.FromDto(dto);
                });

                UpsertNamedAssets(root.dynBodies, ctx.dynamicBodies, name => LoadOrCreatePhysicsAsset(PhysicsDataEditorUtil.BodiesFolder, name, existingDynamicBodies), static (asset, name, dto) =>
                {
                    asset.AssetName = name;
                    asset.FromDto(dto);
                });

                UpsertNamedAssets(root.cctBodies, ctx.cctBodies, name => LoadOrCreatePhysicsAsset(PhysicsDataEditorUtil.BodiesFolder, name, existingCctBodies), static (asset, name, dto) =>
                {
                    asset.AssetName = name;
                    asset.FromDto(dto);
                });

                UpsertNamedAssets(root.charMoveConfigs, ctx.moveConfigs, name => LoadOrCreatePhysicsAsset(PhysicsDataEditorUtil.MoveConfigsFolder, name, existingMoveConfigs), static (asset, name, dto) =>
                {
                    asset.AssetName = name;
                    asset.FromDto(dto);
                });

                UpsertNamedAssets(root.kinematicDriverConfigs, ctx.kinematicConfigs, name => LoadOrCreatePhysicsAsset(PhysicsDataEditorUtil.BehaviorsFolder, name, existingKinematicConfigs), static (asset, name, dto) =>
                {
                    asset.AssetName = name;
                    asset.FromDto(dto);
                });

                UpsertNamedAssets(root.projectileConfigs, ctx.projectileConfigs, name => LoadOrCreatePhysicsAsset(PhysicsDataEditorUtil.BehaviorsFolder, name, existingProjectileConfigs), static (asset, name, dto) =>
                {
                    asset.AssetName = name;
                    asset.FromDto(dto);
                });

                UpsertNamedAssets(root.shapes, ctx.shapes, name => LoadOrCreatePhysicsAsset(PhysicsDataEditorUtil.ShapesFolder, name, existingShapes), static (asset, name, dto) =>
                {
                    asset.AssetName = name;
                    asset.FromDto(dto);
                });

                UpsertNamedAssets(root.templates, ctx.templates, name => LoadOrCreatePhysicsAsset(PhysicsDataEditorUtil.TemplatesFolder, name, existingTemplates), static (asset, name, dto) =>
                {
                    asset.AssetName = name;
                    asset.FromDto(dto);
                });

                ResolveShapeRefs(root.shapes, ctx);
                ResolveCctRefs(root.cctBodies, ctx);
                ResolveTemplateRefs(root.templates, ctx);

                database.SetVersion(root.version);
                database.SetSharedAssets(
                    ctx.materials.Values,
                    ctx.meshes.Values,
                    ctx.shapes.Values,
                    ctx.dynamicBodies.Values,
                    ctx.cctBodies.Values,
                    ctx.moveConfigs.Values,
                    ctx.kinematicConfigs.Values,
                    ctx.projectileConfigs.Values,
                    ctx.templates.Values);
                EditorUtility.SetDirty(database);

                AssignTemplateBindings(ctx.templates);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                int importedCount = ctx.materials.Count
                    + ctx.meshes.Count
                    + ctx.shapes.Count
                    + ctx.dynamicBodies.Count
                    + ctx.cctBodies.Count
                    + ctx.moveConfigs.Count
                    + ctx.kinematicConfigs.Count
                    + ctx.projectileConfigs.Count
                    + ctx.templates.Count;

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

                string[] guids = AssetDatabase.FindAssets("t:PhysicsAssetDatabase", new[] { PhysicsDataEditorUtil.PhysicsDataRoot });
                if (guids.Length != 1)
                {
                    message = guids.Length == 0
                        ? $"No PhysicsAssetDatabase found under '{PhysicsDataEditorUtil.PhysicsDataRoot}'."
                        : $"Multiple PhysicsAssetDatabase assets found under '{PhysicsDataEditorUtil.PhysicsDataRoot}'. Select one explicitly.";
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
            public readonly Dictionary<string, MaterialData>              materials         = new(StringComparer.Ordinal);
            public readonly Dictionary<string, MeshData>                  meshes            = new(StringComparer.Ordinal);
            public readonly Dictionary<string, ShapeData>                 shapes            = new(StringComparer.Ordinal);
            public readonly Dictionary<string, DynamicBodyData>           dynamicBodies     = new(StringComparer.Ordinal);
            public readonly Dictionary<string, CctBodyData>               cctBodies         = new(StringComparer.Ordinal);
            public readonly Dictionary<string, CharacterMoveConfigData>   moveConfigs       = new(StringComparer.Ordinal);
            public readonly Dictionary<string, KinematicDriverConfigData> kinematicConfigs  = new(StringComparer.Ordinal);
            public readonly Dictionary<string, ProjectileConfigData>      projectileConfigs = new(StringComparer.Ordinal);
            public readonly Dictionary<string, ActorTemplateData>         templates         = new(StringComparer.Ordinal);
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

        private static void NormalizeHandleRefs(PhysicsAssetDto root, List<string> warnings)
        {
            if (root == null)
                return;

            NormalizeShapeRefs(root.shapes, warnings);
            NormalizeCctRefs(root.cctBodies, warnings);
            NormalizeTemplateRefs(root.templates, warnings);
        }

        private static void NormalizeShapeRefs(Dictionary<string, ShapeDto> shapes, List<string> warnings)
        {
            if (shapes == null)
                return;

            foreach (KeyValuePair<string, ShapeDto> pair in shapes)
            {
                ShapeDto dto = pair.Value;
                if (dto == null)
                    continue;

                NormalizeHandleRef(dto.material, $"shape '{pair.Key}' material", warnings);
                NormalizeHandleRef(dto.mesh, $"shape '{pair.Key}' mesh", warnings);
            }
        }

        private static void NormalizeCctRefs(Dictionary<string, CctBodyDto> cctBodies, List<string> warnings)
        {
            if (cctBodies == null)
                return;

            foreach (KeyValuePair<string, CctBodyDto> pair in cctBodies)
            { 
                CctBodyDto dto = pair.Value;
                if (dto == null)
                    continue;

                NormalizeHandleRef(dto.material, $"cct_body '{pair.Key}' material", warnings);
            }
        }

        private static void NormalizeTemplateRefs(Dictionary<string, ActorTemplateDto> templates, List<string> warnings)
        {
            if (templates == null)
                return;

            foreach (KeyValuePair<string, ActorTemplateDto> pair in templates)
            {
                ActorTemplateDto dto = pair.Value;
                if (dto?.body == null)
                    continue;

                string label = $"template '{pair.Key}'";
                switch (dto.body)
                {
                    case RigidBodyDto rigidBody:
                        NormalizeHandleRefList(rigidBody.shapes, $"{label} shapes", warnings);
                        NormalizeHandleRef(rigidBody.dynamic, $"{label} dynamic", warnings);
                        if (rigidBody.behavior != null)
                            NormalizeHandleRef(rigidBody.behavior.config, $"{label} behavior config", warnings);
                        break;

                    case CharacterBodyDto characterBody:
                        NormalizeHandleRef(characterBody.cct, $"{label} cct", warnings);
                        NormalizeHandleRefList(characterBody.hitboxes, $"{label} hitboxes", warnings);
                        NormalizeHandleRef(characterBody.moveConfig, $"{label} move_config", warnings);
                        break;
                }
            }
        }

        private static void NormalizeHandleRefList(List<HandleRef> refs, string label, List<string> warnings)
        {
            if (refs == null)
                return;

            for (int i = 0; i < refs.Count; ++i)
                NormalizeHandleRef(refs[i], $"{label}[{i}]", warnings);
        }

        private static void NormalizeHandleRef(HandleRef handleRef, string label, List<string> warnings)
        {
            if (handleRef == null)
                return;

            string name = handleRef.name?.Trim() ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(name))
            {
                ulong expectedKey = PhysicsAssetDatabase.MakeHandleKey(name);
                if (handleRef.key != 0 && handleRef.key != expectedKey)
                    warnings.Add($"[{label}] handle_ref key mismatch. json={handleRef.key}, expected={expectedKey}. Using name-derived key.");

                handleRef.name = name;
                handleRef.key = expectedKey;
                return;
            }

            if (handleRef.key != 0)
                warnings.Add($"[{label}] handle_ref uses numeric-key fallback without name.");
        }

        private static void ResolveShapeRefs(Dictionary<string, ShapeDto> source, ImportContext ctx)
        {
            if (source == null)
                return;

            foreach (KeyValuePair<string, ShapeDto> pair in source)
            {
                string name = pair.Key;
                ShapeDto dto = pair.Value;
                if (!ctx.shapes.TryGetValue(name, out ShapeData asset) || asset == null || dto == null)
                    continue;

                MaterialData material = ResolveNamedRef(dto.material, ctx.materials);
                MeshData mesh = ResolveNamedRef(dto.mesh, ctx.meshes);
                SetObjectField(asset, "material", material);
                SetObjectField(asset, "mesh", mesh);
                EditorUtility.SetDirty(asset);

                if (dto.material != null && material == null)
                    ctx.warnings.Add($"shape '{name}' material ref could not be resolved.");

                bool requiresMesh = dto.type == eShapeType.TriangleMesh || dto.type == eShapeType.ConvexMesh;
                if (requiresMesh && mesh == null)
                    ctx.warnings.Add($"shape '{name}' mesh ref could not be resolved.");
            }
        }

        private static void ResolveCctRefs(Dictionary<string, CctBodyDto> source, ImportContext ctx)
        {
            if (source == null)
                return;

            foreach (KeyValuePair<string, CctBodyDto> pair in source)
            {
                string name = pair.Key;
                CctBodyDto dto = pair.Value;
                if (!ctx.cctBodies.TryGetValue(name, out CctBodyData asset) || asset == null || dto == null)
                    continue;

                MaterialData material = ResolveNamedRef(dto.material, ctx.materials);
                SetObjectField(asset, "material", material);
                EditorUtility.SetDirty(asset);

                if (dto.material != null && material == null)
                    ctx.warnings.Add($"cct_body '{name}' material ref could not be resolved.");
            }
        }

        private static void ResolveTemplateRefs(Dictionary<string, ActorTemplateDto> source, ImportContext ctx)
        {
            if (source == null)
                return;

            foreach (KeyValuePair<string, ActorTemplateDto> pair in source)
            {
                string name = pair.Key;
                ActorTemplateDto dto = pair.Value;
                if (!ctx.templates.TryGetValue(name, out ActorTemplateData asset) || asset == null || dto == null)
                    continue;

                if (dto.bodyType == eBodyType.RigidBody && dto.body is RigidBodyDto rigidBody)
                {
                    SetObjectField(asset, "rigidShapes", ResolveNamedRefList(rigidBody.shapes, ctx.shapes));
                    SetObjectField(asset, "dynamicBody", ResolveNamedRef(rigidBody.dynamic, ctx.dynamicBodies));
                    SetObjectField(asset, "kinematicBehavior", ResolveBehaviorRef(rigidBody.behavior, eRigidBehaviorKind.KinematicDriver, ctx.kinematicConfigs));
                    SetObjectField(asset, "projectileBehavior", ResolveBehaviorRef(rigidBody.behavior, eRigidBehaviorKind.Projectile, ctx.projectileConfigs));
                }
                else if (dto.bodyType == eBodyType.CharacterBody && dto.body is CharacterBodyDto characterBody)
                {
                    SetObjectField(asset, "cctBody", ResolveNamedRef(characterBody.cct, ctx.cctBodies));
                    SetObjectField(asset, "hitboxes", ResolveNamedRefList(characterBody.hitboxes, ctx.shapes));
                    SetObjectField(asset, "moveConfig", ResolveNamedRef(characterBody.moveConfig, ctx.moveConfigs));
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
                AssignTemplateBindingsRecursive(root.transform, templates);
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

        private static TAsset ResolveNamedRef<TAsset>(HandleRef handleRef, Dictionary<string, TAsset> map) where TAsset : UnityEngine.Object
        {
            if (handleRef == null || map == null)
                return null;

            // Resolution policy:
            // - authoring/export uses canonical names
            // - import prefers name lookup first
            // - numeric key lookup is compatibility fallback only
            if (handleRef.HasName && map.TryGetValue(handleRef.name.Trim(), out TAsset byName))
                return byName;

            if (handleRef.HasKey)
            {
                foreach (KeyValuePair<string, TAsset> pair in map)
                {
                    TAsset asset = pair.Value;
                    if (asset is IAssetData namedData && namedData.AssetKey == handleRef.key)
                        return asset;
                }
            }

            return null;
        }

        private static List<TAsset> ResolveNamedRefList<TAsset>(List<HandleRef> refs, Dictionary<string, TAsset> map) where TAsset : UnityEngine.Object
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

        private static TAsset ResolveBehaviorRef<TAsset>(RigidBehaviorDto behavior, eRigidBehaviorKind expectedKind, Dictionary<string, TAsset> map) where TAsset : UnityEngine.Object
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
