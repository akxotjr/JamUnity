using UnityEngine;

using JamUnity.Core.Data;

namespace JamUnity.Physics.Definition
{
    [CreateAssetMenu(menuName = "JamUnity/Physics/Projectile Config Data", fileName = "ProjectileConfigData")]
    public sealed class ProjectileConfigData : AssetData<ProjectileConfigDto>
    {
        [SerializeField] private eProjectileKind        kind;
        [SerializeField] private eProjectileMotionModel motionModel;
        [SerializeField] private Vector3                initialVelocity;
        [SerializeField] private float                  gravityScale    = 1f;
        [SerializeField] private eProjectileHitModel    hitModel;
        [SerializeField] private bool                   useShapeSweep   = true;
        [SerializeField] private bool                   fallbackRaycast = true;
        [SerializeField] private FilterData           requestFd;
        [SerializeField] private float                  maxRange        = 100f;
        [SerializeField] private float                  maxLifetime     = 5f;

        public override ProjectileConfigDto ToDto()
        {
            return new ProjectileConfigDto
            {
                kind   = kind,
                motion = new ProjectileMotionConfigDto
                {
                    model           = motionModel,
                    initialVelocity = PhysicsDtoUtil.ToArray(initialVelocity),
                    gravityScale    = gravityScale,
                },
                hit = new ProjectileHitConfigDto
                {
                    model           = hitModel,
                    useShapeSweep   = useShapeSweep,
                    fallbackRaycast = fallbackRaycast,
                    requestFd       = requestFd,
                },
                lifetime = new ProjectileLifetimeConfigDto
                {
                    maxRange    = maxRange,
                    maxLifetime = maxLifetime,
                },
            };
        }

        public override void FromDto(ProjectileConfigDto dto)
        {
            if (dto == null) return;

            kind = dto.kind;
            if (dto.motion != null)
            {
                motionModel     = dto.motion.model;
                gravityScale    = dto.motion.gravityScale;
                initialVelocity = PhysicsDtoUtil.ToVector3(dto.motion.initialVelocity);
            }

            if (dto.hit != null)
            {
                hitModel        = dto.hit.model;
                useShapeSweep   = dto.hit.useShapeSweep;
                fallbackRaycast = dto.hit.fallbackRaycast;
                requestFd       = dto.hit.requestFd;
            }

            if (dto.lifetime != null)
            {
                maxRange    = dto.lifetime.maxRange;
                maxLifetime = dto.lifetime.maxLifetime;
            }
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
