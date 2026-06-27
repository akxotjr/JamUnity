
namespace JamUnity.Core.Data
{
    public interface IAssetData
    {
        string  AssetName { get; set; }
        ulong   AssetKey { get; }
    }
    
    public interface IAssetData<TDto> : IAssetData where TDto : IJsonDto
    {
        TDto ToDto();
        void FromDto(TDto dto);
    }
} // namespace JamUnity.Core.Data

