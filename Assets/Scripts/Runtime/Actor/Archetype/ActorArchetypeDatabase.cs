using System;
using System.Collections.Generic;
using UnityEngine;

using JamUnity.Core.Data;
using SharedGen = JamUnity.SharedData.Generated;

namespace JamUnity.Actor.Archetype
{
    [CreateAssetMenu(menuName = "JamUnity/Actor Archetype Database", fileName = "ActorArchetypeDatabase")]
    public sealed class ActorArchetypeDatabase : ListBackedDatabase<ActorArchetypeData>
    {
        public const string DatabaseAssetPath = "Assets/Data/ActorArchetypeDatabase.asset";
        public const string ActorArchetypeDataRoot = "Assets/Data/ActorArchetypes";
        public const string DefaultSharedDataPath = Core.Util.Path.ActorArchetypesPath;

        [SerializeField] private string                     sharedDataPath      = DefaultSharedDataPath;
        [SerializeField] private int                        sharedDataVersion   = 1;
        [SerializeField] private List<ActorArchetypeData>   archetypes          = new();

        [NonSerialized] private readonly Dictionary<string, ActorArchetypeData> archetypesByName = new(StringComparer.Ordinal);
        [NonSerialized] private readonly Dictionary<ulong, ActorArchetypeData>  archetypesByKey  = new();
        
        public string                   SharedDataPath      => sharedDataPath;
        public int                      SharedDataVersion   => sharedDataVersion;
        public List<ActorArchetypeData> Archetypes          => archetypes;
        public IReadOnlyDictionary<string, ActorArchetypeData> ArchetypesByName
        {
            get
            {
                EnsureLookupBuilt();
                return archetypesByName;
            }
        }

        public void ApplySharedSync(int version, List<ActorArchetypeData> syncedArchetypes)
        {
            sharedDataVersion = version > 0 ? version : 1;
            archetypes.Clear();
            if (syncedArchetypes != null)
                archetypes.AddRange(syncedArchetypes);
            SortAndCleanInternal();
        }

        public bool TryValidateEntries(out List<string> errors)
        {
            EnsureLookupBuilt();
            errors = new List<string>();

            var seenNames = new HashSet<string>(StringComparer.Ordinal);
            var seenKeys = new Dictionary<ulong, string>();

            for (int i = 0; i < archetypes.Count; ++i)
            {
                ActorArchetypeData archetype = archetypes[i];
                if (archetype == null)
                {
                    errors.Add($"Entry #{i} is null.");
                    continue;
                }

                string name = archetype.AssetName?.Trim() ?? string.Empty;
                string label = string.IsNullOrWhiteSpace(name) ? $"row#{i}" : name;
                if (string.IsNullOrWhiteSpace(name))
                {
                    errors.Add($"[{label}] AssetName is empty.");
                    continue;
                }

                if (!seenNames.Add(name))
                    errors.Add($"Duplicate archetype AssetName '{name}'.");

                if (!archetype.TryGetArchetypeKey(out ulong archetypeKey) || archetypeKey == 0)
                {
                    errors.Add($"[{label}] ArchetypeKey is invalid.");
                    continue;
                }

                if (seenKeys.TryGetValue(archetypeKey, out string existing))
                    errors.Add($"[{label}] duplicate archetypeKey {archetypeKey} already used by {existing}.");
                else
                    seenKeys.Add(archetypeKey, label);
            }

            return errors.Count == 0;
        }

        public bool TryGetArchetype(string archetypeName, out ActorArchetypeData archetype)
        {
            EnsureLookupBuilt();
            archetype = null;

            string name = archetypeName?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(name))
                return false;

            return archetypesByName.TryGetValue(name, out archetype) && archetype != null;
        }

        public bool TryGetArchetype(ulong archetypeKey, out ActorArchetypeData archetype)
        {
            EnsureLookupBuilt();
            if (archetypeKey == 0)
            {
                archetype = null;
                return false;
            }

            return archetypesByKey.TryGetValue(archetypeKey, out archetype) && archetype != null;
        }

        public bool TryGetActorPrefab(ulong archetypeKey, out GameObject actorPrefab)
        {
            actorPrefab = null;
            if (!TryGetArchetype(archetypeKey, out ActorArchetypeData archetype) || archetype == null)
                return false;

            actorPrefab = archetype.ActorPrefab;
            return actorPrefab != null;
        }

        public bool TryBuildSharedRows(out Dictionary<string, SharedGen.ActorArchetypeDto> rows, out List<string> errors)
        {
            rows = new Dictionary<string, SharedGen.ActorArchetypeDto>(StringComparer.Ordinal);
            if (!TryValidateEntries(out errors))
                return false;

            for (int i = 0; i < archetypes.Count; ++i)
            {
                ActorArchetypeData archetype = archetypes[i];
                if (archetype == null)
                    continue;

                string name = archetype.AssetName?.Trim() ?? string.Empty;
                SharedGen.ActorArchetypeDto dto = archetype.ToDto();
                if (dto == null)
                {
                    errors.Add($"[{name}] failed to build dto from ActorArchetypeData.");
                    continue;
                }

                rows[name] = dto;
            }

            if (errors.Count != 0)
                return false;

            rows = BuildSortedSharedMap(rows);
            return true;
        }

        protected override List<ActorArchetypeData> EntryStorage
        {
            get => archetypes;
            set => archetypes = value;
        }

        protected override int CompareEntries(ActorArchetypeData lhs, ActorArchetypeData rhs)
        {
            return string.CompareOrdinal(lhs.AssetName, rhs.AssetName);
        }

        protected override void RebuildLookupCore()
        {
            archetypesByName.Clear();
            archetypesByKey.Clear();

            for (int i = 0; i < archetypes.Count; ++i)
            {
                ActorArchetypeData archetype = archetypes[i];
                if (archetype == null)
                    continue;

                string name = archetype.AssetName?.Trim() ?? string.Empty;
                if (!string.IsNullOrWhiteSpace(name) && !archetypesByName.ContainsKey(name))
                    archetypesByName.Add(name, archetype);

                if (archetype.TryGetArchetypeKey(out ulong archetypeKey) && archetypeKey != 0 && !archetypesByKey.ContainsKey(archetypeKey))
                    archetypesByKey.Add(archetypeKey, archetype);
            }
        }

        private static Dictionary<string, SharedGen.ActorArchetypeDto> BuildSortedSharedMap(Dictionary<string, SharedGen.ActorArchetypeDto> source)
        {
            var result = new Dictionary<string, SharedGen.ActorArchetypeDto>(source.Count, StringComparer.Ordinal);
            var names = new List<string>(source.Keys);
            names.Sort(StringComparer.Ordinal);
            for (int i = 0; i < names.Count; ++i)
                result.Add(names[i], source[names[i]]);
            return result;
        }
    }
    
} // namespace JamUnity.Actor.Archetype
