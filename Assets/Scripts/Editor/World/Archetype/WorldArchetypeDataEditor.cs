using UnityEditor;
using UnityEngine;
using JamUnity.World.Archetype;

namespace JamUnity.Editor.World.Archetype
{
    [CustomEditor(typeof(WorldArchetypeData))]
    public sealed class WorldArchetypeDataEditor : UnityEditor.Editor
    {
        private SerializedProperty assetNameProp;
        private SerializedProperty templateNameProp;
        private SerializedProperty presentationNameProp;
        private SerializedProperty actorArchetypesNameProp;
        private SerializedProperty actorLevelNameProp;
        private SerializedProperty physicsAssetNameProp;

        private void OnEnable()
        {
            assetNameProp              = serializedObject.FindProperty("assetName");
            templateNameProp           = serializedObject.FindProperty("templateName");
            presentationNameProp       = serializedObject.FindProperty("presentationName");
            actorArchetypesNameProp    = serializedObject.FindProperty("actorArchetypesName");
            actorLevelNameProp         = serializedObject.FindProperty("actorLevelName");
            physicsAssetNameProp       = serializedObject.FindProperty("physicsAssetName");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            WorldArchetypeData archetype = (WorldArchetypeData)target;

            EditorGUILayout.PropertyField(assetNameProp, new GUIContent("Asset Name"));

            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.TextField("Archetype Key", archetype.ArchetypeKey.ToString());

            EditorGUILayout.Space(4f);
            EditorGUILayout.LabelField("Authoring References", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(templateNameProp, new GUIContent("Template Name"));
            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.TextField("Template Key", archetype.TemplateKey.ToString());

            EditorGUILayout.Space(6f);
            EditorGUILayout.PropertyField(presentationNameProp, new GUIContent("Presentation Name"));
            EditorGUILayout.PropertyField(actorArchetypesNameProp, new GUIContent("Actor Archetypes Name"));
            EditorGUILayout.PropertyField(actorLevelNameProp, new GUIContent("Actor Level Name"));
            EditorGUILayout.PropertyField(physicsAssetNameProp, new GUIContent("Physics Asset Name"));

            serializedObject.ApplyModifiedProperties();
        }
    }
} // namespace JamUnity.Editor.World.Archetype
