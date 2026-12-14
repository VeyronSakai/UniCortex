namespace UniCortex.Editor.Domains.Interfaces
{
    internal interface IInputOperations
    {
        /// <summary>
        /// Presses all the keys in one event, so they are pressed in the same frame.
        /// </summary>
        void PressKeys(string[] keys);

        /// <summary>
        /// Releases all the keys in one event, so they are released in the same frame.
        /// </summary>
        void ReleaseKeys(string[] keys);

        /// <summary>
        /// Types the characters into the focused text field. Unlike PressKeys, this produces text input, not key
        /// states.
        /// </summary>
        void TypeText(string text);

        void PressMouseButton(float x, float y, string button);
        void ReleaseMouseButton(float x, float y, string button);
        void MoveMouse(float x, float y);

        /// <summary>
        /// Ignores input from the physical keyboard until UnblockPhysicalKeyboard is called, so that it does not
        /// overwrite the simulated keys while they are held. Calls may be nested. Can be called from any thread.
        /// </summary>
        void BlockPhysicalKeyboard();
        void UnblockPhysicalKeyboard();

        /// <summary>
        /// Ignores input from the physical pointers (mouse, pen and touchscreen) until UnblockPhysicalMouse is
        /// called, so that they do not move the simulated pointer during a click or a drag. Calls may be nested.
        /// Can be called from any thread.
        /// </summary>
        void BlockPhysicalMouse();
        void UnblockPhysicalMouse();
    }
}
