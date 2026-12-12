namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Parameter names of mixer groups and effects that are not effect parameter names.
    /// </summary>
    public static class AudioMixerParameters
    {
        /// <summary>
        /// The volume of a group, in dB.
        /// </summary>
        public const string Volume = "volume";

        /// <summary>
        /// The pitch of a group (1 is 100%).
        /// </summary>
        public const string Pitch = "pitch";

        /// <summary>
        /// The mix level of an effect, in dB: the send level of a Send effect, or the wet level of an effect with
        /// wet mixing on.
        /// </summary>
        public const string Mix = "mix";

        /// <summary>
        /// Reported by GET /audio-mixer for an exposed parameter whose group or effect cannot be found.
        /// </summary>
        public const string Other = "other";
    }
}
