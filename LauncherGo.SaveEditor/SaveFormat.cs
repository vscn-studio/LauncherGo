using System.Text;
using VSCore.Format;

namespace LauncherGo.SaveEditor;

// Offsets refer to the original message. Replacements splice one field and retain all other wire bytes.
internal sealed class WireMessage(byte[] bytes)
{
    internal readonly record struct Field(int Number, int Wire, int Start, int Offset, int End, long Integer);
    internal IEnumerable<Field> Fields()
    {
        for (int i = 0; i < bytes.Length;)
        {
            int start = i;
            ulong tag = Varint(ref i);
            if (tag >> 3 is 0 or > 536870911) throw Invalid(start);
            int offset = i, wire = (int)(tag & 7);
            long integer = 0;
            switch (wire)
            {
                case 0: integer = unchecked((long)Varint(ref i)); break;
                case 1: Advance(ref i, 8); break;
                case 2:
                    ulong size = Varint(ref i);
                    offset = i;
                    if (size > int.MaxValue) throw Invalid(start);
                    Advance(ref i, (int)size);
                    break;
                case 5: Advance(ref i, 4); break;
                default: throw Invalid(start);
            }
            yield return new Field((int)(tag >> 3), wire, start, offset, i, integer);
        }
    }

    private static InvalidDataException Invalid(int offset) => new($"Invalid Protobuf field at byte {offset}.");

    private ulong Varint(ref int i)
    {
        ulong result = 0;
        for (int shift = 0; shift <= 63 && i < bytes.Length; shift += 7)
        {
            byte value = bytes[i++];
            if (shift == 63 && value > 1) throw Invalid(i - 1);
            result |= (ulong)(value & 127) << shift;
            if (value < 128) return result;
        }
        throw Invalid(i);
    }

    private void Advance(ref int i, int length)
    {
        if (length > bytes.Length - i) throw Invalid(i);
        i += length;
    }

    internal byte[] Payload(Field field) => bytes[field.Offset..field.End];
    internal byte[] Message(int number) => Payload(Fields().LastOrDefault(x => x.Number == number && x.Wire == 2));
    internal string Text(int number) => Encoding.UTF8.GetString(Message(number));
    internal long? Number(int number) => Fields().Where(x => x.Number == number && x.Wire == 0).Select(x => (long?)x.Integer).LastOrDefault();

    internal byte[] SetNumber(int number, long value)
    {
        using var output = new MemoryStream();
        PbWriter.Int(output, number, value);
        return Replace(number, 0, output.ToArray());
    }
    internal byte[] SetMessage(int number, byte[] value) => Replace(number, 2, PbWriter.MessageBytes(number, value));
    private byte[] Replace(int number, int wire, byte[] replacement)
    {
        var matches = Fields().Where(f => f.Number == number).ToArray();
        if (matches.Length == 0) return [.. bytes, .. replacement];
        if (matches.Length != 1 || matches[0].Wire != wire) throw new InvalidDataException($"Ambiguous field {number}.");
        var field = matches[0];
        return [.. bytes.AsSpan(0, field.Start), .. replacement, .. bytes.AsSpan(field.End)];
    }
}

internal sealed class SaveFormat(byte[] data)
{
    internal WireMessage Game { get; } = new(data);
    internal string Version => Game.Text(21);
    internal bool Is123 => Version.StartsWith("1.23.", StringComparison.Ordinal);
    internal bool Supported => Is123 || Version.StartsWith("1.22.", StringComparison.Ordinal);
    internal void RequireSupported()
    {
        if (!Supported) throw new NotSupportedException($"Unsupported save codec: {Version}. Use the database browser for raw records.");
    }
}
