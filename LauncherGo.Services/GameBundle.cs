using System.Buffers.Binary;
using System.Text;

namespace LauncherGo.Services;

internal static class GameBundle
{
    // The .NET apphost bundle marker is preceded by the little-endian header offset.
    private static readonly byte[] Signature = Convert.FromHexString("8B1202B96A612038727B930214D7A03213F5B9E6EFAE3318EE3B2DCE24B36AAE");

    internal static string? ReadRuntimeConfig(string executable)
    {
        using var stream = File.OpenRead(executable);
        var buffer = new byte[65536];
        var overlap = 0;
        int read;
        while ((read = stream.Read(buffer, overlap, buffer.Length - overlap)) > 0)
        {
            var bytes = buffer.AsSpan(0, overlap + read);
            var marker = bytes.IndexOf(Signature);
            if (marker >= 8)
            {
                var header = BinaryPrimitives.ReadInt64LittleEndian(bytes[(marker - 8)..]);
                if (header <= 0 || header > stream.Length - 12) return null;
                stream.Position = header;
                using var reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
                if (reader.ReadUInt32() < 2) return null;
                stream.Position += 8; // Minor format version and file count.
                reader.ReadString(); // Bundle ID.
                stream.Position += 16; // deps.json location and size.
                var offset = reader.ReadInt64();
                var size = reader.ReadInt64();
                if (size == 0) return null;
                if (offset < 0 || size < 0 || size > Array.MaxLength || offset > stream.Length - size)
                    throw new InvalidDataException(executable);
                stream.Position = offset;
                return Encoding.UTF8.GetString(reader.ReadBytes((int)size));
            }
            overlap = Math.Min(Signature.Length + 7, bytes.Length);
            bytes[^overlap..].CopyTo(buffer);
        }
        return null;
    }
}
