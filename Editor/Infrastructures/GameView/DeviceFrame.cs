using UnityEngine;

namespace UniCortex.Editor.Infrastructures
{
    /// <summary>
    /// What the Simulator view draws around the game image, in the device's portrait layout.
    /// </summary>
    internal sealed class DeviceFrame
    {
        /// <summary>
        /// Frame image of the device (the "overlay" of the device definition). Null when the device has none.
        /// </summary>
        public Texture Overlay { get; }

        /// <summary>
        /// Frame thickness around the screen in pixels: x = left, y = top, z = right, w = bottom.
        /// </summary>
        public Vector4 BorderSize { get; }

        /// <summary>
        /// Native screen resolution of the device in portrait orientation.
        /// </summary>
        public int ScreenWidth { get; }
        public int ScreenHeight { get; }

        /// <summary>
        /// Parts of the screen outside the rendering area (e.g. the Android navigation bar), in the same layout
        /// as BorderSize.
        /// </summary>
        public Vector4 Insets { get; }

        public ScreenOrientation ScreenOrientation { get; }

        /// <summary>
        /// Clockwise rotation of the device in degrees (0, 90, 180 or 270).
        /// </summary>
        public int Rotation { get; }

        public DeviceFrame(Texture overlay, Vector4 borderSize, int screenWidth, int screenHeight, Vector4 insets,
            ScreenOrientation screenOrientation, int rotation)
        {
            Overlay = overlay;
            BorderSize = borderSize;
            ScreenWidth = screenWidth;
            ScreenHeight = screenHeight;
            Insets = insets;
            ScreenOrientation = screenOrientation;
            Rotation = rotation;
        }
    }
}
