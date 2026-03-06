using System.Collections.Generic;
using Rocket.API;

namespace Emqo.infinitefirepower
{
    public class InfinitefirepowerConfiguration : IRocketPluginConfiguration
    {
        public InfinitefirepowerConfiguration()
        {
            Enabled = true;
            ApplyToPlayerWeapons = true;
            ApplyToVehicleTurrets = true;
            IncludeIds = new List<ushort>();
            ExcludeIds = new List<ushort>();
        }

        public bool Enabled { get; set; }

        public bool ApplyToPlayerWeapons { get; set; }

        public bool ApplyToVehicleTurrets { get; set; }

        public List<ushort> IncludeIds { get; set; }

        public List<ushort> ExcludeIds { get; set; }

        public void LoadDefaults()
        {
            Enabled = true;
            ApplyToPlayerWeapons = true;
            ApplyToVehicleTurrets = true;
            IncludeIds = new List<ushort>();
            ExcludeIds = new List<ushort>();
        }
    }
}