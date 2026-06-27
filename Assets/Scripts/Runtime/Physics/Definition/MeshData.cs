using UnityEngine;

using JamUnity.Core.Data;

namespace JamUnity.Physics.Definition
{
    [CreateAssetMenu(menuName = "JamUnity/Physics/Mesh Data", fileName = "PhysicsMeshData")]
    public sealed class MeshData : AssetData<MeshDto>
    {
        [SerializeField] private eMeshType  type;
        [SerializeField] private string     cookedPath      = string.Empty;
        [SerializeField] private string     srcPath         = string.Empty;
        [SerializeField] private int        srcMeshIndex;
        [SerializeField] private int        srcPrimitiveIndex;
    
        public eMeshType Type => type;
        public string CookedPath => cookedPath?.Trim() ?? string.Empty;
    
        public override MeshDto ToDto()
        {
            return new MeshDto
            {
                type                = type,
                cookedPath          = CookedPath,
                srcPath             = srcPath?.Trim() ?? string.Empty,
                srcMeshIndex        = srcMeshIndex,
                srcPrimitiveIndex   = srcPrimitiveIndex,
            };
        }
    
        public override void FromDto(MeshDto dto)
        {
            if (dto == null) return;
    
            type                = dto.type;
            cookedPath          = dto.cookedPath?.Trim() ?? string.Empty;
            srcPath             = dto.srcPath?.Trim() ?? string.Empty;
            srcMeshIndex        = dto.srcMeshIndex;
            srcPrimitiveIndex   = dto.srcPrimitiveIndex;
            SyncAssetIdentity();
        }
    
        protected override ulong ComputeDerivedAssetKey()
        {
            return PhysicsAssetDatabase.MakeHandleKey(AssetName);
        }
    
        private void OnValidate()
        {
            SyncAssetIdentity();
        }
    }
    
} // namespace JamUnity.Physics.Definition

