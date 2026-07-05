using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

using JamUnity.Core.Data;
using JamUnity.World.Runtime;

namespace JamUnity.World.Presentation
{
    [CreateAssetMenu(menuName = "JamUnity/World Presentation Database", fileName = "WorldPresentationDatabase")]
    public sealed class WorldPresentationDatabase : ListBackedDatabase<WorldPresentationDatabase.Entry>
    {
        public const string DatabaseAssetPath = Core.Util.Path.WorldPresentationDatabaseAssetPath;

        [Serializable]
        public class PresentationBinding
        {
            [SerializeField] protected string      presentationName;
            [SerializeField] protected WorldRoot worldRootPrefab;
    
            public string PresentationName
            {
                get => presentationName?.Trim() ?? string.Empty;
                set => presentationName = value?.Trim() ?? string.Empty;
            }
    
            public WorldRoot WorldRootPrefab
            {
                get => worldRootPrefab;
                set => worldRootPrefab = value;
            }
        }
    
        [Serializable]
        public sealed class Entry : PresentationBinding
        {
        }
    
        [SerializeField] private List<Entry> entries = new();
    
        [NonSerialized] private readonly Dictionary<string, Entry> entriesByPresentationName = new(StringComparer.OrdinalIgnoreCase);
    
        public IReadOnlyList<Entry> Entries => EntriesReadonly;
    
        public void SetEntries(IEnumerable<Entry> value)
        {
            SetEntriesInternal(value);
        }
    
        public void SortAndClean()
        {
            SortAndCleanInternal();
        }
    
        public bool TryGetPresentationBinding(string presentationName, out PresentationBinding binding)
        {
            EnsureLookupBuilt();
            binding = null;
            string assetName = presentationName?.Trim() ?? string.Empty;
            return !string.IsNullOrWhiteSpace(assetName)
                && entriesByPresentationName.TryGetValue(assetName, out Entry entry)
                && (binding = entry) != null;
        }
    
        public bool TryGetWorldRootPrefab(string presentationName, out WorldRoot worldRootPrefab)
        {
            worldRootPrefab = null;
            return TryGetPresentationBinding(presentationName, out PresentationBinding binding)
                && (worldRootPrefab = binding.WorldRootPrefab) != null;
        }
    
        protected override List<Entry> EntryStorage
        {
            get => entries;
            set => entries = value;
        }
    
        protected override void NormalizeEntry(Entry entry)
        {
            entry.PresentationName = entry.PresentationName;
        }
    
        protected override int CompareEntries(Entry lhs, Entry rhs)
        {
            return string.CompareOrdinal(lhs.PresentationName, rhs.PresentationName);
        }
    
        protected override void RebuildLookupCore()
        {
            entriesByPresentationName.Clear();
            if (entries == null)
                return;
    
            for (int i = 0; i < entries.Count; ++i)
            {
                Entry entry = entries[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.PresentationName) || entriesByPresentationName.ContainsKey(entry.PresentationName))
                    continue;
    
                entriesByPresentationName.Add(entry.PresentationName, entry);
            }
        }
    }

} // namespace JamUnity.World.Presentation
