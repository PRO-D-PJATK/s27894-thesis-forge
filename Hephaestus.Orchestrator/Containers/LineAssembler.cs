using System.Text;

namespace Hephaestus.Orchestrator.Containers;

internal sealed class LineAssembler(OutputStream stream, Action<OutputLine> emit)
{
    private readonly Decoder _decoder = Encoding.UTF8.GetDecoder();
    private readonly StringBuilder _pending = new();

    public void Append(ReadOnlySpan<byte> bytes)
    {
        Span<char> chars = new char[_decoder.GetCharCount(bytes, flush: false)];
        _decoder.GetChars(bytes, chars, flush: false);

        foreach (var c in chars)
        {
            if (c == '\n')
            {
                Flush();
            }
            else
            {
                _pending.Append(c);
            }
        }
    }

    public void Flush()
    {
        if (_pending.Length == 0)
        {
            return;
        }

        emit(new OutputLine(stream, _pending.ToString().TrimEnd('\r')));
        _pending.Clear();
    }
}
