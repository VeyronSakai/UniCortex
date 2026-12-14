namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Position of a pointer event: either Game View coordinates or the center of a UI object.
    /// The constructor is private, so Coordinates and Target are the only kinds.
    /// </summary>
    public abstract class PointerPosition
    {
        private PointerPosition()
        {
        }

        /// <summary>
        /// Game View coordinates (origin at the bottom-left).
        /// </summary>
        public sealed class Coordinates : PointerPosition
        {
            public float X { get; }
            public float Y { get; }

            public Coordinates(float x, float y)
            {
                X = x;
                Y = y;
            }
        }

        /// <summary>
        /// The center of the UI object with the given instanceId.
        /// </summary>
        public sealed class Target : PointerPosition
        {
            public int InstanceId { get; }

            public Target(int instanceId)
            {
                InstanceId = instanceId;
            }
        }
    }
}
