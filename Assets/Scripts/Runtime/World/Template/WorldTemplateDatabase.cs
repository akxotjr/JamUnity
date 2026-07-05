using System;
using System.Collections.Generic;
using UnityEngine;

using JamUnity.Core.Data;

namespace JamUnity.World.Template
{
    [CreateAssetMenu(menuName = "JamUnity/World Template Database", fileName = "WorldTemplateDatabase")]
    public sealed class WorldTemplateDatabase : ListBackedDatabase<WorldTemplateData>
    {
        public const string DatabaseAssetPath = Core.Util.Path.WorldTemplateDatabaseAssetPath;
        public const string WorldTemplateDataRoot = "Assets/Data/WorldTemplates";
        public const string DefaultSharedDataPath = Core.Util.Path.WorldTemplatesPath;
    
        [SerializeField] private string worldTemplateAssetPath = DefaultSharedDataPath;
        [SerializeField] private int version = 1;
        [SerializeField] private List<WorldTemplateData> entries = new();
    
        [NonSerialized] private readonly Dictionary<string, WorldTemplateData> entriesByName = new(StringComparer.Ordinal);
        [NonSerialized] private readonly Dictionary<ulong, WorldTemplateData>  entriesByTemplateKey = new();
    
        public string WorldTemplateAssetPath => worldTemplateAssetPath?.Trim() ?? string.Empty;
        public string ResolvedWorldTemplateAssetPath => Core.Util.Path.ResolveProjectPath(WorldTemplateAssetPath);
        public int Version => version > 0 ? version : 1;
        public IReadOnlyList<WorldTemplateData> Entries => EntriesReadonly;
        public IReadOnlyDictionary<string, WorldTemplateData> EntriesByName
        {
            get
            {
                EnsureLookupBuilt();
                return entriesByName;
            }
        }
    
        public void SetWorldTemplateAssetPath(string value)
        {
            worldTemplateAssetPath = value?.Trim() ?? string.Empty;
        }
    
        public void SetVersion(int value)
        {
            version = value > 0 ? value : 1;
        }
    
        public void SetEntries(IEnumerable<WorldTemplateData> value)
        {
            SetEntriesInternal(value);
        }
    
        public void SortAndClean()
        {
            SortAndCleanInternal();
        }
    
        public bool TryGetTemplate(string templateName, out WorldTemplateData template)
        {
            EnsureLookupBuilt();
            template = null;
            string tmpName = templateName?.Trim() ?? string.Empty;
            return !string.IsNullOrWhiteSpace(tmpName)
                && entriesByName.TryGetValue(tmpName, out template)
                && template != null;
        }
    
        public bool TryGetTemplate(ulong templateKey, out WorldTemplateData template)
        {
            EnsureLookupBuilt();
            template = null;
            return templateKey != 0
                && entriesByTemplateKey.TryGetValue(templateKey, out template)
                && template != null;
        }
    
        protected override List<WorldTemplateData> EntryStorage
        {
            get => entries;
            set => entries = value;
        }
    
        protected override int CompareEntries(WorldTemplateData lhs, WorldTemplateData rhs)
        {
            return string.CompareOrdinal(lhs.AssetName, rhs.AssetName);
        }
    
        protected override void RebuildLookupCore()
        {
            entriesByName.Clear();
            entriesByTemplateKey.Clear();
    
            for (int i = 0; i < entries.Count; ++i)
            {
                WorldTemplateData entry = entries[i];
                if (entry == null)
                    continue;
    
                string assetName = entry.AssetName?.Trim() ?? string.Empty;
                if (!string.IsNullOrWhiteSpace(assetName) && !entriesByName.ContainsKey(assetName))
                    entriesByName.Add(assetName, entry);
    
                ulong key = entry.TemplateKey;
                if (key != 0 && !entriesByTemplateKey.ContainsKey(key))
                    entriesByTemplateKey.Add(key, entry);
            }
        }
    }
} // namespace JamUnity.World.Template
