using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

using JamUnity.Client.Runtime;
using JamUnity.Core.Input;
using JamUnity.Core.Network;
using JamUnity.World.Runtime;

namespace JamUnity.Editor.Client.Runtime
{
    public static class ClientRootCreationEditor
    {
        [MenuItem("GameObject/JamUnity/Create Client Root", false, 11)]
        public static void CreateClientRootMenu()
        {
            GameObject clientRoot = CreateClientRootInstance();
            Selection.activeGameObject = clientRoot;
        }

        [MenuItem("GameObject/JamUnity/Create Client Root", true)]
        private static bool ValidateCreateClientRootMenu()
        {
            return true;
        }

        public static GameObject CreateClientRootInstance(string rootName = "ClientRoot")
        {
            GameObject clientRoot = new(rootName);
            GameObjectUtility.SetParentAndAlign(clientRoot, Selection.activeGameObject);

            NetworkDriver networkDriver = clientRoot.AddComponent<NetworkDriver>();
            WorldManager worldManager = clientRoot.AddComponent<WorldManager>();
            InputAdapter inputAdapter = clientRoot.AddComponent<InputAdapter>();
            ClientRoot root = clientRoot.AddComponent<ClientRoot>();

            WireClientRootReferences(root, networkDriver, worldManager, inputAdapter);

            Undo.RegisterCreatedObjectUndo(clientRoot, "Create Client Root");
            EditorSceneManager.MarkSceneDirty(clientRoot.scene);
            return clientRoot;
        }

        private static void WireClientRootReferences(
            ClientRoot root,
            NetworkDriver networkDriver,
            WorldManager worldManager,
            InputAdapter inputAdapter)
        {
            SerializedObject rootSo = new(root);
            rootSo.FindProperty("networkDriver").objectReferenceValue = networkDriver;
            rootSo.FindProperty("worldManager").objectReferenceValue = worldManager;
            rootSo.FindProperty("inputAdapter").objectReferenceValue = inputAdapter;
            rootSo.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(root);
            EditorUtility.SetDirty(networkDriver);
            EditorUtility.SetDirty(worldManager);
            EditorUtility.SetDirty(inputAdapter);
        }
    }
} // namespace JamUnity.Editor.Client.Runtime
