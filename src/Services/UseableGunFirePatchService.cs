using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Rocket.Unturned.Player;
using SDG.Unturned;
using Steamworks;

namespace Emqo.infinitefirepower
{
    internal sealed class UseableGunFirePatchService
    {
        private static readonly FieldInfo AmmoField = AccessTools.Field(typeof(UseableGun), "ammo");

        private readonly Harmony _harmony;
        private readonly Dictionary<CSteamID, byte[]> _cachedStateByPlayer;
        private readonly WeaponAmmoPolicy _policy;

        public UseableGunFirePatchService(InfinitefirepowerConfiguration configuration)
        {
            _harmony = new Harmony("Emqo.infinitefirepower.useablegun.fire");
            _cachedStateByPlayer = new Dictionary<CSteamID, byte[]>();
            _policy = new WeaponAmmoPolicy(configuration);
        }

        internal static UseableGunFirePatchService Instance { get; private set; }

        public void Start()
        {
            Instance = this;
            _harmony.PatchAll(typeof(UseableGunFirePatchService).Assembly);
            Provider.onEnemyConnected += OnEnemyConnected;
            Provider.onEnemyDisconnected += OnEnemyDisconnected;
        }

        public void Stop()
        {
            Provider.onEnemyConnected -= OnEnemyConnected;
            Provider.onEnemyDisconnected -= OnEnemyDisconnected;
            _cachedStateByPlayer.Clear();
            _harmony.UnpatchAll(_harmony.Id);
            Instance = null;
        }

        private void OnEnemyConnected(SteamPlayer player)
        {
            _cachedStateByPlayer[player.playerID.steamID] = Array.Empty<byte>();
        }

        private void OnEnemyDisconnected(SteamPlayer player)
        {
            _cachedStateByPlayer.Remove(player.playerID.steamID);
        }

        private bool TryCacheAmmoState(UseableGun gun)
        {
            if (!ShouldPatch(gun, out CSteamID steamId))
            {
                return false;
            }

            PlayerEquipment equipment = gun.player.equipment;
            if (equipment?.state == null)
            {
                return false;
            }

            byte[] snapshot = new byte[equipment.state.Length];
            Buffer.BlockCopy(equipment.state, 0, snapshot, 0, equipment.state.Length);
            _cachedStateByPlayer[steamId] = snapshot;
            return true;
        }

        private bool TryPrimeAmmoState(UseableGun gun)
        {
            if (!ShouldPatch(gun, out CSteamID steamId))
            {
                return false;
            }

            PlayerEquipment equipment = gun.player.equipment;
            if (equipment?.state == null || equipment.state.Length < 11)
            {
                return false;
            }

            byte[] cachedState = null;
            if (_cachedStateByPlayer.TryGetValue(steamId, out byte[] existingState) && existingState?.Length >= 10)
            {
                cachedState = existingState;
            }

            EnsureMagazineAndAmmo(gun, equipment.state, cachedState);

            if (AmmoField != null)
            {
                AmmoField.SetValue(gun, gun.equippedGunAsset.ammoMax);
            }

            gun.updateState(equipment.state);
            return true;
        }

        private bool TryRestoreAmmoState(UseableGun gun)
        {
            if (!ShouldPatch(gun, out CSteamID steamId))
            {
                return false;
            }

            return TryApplyFullAmmoState(gun, steamId);
        }

        private bool TryApplyFullAmmoState(UseableGun gun, CSteamID steamId)
        {
            PlayerEquipment equipment = gun.player.equipment;
            if (equipment?.state == null || equipment.state.Length < 11)
            {
                return false;
            }

            equipment.updateState();

            byte[] targetState = new byte[equipment.state.Length];
            Buffer.BlockCopy(equipment.state, 0, targetState, 0, equipment.state.Length);

            byte[] cachedState = null;
            if (_cachedStateByPlayer.TryGetValue(steamId, out byte[] existingState) && existingState?.Length >= 10)
            {
                cachedState = existingState;
            }

            EnsureMagazineAndAmmo(gun, targetState, cachedState);
            Buffer.BlockCopy(targetState, 0, equipment.state, 0, equipment.state.Length);

            if (AmmoField != null)
            {
                AmmoField.SetValue(gun, gun.equippedGunAsset.ammoMax);
            }

            gun.updateState(equipment.state);
            equipment.sendUpdateState();
            return true;
        }

        private static void EnsureMagazineAndAmmo(UseableGun gun, byte[] state, byte[] cachedState)
        {
            if (state == null || state.Length < 11)
            {
                return;
            }

            ushort magazineId = ExtractMagazineId(state);
            if (magazineId == 0)
            {
                magazineId = ExtractMagazineId(cachedState);
            }

            if (magazineId == 0)
            {
                ItemMagazineAsset defaultMagazine = gun.equippedGunAsset.SelectDefaultMagazine();
                magazineId = defaultMagazine?.id ?? gun.equippedGunAsset.GetDefaultMagazineLegacyId();
            }

            state[8] = (byte)(magazineId & 0xFF);
            state[9] = (byte)(magazineId >> 8);
            state[10] = gun.equippedGunAsset.ammoMax;
        }

        private static ushort ExtractMagazineId(byte[] state)
        {
            if (state == null || state.Length < 10)
            {
                return 0;
            }

            return (ushort)(state[8] | (state[9] << 8));
        }

        private bool ShouldPatch(UseableGun gun, out CSteamID steamId)
        {
            steamId = CSteamID.Nil;

            if (gun?.player?.channel?.owner == null || gun.equippedGunAsset == null)
            {
                return false;
            }

            UnturnedPlayer player = UnturnedPlayer.FromCSteamID(gun.player.channel.owner.playerID.steamID);
            if (player == null)
            {
                return false;
            }

            GunAssetMetadata metadata = new GunAssetMetadata(
                gun.equippedGunAsset.id,
                gun.equippedGunAsset.GUID,
                gun.equippedGunAsset.FriendlyName,
                player.IsInVehicle);

            if (!_policy.ShouldApply(metadata))
            {
                return false;
            }

            steamId = gun.player.channel.owner.playerID.steamID;
            return true;
        }

        [HarmonyPatch(typeof(UseableGun), "fire")]
        private static class UseableGunFirePatch
        {
            [HarmonyPrefix]
            private static void Prefix(UseableGun __instance)
            {
                Instance?.TryCacheAmmoState(__instance);
                Instance?.TryPrimeAmmoState(__instance);
            }

            [HarmonyPostfix]
            private static void Postfix(UseableGun __instance)
            {
                Instance?.TryRestoreAmmoState(__instance);
            }
        }
    }
}