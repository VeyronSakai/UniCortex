namespace UniCortex.Editor.Domains.Interfaces
{
    internal interface IBuildTargetOperations
    {
        string GetActiveBuildTarget();

        /// <summary>
        /// Returns the canonical build target name that matches the given name (case-insensitive),
        /// or null when no build target has that name.
        /// </summary>
        string ResolveBuildTarget(string name);

        /// <summary>
        /// Returns whether the platform module of the build target is installed in this Editor.
        /// </summary>
        bool IsBuildTargetSupported(string buildTarget);

        /// <summary>
        /// Returns the names of the build targets whose platform modules are installed.
        /// </summary>
        string[] GetSupportedBuildTargets();

        /// <summary>
        /// Switches the active build target synchronously. Returns false when the switch failed.
        /// </summary>
        bool SwitchActiveBuildTarget(string buildTarget);
    }
}
