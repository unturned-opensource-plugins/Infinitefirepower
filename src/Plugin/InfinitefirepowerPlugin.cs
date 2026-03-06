using System.Reflection;
using Rocket.Core.Logging;
using Rocket.Core.Plugins;

namespace Emqo.infinitefirepower
{
    public class InfinitefirepowerPlugin : RocketPlugin<InfinitefirepowerConfiguration>
    {
        private EquippedWeaponRefreshService _refreshService;
        private UseableGunFirePatchService _firePatchService;

        protected override void Load()
        {
            InfinitefirepowerConfiguration configuration = Configuration.Instance ?? new InfinitefirepowerConfiguration();
            configuration.IncludeIds = configuration.IncludeIds ?? new System.Collections.Generic.List<ushort>();
            configuration.ExcludeIds = configuration.ExcludeIds ?? new System.Collections.Generic.List<ushort>();

            _refreshService = new EquippedWeaponRefreshService();
            _firePatchService = new UseableGunFirePatchService(configuration);
            _firePatchService.Start();

            EquippedWeaponRefreshResult refreshResult = _refreshService.RefreshAll();

            Logger.Log($"{Name} {Assembly.GetName().Version.ToString(3)} has been loaded!");
            Logger.Log(
                $"{Name} config => Enabled={configuration.Enabled}, PlayerWeapons={configuration.ApplyToPlayerWeapons}, VehicleTurrets={configuration.ApplyToVehicleTurrets}, IncludeIds={configuration.IncludeIds.Count}, ExcludeIds={configuration.ExcludeIds.Count}");
            Logger.Log($"{Name} is running in runtime refill mode for durability compatibility.");
            Logger.Log(
                $"{Name} refreshed equipped weapons for {refreshResult.RefreshedCount}/{refreshResult.OnlinePlayerCount} players " +
                $"(skipped: {refreshResult.SkippedCount}, failed: {refreshResult.FailedCount}).");
            Logger.Log($"{Name} installed UseableGun.fire runtime patch.");
        }

        protected override void Unload()
        {
            _firePatchService?.Stop();
            Logger.Log($"{Name} removed UseableGun.fire runtime patch.");
            Logger.Log($"{Name} has been unloaded!");
        }
    }
}