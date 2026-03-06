using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Rocket.Core.Logging;
using SDG.Unturned;

namespace Emqo.infinitefirepower
{
    internal sealed class InfiniteAmmoAssetService
    {
        private const BindingFlags AllBindings =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static readonly MethodInfo FindAssetsMethod = ResolveFindAssetsMethod();
        private static readonly PropertyInfo InfiniteAmmoProperty = FindNamedProperty(typeof(ItemGunAsset), "infiniteAmmo");
        private static readonly PropertyInfo AssetIdProperty = FindNamedProperty(typeof(ItemGunAsset), "id");
        private static readonly PropertyInfo AssetGuidProperty = FindNamedProperty(typeof(ItemGunAsset), "GUID");
        private static readonly PropertyInfo AssetNameProperty =
            FindNamedProperty(typeof(ItemGunAsset), "FriendlyName") ??
            FindNamedProperty(typeof(ItemGunAsset), "friendlyName") ??
            FindNamedProperty(typeof(ItemGunAsset), "itemName") ??
            FindNamedProperty(typeof(ItemGunAsset), "assetName");
        private static readonly PropertyInfo IsTurretProperty = FindNamedProperty(typeof(ItemGunAsset), "isTurret");

        private readonly InfinitefirepowerConfiguration _configuration;
        private readonly Dictionary<ItemGunAsset, bool> _originalStates;
        private readonly WeaponAmmoPolicy _policy;

        public InfiniteAmmoAssetService(InfinitefirepowerConfiguration configuration)
        {
            _configuration = configuration ?? new InfinitefirepowerConfiguration();
            _configuration.IncludeIds = _configuration.IncludeIds ?? new List<ushort>();
            _configuration.ExcludeIds = _configuration.ExcludeIds ?? new List<ushort>();
            _originalStates = new Dictionary<ItemGunAsset, bool>();
            _policy = new WeaponAmmoPolicy(_configuration);
        }

        public InfiniteAmmoApplyResult Apply()
        {
            InfiniteAmmoApplyResult result = new InfiniteAmmoApplyResult();

            if (!_configuration.Enabled)
            {
                Logger.LogWarning("Infinite ammo policy is disabled in configuration.");
                return result;
            }

            List<ItemGunAsset> assets = LoadGunAssets();
            result.TotalCount = assets.Count;

            foreach (ItemGunAsset asset in assets)
            {
                GunAssetMetadata metadata;
                string failureReason;

                if (!TryReadMetadata(asset, out metadata, out failureReason))
                {
                    result.FailedCount++;
                    Logger.LogWarning($"Failed to inspect gun asset: {failureReason}");
                    continue;
                }

                if (!_policy.ShouldApply(metadata))
                {
                    result.SkippedCount++;
                    continue;
                }

                bool originalValue;
                if (!TrySetInfiniteAmmo(asset, true, out originalValue, out failureReason))
                {
                    result.FailedCount++;
                    Logger.LogWarning(
                        $"Failed to apply infinite ammo for gun {metadata.Id} ({metadata.Name}): {failureReason}");
                    continue;
                }

                if (!_originalStates.ContainsKey(asset))
                {
                    _originalStates.Add(asset, originalValue);
                }

                result.AppliedCount++;
            }

            if (result.TotalCount == 0)
            {
                Logger.LogWarning("No ItemGunAsset assets were discovered. Check plugin load timing.");
            }

            return result;
        }

        public int Restore()
        {
            int restoredCount = 0;

            foreach (KeyValuePair<ItemGunAsset, bool> entry in _originalStates)
            {
                bool ignoredValue;
                string failureReason;
                if (!TrySetInfiniteAmmo(entry.Key, entry.Value, out ignoredValue, out failureReason))
                {
                    Logger.LogWarning($"Failed to restore gun asset state: {failureReason}");
                    continue;
                }

                restoredCount++;
            }

            _originalStates.Clear();
            return restoredCount;
        }

        private static List<ItemGunAsset> LoadGunAssets()
        {
            List<ItemGunAsset> assets = new List<ItemGunAsset>();
            FindAssetsMethod.Invoke(null, new object[] { assets });
            return assets;
        }

        private static bool TryReadMetadata(
            ItemGunAsset asset,
            out GunAssetMetadata metadata,
            out string failureReason)
        {
            metadata = null;
            failureReason = null;

            if (InfiniteAmmoProperty == null)
            {
                failureReason = "ItemGunAsset.infiniteAmmo property was not found.";
                return false;
            }

            ushort id = TryReadValue<ushort>(asset, AssetIdProperty);
            Guid guid = TryReadValue<Guid>(asset, AssetGuidProperty);
            string name = TryReadValue<string>(asset, AssetNameProperty) ?? guid.ToString();
            bool isTurret = TryReadValue<bool>(asset, IsTurretProperty);

            metadata = new GunAssetMetadata(id, guid, name, isTurret);
            return true;
        }

        private static bool TrySetInfiniteAmmo(
            ItemGunAsset asset,
            bool desiredValue,
            out bool originalValue,
            out string failureReason)
        {
            originalValue = false;
            failureReason = null;

            if (InfiniteAmmoProperty == null || !InfiniteAmmoProperty.CanRead || !InfiniteAmmoProperty.CanWrite)
            {
                failureReason = "ItemGunAsset.infiniteAmmo property is not writable.";
                return false;
            }

            originalValue = (bool)InfiniteAmmoProperty.GetValue(asset, null);
            InfiniteAmmoProperty.SetValue(asset, desiredValue, null);
            return true;
        }

        private static T TryReadValue<T>(object instance, PropertyInfo property)
        {
            if (property == null || !property.CanRead)
            {
                return default(T);
            }

            object value = property.GetValue(instance, null);
            if (value is T typedValue)
            {
                return typedValue;
            }

            return default(T);
        }

        private static MethodInfo ResolveFindAssetsMethod()
        {
            MethodInfo method = typeof(Assets)
                .GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                .FirstOrDefault(info =>
                    info.Name == "FindAssetsByType_UseDefaultAssetMapping" &&
                    info.IsGenericMethodDefinition &&
                    HasListParameter(info));

            if (method == null)
            {
                method = typeof(Assets)
                    .GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                    .FirstOrDefault(info =>
                        info.Name == "find" &&
                        info.IsGenericMethodDefinition &&
                        HasListParameter(info));
            }

            if (method == null)
            {
                throw new InvalidOperationException("Unable to locate a static asset enumeration method.");
            }

            return method.MakeGenericMethod(typeof(ItemGunAsset));
        }

        private static bool HasListParameter(MethodInfo method)
        {
            ParameterInfo[] parameters = method.GetParameters();
            if (parameters.Length != 1)
            {
                return false;
            }

            Type parameterType = parameters[0].ParameterType;
            return parameterType.IsGenericType &&
                parameterType.GetGenericTypeDefinition() == typeof(List<>);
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
    }
}