using UnityEditor;
using UnityEngine;
using JamUnity.World.Runtime;

namespace JamUnity.Editor.World.Runtime
{
    [CustomEditor(typeof(WorldRoot))]
    public sealed class WorldRootEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.HelpBox(
                "WorldRoot is the world-local runtime root. Keep WorldPresenter and ActorManager here. World-local databases are expected to be configured by WorldManager from world_archetype data after prefab instantiation. Runtime-spawned actors should go under RuntimeActors. Level/local world content should live under LevelActors.",
                MessageType.Info);

            DrawDefaultInspector();

            var worldRoot = (WorldRoot)target;
            DrawWarnings(worldRoot);

            serializedObject.ApplyModifiedProperties();
        }

        private static void DrawWarnings(WorldRoot worldRoot)
        {
            if (worldRoot.WorldPresenter == null)
                EditorGUILayout.HelpBox("WorldRoot requires WorldPresenter.", MessageType.Warning);

            if (worldRoot.ActorManager == null)
                EditorGUILayout.HelpBox("WorldRoot requires ActorManager.", MessageType.Warning);

            if (worldRoot.RuntimeActorsRoot == worldRoot.transform)
                EditorGUILayout.HelpBox("RuntimeActorsRoot is not set. A direct child named 'RuntimeActors' is recommended.", MessageType.Warning);

            if (worldRoot.LevelActorsRoot == worldRoot.transform)
                EditorGUILayout.HelpBox("LevelActorsRoot is not set. A direct child named 'LevelActors' is recommended.", MessageType.Info);
        }
    }
} // namespace JamUnity.Editor.World.Runtime
