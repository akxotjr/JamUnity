using UnityEngine;
using UnityEngine.Serialization;

using JamUnity.Core.Data;

namespace JamUnity.World.Archetype
{
    [CreateAssetMenu(menuName = "JamUnity/World Archetype Data", fileName = "WorldArchetypeData")]
    public sealed class WorldArchetypeData : AssetData<WorldArchetypeDto>
    {
        [SerializeField] private string templateName;
        [SerializeField, HideInInspector] private ulong templateKey;
        [FormerlySerializedAs("sceneName")]
        [SerializeField] private string presentationName;
        [SerializeField] private string actorArchetypesName;
        [SerializeField] private string actorLevelName;
        [SerializeField] private string physicsAssetName;
    
        public ulong ArchetypeKey => AssetKey;
        public string TemplateName => templateName?.Trim() ?? string.Empty;
        public ulong TemplateKey => !string.IsNullOrWhiteSpace(TemplateName)
            ? Core.Util.StableKey.MakeStableKey(TemplateName)
            : templateKey;
        public string PresentationName => presentationName?.Trim() ?? string.Empty;
        public string ActorArchetypesName => actorArchetypesName?.Trim() ?? string.Empty;
        public string ActorLevelName => actorLevelName?.Trim() ?? string.Empty;
        public string PhysicsAssetName => physicsAssetName?.Trim() ?? string.Empty;
    
        public override WorldArchetypeDto ToDto()
        {
            return new WorldArchetypeDto
            {
                archetypeKey        = ArchetypeKey,
                templateName        = TemplateName,
                templateKey         = TemplateKey,
                presentationName    = PresentationName,
                actorArchetypesName = ActorArchetypesName,
                actorLevelName      = ActorLevelName,
                physicsAssetName    = PhysicsAssetName,
            };
        }
    
        public override void FromDto(WorldArchetypeDto dto)
        {
            if (dto == null) return;
    
            templateName        = dto.templateName?.Trim() ?? string.Empty;
            templateKey         = dto.templateKey;
            presentationName    = dto.presentationName?.Trim() ?? string.Empty;
            actorArchetypesName = dto.actorArchetypesName?.Trim() ?? string.Empty;
            actorLevelName      = dto.actorLevelName?.Trim() ?? string.Empty;
            physicsAssetName    = dto.physicsAssetName?.Trim() ?? string.Empty;
            SyncDerivedKeys();
        }
    
        protected override ulong ComputeDerivedAssetKey()
        {
            return Core.Util.StableKey.MakeStableKey(AssetName);
        }
    
        private void OnValidate()
        {
            SyncDerivedKeys();
        }
    
        private void SyncDerivedKeys()
        {
            SyncAssetIdentity();
            templateKey = !string.IsNullOrWhiteSpace(TemplateName)
                ? Core.Util.StableKey.MakeStableKey(TemplateName)
                : templateKey;
        }
    }
    
} // namespace JamUnity.World.Archetype
