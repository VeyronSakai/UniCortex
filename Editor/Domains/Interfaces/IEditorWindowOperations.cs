using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.Domains.Interfaces
{
    internal interface IEditorWindowOperations
    {
        void FocusSceneView();
        /// <summary>
        /// Focuses the main Play Mode view (the Game view or the Simulator view) if one is open, without opening one.
        /// </summary>
        void FocusGameView();
        /// <summary>
        /// Focuses the main Play Mode view, opening a Game View when none is open.
        /// </summary>
        void OpenGameView();
        (int width, int height) GetGameViewSize();
        /// <summary>
        /// The sizes of the current platform with the selected index. Opens the Game View when it is not open.
        /// </summary>
        GetGameViewSizeListResponse GetGameViewSizeList();

        /// <summary>
        /// The sizes of the current platform. Unlike GetGameViewSizeList, this does not open the Game View.
        /// </summary>
        GameViewSizeEntry[] GetGameViewSizes();

        /// <summary>
        /// Adds a fixed resolution to the end of the size list of the current platform without selecting it,
        /// and returns its index.
        /// </summary>
        int AddGameViewSize(string name, int width, int height);

        void SetGameViewSize(int index);
        (float scale, float minScale, float maxScale) GetGameViewScale();
        /// <summary>
        /// Zooms the Game View around the center of its visible area, clamping scale to the range the view allows,
        /// and returns the scale applied.
        /// </summary>
        float SetGameViewScale(float scale);
    }
}
