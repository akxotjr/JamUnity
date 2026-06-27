using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

using JamUnity.Core.Data;

namespace JamUnity.Physics.Definition
{
    public sealed class PoseDto : IJsonDto
    {
        [JsonProperty("p")]
        public float[] p;
    
        [JsonProperty("q")]
        public float[] q;
    }
    
    public sealed class MaterialDto : IJsonDto
    {
        [JsonProperty("static_friction")]
        public float staticFriction;
        [JsonProperty("dynamic_friction")]
        public float dynamicFriction;
        [JsonProperty("restitution")]
        public float restitution;
    }
    
    public sealed class MeshDto : IJsonDto
    {
        [JsonProperty("type"), JsonConverter(typeof(StringEnumConverter))]
        public eMeshType type;
        [JsonProperty("cooked_path")]
        public string cookedPath;
        [JsonProperty("src_path")]
        public string srcPath;
        [JsonProperty("src_mesh_index")]
        public int srcMeshIndex;
        [JsonProperty("src_primitive_index")]
        public int srcPrimitiveIndex;
    }
    
    public sealed class ShapeDto : IJsonDto
    {
        [JsonProperty("type"), JsonConverter(typeof(StringEnumConverter))]
        public eShapeType type;
        [JsonProperty("local_pose")]
        public PoseDto localPose;
        [JsonProperty("material")]
        public HandleRef material;
        [JsonProperty("shape_flag"), JsonConverter(typeof(StringEnumConverter))]
        public eShapeFlag shapeFlag;
        [JsonProperty("sim_filter")]
        public FilterData simFilter;
        [JsonProperty("qry_filter")]
        public FilterData qryFilter;
        [JsonProperty("contact_offset")]
        public float contactOffset;
        [JsonProperty("rest_offset")]
        public float restOffset;
        [JsonProperty("half_extents")]
        public float[] halfExtents;
        [JsonProperty("radius")]
        public float radius;
        [JsonProperty("half_height")]
        public float halfHeight;
        [JsonProperty("mesh")]
        public HandleRef mesh;
    }
    
    public sealed class DynamicBodyDto : IJsonDto
    {
        [JsonProperty("density")]
        public float density;
        [JsonProperty("linear_velocity")]
        public float[] linearVelocity;
        [JsonProperty("angular_velocity")]
        public float[] angularVelocity;
        [JsonProperty("linear_damping")]
        public float linearDamping;
        [JsonProperty("angular_damping")]
        public float angularDamping;
    }
    
    public sealed class CctBodyDto : IJsonDto
    {
        [JsonProperty("radius")]
        public float radius;
        [JsonProperty("height")]
        public float height;
        [JsonProperty("material")]
        public HandleRef material;
        [JsonProperty("density")]
        public float density;
        [JsonProperty("policy"), JsonConverter(typeof(StringEnumConverter))]
        public eCCTPolicy policy;
        [JsonProperty("slope_limit")]
        public float slopeLimit;
        [JsonProperty("invisible_wall_height")]
        public float invisibleWallHeight;
        [JsonProperty("max_jump_height")]
        public float maxJumpHeight;
        [JsonProperty("contact_offset")]
        public float contactOffset;
        [JsonProperty("step_offset")]
        public float stepOffset;
        [JsonProperty("scale_coeff")]
        public float scaleCoeff;
        [JsonProperty("volume_growth")]
        public float volumeGrowth;
    }
    
    public sealed class StanceConfigDto : IJsonDto
    {
        [JsonProperty("standing_height")]
        public float standingHeight;
        [JsonProperty("crouch_height")]
        public float crouchHeight;
        [JsonProperty("crouch_speed_multiplier")]
        public float crouchSpeedMultiplier;
        [JsonProperty("hold_to_crouch")]
        public bool holdToCrouch;
        [JsonProperty("prone_height")]
        public float proneHeight;
        [JsonProperty("prone_speed_multiplier")]
        public float proneSpeedMultiplier;
        [JsonProperty("hold_to_prone")]
        public bool holdToProne;
    }
    
    public sealed class GaitConfigDto : IJsonDto
    {
        [JsonProperty("walk_speed_multiplier")]
        public float walkSpeedMultiplier;
        [JsonProperty("run_speed_multiplier")]
        public float runSpeedMultiplier;
        [JsonProperty("sprint_speed_multiplier")]
        public float sprintSpeedMultiplier;
        [JsonProperty("sprint_accel_multiplier")]
        public float sprintAccelMultiplier;
        [JsonProperty("sprint_min_speed_to_start")]
        public float sprintMinSpeedToStart;
        [JsonProperty("sprint_allow_in_air")]
        public bool sprintAllowInAir;
    }
    
    public sealed class JumpConfigDto : IJsonDto
    {
        [JsonProperty("speed")]
        public float speed;
        [JsonProperty("coyote_time")]
        public float coyoteTime;
        [JsonProperty("jump_buffer")]
        public float jumpBuffer;
        [JsonProperty("edge_trigger")]
        public bool edgeTrigger;
    }
    
    public sealed class DashConfigDto : IJsonDto
    {
        [JsonProperty("speed")]
        public float speed;
        [JsonProperty("duration")]
        public float duration;
        [JsonProperty("override_locomotion")]
        public bool overrideLocomotion;
        [JsonProperty("allow_in_air")]
        public bool allowInAir;
        [JsonProperty("end_on_collision")]
        public bool endOnCollision;
        [JsonProperty("steer_factor")]
        public float steerFactor;
    }
    
    public sealed class CharacterMoveConfigDto : IJsonDto
    {
        [JsonProperty("gravity")]
        public float gravity;
        [JsonProperty("ground_accel")]
        public float groundAccel;
        [JsonProperty("ground_friction")]
        public float groundFriction;
        [JsonProperty("ground_max_speed")]
        public float groundMaxSpeed;
        [JsonProperty("air_accel")]
        public float airAccel;
        [JsonProperty("air_max_speed")]
        public float airMaxSpeed;
        [JsonProperty("cap_horizontal_only")]
        public bool capHorizontalOnly;
        [JsonProperty("hard_speed_cap_air")]
        public float hardSpeedCapAir;
        [JsonProperty("soft_cap_start_air")]
        public float softCapStartAir;
        [JsonProperty("soft_cap_strength_air")]
        public float softCapStrengthAir;
        [JsonProperty("stance")]
        public StanceConfigDto stance;
        [JsonProperty("gait")]
        public GaitConfigDto gait;
        [JsonProperty("jump")]
        public JumpConfigDto jump;
        [JsonProperty("dash")]
        public DashConfigDto dash;
    }
    
    public sealed class EaseProfileDto : IJsonDto
    {
        [JsonProperty("ease_in_time")]
        public float easeInTime;
        [JsonProperty("ease_out_time")]
        public float easeOutTime;
    }
    
    public sealed class KinematicCommonDto : IJsonDto
    {
        [JsonProperty("compute_derived_vel")]
        public bool computeDerivedVel;
        [JsonProperty("carry_riders")]
        public bool carryRiders;
        [JsonProperty("sweep")]
        public bool sweep;
        [JsonProperty("max_speed")]
        public float maxSpeed;
    }
    
    public sealed class WaypointDto : IJsonDto
    {
        [JsonProperty("pose")]
        public PoseDto pose;
        [JsonProperty("pause_duration")]
        public float pauseDuration;
    }
    
    public abstract class KinematicSourceDto : IJsonDto
    {
        [JsonProperty("source_type"), JsonConverter(typeof(StringEnumConverter))]
        public eKinematicSourceType sourceType;
    }
    
    public sealed class WaypointSourceDto : KinematicSourceDto
    {
        [JsonProperty("waypoints")]
        public List<WaypointDto> waypoints;
        [JsonProperty("speed")]
        public float speed;
        [JsonProperty("loop_mode"), JsonConverter(typeof(StringEnumConverter))]
        public eWaypointLoopMode loopMode;
        [JsonProperty("use_ease_profile")]
        public bool useEaseProfile;
        [JsonProperty("ease_type"), JsonConverter(typeof(StringEnumConverter))]
        public eKinematicEaseType easeType;
        [JsonProperty("ease_profile")]
        public EaseProfileDto easeProfile;
    }
    
    public sealed class CurveSourceDto : KinematicSourceDto
    {
        [JsonProperty("control_points")]
        public List<float[]> controlPoints;
        [JsonProperty("type"), JsonConverter(typeof(StringEnumConverter))]
        public eKinematicCurveType curveType;
        [JsonProperty("speed")]
        public float speed;
        [JsonProperty("duration")]
        public float duration;
        [JsonProperty("loop")]
        public bool loop;
        [JsonProperty("build_segments")]
        public uint buildSegments;
        [JsonProperty("use_ease_profile")]
        public bool useEaseProfile;
        [JsonProperty("ease_type"), JsonConverter(typeof(StringEnumConverter))]
        public eKinematicEaseType easeType;
        [JsonProperty("ease_profile")]
        public EaseProfileDto easeProfile;
        [JsonProperty("alpha")]
        public float alpha;
        [JsonProperty("degree")]
        public uint degree;
    }
    
    public sealed class OrbitSourceDto : KinematicSourceDto
    {
        [JsonProperty("center_mode"), JsonConverter(typeof(StringEnumConverter))]
        public eOrbitCenterMode centerMode;
        [JsonProperty("fixed_center")]
        public float[] fixedCenter;
        [JsonProperty("target_offset")]
        public float[] targetOffset;
        [JsonProperty("plane_mode"), JsonConverter(typeof(StringEnumConverter))]
        public eOrbitPlaneMode planeMode;
        [JsonProperty("custom_plane_normal")]
        public float[] customPlaneNormal;
        [JsonProperty("radius_mode"), JsonConverter(typeof(StringEnumConverter))]
        public eOrbitRadiusMode radiusMode;
        [JsonProperty("radius")]
        public float radius;
        [JsonProperty("ellipse_radius")]
        public float[] ellipseRadius;
        [JsonProperty("initial_angle_rad")]
        public float initialAngleRad;
        [JsonProperty("angular_speed_rad")]
        public float angularSpeedRad;
        [JsonProperty("end_mode"), JsonConverter(typeof(StringEnumConverter))]
        public eOrbitEndMode endMode;
        [JsonProperty("min_angle_rad")]
        public float minAngleRad;
        [JsonProperty("max_angle_rad")]
        public float maxAngleRad;
        [JsonProperty("orientation_mode"), JsonConverter(typeof(StringEnumConverter))]
        public eOrbitOrientationMode orientationMode;
        [JsonProperty("initial_rotation")]
        public float[] initialRotation;
        [JsonProperty("use_ease_at_ends")]
        public bool useEaseAtEnds;
        [JsonProperty("end_ease_profile")]
        public EaseProfileDto endEaseProfile;
        [JsonProperty("compute_derived_velocity")]
        public bool computeDerivedVelocity;
    }
    
    public sealed class FollowSourceDto : KinematicSourceDto
    {
        [JsonProperty("target_id")]
        public uint targetId;
        [JsonProperty("offset")]
        public float[] offset;
        [JsonProperty("offset_space"), JsonConverter(typeof(StringEnumConverter))]
        public eFollowOffsetSpace offsetSpace;
        [JsonProperty("position_follow_speed")]
        public float positionFollowSpeed;
        [JsonProperty("rotation_follow_speed")]
        public float rotationFollowSpeed;
        [JsonProperty("max_linear_speed")]
        public float maxLinearSpeed;
        [JsonProperty("max_angular_speed")]
        public float maxAngularSpeed;
        [JsonProperty("rotation_mode"), JsonConverter(typeof(StringEnumConverter))]
        public eFollowRotationMode rotationMode;
        [JsonProperty("snap_if_target_missing")]
        public bool snapIfTargetMissing;
        [JsonProperty("keep_last_pose_if_missing")]
        public bool keepLastPoseIfMissing;
        [JsonProperty("compute_derived_velocity")]
        public bool computeDerivedVelocity;
    }
    
    public sealed class NetworkPoseSourceDto : KinematicSourceDto
    {
        [JsonProperty("compute_derived_velocity")]
        public bool computeDerivedVelocity;
    }
    
    public sealed class KinematicDriverConfigDto : IJsonDto
    {
        [JsonProperty("common")]
        public KinematicCommonDto common;
        [JsonProperty("source"), JsonConverter(typeof(KinematicSourceJsonConverter))]
        public KinematicSourceDto source;
    }
    
    public sealed class ProjectileMotionConfigDto : IJsonDto
    {
        [JsonProperty("model"), JsonConverter(typeof(StringEnumConverter))]
        public eProjectileMotionModel model;
        [JsonProperty("initial_velocity")]
        public float[] initialVelocity;
        [JsonProperty("gravity_scale")]
        public float gravityScale;
    }
    
    public sealed class ProjectileHitConfigDto : IJsonDto
    {
        [JsonProperty("model"), JsonConverter(typeof(StringEnumConverter))]
        public eProjectileHitModel model;
        [JsonProperty("use_shape_sweep")]
        public bool useShapeSweep;
        [JsonProperty("fallback_raycast")]
        public bool fallbackRaycast;
        [JsonProperty("request_fd")]
        public FilterData requestFd;
    }
    
    public sealed class ProjectileLifetimeConfigDto : IJsonDto
    {
        [JsonProperty("max_range")]
        public float maxRange;
        [JsonProperty("max_lifetime")]
        public float maxLifetime;
    }
    
    public sealed class ProjectileHomingConfigDto : IJsonDto
    {
        [JsonProperty("target_id")]
        public uint targetId;
        [JsonProperty("max_speed")]
        public float maxSpeed;
        [JsonProperty("acceleration")]
        public float acceleration;
        [JsonProperty("max_turn_rate")]
        public float maxTurnRate;
        [JsonProperty("enable_homing")]
        public bool enableHoming;
        [JsonProperty("keep_speed_constant")]
        public bool keepSpeedConstant;
        [JsonProperty("reacquire_target")]
        public bool reacquireTarget;
        [JsonProperty("keep_last_direction")]
        public bool keepLastDirection;
        [JsonProperty("lead_time_scale")]
        public float leadTimeScale;
        [JsonProperty("max_predict_time")]
        public float maxPredictTime;
        [JsonProperty("navigation_gain")]
        public float navigationGain;
        [JsonProperty("max_lateral_accel")]
        public float maxLateralAccel;
    }
    
    public sealed class ProjectileConfigDto : IJsonDto
    {
        [JsonProperty("kind"), JsonConverter(typeof(StringEnumConverter))]
        public eProjectileKind kind;
        [JsonProperty("motion")]
        public ProjectileMotionConfigDto motion;
        [JsonProperty("hit")]
        public ProjectileHitConfigDto hit;
        [JsonProperty("lifetime")]
        public ProjectileLifetimeConfigDto lifetime;
        [JsonProperty("homing")]
        public ProjectileHomingConfigDto homing;
    }
    
    public sealed class RigidBehaviorDto : IJsonDto
    {
        [JsonProperty("kind"), JsonConverter(typeof(StringEnumConverter))]
        public eRigidBehaviorKind kind;
        [JsonProperty("config")]
        public HandleRef config;
    }
    
    public abstract class ActorTemplateBodyDto : IJsonDto
    {
    }
    
    public sealed class RigidBodyDto : ActorTemplateBodyDto
    {
        [JsonProperty("shapes")]
        public List<HandleRef> shapes;
        [JsonProperty("dynamic")]
        public HandleRef dynamic;
        [JsonProperty("behavior")]
        public RigidBehaviorDto behavior;
    }
    
    public sealed class CharacterBodyDto : ActorTemplateBodyDto
    {
        [JsonProperty("cct")]
        public HandleRef cct;
        [JsonProperty("hitboxes")]
        public List<HandleRef> hitboxes;
        [JsonProperty("controller_type"), JsonConverter(typeof(StringEnumConverter))]
        public eControllerType controllerType;
        [JsonProperty("move_config")]
        public HandleRef moveConfig;
    }
    
    [JsonConverter(typeof(ActorTemplateJsonConverter))]
    public sealed class ActorTemplateDto : IJsonDto
    {
        [JsonProperty("actor_type"), JsonConverter(typeof(StringEnumConverter))]
        public eActorType actorType;
        [JsonProperty("body_type"), JsonConverter(typeof(StringEnumConverter))]
        public eBodyType bodyType;
        [JsonProperty("motion_type"), JsonConverter(typeof(StringEnumConverter))]
        public eMotionType motionType;
        [JsonProperty("motion_flags"), JsonConverter(typeof(StringEnumConverter))]
        public List<eMotionFlag> motionFlags;
        [JsonProperty("spawn_policy"), JsonConverter(typeof(StringEnumConverter))]
        public eSpawnPolicy spawnPolicy;
        [JsonProperty("allow_replication")]
        public bool allowReplication;
        [JsonProperty("body")]
        public ActorTemplateBodyDto body;
    }
    
    public sealed class PhysicsAssetDto : IJsonDto
    {
        [JsonProperty("version")]
        public int version = 1;
        [JsonProperty("materials")]
        public Dictionary<string, MaterialDto> materials = new();
        [JsonProperty("meshes")]
        public Dictionary<string, MeshDto> meshes = new();
        [JsonProperty("shapes")]
        public Dictionary<string, ShapeDto> shapes = new();
        [JsonProperty("dyn_bodies")]
        public Dictionary<string, DynamicBodyDto> dynBodies = new();
        [JsonProperty("cct_bodies")]
        public Dictionary<string, CctBodyDto> cctBodies = new();
        [JsonProperty("char_move_configs")]
        public Dictionary<string, CharacterMoveConfigDto> charMoveConfigs = new();
        [JsonProperty("kinematic_driver_configs")]
        public Dictionary<string, KinematicDriverConfigDto> kinematicDriverConfigs = new();
        [JsonProperty("projectile_configs")]
        public Dictionary<string, ProjectileConfigDto> projectileConfigs = new();
        [JsonProperty("templates")]
        public Dictionary<string, ActorTemplateDto> templates = new();
    }
    
} // namespace JamUnity.Physics.Definition

