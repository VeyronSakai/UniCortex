using System.Text;

namespace UniCortex.Core.Infrastructures;

/// <summary>
/// Writes to another writer with each control character replaced by U+FFFD, except tab, line feed and carriage
/// return. The CLI prints names that come from the project and the Editor (e.g. GameObject, AudioMixer group and
/// simulator device names), and a terminal would run an escape sequence in such a name: fake or hide output, change
/// the window title, or write the clipboard (OSC 52).
/// </summary>
public sealed class ControlCharacterFilteringTextWriter : TextWriter
{
    private const char Replacement = '\uFFFD';

    private readonly TextWriter _inner;

    public ControlCharacterFilteringTextWriter(TextWriter inner)
    {
        _inner = inner;
    }

    /// <inheritdoc />
    public override Encoding Encoding => _inner.Encoding;

    /// <inheritdoc />
    public override void Write(char value)
    {
        _inner.Write(IsFiltered(value) ? Replacement : value);
    }

    /// <inheritdoc />
    public override void Write(string? value)
    {
        _inner.Write(Filter(value));
    }

    /// <inheritdoc />
    public override void Write(char[] buffer, int index, int count)
    {
        _inner.Write(Filter(new string(buffer, index, count)));
    }

    /// <inheritdoc />
    public override void Flush()
    {
        _inner.Flush();
    }

    /// <summary>
    /// Returns the value with each control character replaced, or the value itself when it has none.
    /// </summary>
    internal static string? Filter(string? value)
    {
        if (value == null)
        {
            return null;
        }

        var first = -1;
        for (var i = 0; i < value.Length; i++)
        {
            if (IsFiltered(value[i]))
            {
                first = i;
                break;
            }
        }

        if (first < 0)
        {
            return value;
        }

        var builder = new StringBuilder(value.Length);
        builder.Append(value, 0, first);
        for (var i = first; i < value.Length; i++)
        {
            builder.Append(IsFiltered(value[i]) ? Replacement : value[i]);
        }

        return builder.ToString();
    }

    /// <summary>
    /// The C0 controls (ESC among them) other than tab, line feed and carriage return, DEL, and the C1 controls
    /// (e.g. CSI U+009B, which some terminals take as ESC [).
    /// </summary>
    private static bool IsFiltered(char c)
    {
        return (c < ' ' && c != '\t' && c != '\n' && c != '\r') || (c >= '\u007F' && c <= '\u009F');
    }
}
