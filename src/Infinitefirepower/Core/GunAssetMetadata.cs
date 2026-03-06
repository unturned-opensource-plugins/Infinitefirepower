using System;

namespace Emqo.infinitefirepower
{
    internal sealed class GunAssetMetadata
    {
        public GunAssetMetadata(ushort id, Guid guid, string name, bool isTurret)
        {
            Id = id;
            Guid = guid;
            Name = name;
            IsTurret = isTurret;
        }

        public ushort Id { get; }

        public Guid Guid { get; }

        public string Name { get; }

        public bool IsTurret { get; }
    }
}