namespace Emqo.infinitefirepower
{
    internal static class MagazineAmmoStateResolver
    {
        public static MagazineAmmoState Resolve(
            byte[] currentState,
            byte[] cachedState,
            ushort fallbackMagazineId,
            byte fallbackAmmoCapacity,
            System.Func<ushort, byte?> tryGetMagazineCapacity)
        {
            ushort magazineId = ExtractMagazineId(currentState);
            if (magazineId == 0)
            {
                magazineId = ExtractMagazineId(cachedState);
            }

            if (magazineId == 0)
            {
                magazineId = fallbackMagazineId;
            }

            byte ammoCapacity = fallbackAmmoCapacity;
            if (magazineId != 0 && tryGetMagazineCapacity != null)
            {
                ammoCapacity = tryGetMagazineCapacity(magazineId) ?? fallbackAmmoCapacity;
            }

            return new MagazineAmmoState(magazineId, ammoCapacity);
        }

        public static void Apply(byte[] state, MagazineAmmoState resolvedState)
        {
            if (state == null || state.Length < 11)
            {
                return;
            }

            state[8] = (byte)(resolvedState.MagazineId & 0xFF);
            state[9] = (byte)(resolvedState.MagazineId >> 8);
            state[10] = resolvedState.AmmoCapacity;
        }

        public static ushort ExtractMagazineId(byte[] state)
        {
            if (state == null || state.Length < 10)
            {
                return 0;
            }

            return (ushort)(state[8] | (state[9] << 8));
        }
    }
}
