using System.IO;
using UnityEditor;
using UnityEngine;
using JamUnity.Core.Data;
using JamUnity.Editor.Core;
using JamUnity.Physics.Definition;

namespace JamUnity.Editor.Physics.Definition
{
    internal static class PhysicsDataEditorUtil
    {
        public const string PhysicsDataRoot   = "Assets/Data/Physics";
        public const string MaterialsFolder   = PhysicsDataRoot + "/Materials";
        public const string MeshesFolder      = PhysicsDataRoot + "/Meshes";
        public const string ShapesFolder      = PhysicsDataRoot + "/Shapes";
        public const string BodiesFolder      = PhysicsDataRoot + "/Bodies";
        public const string MoveConfigsFolder = PhysicsDataRoot + "/MoveConfigs";
        public const string BehaviorsFolder   = PhysicsDataRoot + "/Behaviors";
        public const string TemplatesFolder   = PhysicsDataRoot + "/Templates";

        public static void DrawObjectFieldWithCreate<T>(SerializedProperty property, string folderPath, string defaultName) where T : ScriptableObject
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(property);
            if (property.objectReferenceValue == null)
            {
                if (GUILayout.Button("New", GUILayout.Width(56f)))
                {
                    T asset = CreateDataAsset<T>(folderPath, defaultName);
                    if (asset != null)
                        property.objectReferenceValue = asset;
                }
            }
            EditorGUILayout.EndHorizontal();
        }

        public static void DrawCreateAndAddButton<T>(SerializedProperty arrayProperty, string folderPath, string defaultName) where T : ScriptableObject
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Create And Add", GUILayout.Width(120f)))
            {
                T asset = CreateDataAsset<T>(folderPath, defaultName);
                if (asset != null)
                {
                    int index = arrayProperty.arraySize;
                    arrayProperty.InsertArrayElementAtIndex(index);
                    arrayProperty.GetArrayElementAtIndex(index).objectReferenceValue = asset;
                }
            }
            EditorGUILayout.EndHorizontal();
        }

        public static T CreateDataAsset<T>(string folderPath, string defaultName) where T : ScriptableObject
        {
            AssetEditorUtil.EnsureFolderHierarchy(folderPath);

            var asset = ScriptableObject.CreateInstance<T>();
            string safeName = SanitizeFileName(defaultName);
            string assetPath = AssetDatabase.GenerateUniqueAssetPath($"{folderPath}/{safeName}.asset");
            AssetDatabase.CreateAsset(asset, assetPath);
            if (asset is IAssetData namedAsset)
                namedAsset.AssetName = safeName;

            TryRegisterWithDefaultDatabase(asset);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorGUIUtility.PingObject(asset);
            Selection.activeObject = asset;
            return asset;
        }

        public static T LoadOrRepairNamedAsset<T>(string folderPath, string assetName) where T : ScriptableObject
        {
            string safeName = SanitizeFileName(assetName);
            string assetPath = $"{folderPath}/{safeName}.asset";

            if (!File.Exists(assetPath))
                return null;

            T asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (asset != null)
                return asset;

            MonoScript monoScript = FindMonoScript<T>();
            if (monoScript == null)
                return null;

            string scriptPath = AssetDatabase.GetAssetPath(monoScript);
            string scriptGuid = AssetDatabase.AssetPathToGUID(scriptPath);
            if (string.IsNullOrWhiteSpace(scriptGuid))
                return null;

            string text = File.ReadAllText(assetPath);
            if (!string.IsNullOrWhiteSpace(text) && text.Contains("m_Script: {fileID: 0}"))
            {
                text = text.Replace(
                    "m_Script: {fileID: 0}",
                    $"m_Script: {{fileID: 11500000, guid: {scriptGuid}, type: 3}}");
                File.WriteAllText(assetPath, text);
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
                if (asset != null)
                    return asset;
            }

            File.Delete(assetPath);
            AssetDatabase.Refresh();

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, assetPath);
            if (asset is IAssetData namedAsset)
                namedAsset.AssetName = safeName;
            return asset;
        }

        public static string SanitizeFileName(string value)
        {
            return AssetEditorUtil.SanitizeFileName(string.IsNullOrWhiteSpace(value) ? "PhysicsData" : value);
        }

        private static MonoScript FindMonoScript<T>() where T : ScriptableObject
        {
            string[] guids = AssetDatabase.FindAssets($"{typeof(T).Name} t:MonoScript", new[] { "Assets/Scripts" });
            for (int i = 0; i < guids.Length; ++i)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                MonoScript script = AssetDatabase.LoadAssetAtPath<MonoScript>(assetPath);
                if (script != null && script.GetClass() == typeof(T))
                    return script;
            }

            return null;
        }

        private static void TryRegisterWithDefaultDatabase(ScriptableObject asset)
        {
            string[] guids = AssetDatabase.FindAssets("t:PhysicsAssetDatabase", new[] { PhysicsDataRoot });
            if (guids.Length != 1)
                return;

            string assetPath = AssetDatabase.GUIDToAssetPath(guids[0]);
            PhysicsAssetDatabase database = AssetDatabase.LoadAssetAtPath<PhysicsAssetDatabase>(assetPath);
            if (database == null)
                return;

            database.RegisterSharedAsset(asset);
            EditorUtility.SetDirty(database);
        }
    }
} // namespace JamUnity.Editor.Physics.Definition
