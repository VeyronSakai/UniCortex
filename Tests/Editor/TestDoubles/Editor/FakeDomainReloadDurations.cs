using UniCortex.Editor.Domains.Interfaces;

namespace UniCortex.Editor.Tests.TestDoubles
{
    internal sealed class FakeDomainReloadDurations : IDomainReloadDurations
    {
        public long LastMilliseconds { get; set; }
        public long FastestMilliseconds { get; set; }
    }
}
