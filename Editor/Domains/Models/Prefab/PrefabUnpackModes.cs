namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Unpack modes of a prefab instance, matching the names of UnityEditor.PrefabUnpackMode.
    /// </summary>
    public static class PrefabUnpackModes
    {
        /// <summary>
        /// Unpacks only the outermost prefab instance. Nested prefab instances inside it stay linked to their prefabs.
        /// </summary>
        public const string OutermostRoot = "OutermostRoot";

        /// <summary>
        /// Unpacks the prefab instance and every nested prefab instance inside it.
        /// </summary>
        public const string Completely = "Completely";
    }
}
