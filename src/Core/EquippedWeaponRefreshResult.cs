namespace Emqo.infinitefirepower
{
    internal sealed class EquippedWeaponRefreshResult
    {
        public int OnlinePlayerCount { get; set; }

        public int RefreshedCount { get; set; }

        public int SkippedCount { get; set; }

        public int FailedCount { get; set; }
    }
}