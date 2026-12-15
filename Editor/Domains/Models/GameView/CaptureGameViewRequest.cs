using System;

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class CaptureGameViewRequest
    {
        /// <summary>
        /// Draw the outline of the safe area (Screen.safeArea) on the captured image.
        /// </summary>
        public bool drawSafeArea;

        /// <summary>
        /// Draw the device frame of the Simulator view (bezel, rounded corners, notch) around the image.
        /// When omitted, the frame is drawn in the Simulator view only. true is an error in the Game view.
        /// </summary>
        public bool? deviceFrame;
    }
}
