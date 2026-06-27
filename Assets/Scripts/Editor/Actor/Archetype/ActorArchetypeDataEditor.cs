using UnityEditor;
using UnityEngine;
using JamUnity.Actor.Archetype;
using JamUnity.Actor.Runtime;
using JamUnity.Editor.Actor.Runtime;
using JamUnity.Physics.Definition;

namespace JamUnity.Editor.Actor.Archetype
{
    [CustomEditor(typeof(ActorArchetypeData))]
    public sealed class ActorArchetypeDataEditor : UnityEditor.Editor
    {
        private SerializedProperty assetNameProp;
        private SerializedProperty archetypeKeyOverrideProp;
        private SerializedProperty actorPrefabProp;

    private void OnEnable()
    {
        assetNameProp            = serializedObject.FindProperty("assetName");
        archetypeKeyOverrideProp = serializedObject.FindProperty("archetypeKeyOverride");
        actorPrefabProp          = serializedObject.FindProperty("actorPrefab");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        var actorData = (ActorArchetypeData)target;

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Import Archetypes"))
        {
            if (!ActorArchetypeImporter.TryImportActorArchetypes(out string message))
                Debug.LogError(message);
        }
        if (GUILayout.Button("Export Archetypes"))
        {
            if (!ActorArchetypeExporter.TryExportActorArchetypes(out _, out string message))
                Debug.LogError(message);
        }
        if (GUILayout.Button("Validate"))
        {
            if (ActorArchetypeImporter.TryValidateActorArchetypesImport(out string message))
                Debug.Log(message);
            else
                Debug.LogError(message);
        }
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.Space();

        EditorGUILayout.PropertyField(assetNameProp, new GUIContent("Asset Name"));
        EditorGUILayout.PropertyField(archetypeKeyOverrideProp);
        EditorGUILayout.PropertyField(actorPrefabProp, new GUIContent("Actor Prefab"));

        using (new EditorGUI.DisabledScope(true))
        {
            EditorGUILayout.TextField("Resolved Archetype Key", actorData.ArchetypeKey);
            if (actorData.TryGetPhysicsPrefabAuthoring(out PhysicsPrefabAuthoring physicsAuthoring))
                EditorGUILayout.ObjectField("Physics Template", physicsAuthoring.Template, typeof(ActorTemplateData), false);
        }

        DrawWarnings(actorData);

        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("Actor Authoring", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Actor Prefab 기준 구조: root = ActorRootMarker, child Visual = optional, child Physical = optional. Physical이 필요하면 Add Physical Part로 추가하고, 있으면 ActorPhysicalMarker + PhysicsPrefabAuthoring가 필요합니다.", MessageType.Info);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Create Actor Root"))
        {
            GameObject created = ActorCreationEditor.CreateActorRootInstance();
            Selection.activeGameObject = created;
        }

        if (GUILayout.Button("Create Prefab And Link"))
        {
            ActorCreationEditor.CreateActorPrefabAndLink(actorData);
        }
        EditorGUILayout.EndHorizontal();

        if (Selection.activeGameObject != null && GUILayout.Button("Save Selected ActorRoot And Link"))
        {
            ActorCreationEditor.SaveActorRootAsPrefabAndLink(actorData, Selection.activeGameObject);
        }

        serializedObject.ApplyModifiedProperties();
    }

    private static void DrawWarnings(ActorArchetypeData actorData)
    {
        if (actorData.ActorPrefab == null)
        {
            EditorGUILayout.HelpBox("Actor Prefab이 비어 있습니다.", MessageType.Warning);
            return;
        }

        if (!actorData.HasActorRootMarker())
            EditorGUILayout.HelpBox("actorPrefab root에 ActorRootMarker가 필요합니다.", MessageType.Warning);

        if (actorData.HasPhysicalChild() && !actorData.TryGetPhysicsPrefabAuthoring(out _))
            EditorGUILayout.HelpBox("actorPrefab의 Physical 아래에 PhysicsPrefabAuthoring가 필요합니다.", MessageType.Warning);
        else if (actorData.TryGetPhysicsPrefabAuthoring(out PhysicsPrefabAuthoring physicsAuthoring) && physicsAuthoring.Template == null)
            EditorGUILayout.HelpBox("actorPrefab의 PhysicsPrefabAuthoring.Template이 비어 있습니다.", MessageType.Warning);

        if (!actorData.HasVisualChild())
            EditorGUILayout.HelpBox("Visual child는 optional입니다. 보이지 않는 actor가 아니면 두는 편이 좋습니다.", MessageType.Info);
    }
    }
} // namespace JamUnity.Editor.Actor.Archetype
