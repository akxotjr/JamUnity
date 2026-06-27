using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using JamUnity.Actor.Runtime;
using JamUnity.World.Runtime;

namespace JamUnity.Editor.World.Runtime
{
    public static class WorldRootCreationEditor
    {
        [MenuItem("GameObject/JamUnity/Create World Root", false, 12)]
        public static void CreateWorldRootMenu()
        {
            GameObject worldRoot = CreateWorldRootInstance();
            Selection.activeGameObject = worldRoot;
        }

        [MenuItem("GameObject/JamUnity/Create World Root", true)]
        private static bool ValidateCreateWorldRootMenu()
        {
            return true;
        }

        public static GameObject CreateWorldRootInstance(string worldName = "WorldRoot")
        {
            GameObject worldRoot     = new(worldName);
            GameObject runtimeActors = new("RuntimeActors");
            GameObject levelActors   = new("LevelActors");

            GameObjectUtility.SetParentAndAlign(worldRoot, Selection.activeGameObject);
            runtimeActors.transform.SetParent(worldRoot.transform, false);
            levelActors.transform.SetParent(worldRoot.transform, false);

            WorldPresenter presenter = worldRoot.AddComponent<WorldPresenter>();
            ActorManager actorManager = worldRoot.AddComponent<ActorManager>();
            WorldRoot root = worldRoot.AddComponent<WorldRoot>();

            WireWorldRootReferences(presenter, actorManager, root, runtimeActors.transform, levelActors.transform);

            Undo.RegisterCreatedObjectUndo(worldRoot, "Create World Root");
            EditorSceneManager.MarkSceneDirty(worldRoot.scene);
            return worldRoot;
        }

        private static void WireWorldRootReferences(
            WorldPresenter presenter,
            ActorManager actorManager,
            WorldRoot root,
            Transform runtimeActorsRoot,
            Transform levelActorsRoot)
        {
            SerializedObject presenterSo = new(presenter);
            presenterSo.FindProperty("actorManager").objectReferenceValue = actorManager;
            presenterSo.FindProperty("worldRoot").objectReferenceValue = root;
            presenterSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject actorManagerSo = new(actorManager);
            actorManagerSo.FindProperty("defaultParent").objectReferenceValue = runtimeActorsRoot;
            actorManagerSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject rootSo = new(root);
            rootSo.FindProperty("worldPresenter").objectReferenceValue = presenter;
            rootSo.FindProperty("actorManager").objectReferenceValue = actorManager;
            rootSo.FindProperty("runtimeActorsRoot").objectReferenceValue = runtimeActorsRoot;
            rootSo.FindProperty("levelActorsRoot").objectReferenceValue = levelActorsRoot;
            rootSo.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(presenter);
            EditorUtility.SetDirty(actorManager);
            EditorUtility.SetDirty(root);
        }
    }
} // namespace JamUnity.Editor.World.Runtime
