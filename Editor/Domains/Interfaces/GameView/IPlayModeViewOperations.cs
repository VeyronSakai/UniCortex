using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.Domains.Interfaces
{
    /// <summary>
    /// Operations on the Play Mode window, which shows either the Game view or the Simulator view.
    /// </summary>
    internal interface IPlayModeViewOperations
    {
        /// <summary>
        /// Returns one of PlayModeViewTypes.
        /// </summary>
        string GetViewType();

        /// <summary>
        /// viewType is one of PlayModeViewTypes.
        /// </summary>
        void SetViewType(string viewType);

        GetSimulatorDeviceListResponse GetSimulatorDeviceList();
        void SetSimulatorDevice(int index);

        /// <summary>
        /// rotation is the clockwise rotation of the device in degrees (0, 90, 180 or 270).
        /// </summary>
        void SetSimulatorRotation(int rotation);

        /// <summary>
        /// Returns the selected device name and its rotation.
        /// </summary>
        (string deviceName, int rotation) GetSimulatorDevice();

        GetScreenSafeAreaResponse GetScreenSafeArea();
    }
}
