using System.IO;

namespace MultiCodexPets.Windows.Services;

public static class ImageDimensionsReader
{
    public static ImageDimensions Read(string path)
    {
        using var stream = File.OpenRead(path);
        Span<byte> header = stackalloc byte[30];
        var read = stream.Read(header);
        if (read < 24)
        {
            throw new InvalidDataException("Image header is too short.");
        }

        if (IsPng(header))
        {
            return new ImageDimensions(ReadBigEndianInt32(header[16..20]), ReadBigEndianInt32(header[20..24]));
        }

        if (IsWebP(header))
        {
            stream.Position = 0;
            return ReadWebP(stream);
        }

        throw new InvalidDataException("Only PNG and WebP spritesheets are supported.");
    }

    public static bool MatchesCodexAtlas(string path)
    {
        var dimensions = Read(path);
        return dimensions.Width == AnimationTimeline.AtlasWidth && dimensions.Height == AnimationTimeline.AtlasHeight;
    }

    private static bool IsPng(ReadOnlySpan<byte> data)
    {
        ReadOnlySpan<byte> signature = stackalloc byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        return data.StartsWith(signature);
    }

    private static bool IsWebP(ReadOnlySpan<byte> data)
    {
        return data[0] == 'R' && data[1] == 'I' && data[2] == 'F' && data[3] == 'F'
            && data[8] == 'W' && data[9] == 'E' && data[10] == 'B' && data[11] == 'P';
    }

    private static ImageDimensions ReadWebP(Stream stream)
    {
        using var reader = new BinaryReader(stream, System.Text.Encoding.ASCII, leaveOpen: true);
        stream.Position = 12;

        while (stream.Position + 8 <= stream.Length)
        {
            var chunk = new string(reader.ReadChars(4));
            var size = reader.ReadUInt32();
            var chunkStart = stream.Position;

            if (chunk == "VP8X")
            {
                reader.ReadByte();
                reader.ReadBytes(3);
                return new ImageDimensions(ReadUInt24(reader) + 1, ReadUInt24(reader) + 1);
            }

            if (chunk == "VP8 ")
            {
                reader.ReadBytes(6);
                var width = reader.ReadUInt16() & 0x3FFF;
                var height = reader.ReadUInt16() & 0x3FFF;
                return new ImageDimensions(width, height);
            }

            if (chunk == "VP8L")
            {
                var signature = reader.ReadByte();
                if (signature != 0x2F)
                {
                    throw new InvalidDataException("Invalid VP8L signature.");
                }

                var bits = reader.ReadUInt32();
                var width = (int)((bits & 0x3FFF) + 1);
                var height = (int)(((bits >> 14) & 0x3FFF) + 1);
                return new ImageDimensions(width, height);
            }

            stream.Position = chunkStart + size + (size % 2);
        }

        throw new InvalidDataException("Could not find a WebP image dimension chunk.");
    }

    private static int ReadBigEndianInt32(ReadOnlySpan<byte> bytes)
    {
        return (bytes[0] << 24) | (bytes[1] << 16) | (bytes[2] << 8) | bytes[3];
    }

    private static int ReadUInt24(BinaryReader reader)
    {
        var b0 = reader.ReadByte();
        var b1 = reader.ReadByte();
        var b2 = reader.ReadByte();
        return b0 | (b1 << 8) | (b2 << 16);
    }
}

public readonly record struct ImageDimensions(int Width, int Height);
