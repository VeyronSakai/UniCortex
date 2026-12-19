using System.Text;

namespace UniCortex.Core.Infrastructures;

/// <summary>
/// Writes to another writer with each control character replaced by U+FFFD, except tab, line feed, and carriage
/// return followed by line feed. The CLI prints names that come from the project and the Editor (e.g. GameObject,
/// AudioMixer group and simulator device names), and a terminal would run an escape sequence in such a name: fake or
/// hide output, change the window title, or write the clipboard (OSC 52). A carriage return alone moves back to the
/// start of the line, so that the text after it overwrites what was printed before.
/// </summary>
public sealed class ControlCharacterFilteringTextWriter(TextWriter inner) : TextWriter
{
    private const char Replacement = '\uFFFD';

    /// <summary>
    /// Whether a carriage return was written and is held until the next character shows whether a line feed follows
    /// it. Line breaks can be written in pieces (e.g. "\r" and "\n" by separate calls), so the decision waits for the
    /// next write. Console.SetOut makes the calls one at a time, so this needs no lock.
    /// </summary>
    private bool _pendingCarriageReturn;

    /// <inheritdoc />
    public override Encoding Encoding => inner.Encoding;

    /// <inheritdoc />
    public override void Write(char value)
    {
        if (_pendingCarriageReturn)
        {
            _pendingCarriageReturn = false;
            if (value == '\n')
            {
                inner.Write("\r\n");
                return;
            }

            inner.Write(Replacement);
        }

        if (value == '\r')
        {
            _pendingCarriageReturn = true;
            return;
        }

        inner.Write(IsFiltered(value) ? Replacement : value);
    }

    /// <inheritdoc />
    public override void Write(string? value)
    {
        WriteFiltered(value.AsSpan());
    }

    /// <inheritdoc />
    public override void Write(char[] buffer, int index, int count)
    {
        WriteFiltered(buffer.AsSpan(index, count));
    }

    /// <summary>
    /// Writes a carriage return still held as a lone one, since nothing written before the flush follows it.
    /// </summary>
    public override void Flush()
    {
        if (_pendingCarriageReturn)
        {
            _pendingCarriageReturn = false;
            inner.Write(Replacement);
        }

        inner.Flush();
    }

    /// <summary>
    /// Writes the runs of characters that need no change as they are, and each other character through Write(char).
    /// </summary>
    private void WriteFiltered(ReadOnlySpan<char> value)
    {
        var start = 0;
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            if (!_pendingCarriageReturn && c != '\r' && !IsFiltered(c))
            {
                continue;
            }

            if (i > start)
            {
                inner.Write(value[start..i]);
            }

            Write(c);
            start = i + 1;
        }

        if (start < value.Length)
        {
            inner.Write(value[start..]);
        }
    }

    /// <summary>
    /// The C0 controls (ESC among them) other than tab, line feed and carriage return, DEL, and the C1 controls
    /// (e.g. CSI U+009B, which some terminals take as ESC [). Carriage returns are handled by Write(char).
    /// </summary>
    private static bool IsFiltered(char c)
    {
        return (c < ' ' && c != '\t' && c != '\n' && c != '\r') || (c >= '\u007F' && c <= '\u009F');
    }
}
