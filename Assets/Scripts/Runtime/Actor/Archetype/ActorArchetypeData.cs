using System;
using System.Globalization;
using UnityEngine;

using JamUnity.Core.Data;
using JamUnity.Actor.Runtime;
using JamUnity.Physics.Definition;

namespace JamUnity.Actor.Archetype
{ 
    [CreateAssetMenu(menuName = "JamUnity/Actor Archetype Data", fileName = "ActorArchetypeData")]
    public sealed class ActorArchetypeData : AssetData<ActorArchetypeDto>
    {
        [SerializeField] private string     archetypeKeyOverride;
        [SerializeField, HideInInspector] private string archetypeKey;
        [SerializeField] private GameObject actorPrefab;

        public string ArchetypeName         => AssetName;
        public string ArchetypeKeyOverride  => archetypeKeyOverride;
        public string ArchetypeKey          => archetypeKey;

        public override ulong AssetKey
        {
            get
            {
                if (!TryGetArchetypeKey(out ulong key) || key == 0)
                    return 0;

                return key;
            }
        }
        public GameObject ActorPrefab => actorPrefab;

        public bool TryGetPhysicsPrefabAuthoring(out PhysicsPrefabAuthoring authoring)
        {
            authoring = null;
            if (actorPrefab == null)
                return false;

            ActorPhysicalMarker physicalMarker = actorPrefab.GetComponentInChildren<ActorPhysicalMarker>(true);
            if (physicalMarker != null)
                authoring = physicalMarker.GetComponent<PhysicsPrefabAuthoring>();

            if (authoring == null)
                authoring = actorPrefab.GetComponentInChildren<PhysicsPrefabAuthoring>(true);

            return authoring != null;
        }

        public override ActorArchetypeDto ToDto()
        {
            string name = AssetName;
            if (string.IsNullOrWhiteSpace(name))
                return null;
            if (!TryGetArchetypeKey(out ulong key) || key == 0)
                return null;

            ActorTemplateData physicsTemplate = null;
            if (TryGetPhysicsPrefabAuthoring(out PhysicsPrefabAuthoring physicsAuthoring))
                physicsTemplate = physicsAuthoring.Template;

            string physicsPrefab = physicsTemplate != null ? physicsTemplate.AssetName?.Trim() ?? string.Empty : string.Empty;
            ulong physicsPrefabKey = physicsTemplate != null ? physicsTemplate.AssetKey : 0;

            return new ActorArchetypeDto
            {
                archetypeKey = key,
                physicsPrefab = physicsPrefab,
                physicsPrefabKey = physicsPrefabKey,
            };
        }

        public override void FromDto(ActorArchetypeDto dto)
        {
            if (dto == null)
                return;

            ulong expectedKey = MakeArchetypeKey(AssetName);
            archetypeKeyOverride = dto.archetypeKey != 0 && dto.archetypeKey != expectedKey
                ? dto.archetypeKey.ToString(CultureInfo.InvariantCulture)
                : string.Empty;

            SyncDerivedFields();
        }

        public void SetArchetypeName(string value)
        {
            AssetName = value;
            SyncDerivedFields();
        }

        public void SetArchetypeKeyOverride(string value)
        {
            archetypeKeyOverride = value?.Trim() ?? string.Empty;
            SyncDerivedFields();
        }

        public void SetActorPrefab(GameObject value)
        {
            actorPrefab = value;
        }

        public bool HasVisualChild()
        {
            if (actorPrefab == null)
                return false;

            if (actorPrefab.GetComponentInChildren<ActorVisualMarker>(true) != null)
                return true;

            return TryFindNamedChild("Visual", out _);
        }

        public bool HasPhysicalChild()
        {
            if (actorPrefab == null)
                return false;

            if (actorPrefab.GetComponentInChildren<ActorPhysicalMarker>(true) != null)
                return true;

            return TryFindNamedChild("Physical", out _);
        }

        public bool HasActorRootMarker()
        {
            return actorPrefab != null && actorPrefab.GetComponent<ActorRootMarker>() != null;
        }

        public bool TryGetArchetypeKey(out ulong key)
        {
            if (!string.IsNullOrWhiteSpace(archetypeKeyOverride))
                return TryParseKey(archetypeKeyOverride, out key);

            return TryParseKey(archetypeKey, out key);
        }

        public static ulong MakeArchetypeKey(string archetypeName)
        {
            return Core.Util.StableKey.MakeStableKey(archetypeName);
        }

        public static bool TryParseKey(string raw, out ulong key)
        {
            return Core.Util.StableKey.TryParseUlongKey(raw, out key);
        }

        public void SyncDerivedFields()
        {
            if (!string.IsNullOrWhiteSpace(archetypeKeyOverride))
            {
                if (TryParseKey(archetypeKeyOverride, out ulong overrideKey) && overrideKey != 0)
                    archetypeKey = overrideKey.ToString(CultureInfo.InvariantCulture);
                return;
            }

            ulong key = MakeArchetypeKey(AssetName);
            archetypeKey = key != 0 ? key.ToString(CultureInfo.InvariantCulture) : string.Empty;
        }

        private void OnValidate()
        {
            EnsureAssetNameInitialized();
            SyncDerivedFields();
        }

        private bool TryFindNamedChild(string childName, out Transform child)
        {
            child = null;
            if (actorPrefab == null)
                return false;

            Transform root = actorPrefab.transform;
            for (int i = 0; i < root.childCount; ++i)
            {
                Transform current = root.GetChild(i);
                if (string.Equals(current.name, childName, StringComparison.Ordinal))
                {
                    child = current;
                    return true;
                }
            }

            return false;
        }
    }
    
} // namespace JamUnity.Actor.Archetype
