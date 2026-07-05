using UnityEngine;

using JamUnity.Core.Data;
using JamUnity.World.Runtime;
using SharedGen = JamUnity.SharedData.Generated;

namespace JamUnity.World.Template
{
    [CreateAssetMenu(menuName = "JamUnity/World Template Data", fileName = "WorldTemplateData")]
    public sealed class WorldTemplateData : AssetData<SharedGen.WorldTemplateDto>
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

        public override SharedGen.WorldTemplateDto ToDto()
        {
            return new SharedGen.WorldTemplateDto
            {
                templateKey = TemplateKey,
                kind = ToGeneratedKind(kind),
                group = (int)group,
                allowMultipleInstancePerUser = allowMultipleInstancePerUser,
                persistent = persistent,
                destroyWhenEmpty = destroyWhenEmpty,
                isPrivate = isPrivate,
                maxActiveGameplayMemberships = (int)maxActiveGameplayMemberships,
                capacity = (int)capacity,
                tickMode = ToGeneratedTickMode(tickMode),
            };
        }

        public override void FromDto(SharedGen.WorldTemplateDto dto)
        {
            if (dto == null)
                return;

            kind = FromGeneratedKind(dto.kind);
            group = dto.group > 0 ? (uint)dto.group : 0u;
            allowMultipleInstancePerUser = dto.allowMultipleInstancePerUser;
            persistent = dto.persistent;
            destroyWhenEmpty = dto.destroyWhenEmpty;
            isPrivate = dto.isPrivate;
            maxActiveGameplayMemberships = dto.maxActiveGameplayMemberships > 0 ? (uint)dto.maxActiveGameplayMemberships : 0u;
            capacity = dto.capacity > 0 ? (uint)dto.capacity : 0u;
            tickMode = FromGeneratedTickMode(dto.tickMode);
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

        private static SharedGen.eWorldTemplateDtoKind ToGeneratedKind(eWorldKind value)
        {
            return value switch
            {
                eWorldKind.Virtual => SharedGen.eWorldTemplateDtoKind.Virtual,
                _ => SharedGen.eWorldTemplateDtoKind.Physical,
            };
        }

        private static eWorldKind FromGeneratedKind(SharedGen.eWorldTemplateDtoKind value)
        {
            return value switch
            {
                SharedGen.eWorldTemplateDtoKind.Virtual => eWorldKind.Virtual,
                _ => eWorldKind.Physical,
            };
        }

        private static SharedGen.eWorldTemplateDtoTickMode ToGeneratedTickMode(eWorldTickMode value)
        {
            return value switch
            {
                eWorldTickMode.None => SharedGen.eWorldTemplateDtoTickMode.None,
                eWorldTickMode.OnDemand => SharedGen.eWorldTemplateDtoTickMode.OnDemand,
                _ => SharedGen.eWorldTemplateDtoTickMode.Fixed,
            };
        }

        private static eWorldTickMode FromGeneratedTickMode(SharedGen.eWorldTemplateDtoTickMode value)
        {
            return value switch
            {
                SharedGen.eWorldTemplateDtoTickMode.None => eWorldTickMode.None,
                SharedGen.eWorldTemplateDtoTickMode.OnDemand => eWorldTickMode.OnDemand,
                _ => eWorldTickMode.Fixed,
            };
        }
    }
} // namespace JamUnity.World.Template
