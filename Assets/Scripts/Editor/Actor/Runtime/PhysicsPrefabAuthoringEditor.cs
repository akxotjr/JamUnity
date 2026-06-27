using UnityEditor;
using UnityEngine;
using JamUnity.Editor.Physics.Definition;
using JamUnity.Physics.Definition;
using JamUnity.Actor.Runtime;

namespace JamUnity.Editor.Actor.Runtime
{
    [CustomEditor(typeof(PhysicsPrefabAuthoring))]
    public sealed class PhysicsPrefabAuthoringEditor : UnityEditor.Editor
    {
        private SerializedProperty templateProp;
        private UnityEditor.Editor cachedTemplateEditor;

        private void OnEnable()
        {
            templateProp = serializedObject.FindProperty("template");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            PhysicsPrefabAuthoring authoring = (PhysicsPrefabAuthoring)target;

            PhysicsDataEditorUtil.DrawObjectFieldWithCreate<ActorTemplateData>(templateProp, PhysicsDataEditorUtil.TemplatesFolder, "ActorTemplateData");

            EditorGUILayout.Space(4f);
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.TextField("Resolved Template Name", authoring.TemplateName);
                EditorGUILayout.TextField("Resolved Template Key", authoring.TemplateKey.ToString());
            }

            if (templateProp.objectReferenceValue == null)
            {
                EditorGUILayout.HelpBox("ActorTemplateData를 지정해야 합니다.", MessageType.Warning);
            }
            else
            {
                EditorGUILayout.Space(6f);
                EditorGUILayout.LabelField("Template Asset", EditorStyles.boldLabel);
                CreateCachedEditor(templateProp.objectReferenceValue, null, ref cachedTemplateEditor);
                cachedTemplateEditor?.OnInspectorGUI();
            }

            serializedObject.ApplyModifiedProperties();
        }
    }
} // namespace JamUnity.Editor.Actor.Runtime
