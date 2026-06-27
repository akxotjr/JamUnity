using UnityEngine;

using JamUnity.Physics.Definition;

namespace JamUnity.Actor.Runtime
{
    [DisallowMultipleComponent]
    [AddComponentMenu("JamUnity/Actor/Physics Prefab Authoring")]
    public sealed class PhysicsPrefabAuthoring : MonoBehaviour
    {
        [SerializeField] private ActorTemplateData template;
    
        public ActorTemplateData Template => template;
        public string TemplateName => template != null ? template.AssetName?.Trim() ?? string.Empty : string.Empty;
        public ulong TemplateKey => template != null ? template.AssetKey : 0;
    
        public void SetTemplate(ActorTemplateData value)
        {
            template = value;
        }
    }

} // namespace JamUnity.Actor.Runtime
