using System.Collections.Generic;

namespace Emqo.infinitefirepower
{
    internal sealed class WeaponAmmoPolicy
    {
        private readonly bool _applyToPlayerWeapons;
        private readonly bool _applyToVehicleTurrets;
        private readonly HashSet<ushort> _includeIds;
        private readonly HashSet<ushort> _excludeIds;

        public WeaponAmmoPolicy(InfinitefirepowerConfiguration configuration)
        {
            _applyToPlayerWeapons = configuration.ApplyToPlayerWeapons;
            _applyToVehicleTurrets = configuration.ApplyToVehicleTurrets;
            _includeIds = new HashSet<ushort>(configuration.IncludeIds ?? new List<ushort>());
            _excludeIds = new HashSet<ushort>(configuration.ExcludeIds ?? new List<ushort>());
        }

        public bool ShouldApply(GunAssetMetadata metadata)
        {
            if (_excludeIds.Contains(metadata.Id))
            {
                return false;
            }

            if (_includeIds.Contains(metadata.Id))
            {
                return true;
            }

            if (metadata.IsTurret)
            {
                return _applyToVehicleTurrets;
            }

            return _applyToPlayerWeapons;
        }
    }
}