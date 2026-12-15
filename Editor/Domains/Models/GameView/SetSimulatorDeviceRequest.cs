using System;

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class SetSimulatorDeviceRequest
    {
        /// <summary>
        /// Index of the device from GET /game-view/simulator/devices. -1 keeps the current device.
        /// </summary>
        public int index = -1;

        /// <summary>
        /// Clockwise rotation of the device in degrees (0, 90, 180 or 270). -1 keeps the current rotation.
        /// </summary>
        public int rotation = -1;
    }
}
