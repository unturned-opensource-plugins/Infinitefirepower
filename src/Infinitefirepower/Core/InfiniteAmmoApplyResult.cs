namespace Emqo.infinitefirepower
{
    internal sealed class InfiniteAmmoApplyResult
    {
        public int TotalCount { get; set; }

        public int AppliedCount { get; set; }

        public int SkippedCount { get; set; }

        public int FailedCount { get; set; }
    }
}