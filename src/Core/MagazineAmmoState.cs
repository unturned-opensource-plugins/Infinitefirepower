namespace Emqo.infinitefirepower
{
    internal readonly struct MagazineAmmoState
    {
        public MagazineAmmoState(ushort magazineId, byte ammoCapacity)
        {
            MagazineId = magazineId;
            AmmoCapacity = ammoCapacity;
        }

        public ushort MagazineId { get; }

        public byte AmmoCapacity { get; }
    }
}
