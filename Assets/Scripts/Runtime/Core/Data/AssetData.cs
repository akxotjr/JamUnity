using UnityEngine;

namespace JamUnity.Core.Data
{
    public abstract class AssetData : ScriptableObject, IAssetData
    {
        [SerializeField] private string assetName;
        [SerializeField, HideInInspector] private ulong assetKey;
    
        public virtual string AssetName
        {
            get => assetName?.Trim() ?? string.Empty;
            set => assetName = value?.Trim() ?? string.Empty;
        }
    
        public virtual ulong AssetKey => assetKey;
    
        protected void EnsureAssetNameInitialized()
        {
            if (string.IsNullOrWhiteSpace(assetName))
                assetName = name;
        }
    
        protected virtual ulong ComputeDerivedAssetKey()
        {
            return 0;
        }
    
        protected void SyncAssetIdentity()
        {
            EnsureAssetNameInitialized();
            assetKey = ComputeDerivedAssetKey();
        }
    
        protected void SetSerializedAssetKey(ulong value)
        {
            assetKey = value;
        }
    }
    
    public abstract class AssetData<TDto> : AssetData, IAssetData<TDto>
        where TDto : IJsonDto
    {
        public abstract TDto ToDto();
        public abstract void FromDto(TDto dto);
    }
    
} // namespace JamUnity.Core.Data

