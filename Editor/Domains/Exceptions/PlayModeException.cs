using System;

namespace UniCortex.Editor.Domains.Exceptions
{
    /// <summary>
    /// Thrown when an operation is refused because the Editor is in play mode.
    /// </summary>
    internal sealed class PlayModeException : InvalidOperationException
    {
        public PlayModeException(string message) : base(message)
        {
        }
    }
}
