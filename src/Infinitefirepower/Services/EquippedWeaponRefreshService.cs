using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Rocket.Core.Logging;
using Rocket.Unturned.Player;
using SDG.Unturned;

namespace Emqo.infinitefirepower
{
    internal sealed class EquippedWeaponRefreshService
    {
        private static readonly FieldInfo GunAmmoField = AccessTools.Field(typeof(UseableGun), "ammo");
        private const BindingFlags AllBindings =
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private static readonly MemberInfo ClientsMember =
            (MemberInfo)FindNamedProperty(typeof(Provider), "clients") ??
            FindNamedField(typeof(Provider), "clients");
        private static readonly MemberInfo SteamPlayerPlayerMember =
            (MemberInfo)FindNamedProperty(typeof(SteamPlayer), "player") ??
            FindNamedField(typeof(SteamPlayer), "player");
        private static readonly MemberInfo EquippedPageMember =
            (MemberInfo)FindNamedProperty(typeof(PlayerEquipment), "equippedPage") ??
            FindNamedField(typeof(PlayerEquipment), "equippedPage");
        private static readonly MemberInfo EquippedXMember =
            (MemberInfo)FindNamedProperty(typeof(PlayerEquipment), "equipped_x") ??
            FindNamedField(typeof(PlayerEquipment), "equipped_x");
        private static readonly MemberInfo EquippedYMember =
            (MemberInfo)FindNamedProperty(typeof(PlayerEquipment), "equipped_y") ??
            FindNamedField(typeof(PlayerEquipment), "equipped_y");

        public EquippedWeaponRefreshResult RefreshAll()
        {
            EquippedWeaponRefreshResult result = new EquippedWeaponRefreshResult();

            if (ClientsMember == null)
            {
                Logger.LogWarning("Unable to find Provider.clients, skipping equipped weapon refresh.");
                return result;
            }

            IEnumerable clients = ReadMemberValue(null, ClientsMember) as IEnumerable;
            if (clients == null)
            {
                Logger.LogWarning("Provider.clients was not enumerable, skipping equipped weapon refresh.");
                return result;
            }

            foreach (object steamPlayer in clients)
            {
                result.OnlinePlayerCount++;

                string failureReason;
                RefreshOutcome outcome = TryRefresh(steamPlayer, out failureReason);
                switch (outcome)
                {
                    case RefreshOutcome.Refreshed:
                        result.RefreshedCount++;
                        break;
                    case RefreshOutcome.Skipped:
                        result.SkippedCount++;
                        break;
                    default:
                        result.FailedCount++;
                        Logger.LogWarning($"Failed to refresh equipped weapon: {failureReason}");
                        break;
                }
            }

            return result;
        }

        private static RefreshOutcome TryRefresh(object steamPlayer, out string failureReason)
        {
            failureReason = null;

            Player player = ReadMemberValue(steamPlayer, SteamPlayerPlayerMember) as Player;
            if (player == null)
            {
                return RefreshOutcome.Skipped;
            }

            PlayerEquipment equipment = player.equipment;
            if (equipment == null)
            {
                return RefreshOutcome.Skipped;
            }

            NormalizeGunState(equipment);

            UnturnedPlayer unturnedPlayer = UnturnedPlayer.FromCSteamID(player.channel.owner.playerID.steamID);
            if (unturnedPlayer != null && unturnedPlayer.IsInVehicle)
            {
                ItemAsset equippedAsset = equipment.asset;
                if (equippedAsset == null || equipment.state == null)
                {
                    failureReason = "vehicle turret asset or state was unavailable.";
                    return RefreshOutcome.Failed;
                }

                SyncCurrentUseable(equipment);
                TryInvoke(equipment, "sendUpdateState");
                TryInvoke(equipment, "turretDequipServer");
                if (TryInvoke(equipment, "turretEquipServer", equippedAsset.id, equipment.state))
                {
                    return RefreshOutcome.Refreshed;
                }

                failureReason = "vehicle turret refresh method was unavailable.";
                return RefreshOutcome.Failed;
            }

            byte equippedPage;
            byte equippedX;
            byte equippedY;
            if (!TryReadByte(equipment, EquippedPageMember, out equippedPage) ||
                !TryReadByte(equipment, EquippedXMember, out equippedX) ||
                !TryReadByte(equipment, EquippedYMember, out equippedY))
            {
                failureReason = "equipped slot coordinates were unavailable.";
                return RefreshOutcome.Failed;
            }

            if (equippedPage == byte.MaxValue)
            {
                return RefreshOutcome.Skipped;
            }

            SyncCurrentUseable(equipment);
            TryInvoke(equipment, "sendUpdateState");
            if (TryInvoke(equipment, "tellEquip", equippedPage, equippedX, equippedY) ||
                TryInvoke(equipment, "ServerEquip", equippedPage, equippedX, equippedY) ||
                TryInvoke(equipment, "sendSlot", equippedPage, equippedX, equippedY) ||
                TryInvoke(equipment, "equip", equippedPage, equippedX, equippedY) ||
                TryInvoke(equipment, "sendSlot", equippedPage))
            {
                return RefreshOutcome.Refreshed;
            }

            failureReason = "no compatible equipment refresh method was found.";
            return RefreshOutcome.Failed;
        }

        private static void NormalizeGunState(PlayerEquipment equipment)
        {
            if (!(equipment.asset is ItemGunAsset gunAsset) || equipment.state == null || equipment.state.Length < 11)
            {
                return;
            }

            ushort magazineId = (ushort)(equipment.state[8] | (equipment.state[9] << 8));
            if (magazineId == 0)
            {
                ItemMagazineAsset defaultMagazine = gunAsset.SelectDefaultMagazine();
                magazineId = defaultMagazine?.id ?? gunAsset.GetDefaultMagazineLegacyId();
            }

            equipment.state[8] = (byte)(magazineId & 0xFF);
            equipment.state[9] = (byte)(magazineId >> 8);
            equipment.state[10] = gunAsset.ammoMax;
        }

        private static void SyncCurrentUseable(PlayerEquipment equipment)
        {
            if (!(equipment.useable is UseableGun gun) || equipment.state == null)
            {
                return;
            }

            if (GunAmmoField != null)
            {
                GunAmmoField.SetValue(gun, gun.equippedGunAsset.ammoMax);
            }

            gun.updateState(equipment.state);
        }

        private static bool TryInvoke(object instance, string methodName, params object[] arguments)
        {
            MethodInfo[] methods = instance.GetType()
                .GetMethods(AllBindings)
                .Where(method => method.Name == methodName)
                .ToArray();

            foreach (MethodInfo method in methods)
            {
                ParameterInfo[] parameters = method.GetParameters();
                if (parameters.Length != arguments.Length)
                {
                    continue;
                }

                object[] preparedArguments = new object[arguments.Length];
                bool compatible = true;

                for (int index = 0; index < parameters.Length; index++)
                {
                    object argument = arguments[index];
                    Type parameterType = parameters[index].ParameterType;

                    if (argument == null)
                    {
                        preparedArguments[index] = null;
                        continue;
                    }

                    if (parameterType.IsInstanceOfType(argument))
                    {
                        preparedArguments[index] = argument;
                        continue;
                    }

                    try
                    {
                        preparedArguments[index] = Convert.ChangeType(argument, parameterType);
                    }
                    catch
                    {
                        compatible = false;
                        break;
                    }
                }

                if (!compatible)
                {
                    continue;
                }

                try
                {
                    method.Invoke(instance, preparedArguments);
                    return true;
                }
                catch
                {
                }
            }

            return false;
        }

        private static bool TryReadByte(object instance, MemberInfo member, out byte value)
        {
            value = byte.MaxValue;
            object rawValue = ReadMemberValue(instance, member);
            if (rawValue == null)
            {
                return false;
            }

            try
            {
                value = Convert.ToByte(rawValue);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static object ReadMemberValue(object instance, MemberInfo member)
        {
            if (member is PropertyInfo property)
            {
                return property.GetValue(instance, null);
            }

            if (member is FieldInfo field)
            {
                return field.GetValue(instance);
            }

            return null;
        }

        private static PropertyInfo FindNamedProperty(Type type, string name)
        {
            while (type != null)
            {
                PropertyInfo property = type.GetProperty(name, AllBindings);
                if (property != null)
                {
                    return property;
                }

                type = type.BaseType;
            }

            return null;
        }

        private static FieldInfo FindNamedField(Type type, string name)
        {
            while (type != null)
            {
                FieldInfo field = type.GetField(name, AllBindings);
                if (field != null)
                {
                    return field;
                }

                type = type.BaseType;
            }

            return null;
        }

        private enum RefreshOutcome
        {
            Skipped,
            Refreshed,
            Failed
        }
    }
}