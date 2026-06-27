using UnityEditor;
using UnityEngine;
using JamUnity.World.Template;

namespace JamUnity.Editor.World.Template
{
    [CustomEditor(typeof(WorldTemplateData))]
    public sealed class WorldTemplateDataEditor : UnityEditor.Editor
    {
        private SerializedProperty assetNameProp;
        private SerializedProperty kindProp;
        private SerializedProperty groupProp;
        private SerializedProperty allowMultipleInstancePerUserProp;
        private SerializedProperty persistentProp;
        private SerializedProperty destroyWhenEmptyProp;
        private SerializedProperty isPrivateProp;
        private SerializedProperty maxActiveGameplayMembershipsProp;
        private SerializedProperty capacityProp;
        private SerializedProperty tickModeProp;

        private void OnEnable()
        {
            assetNameProp                        = serializedObject.FindProperty("assetName");
            kindProp                             = serializedObject.FindProperty("kind");
            groupProp                            = serializedObject.FindProperty("group");
            allowMultipleInstancePerUserProp     = serializedObject.FindProperty("allowMultipleInstancePerUser");
            persistentProp                       = serializedObject.FindProperty("persistent");
            destroyWhenEmptyProp                 = serializedObject.FindProperty("destroyWhenEmpty");
            isPrivateProp                        = serializedObject.FindProperty("isPrivate");
            maxActiveGameplayMembershipsProp     = serializedObject.FindProperty("maxActiveGameplayMemberships");
            capacityProp                         = serializedObject.FindProperty("capacity");
            tickModeProp                         = serializedObject.FindProperty("tickMode");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            WorldTemplateData template = (WorldTemplateData)target;

            EditorGUILayout.PropertyField(assetNameProp, new GUIContent("Asset Name"));

            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.TextField("Template Key", template.TemplateKey.ToString());

            EditorGUILayout.Space(4f);
            EditorGUILayout.LabelField("Runtime", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(kindProp);
            EditorGUILayout.PropertyField(groupProp);
            EditorGUILayout.PropertyField(tickModeProp);
            EditorGUILayout.PropertyField(capacityProp);
            EditorGUILayout.PropertyField(maxActiveGameplayMembershipsProp);

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("Lifecycle", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(allowMultipleInstancePerUserProp);
            EditorGUILayout.PropertyField(persistentProp);
            EditorGUILayout.PropertyField(destroyWhenEmptyProp);
            EditorGUILayout.PropertyField(isPrivateProp);
            serializedObject.ApplyModifiedProperties();
        }
    }
} // namespace JamUnity.Editor.World.Template
