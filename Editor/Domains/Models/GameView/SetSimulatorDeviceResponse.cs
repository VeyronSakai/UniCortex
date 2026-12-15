using System;

#nullable enable

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class SetSimulatorDeviceResponse
    {
        public string deviceName;

        /// <summary>
        /// Clockwise rotation of the device in degrees (0, 90, 180 or 270).
        /// </summary>
        public int rotation;

        public SetSimulatorDeviceResponse(string deviceName, int rotation)
        {
            this.deviceName = deviceName;
            this.rotation = rotation;
        }
    }
}
