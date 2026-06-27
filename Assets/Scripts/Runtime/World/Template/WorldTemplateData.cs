using UnityEngine;

using JamUnity.Core.Data;
using JamUnity.World.Runtime;

namespace JamUnity.World.Template
{
    [CreateAssetMenu(menuName = "JamUnity/World Template Data", fileName = "WorldTemplateData")]
    public sealed class WorldTemplateData : AssetData<WorldTemplateDto>
    {
        [SerializeField] private eWorldKind     kind  = eWorldKind.Physical;
        [SerializeField] private uint           group = 1;
        [SerializeField] private bool           allowMultipleInstancePerUser;
        [SerializeField] private bool           persistent;
        [SerializeField] private bool           destroyWhenEmpty = true;
        [SerializeField] private bool           isPrivate;
        [SerializeField] private uint           maxActiveGameplayMemberships = 1;
        [SerializeField] private uint           capacity = 32;
        [SerializeField] private eWorldTickMode tickMode = eWorldTickMode.Fixed;
    
        public ulong            TemplateKey => AssetKey;
        public eWorldKind       Kind => kind;
        public uint             Group => group;
        public bool             AllowMultipleInstancePerUser => allowMultipleInstancePerUser;
        public bool             Persistent => persistent;
        public bool             DestroyWhenEmpty => destroyWhenEmpty;
        public bool             IsPrivate => isPrivate;
        public uint             MaxActiveGameplayMemberships => maxActiveGameplayMemberships;
        public uint             Capacity => capacity;
        public eWorldTickMode   TickMode => tickMode;
    
        public override WorldTemplateDto ToDto()
        {
            return new WorldTemplateDto
            {
                templateKey                  = TemplateKey,
                kind                         = kind,
                group                        = group,
                allowMultipleInstancePerUser = allowMultipleInstancePerUser,
                persistent                   = persistent,
                destroyWhenEmpty             = destroyWhenEmpty,
                isPrivate                    = isPrivate,
                maxActiveGameplayMemberships = maxActiveGameplayMemberships,
                capacity                     = capacity,
                tickMode                     = tickMode,
            };
        }
    
        public override void FromDto(WorldTemplateDto dto)
        {
            if (dto == null) return;
    
            kind                            = dto.kind;
            group                           = dto.group;
            allowMultipleInstancePerUser    = dto.allowMultipleInstancePerUser;
            persistent                      = dto.persistent;
            destroyWhenEmpty                = dto.destroyWhenEmpty;
            isPrivate                       = dto.isPrivate;
            maxActiveGameplayMemberships    = dto.maxActiveGameplayMemberships;
            capacity                        = dto.capacity;
            tickMode                        = dto.tickMode;
            SyncAssetIdentity();
        }
    
        protected override ulong ComputeDerivedAssetKey()
        {
            return Core.Util.StableKey.MakeStableKey(AssetName);
        }
    
        private void OnValidate()
        {
            SyncAssetIdentity();
        }
    }

    
} // namespace JamUnity.World.Template
