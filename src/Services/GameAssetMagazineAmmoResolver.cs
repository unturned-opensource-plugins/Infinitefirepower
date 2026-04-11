using System;
using System.Reflection;
using SDG.Unturned;

namespace Emqo.infinitefirepower
{
    internal static class GameAssetMagazineAmmoResolver
    {
        private const BindingFlags AllBindings =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static readonly MemberInfo MaxAmountMember =
            (MemberInfo)FindNamedProperty(typeof(ItemAsset), "MaxAmount") ??
            (MemberInfo)FindNamedProperty(typeof(ItemAsset), "amount") ??
            (MemberInfo)FindNamedField(typeof(ItemAsset), "MaxAmount") ??
            (MemberInfo)FindNamedField(typeof(ItemAsset), "amount");

        public static MagazineAmmoState Resolve(ItemGunAsset gunAsset, byte[] currentState, byte[] cachedState = null)
        {
            ushort fallbackMagazineId = GetFallbackMagazineId(gunAsset);
            return MagazineAmmoStateResolver.Resolve(
                currentState,
                cachedState,
                fallbackMagazineId,
                gunAsset?.ammoMax ?? 0,
                TryGetMagazineCapacity);
        }

        private static ushort GetFallbackMagazineId(ItemGunAsset gunAsset)
        {
            if (gunAsset == null)
            {
                return 0;
            }

            ItemMagazineAsset defaultMagazine = gunAsset.SelectDefaultMagazine();
            return defaultMagazine?.id ?? gunAsset.GetDefaultMagazineLegacyId();
        }

        private static byte? TryGetMagazineCapacity(ushort magazineId)
        {
            ItemMagazineAsset magazineAsset = Assets.find(EAssetType.ITEM, magazineId) as ItemMagazineAsset;
            if (magazineAsset == null || MaxAmountMember == null)
            {
                return null;
            }

            object rawValue = ReadMemberValue(magazineAsset, MaxAmountMember);
            if (rawValue == null)
            {
                return null;
            }

            try
            {
                return Convert.ToByte(rawValue);
            }
            catch
            {
                return null;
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
    }
}
