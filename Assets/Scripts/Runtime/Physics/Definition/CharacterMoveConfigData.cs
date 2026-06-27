using System;
using UnityEngine;

using JamUnity.Core.Data;

namespace JamUnity.Physics.Definition
{
        
    [CreateAssetMenu(menuName = "JamUnity/Physics/Character Move Config Data", fileName = "CharacterMoveConfigData")]
    public sealed class CharacterMoveConfigData : AssetData<CharacterMoveConfigDto>
    {
        [Serializable]
        public struct StanceConfig
        {
            public float standingHeight;
            public float crouchHeight;
            public float crouchSpeedMultiplier;
            public bool  holdToCrouch;
            public float proneHeight;
            public float proneSpeedMultiplier;
            public bool  holdToProne;
        }

        [Serializable]
        public struct GaitConfig
        {
            public float walkSpeedMultiplier;
            public float runSpeedMultiplier;
            public float sprintSpeedMultiplier;
            public float sprintAccelMultiplier;
            public float sprintMinSpeedToStart;
            public bool  sprintAllowInAir;
        }

        [Serializable]
        public struct JumpConfig
        {
            public float speed;
            public float coyoteTime;
            public float jumpBuffer;
            public bool  edgeTrigger;
        }

        [Serializable]
        public struct DashConfig
        {
            public float speed;
            public float duration;
            public bool  overrideLocomotion;
            public bool  allowInAir;
            public bool  endOnCollision;
            public float steerFactor;
        }

        [SerializeField] private float gravity            = 25f;
        [SerializeField] private float groundAccel        = 35f;
        [SerializeField] private float groundFriction     = 8f;
        [SerializeField] private float groundMaxSpeed     = 5f;
        [SerializeField] private float airAccel           = 10f;
        [SerializeField] private float airMaxSpeed        = 10f;
        [SerializeField] private bool  capHorizontalOnly  = true;
        [SerializeField] private float hardSpeedCapAir    = 7.5f;
        [SerializeField] private float softCapStartAir    = 7f;
        [SerializeField] private float softCapStrengthAir = 20f;
        [SerializeField] private StanceConfig stance;
        [SerializeField] private GaitConfig   gait;
        [SerializeField] private JumpConfig   jump;
        [SerializeField] private DashConfig   dash;

        public override CharacterMoveConfigDto ToDto()
        {
            return new CharacterMoveConfigDto
            {
                gravity             = gravity,
                groundAccel         = groundAccel,
                groundFriction      = groundFriction,
                groundMaxSpeed      = groundMaxSpeed,
                airAccel            = airAccel,
                airMaxSpeed         = airMaxSpeed,
                capHorizontalOnly   = capHorizontalOnly,
                hardSpeedCapAir     = hardSpeedCapAir,
                softCapStartAir     = softCapStartAir,
                softCapStrengthAir  = softCapStrengthAir,
                stance = new StanceConfigDto
                {
                    standingHeight          = stance.standingHeight,
                    crouchHeight            = stance.crouchHeight,
                    crouchSpeedMultiplier   = stance.crouchSpeedMultiplier,
                    holdToCrouch            = stance.holdToCrouch,
                    proneHeight             = stance.proneHeight,
                    proneSpeedMultiplier    = stance.proneSpeedMultiplier,
                    holdToProne             = stance.holdToProne,
                },
                gait = new GaitConfigDto
                {
                    walkSpeedMultiplier     = gait.walkSpeedMultiplier,
                    runSpeedMultiplier      = gait.runSpeedMultiplier,
                    sprintSpeedMultiplier   = gait.sprintSpeedMultiplier,
                    sprintAccelMultiplier   = gait.sprintAccelMultiplier,
                    sprintMinSpeedToStart   = gait.sprintMinSpeedToStart,
                    sprintAllowInAir        = gait.sprintAllowInAir,
                },
                jump = new JumpConfigDto
                {
                    speed       = jump.speed,
                    coyoteTime  = jump.coyoteTime,
                    jumpBuffer  = jump.jumpBuffer,
                    edgeTrigger = jump.edgeTrigger,
                },
                dash = new DashConfigDto
                {
                    speed               = dash.speed,
                    duration            = dash.duration,
                    overrideLocomotion  = dash.overrideLocomotion,
                    allowInAir          = dash.allowInAir,
                    endOnCollision      = dash.endOnCollision,
                    steerFactor         = dash.steerFactor,
                },
            };
        }

        public override void FromDto(CharacterMoveConfigDto dto)
        {
            if (dto == null) return;

            gravity             = dto.gravity;
            groundAccel         = dto.groundAccel;
            groundFriction      = dto.groundFriction;
            groundMaxSpeed      = dto.groundMaxSpeed;
            airAccel            = dto.airAccel;
            airMaxSpeed         = dto.airMaxSpeed;
            capHorizontalOnly   = dto.capHorizontalOnly;
            hardSpeedCapAir     = dto.hardSpeedCapAir;
            softCapStartAir     = dto.softCapStartAir;
            softCapStrengthAir  = dto.softCapStrengthAir;

            if (dto.stance != null)
            {
                stance.standingHeight        = dto.stance.standingHeight;
                stance.crouchHeight          = dto.stance.crouchHeight;
                stance.crouchSpeedMultiplier = dto.stance.crouchSpeedMultiplier;
                stance.holdToCrouch          = dto.stance.holdToCrouch;
                stance.proneHeight           = dto.stance.proneHeight;
                stance.proneSpeedMultiplier  = dto.stance.proneSpeedMultiplier;
                stance.holdToProne           = dto.stance.holdToProne;
            }

            if (dto.gait != null)
            {
                gait.walkSpeedMultiplier    = dto.gait.walkSpeedMultiplier;
                gait.runSpeedMultiplier     = dto.gait.runSpeedMultiplier;
                gait.sprintSpeedMultiplier  = dto.gait.sprintSpeedMultiplier;
                gait.sprintAccelMultiplier  = dto.gait.sprintAccelMultiplier;
                gait.sprintMinSpeedToStart  = dto.gait.sprintMinSpeedToStart;
                gait.sprintAllowInAir       = dto.gait.sprintAllowInAir;
            }

            if (dto.jump != null)
            {
                jump.speed       = dto.jump.speed;
                jump.coyoteTime  = dto.jump.coyoteTime;
                jump.jumpBuffer  = dto.jump.jumpBuffer;
                jump.edgeTrigger = dto.jump.edgeTrigger;
            }

            if (dto.dash != null)
            {
                dash.speed              = dto.dash.speed;
                dash.duration           = dto.dash.duration;
                dash.overrideLocomotion = dto.dash.overrideLocomotion;
                dash.allowInAir         = dto.dash.allowInAir;
                dash.endOnCollision     = dto.dash.endOnCollision;
                dash.steerFactor        = dto.dash.steerFactor;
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
