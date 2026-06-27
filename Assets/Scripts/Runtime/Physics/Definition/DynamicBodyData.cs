using UnityEngine;

using JamUnity.Core.Data;

namespace JamUnity.Physics.Definition
{
    [CreateAssetMenu(menuName = "JamUnity/Physics/Dynamic Body Data", fileName = "DynamicBodyData")]
    public sealed class DynamicBodyData : AssetData<DynamicBodyDto>
    {
        [SerializeField] private float   density        = 1f;
        [SerializeField] private Vector3 linearVelocity;
        [SerializeField] private Vector3 angularVelocity;
        [SerializeField] private float   linearDamping;
        [SerializeField] private float   angularDamping;
    
        public override DynamicBodyDto ToDto()
        {
            return new DynamicBodyDto
            {
                density         = density,
                linearVelocity  = PhysicsDtoUtil.ToArray(linearVelocity),
                angularVelocity = PhysicsDtoUtil.ToArray(angularVelocity),
                linearDamping   = linearDamping,
                angularDamping  = angularDamping,
            };
        }
    
        public override void FromDto(DynamicBodyDto dto)
        {
            if (dto == null) return;
    
            density         = dto.density;
            linearVelocity  = PhysicsDtoUtil.ToVector3(dto.linearVelocity);
            angularVelocity = PhysicsDtoUtil.ToVector3(dto.angularVelocity);
            linearDamping   = dto.linearDamping;
            angularDamping  = dto.angularDamping;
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

