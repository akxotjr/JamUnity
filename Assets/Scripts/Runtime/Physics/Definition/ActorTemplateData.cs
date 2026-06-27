using System.Collections.Generic;
using UnityEngine;

using JamUnity.Core.Data;

namespace JamUnity.Physics.Definition
{
    [CreateAssetMenu(menuName = "JamUnity/Physics/Actor Template Data", fileName = "PhysicsActorTemplateData")]
    public sealed class ActorTemplateData : AssetData<ActorTemplateDto>
    {
        [SerializeField] private eActorType                     actorType;
        [SerializeField] private eBodyType                      bodyType;
        [SerializeField] private eMotionType                    motionType;
        [SerializeField] private eMotionFlag                    motionFlags;
        [SerializeField] private eSpawnPolicy                   spawnPolicy = eSpawnPolicy.RuntimeOnly;
        [SerializeField] private bool                           allowReplication = true;
        [SerializeField] private List<ShapeData>       rigidShapes = new();
        [SerializeField] private DynamicBodyData              dynamicBody;
        [SerializeField] private eRigidBehaviorKind             behaviorKind;
        [SerializeField] private KinematicDriverConfigData    kinematicBehavior;
        [SerializeField] private ProjectileConfigData         projectileBehavior;
        [SerializeField] private CctBodyData                  cctBody;
        [SerializeField] private List<ShapeData>       hitboxes = new();
        [SerializeField] private eControllerType                controllerType = eControllerType.Player;
        [SerializeField] private CharacterMoveConfigData      moveConfig;
    
        public eActorType                           ActorType       => actorType;
        public eBodyType                            BodyType => bodyType;
        public eMotionType                          MotionType => motionType;
        public eRigidBehaviorKind                   BehaviorKind => behaviorKind;
        public IReadOnlyList<ShapeData>    RigidShapes => rigidShapes;
        public DynamicBodyData                    DynamicBody => dynamicBody;
        public KinematicDriverConfigData          KinematicBehavior => kinematicBehavior;
        public ProjectileConfigData               ProjectileBehavior => projectileBehavior;
        public CctBodyData                        CctBody => cctBody;
        public IReadOnlyList<ShapeData>    Hitboxes => hitboxes;
        public CharacterMoveConfigData            MoveConfig => moveConfig;
    
        public override ActorTemplateDto ToDto()
        {
            List<HandleRef> rigidShapeRefs = new();
            for (int i = 0; i < rigidShapes.Count; ++i)
            {
                HandleRef handleRef = HandleRef.FromAsset(rigidShapes[i]);
                if (handleRef != null)
                    rigidShapeRefs.Add(handleRef);
            }
    
            List<HandleRef> hitboxRefs = new();
            for (int i = 0; i < hitboxes.Count; ++i)
            {
                HandleRef handleRef = HandleRef.FromAsset(hitboxes[i]);
                if (handleRef != null)
                    hitboxRefs.Add(handleRef);
            }
    
            RigidBehaviorDto behavior = null;
            if (behaviorKind == eRigidBehaviorKind.KinematicDriver && kinematicBehavior != null)
            {
                behavior = new RigidBehaviorDto
                {
                    kind   = behaviorKind,
                    config = HandleRef.FromAsset(kinematicBehavior),
                };
            }
            else if (behaviorKind == eRigidBehaviorKind.Projectile && projectileBehavior != null)
            {
                behavior = new RigidBehaviorDto
                {
                    kind   = behaviorKind,
                    config = HandleRef.FromAsset(projectileBehavior),
                };
            }
    
            ActorTemplateBodyDto body = bodyType == eBodyType.RigidBody
                ? new RigidBodyDto
                {
                    shapes   = rigidShapeRefs,
                    dynamic  = HandleRef.FromAsset(dynamicBody),
                    behavior = behavior,
                }
                : new CharacterBodyDto
                {
                    cct             = HandleRef.FromAsset(cctBody),
                    hitboxes        = hitboxRefs,
                    controllerType  = controllerType,
                    moveConfig      = HandleRef.FromAsset(moveConfig),
                };
    
            return new ActorTemplateDto
            {
                actorType        = actorType,
                bodyType         = bodyType,
                motionType       = motionType,
                motionFlags      = PhysicsDtoUtil.ToMotionFlagList(motionFlags),
                spawnPolicy      = spawnPolicy,
                allowReplication = allowReplication,
                body             = body,
            };
        }
    
        public override void FromDto(ActorTemplateDto dto)
        {
            if (dto == null) return;
    
            actorType        = dto.actorType;
            bodyType         = dto.bodyType;
            motionType       = dto.motionType;
            motionFlags      = PhysicsDtoUtil.ToMotionFlagMask(dto.motionFlags);
            spawnPolicy      = dto.spawnPolicy;
            allowReplication = dto.allowReplication;
            if (dto.body is CharacterBodyDto characterBody)
                controllerType = characterBody.controllerType;
            SyncAssetIdentity();
        }
    
        private void OnValidate()
        {
            SyncAssetIdentity();
        }
    
        protected override ulong ComputeDerivedAssetKey()
        {
            return PhysicsAssetDatabase.MakeHandleKey(AssetName);
        }
    }
    
} // namespace JamUnity.Physics.Definition

