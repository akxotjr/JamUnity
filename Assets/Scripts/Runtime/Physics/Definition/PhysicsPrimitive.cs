using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

using JamUnity.Core.Data;

namespace JamUnity.Physics.Definition
{
    [Serializable]
    public struct FilterData
    {
        public uint word0;
        public uint word1;
        public uint word2;
        public uint word3;
    }
    
    [Serializable]
    [JsonConverter(typeof(HandleRefJsonConverter))]
    public sealed class HandleRef : IJsonDto
    {
        public string name;
        public ulong  key;
    
        public bool HasName => !string.IsNullOrWhiteSpace(name);
        public bool HasKey => key != 0;
    
        public static HandleRef FromAsset(IAssetData asset)
        {
            if (asset == null)
                return null;
    
            return new HandleRef
            {
                name = asset.AssetName,
                key  = asset.AssetKey,
            };
        }
    }
    
    internal sealed class HandleRefJsonConverter : JsonConverter
    {
        public override bool CanConvert(Type objectType)
        {
            return objectType == typeof(HandleRef);
        }
    
        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null)
                return null;
    
            if (reader.TokenType == JsonToken.String)
                return new HandleRef { name = (string)reader.Value };
    
            if (reader.TokenType == JsonToken.Integer)
                return new HandleRef { key = Convert.ToUInt64(reader.Value) };
    
            if (reader.TokenType == JsonToken.StartObject)
            {
                var handleRef = new HandleRef();
                while (reader.Read())
                {
                    if (reader.TokenType == JsonToken.EndObject)
                        break;
    
                    if (reader.TokenType != JsonToken.PropertyName)
                        continue;
    
                    string propertyName = (string)reader.Value;
                    if (!reader.Read())
                        break;
    
                    switch (propertyName)
                    {
                        case "name":
                            handleRef.name = reader.Value as string;
                            break;
                        case "key":
                            if (reader.TokenType == JsonToken.Integer)
                                handleRef.key = Convert.ToUInt64(reader.Value);
                            break;
                    }
                }
    
                return handleRef;
            }
    
            return null;
        }
    
        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            HandleRef handleRef = value as HandleRef;
            if (handleRef == null)
            {
                writer.WriteNull();
                return;
            }
    
            if (handleRef.HasName)
            {
                writer.WriteValue(handleRef.name);
                return;
            }
    
            if (handleRef.HasKey)
            {
                writer.WriteValue(handleRef.key);
                return;
            }
    
            writer.WriteNull();
        }
    }
    
    internal sealed class KinematicSourceJsonConverter : JsonConverter
    {
        public override bool CanConvert(Type objectType)
        {
            return objectType == typeof(KinematicSourceDto);
        }
    
        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null)
                return null;
    
            JObject obj = JObject.Load(reader);
            if (obj["source_type"] == null)
                return null;
    
            eKinematicSourceType sourceType = obj["source_type"].ToObject<eKinematicSourceType>(serializer);
            KinematicSourceDto dto = sourceType switch
            {
                eKinematicSourceType.Waypoint    => new WaypointSourceDto(),
                eKinematicSourceType.Curve       => new CurveSourceDto(),
                eKinematicSourceType.Orbit       => new OrbitSourceDto(),
                eKinematicSourceType.Follow      => new FollowSourceDto(),
                eKinematicSourceType.NetworkPose => new NetworkPoseSourceDto(),
                _ => null,
            };
    
            if (dto == null)
                return null;
    
            serializer.Populate(obj.CreateReader(), dto);
            return dto;
        }
    
        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            if (value == null)
            {
                writer.WriteNull();
                return;
            }
    
            serializer.Serialize(writer, value, value.GetType());
        }
    }
    
    internal sealed class ActorTemplateJsonConverter : JsonConverter
    {
        public override bool CanConvert(Type objectType)
        {
            return objectType == typeof(ActorTemplateDto);
        }
    
        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null)
                return null;
    
            JObject obj = JObject.Load(reader);
            ActorTemplateDto dto = new()
            {
                actorType        = obj["actor_type"] != null ? obj["actor_type"].ToObject<eActorType>(serializer) : default,
                bodyType         = obj["body_type"] != null ? obj["body_type"].ToObject<eBodyType>(serializer) : default,
                motionType       = obj["motion_type"] != null ? obj["motion_type"].ToObject<eMotionType>(serializer) : default,
                motionFlags      = obj["motion_flags"] != null ? obj["motion_flags"].ToObject<System.Collections.Generic.List<eMotionFlag>>(serializer) : null,
                spawnPolicy      = obj["spawn_policy"] != null ? obj["spawn_policy"].ToObject<eSpawnPolicy>(serializer) : default,
                allowReplication = obj["allow_replication"] != null && obj["allow_replication"].ToObject<bool>(serializer),
            };
    
            JToken bodyToken = obj["body"];
            if (bodyToken == null || bodyToken.Type == JTokenType.Null)
                return dto;
    
            dto.body = dto.bodyType switch
            {
                eBodyType.RigidBody => bodyToken.ToObject<RigidBodyDto>(serializer),
                eBodyType.CharacterBody => bodyToken.ToObject<CharacterBodyDto>(serializer),
                _ => null,
            };
    
            return dto;
        }
    
        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            ActorTemplateDto dto = value as ActorTemplateDto;
            if (dto == null)
            {
                writer.WriteNull();
                return;
            }
    
            writer.WriteStartObject();
    
            writer.WritePropertyName("actor_type");
            serializer.Serialize(writer, dto.actorType);
    
            writer.WritePropertyName("body_type");
            serializer.Serialize(writer, dto.bodyType);
    
            writer.WritePropertyName("motion_type");
            serializer.Serialize(writer, dto.motionType);
    
            writer.WritePropertyName("motion_flags");
            serializer.Serialize(writer, dto.motionFlags);
    
            writer.WritePropertyName("spawn_policy");
            serializer.Serialize(writer, dto.spawnPolicy);
    
            writer.WritePropertyName("allow_replication");
            serializer.Serialize(writer, dto.allowReplication);
    
            writer.WritePropertyName("body");
            serializer.Serialize(writer, dto.body, dto.body?.GetType() ?? typeof(object));
    
            writer.WriteEndObject();
        }
    }
    
    internal static class PhysicsDtoUtil
    {
        public static float[] ToArray(Vector3 value) => new[] { value.x, value.y, value.z };
    
        public static float[] ToArray(Quaternion value) => new[] { value.x, value.y, value.z, value.w };
    
        public static Vector3 ToVector3(float[] value)
        {
            if (value == null || value.Length < 3)
                return Vector3.zero;
    
            return new Vector3(value[0], value[1], value[2]);
        }
    
        public static Quaternion ToQuaternion(float[] value)
        {
            if (value == null || value.Length < 4)
                return Quaternion.identity;
    
            return new Quaternion(value[0], value[1], value[2], value[3]);
        }
    
        public static List<eMotionFlag> ToMotionFlagList(eMotionFlag flags)
        {
            List<eMotionFlag> result = new();
            if (flags == eMotionFlag.None)
                return result;
    
            foreach (eMotionFlag value in Enum.GetValues(typeof(eMotionFlag)))
            {
                if (value == eMotionFlag.None)
                    continue;
    
                if ((flags & value) == value)
                    result.Add(value);
            }
    
            return result;
        }
    
        public static eMotionFlag ToMotionFlagMask(IReadOnlyList<eMotionFlag> flags)
        {
            eMotionFlag result = eMotionFlag.None;
            if (flags == null)
                return result;
    
            for (int i = 0; i < flags.Count; ++i)
                result |= flags[i];
    
            return result;
        }
    }

} // namespace JamUnity.Physics.Definition
