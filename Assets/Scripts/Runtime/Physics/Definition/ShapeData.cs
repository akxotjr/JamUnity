using UnityEngine;

using JamUnity.Core.Data;

namespace JamUnity.Physics.Definition
{
    [CreateAssetMenu(menuName = "JamUnity/Physics/Shape Data", fileName = "PhysicsShapeData")]
    public sealed class ShapeData : AssetData<ShapeDto>
    {
        [SerializeField] private eShapeType     type;
        [SerializeField] private Vector3        localPosition;
        [SerializeField] private Quaternion     localRotation = Quaternion.identity;
        [SerializeField] private MaterialData   material;
        [SerializeField] private eShapeFlag     shapeFlag;
        [SerializeField] private FilterData   simFilter;
        [SerializeField] private FilterData   qryFilter;
        [SerializeField] private float          contactOffset;
        [SerializeField] private float          restOffset  = 0.02f;
        [SerializeField] private Vector3        halfExtents = Vector3.one * 0.5f;
        [SerializeField] private float          radius      = 0.5f;
        [SerializeField] private float          halfHeight  = 0.5f;
        [SerializeField] private MeshData       mesh;
    
        public eShapeType   Type     => type;
        public MaterialData Material => material;
        public MeshData     Mesh     => mesh;
    
        public override ShapeDto ToDto()
        {
            return new ShapeDto
            {
                type      = type,
                localPose = new PoseDto
                {
                    p = PhysicsDtoUtil.ToArray(localPosition),
                    q = PhysicsDtoUtil.ToArray(localRotation),
                },
                material        = HandleRef.FromAsset(material),
                shapeFlag       = shapeFlag,
                simFilter       = simFilter,
                qryFilter       = qryFilter,
                contactOffset   = contactOffset,
                restOffset      = restOffset,
                halfExtents     = PhysicsDtoUtil.ToArray(halfExtents),
                radius          = radius,
                halfHeight      = halfHeight,
                mesh            = HandleRef.FromAsset(mesh),
            };
        }
    
        public override void FromDto(ShapeDto dto)
        {
            if (dto == null) return;
    
            type            = dto.type;
            localPosition   = PhysicsDtoUtil.ToVector3(dto.localPose?.p);
            localRotation   = PhysicsDtoUtil.ToQuaternion(dto.localPose?.q);
            shapeFlag       = dto.shapeFlag;
            simFilter       = dto.simFilter;
            qryFilter       = dto.qryFilter;
            contactOffset   = dto.contactOffset;
            restOffset      = dto.restOffset;
            halfExtents     = PhysicsDtoUtil.ToVector3(dto.halfExtents);
            radius          = dto.radius;
            halfHeight      = dto.halfHeight;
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

