using System.Reflection;
using Rocket.Core.Logging;
using Rocket.Core.Plugins;

namespace Emqo.infinitefirepower
{
    public class infinitefirepowerPlugin : RocketPlugin<infinitefirepowerConfiguration>
    {
        private InfiniteAmmoAssetService _assetService;
        private EquippedWeaponRefreshService _refreshService;
        private UseableGunFirePatchService _firePatchService;

        protected override void Load()
        {
            infinitefirepowerConfiguration configuration = Configuration.Instance ?? new infinitefirepowerConfiguration();
            configuration.IncludeIds = configuration.IncludeIds ?? new System.Collections.Generic.List<ushort>();
            configuration.ExcludeIds = configuration.ExcludeIds ?? new System.Collections.Generic.List<ushort>();

            _assetService = new InfiniteAmmoAssetService(configuration);
            _refreshService = new EquippedWeaponRefreshService();
            _firePatchService = new UseableGunFirePatchService(configuration);
            _firePatchService.Start();

            InfiniteAmmoApplyResult applyResult = _assetService.Apply();
            EquippedWeaponRefreshResult refreshResult = _refreshService.RefreshAll();

            Logger.Log($"{Name} {Assembly.GetName().Version.ToString(3)} has been loaded!");
            Logger.Log(
                $"{Name} config => Enabled={configuration.Enabled}, PlayerWeapons={configuration.ApplyToPlayerWeapons}, VehicleTurrets={configuration.ApplyToVehicleTurrets}, IncludeIds={configuration.IncludeIds.Count}, ExcludeIds={configuration.ExcludeIds.Count}");
            Logger.Log(
                $"{Name} applied infinite ammo to {applyResult.AppliedCount}/{applyResult.TotalCount} gun assets " +
                $"(skipped: {applyResult.SkippedCount}, failed: {applyResult.FailedCount}).");
            Logger.Log(
                $"{Name} refreshed equipped weapons for {refreshResult.RefreshedCount}/{refreshResult.OnlinePlayerCount} players " +
                $"(skipped: {refreshResult.SkippedCount}, failed: {refreshResult.FailedCount}).");
            Logger.Log($"{Name} installed UseableGun.fire runtime patch.");
        }

        protected override void Unload()
        {
            _firePatchService?.Stop();

            int restoredCount = _assetService?.Restore() ?? 0;
            EquippedWeaponRefreshResult refreshResult = _refreshService?.RefreshAll() ?? new EquippedWeaponRefreshResult();

            Logger.Log($"{Name} restored {restoredCount} gun assets.");
            Logger.Log(
                $"{Name} refreshed equipped weapons for {refreshResult.RefreshedCount}/{refreshResult.OnlinePlayerCount} players after restore " +
                $"(skipped: {refreshResult.SkippedCount}, failed: {refreshResult.FailedCount}).");
            Logger.Log($"{Name} has been unloaded!");
        }
    }
}