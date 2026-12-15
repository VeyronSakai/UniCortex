using System.Text;
using Microsoft.Extensions.Logging;
using UniCortex.Core.Domains;
using UniCortex.Core.Domains.Interfaces;
using UniCortex.Core.Domains.Models;

namespace UniCortex.Core.Infrastructures;

/// <summary>
/// Fails a request that waits for the Unity Editor while a modal dialog of the Editor is open.
/// The Editor runs requests on its main thread, which does not run until the dialog is closed, so the request would
/// otherwise wait until someone closes the dialog. The dialogs are read with the OS window APIs while the request
/// waits.
/// </summary>
public class EditorDialogWatchHandler(
    ILogger<EditorDialogWatchHandler> logger,
    IUnityEditorProcessProvider processProvider,
    IEditorDialogAccessor dialogAccessor) : DelegatingHandler
{
    /// <summary>
    /// Most requests finish within this time, so the dialogs are not read for them.
    /// </summary>
    internal TimeSpan FirstCheckDelay { get; init; } = TimeSpan.FromSeconds(5);
    internal TimeSpan CheckInterval { get; init; } = TimeSpan.FromSeconds(2);

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using var sendCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var sendTask = base.SendAsync(request, sendCts.Token);
        var delay = FirstCheckDelay;
        var failureLogged = false;

        while (true)
        {
            var completed = await Task.WhenAny(sendTask, Task.Delay(delay, cancellationToken));
            if (completed == sendTask)
            {
                return await sendTask;
            }

            cancellationToken.ThrowIfCancellationRequested();

            // The OS window APIs can block for a while (e.g. the Accessibility API waits for the Editor to answer).
            var (dialogs, error) = await Task.Run(ReadDialogs, cancellationToken);
            // When the dialogs cannot be read, the request just keeps waiting for the response. The warning says why,
            // so that the user can fix it (e.g. grant the Accessibility permission on macOS).
            if (error != null && !failureLogged)
            {
                logger.LogWarning("Could not check the Unity Editor's modal dialogs: {Message}", error.Message);
                failureLogged = true;
            }

            if (sendTask.IsCompleted)
            {
                return await sendTask;
            }

            if (dialogs.Count > 0)
            {
                await sendCts.CancelAsync();
                _ = sendTask.ContinueWith(t => t.Exception, TaskContinuationOptions.OnlyOnFaulted);
                throw new InvalidOperationException(CreateBlockedByDialogMessage(dialogs));
            }

            delay = CheckInterval;
        }
    }

    private (IReadOnlyList<EditorDialog> Dialogs, Exception? Error) ReadDialogs()
    {
        try
        {
            return (dialogAccessor.GetDialogs(processProvider.GetProcessId()), null);
        }
        catch (Exception ex)
        {
            return ([], ex);
        }
    }

    private static string CreateBlockedByDialogMessage(IReadOnlyList<EditorDialog> dialogs)
    {
        var builder = new StringBuilder();
        builder.AppendLine(
            "The Unity Editor is blocked by a modal dialog, so it cannot respond until the dialog is closed.");
        // By index: foreach over the interface would allocate an enumerator.
        for (var i = 0; i < dialogs.Count; i++)
        {
            var dialog = dialogs[i];
            builder.AppendLine();
            builder.AppendLine($"Title: {dialog.title}");
            if (dialog.message.Length > 0)
            {
                builder.AppendLine($"Message: {dialog.message}");
            }

            builder.AppendLine(dialog.buttons.Count > 0
                ? $"Buttons: {string.Join(", ", dialog.buttons.Select(b => $"\"{b}\""))}"
                : "Buttons: none could be read");
        }

        builder.AppendLine();
        builder.Append(
            "The request was already sent to the Editor: it may have opened the dialog, or it may still run after " +
            "the dialog is closed. Close the dialog with click_editor_dialog_button (CLI: editor dialog click " +
            "<button>), or ask the user to close it, then check the result before retrying the request.");
        if (dialogs.Any(dialog => dialog.buttons.Count == 0))
        {
            builder.Append(' ').Append(EditorDialogButtonLabel.UnreadButtonsHint);
        }

        return builder.ToString();
    }
}
