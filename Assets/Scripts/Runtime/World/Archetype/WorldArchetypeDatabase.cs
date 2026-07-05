using System;
using System.Collections.Generic;
using UnityEngine;

using JamUnity.Core.Data;

namespace JamUnity.World.Archetype
{
    [CreateAssetMenu(menuName = "JamUnity/World Archetype Database", fileName = "WorldArchetypeDatabase")]
    public sealed class WorldArchetypeDatabase : ListBackedDatabase<WorldArchetypeData>
    {
        public const string DatabaseAssetPath = Core.Util.Path.WorldArchetypeDatabaseAssetPath;
        public const string WorldArchetypeDataRoot = "Assets/Data/WorldArchetypes";
        public const string DefaultSharedDataPath = Core.Util.Path.WorldArchetypesPath;
    
        [SerializeField] private string worldArchetypesAssetPath = DefaultSharedDataPath;
        [SerializeField] private int    version = 1;
        [SerializeField] private List<WorldArchetypeData> entries = new();
    
        [NonSerialized] private readonly Dictionary<string, WorldArchetypeData> entriesByName = new(StringComparer.Ordinal);
        [NonSerialized] private readonly Dictionary<ulong, WorldArchetypeData>  entriesByTemplateKey = new();
        [NonSerialized] private readonly Dictionary<ulong, WorldArchetypeData>  entriesByArchetypeKey = new();
    
        public string WorldArchetypesAssetPath => worldArchetypesAssetPath?.Trim() ?? string.Empty;
        public string ResolvedWorldArchetypesAssetPath => Core.Util.Path.ResolveProjectPath(WorldArchetypesAssetPath);
        public int Version => version > 0 ? version : 1;
        public IReadOnlyList<WorldArchetypeData> Entries => EntriesReadonly;
        public IReadOnlyDictionary<string, WorldArchetypeData> EntriesByName
        {
            get
            {
                EnsureLookupBuilt();
                return entriesByName;
            }
        }
    
        public void SetWorldArchetypesAssetPath(string value)
        {
            worldArchetypesAssetPath = value?.Trim() ?? string.Empty;
        }
    
        public void SetVersion(int value)
        {
            version = value > 0 ? value : 1;
        }
    
        public void SetEntries(IEnumerable<WorldArchetypeData> value)
        {
            SetEntriesInternal(value);
        }
    
        public void SortAndClean()
        {
            SortAndCleanInternal();
        }
    
        public bool TryGetArchetype(string archetypeName, out WorldArchetypeData archetype)
        {
            EnsureLookupBuilt();
            archetype = null;
            string assetName = archetypeName?.Trim() ?? string.Empty;
            return !string.IsNullOrWhiteSpace(assetName)
                && entriesByName.TryGetValue(assetName, out archetype)
                && archetype != null;
        }
    
        public bool TryGetArchetypeByTemplateKey(ulong templateKey, out WorldArchetypeData archetype)
        {
            EnsureLookupBuilt();
            archetype = null;
            return templateKey != 0
                && entriesByTemplateKey.TryGetValue(templateKey, out archetype)
                && archetype != null;
        }
    
        public bool TryGetArchetypeByArchetypeKey(ulong archetypeKey, out WorldArchetypeData archetype)
        {
            EnsureLookupBuilt();
            archetype = null;
            return archetypeKey != 0
                && entriesByArchetypeKey.TryGetValue(archetypeKey, out archetype)
                && archetype != null;
        }
    
        protected override List<WorldArchetypeData> EntryStorage
        {
            get => entries;
            set => entries = value;
        }
    
        protected override int CompareEntries(WorldArchetypeData lhs, WorldArchetypeData rhs)
        {
            return string.CompareOrdinal(lhs.AssetName, rhs.AssetName);
        }
    
        protected override void RebuildLookupCore()
        {
            entriesByName.Clear();
            entriesByTemplateKey.Clear();
            entriesByArchetypeKey.Clear();
    
            for (int i = 0; i < entries.Count; ++i)
            {
                WorldArchetypeData entry = entries[i];
                if (entry == null)
                    continue;
    
                string assetName = entry.AssetName?.Trim() ?? string.Empty;
                if (!string.IsNullOrWhiteSpace(assetName))
                    entriesByName.TryAdd(assetName, entry);
    
                ulong templateKey = entry.TemplateKey;
                if (templateKey != 0)
                    entriesByTemplateKey.TryAdd(templateKey, entry);

                ulong archetypeKey = entry.ArchetypeKey;
                if (archetypeKey != 0)
                    entriesByArchetypeKey.TryAdd(archetypeKey, entry);
            }
        }
    }
    
} // namespace JamUnity.World.Archetype
