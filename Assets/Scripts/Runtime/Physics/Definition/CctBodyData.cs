using UnityEngine;

using JamUnity.Core.Data;

namespace JamUnity.Physics.Definition
{
    [CreateAssetMenu(menuName = "JamUnity/Physics/CCT Body Data", fileName = "CctBodyData")]
    public sealed class CctBodyData : AssetData<CctBodyDto>
    {
        [SerializeField] private float          radius          = 0.5f;
        [SerializeField] private float          height          = 1f;
        [SerializeField] private MaterialData   material;
        [SerializeField] private float          density         = 10f;
        [SerializeField] private eCCTPolicy     policy          = eCCTPolicy.Default;
        [SerializeField] private float          slopeLimit      = 0.707f;
        [SerializeField] private float          invisibleWallHeight;
        [SerializeField] private float          maxJumpHeight;
        [SerializeField] private float          contactOffset   = 0.1f;
        [SerializeField] private float          stepOffset      = 0.5f;
        [SerializeField] private float          scaleCoeff      = 0.8f;
        [SerializeField] private float          volumeGrowth    = 1.5f;

        public MaterialData Material => material;

        public override CctBodyDto ToDto()
        {
            return new CctBodyDto
            {
                radius              = radius,
                height              = height,
                material            = HandleRef.FromAsset(material),
                density             = density,
                policy              = policy,
                slopeLimit          = slopeLimit,
                invisibleWallHeight = invisibleWallHeight,
                maxJumpHeight       = maxJumpHeight,
                contactOffset       = contactOffset,
                stepOffset          = stepOffset,
                scaleCoeff          = scaleCoeff,
                volumeGrowth        = volumeGrowth,
            };
        }

        public override void FromDto(CctBodyDto dto)
        {
            if (dto == null) return;

            radius              = dto.radius;
            height              = dto.height;
            density             = dto.density;
            policy              = dto.policy;
            slopeLimit          = dto.slopeLimit;
            invisibleWallHeight = dto.invisibleWallHeight;
            maxJumpHeight       = dto.maxJumpHeight;
            contactOffset       = dto.contactOffset;
            stepOffset          = dto.stepOffset;
            scaleCoeff          = dto.scaleCoeff;
            volumeGrowth        = dto.volumeGrowth;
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
