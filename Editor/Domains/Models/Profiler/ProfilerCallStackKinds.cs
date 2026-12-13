namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Kinds of samples whose call stacks the Profiler can record: the choices of Call Stacks in the CPU Usage
    /// module.
    /// </summary>
    public static class ProfilerCallStackKinds
    {
        /// <summary>
        /// Managed allocations (GC.Alloc samples).
        /// </summary>
        public const string GCAlloc = "GCAlloc";

        /// <summary>
        /// Persistent native allocations made with UnsafeUtility.Malloc.
        /// </summary>
        public const string UnsafeUtilityMalloc = "UnsafeUtilityMalloc";

        /// <summary>
        /// Waits for jobs with JobHandle.Complete.
        /// </summary>
        public const string JobHandleComplete = "JobHandleComplete";

        /// <summary>
        /// Native allocations of the Editor.
        /// </summary>
        public const string NativeAlloc = "NativeAlloc";

        /// <summary>
        /// Every kind, in the order the CPU Usage module lists them.
        /// </summary>
        public static readonly string[] All = { GCAlloc, UnsafeUtilityMalloc, JobHandleComplete, NativeAlloc };
    }
}
