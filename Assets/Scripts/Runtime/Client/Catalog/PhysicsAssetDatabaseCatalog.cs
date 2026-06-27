using System;
using System.Collections.Generic;
using UnityEngine;

using JamUnity.Core.Data;
using JamUnity.Physics.Definition;

namespace JamUnity.Client.Catalog
{
    [CreateAssetMenu(menuName = "JamUnity/World/Physics Asset Database Catalog", fileName = "PhysicsAssetDatabaseCatalog")]
    public sealed class PhysicsAssetDatabaseCatalog : ListBackedDatabase<PhysicsAssetDatabaseCatalog.Entry>
    {
        [Serializable]
        public sealed class Entry
        {
            [SerializeField, HideInInspector] private string name;
            [SerializeField] private PhysicsAssetDatabase database;
    
            public string Name
            {
                get => name?.Trim() ?? string.Empty;
                set => name = value?.Trim() ?? string.Empty;
            }
    
            public PhysicsAssetDatabase Database
            {
                get => database;
                set => database = value;
            }
    
            public void SyncNameFromDatabase()
            {
                if (database == null)
                    return;
    
                string databaseName = database.name?.Trim() ?? string.Empty;
                if (!string.IsNullOrWhiteSpace(databaseName))
                    name = databaseName;
            }
        }
    
        [SerializeField] private List<Entry> entries = new();
    
        [NonSerialized] private readonly Dictionary<string, PhysicsAssetDatabase> databasesByName = new(StringComparer.Ordinal);
    
        public IReadOnlyList<Entry> Entries => entries;
    
        public void SetEntries(IEnumerable<Entry> value)
        {
            SetEntriesInternal(value);
        }
    
        public void SortAndClean()
        {
            SortAndCleanInternal();
        }
    
        public bool TryGetDatabase(string name, out PhysicsAssetDatabase database)
        {
            EnsureLookupBuilt();
            database = null;
            string normalized = name?.Trim() ?? string.Empty;
            return !string.IsNullOrWhiteSpace(normalized)
                && databasesByName.TryGetValue(normalized, out database)
                && database != null;
        }
    
        protected override List<Entry> EntryStorage
        {
            get => entries;
            set => entries = value;
        }
    
        protected override void NormalizeEntry(Entry entry)
        {
            entry.SyncNameFromDatabase();
            entry.Name = entry.Name;
        }
    
        protected override int CompareEntries(Entry lhs, Entry rhs)
        {
            return string.CompareOrdinal(lhs.Name, rhs.Name);
        }
    
        protected override void RebuildLookupCore()
        {
            databasesByName.Clear();
            if (entries == null)
                return;
    
            for (int i = 0; i < entries.Count; ++i)
            {
                Entry entry = entries[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.Name) || entry.Database == null)
                    continue;
    
                if (!databasesByName.ContainsKey(entry.Name))
                    databasesByName.Add(entry.Name, entry.Database);
            }
        }
    }
    
} // namespace JamUnity.Client.Catalog


