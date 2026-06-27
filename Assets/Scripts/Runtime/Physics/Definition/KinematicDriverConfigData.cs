using System;
using System.Collections.Generic;
using UnityEngine;

using JamUnity.Core.Data;

namespace JamUnity.Physics.Definition
{
    [CreateAssetMenu(menuName = "JamUnity/Physics/Kinematic Driver Config Data", fileName = "KinematicDriverConfigData")]
    public sealed class KinematicDriverConfigData : AssetData<KinematicDriverConfigDto>
    {
        [Serializable]
        public struct Waypoint
        {
            public Vector3 p;
        }

        [Serializable]
        public struct OrbitConfig
        {
            public Vector3 center;
            public Vector3 axis;
            public float   radius;
        }

        [Serializable]
        public struct FollowConfig
        {
            public Vector3 offset;
        }

        [SerializeField] private bool                   computeDerivedVel = true;
        [SerializeField] private bool                   carryRiders = true;
        [SerializeField] private bool                   sweep = true;
        [SerializeField] private float                  maxSpeed = 10f;
        [SerializeField] private eKinematicSourceType   sourceType;
        [SerializeField] private float                  speed = 1f;
        [SerializeField] private float                  duration = 1f;
        [SerializeField] private bool                   loop;
        [SerializeField] private bool                   buildSegments;
        [SerializeField] private bool                   useEaseProfile;
        [SerializeField] private eKinematicEaseType     easeType;
        [SerializeField] private float                  alpha = 1f;
        [SerializeField] private eKinematicCurveType    curveType;
        [SerializeField] private List<Waypoint>         waypoints = new();
        [SerializeField] private List<Vector3>          controlPoints = new();
        [SerializeField] private OrbitConfig            orbit;
        [SerializeField] private FollowConfig           follow;
        [SerializeField] private bool                   networkPoseComputeDerivedVelocity = true;

        public IReadOnlyList<Waypoint> Waypoints     => waypoints;
        public IReadOnlyList<Vector3>  ControlPoints => controlPoints;

        public override KinematicDriverConfigDto ToDto()
        {
            List<WaypointDto> waypointDtos = new();
            for (int i = 0; i < waypoints.Count; ++i)
            {
                waypointDtos.Add(new WaypointDto
                {
                    pose = new PoseDto
                    {
                        p = PhysicsDtoUtil.ToArray(waypoints[i].p),
                        q = PhysicsDtoUtil.ToArray(Quaternion.identity),
                    },
                    pauseDuration = 0f,
                });
            }

            List<float[]> controlPointDtos = new();
            for (int i = 0; i < controlPoints.Count; ++i)
                controlPointDtos.Add(PhysicsDtoUtil.ToArray(controlPoints[i]));

            KinematicSourceDto source = CreateSourceDto(waypointDtos, controlPointDtos);

            return new KinematicDriverConfigDto
            {
                common = new KinematicCommonDto
                {
                    computeDerivedVel = computeDerivedVel,
                    carryRiders       = carryRiders,
                    sweep             = sweep,
                    maxSpeed          = maxSpeed,
                },
                source = source,
            };
        }

        public override void FromDto(KinematicDriverConfigDto dto)
        {
            if (dto == null) return;

            if (dto.common != null)
            {
                computeDerivedVel = dto.common.computeDerivedVel;
                carryRiders       = dto.common.carryRiders;
                sweep             = dto.common.sweep;
                maxSpeed          = dto.common.maxSpeed;
            }

            if (dto.source == null)
                return;

            waypoints.Clear();
            controlPoints.Clear();
            ApplySourceDto(dto.source);
            SyncAssetIdentity();
        }

        private KinematicSourceDto CreateSourceDto(List<WaypointDto> waypointDtos, List<float[]> controlPointDtos)
        {
            switch (sourceType)
            {
                case eKinematicSourceType.Waypoint:
                    return new WaypointSourceDto
                    {
                        sourceType      = eKinematicSourceType.Waypoint,
                        waypoints       = waypointDtos,
                        speed           = speed,
                        loopMode        = loop ? eWaypointLoopMode.Loop : eWaypointLoopMode.Once,
                        useEaseProfile  = useEaseProfile,
                        easeType        = easeType,
                    };

                case eKinematicSourceType.Curve:
                    return new CurveSourceDto
                    {
                        sourceType      = eKinematicSourceType.Curve,
                        controlPoints   = controlPointDtos,
                        curveType       = curveType,
                        speed           = speed,
                        duration        = duration,
                        loop            = loop,
                        buildSegments   = buildSegments ? 64u : 0u,
                        useEaseProfile  = useEaseProfile,
                        easeType        = easeType,
                        alpha           = alpha,
                        degree          = 3u,
                    };

                case eKinematicSourceType.Orbit:
                    return new OrbitSourceDto
                    {
                        sourceType              = eKinematicSourceType.Orbit,
                        centerMode              = eOrbitCenterMode.FixedPoint,
                        fixedCenter             = PhysicsDtoUtil.ToArray(orbit.center),
                        planeMode               = eOrbitPlaneMode.Custom,
                        customPlaneNormal       = PhysicsDtoUtil.ToArray(orbit.axis),
                        radiusMode              = eOrbitRadiusMode.Circle,
                        radius                  = orbit.radius,
                        endMode                 = loop ? eOrbitEndMode.Loop : eOrbitEndMode.Clamp,
                        orientationMode         = eOrbitOrientationMode.OrientAlongVelocity,
                        computeDerivedVelocity  = networkPoseComputeDerivedVelocity,
                    };

                case eKinematicSourceType.Follow:
                    return new FollowSourceDto
                    {
                        sourceType              = eKinematicSourceType.Follow,
                        offset                  = PhysicsDtoUtil.ToArray(follow.offset),
                        offsetSpace             = eFollowOffsetSpace.TargetLocal,
                        rotationMode            = eFollowRotationMode.KeepWorldRotation,
                        keepLastPoseIfMissing   = true,
                        computeDerivedVelocity  = networkPoseComputeDerivedVelocity,
                    };

                case eKinematicSourceType.NetworkPose:
                default:
                    return new NetworkPoseSourceDto
                    {
                        sourceType             = eKinematicSourceType.NetworkPose,
                        computeDerivedVelocity = networkPoseComputeDerivedVelocity,
                    };
            }
        }

        private void ApplySourceDto(KinematicSourceDto source)
        {
            if (source == null)
                return;

            sourceType = source.sourceType;

            switch (source)
            {
                case WaypointSourceDto waypointSource:
                    speed           = waypointSource.speed;
                    loop            = waypointSource.loopMode == eWaypointLoopMode.Loop;
                    useEaseProfile  = waypointSource.useEaseProfile;
                    easeType        = waypointSource.easeType;
                    if (waypointSource.waypoints != null)
                    {
                        for (int i = 0; i < waypointSource.waypoints.Count; ++i)
                            waypoints.Add(new Waypoint { p = PhysicsDtoUtil.ToVector3(waypointSource.waypoints[i].pose?.p) });
                    }
                    break;

                case CurveSourceDto curveSource:
                    speed           = curveSource.speed;
                    duration        = curveSource.duration;
                    loop            = curveSource.loop;
                    buildSegments   = curveSource.buildSegments != 0;
                    useEaseProfile  = curveSource.useEaseProfile;
                    easeType        = curveSource.easeType;
                    alpha           = curveSource.alpha;
                    curveType       = curveSource.curveType;
                    if (curveSource.controlPoints != null)
                    {
                        for (int i = 0; i < curveSource.controlPoints.Count; ++i)
                            controlPoints.Add(PhysicsDtoUtil.ToVector3(curveSource.controlPoints[i]));
                    }
                    break;

                case OrbitSourceDto orbitSource:
                    orbit.center = PhysicsDtoUtil.ToVector3(orbitSource.fixedCenter);
                    orbit.axis   = PhysicsDtoUtil.ToVector3(orbitSource.customPlaneNormal);
                    orbit.radius = orbitSource.radius;
                    loop         = orbitSource.endMode == eOrbitEndMode.Loop;
                    networkPoseComputeDerivedVelocity = orbitSource.computeDerivedVelocity;
                    break;

                case FollowSourceDto followSource:
                    follow.offset = PhysicsDtoUtil.ToVector3(followSource.offset);
                    networkPoseComputeDerivedVelocity = followSource.computeDerivedVelocity;
                    break;

                case NetworkPoseSourceDto networkPoseSource:
                    networkPoseComputeDerivedVelocity = networkPoseSource.computeDerivedVelocity;
                    break;
            }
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

