using UnityEditor;
using UnityEngine;
using JamUnity.Actor.Runtime;

namespace JamUnity.Editor.Actor.Runtime
{
    [CustomEditor(typeof(LevelSpawnAuthoring))]
    public sealed class ActorLevelAuthoringEditor : UnityEditor.Editor
    {
        private SerializedProperty exportEnabledProp;
        private SerializedProperty layerNameProp;
        private SerializedProperty levelActorIdProp;
        private SerializedProperty actorArchetypeProp;

        private void OnEnable()
        {
            exportEnabledProp = serializedObject.FindProperty("exportEnabled");
            layerNameProp = serializedObject.FindProperty("layerName");
            levelActorIdProp = serializedObject.FindProperty("levelActorId");
            actorArchetypeProp = serializedObject.FindProperty("actorArchetype");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            var authoring = (LevelSpawnAuthoring)target;

            EditorGUILayout.PropertyField(exportEnabledProp);
            EditorGUILayout.PropertyField(layerNameProp);
            EditorGUILayout.PropertyField(levelActorIdProp);
            EditorGUILayout.PropertyField(actorArchetypeProp, new GUIContent("Actor Archetype"));

            DrawWarnings(authoring);

            serializedObject.ApplyModifiedProperties();
        }

        private static void DrawWarnings(LevelSpawnAuthoring authoring)
        {
            if (!authoring.ExportEnabled)
            {
                EditorGUILayout.HelpBox("Export가 꺼져 있으면 world level json에 포함되지 않습니다.", MessageType.Info);
                return;
            }

            if (authoring.ActorArchetype == null)
            {
                EditorGUILayout.HelpBox("level-spawn actorArchetype이 비어 있습니다.", MessageType.Warning);
                return;
            }

            if (!authoring.TryGetArchetypeKey(out ulong archetypeKey))
            {
                EditorGUILayout.HelpBox("actorArchetype의 archetype key가 invalid입니다.", MessageType.Warning);
                return;
            }

            EditorGUILayout.HelpBox($"Resolved archetype_key = {archetypeKey}", MessageType.Info);

            if (!authoring.ActorArchetype.HasActorRootMarker())
                EditorGUILayout.HelpBox("actorArchetype의 actorPrefab root에 ActorRootMarker가 필요합니다.", MessageType.Warning);

            if (!authoring.ActorArchetype.HasPhysicalChild())
                EditorGUILayout.HelpBox("level actor archetype은 Physical child가 필요합니다.", MessageType.Warning);
        }
    }
} // namespace JamUnity.Editor.Actor.Runtime
