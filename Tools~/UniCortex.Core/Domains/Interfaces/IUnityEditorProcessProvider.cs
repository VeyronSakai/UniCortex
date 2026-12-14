namespace UniCortex.Core.Domains.Interfaces;

public interface IUnityEditorProcessProvider
{
    /// <summary>
    /// Returns the process ID of the running Unity Editor of the project at UNICORTEX_PROJECT_PATH, read from
    /// Library/EditorInstance.json. Throws <see cref="InvalidOperationException"/> when the variable is not set, the
    /// file is missing, or the process is not running.
    /// </summary>
    int GetProcessId();
}
