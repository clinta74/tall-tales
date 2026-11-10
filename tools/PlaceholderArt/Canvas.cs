using System.IO.Compression;

namespace PlaceholderArt;

public readonly record struct Rgba(byte R, byte G, byte B, byte A = 255)
{
    public static readonly Rgba Clear = new(0, 0, 0, 0);

    public static Rgba Hex(string hex) => new(
        Convert.ToByte(hex[1..3], 16), Convert.ToByte(hex[3..5], 16), Convert.ToByte(hex[5..7], 16),
        hex.Length > 7 ? Convert.ToByte(hex[7..9], 16) : (byte)255);

    /// <summary>Lighter for a positive amount, darker for a negative one.</summary>
    public Rgba Shade(float amount)
    {
        byte Mix(byte c) => (byte)Math.Clamp(amount >= 0 ? c + (255 - c) * amount : c * (1 + amount), 0, 255);
        return new(Mix(R), Mix(G), Mix(B), A);
    }
}

/// <summary>An RGBA pixel grid with just enough drawing and a PNG writer for placeholder art.</summary>
public sealed class Canvas(int width, int height)
{
    public int Width { get; } = width;
    public int Height { get; } = height;
    readonly Rgba[] pixels = new Rgba[width * height];

    public Rgba this[int x, int y]
    {
        get => x >= 0 && y >= 0 && x < Width && y < Height ? pixels[y * Width + x] : Rgba.Clear;
        set { if (x >= 0 && y >= 0 && x < Width && y < Height) pixels[y * Width + x] = value; }
    }

    public void Rect(int x, int y, int w, int h, Rgba c)
    {
        for (var j = y; j < y + h; j++)
            for (var i = x; i < x + w; i++)
                this[i, j] = c;
    }

    public void Ellipse(float cx, float cy, float rx, float ry, Rgba c)
    {
        for (var y = (int)(cy - ry); y <= (int)(cy + ry) + 1; y++)
            for (var x = (int)(cx - rx); x <= (int)(cx + rx) + 1; x++)
            {
                var dx = (x + 0.5f - cx) / rx;
                var dy = (y + 0.5f - cy) / ry;
                if (dx * dx + dy * dy <= 1) this[x, y] = c;
            }
    }

    /// <summary>Copies another canvas in, skipping its transparent pixels.</summary>
    public void Stamp(Canvas source, int ox, int oy, bool mirror = false)
    {
        for (var y = 0; y < source.Height; y++)
            for (var x = 0; x < source.Width; x++)
            {
                var c = source[mirror ? source.Width - 1 - x : x, y];
                if (c.A > 0) this[ox + x, oy + y] = c;
            }
    }

    /// <summary>Rings every opaque shape in a 1px outline, keeping inside the given cell size so sprites don't bleed into their neighbours.</summary>
    public void Outline(Rgba c, int cellWidth, int cellHeight)
    {
        var copy = (Rgba[])pixels.Clone();
        bool Solid(int x, int y, int cx, int cy) =>
            x >= cx && y >= cy && x < cx + cellWidth && y < cy + cellHeight && copy[y * Width + x].A > 200;
        for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
            {
                if (copy[y * Width + x].A > 0) continue;
                var cx = x / cellWidth * cellWidth;
                var cy = y / cellHeight * cellHeight;
                if (Solid(x - 1, y, cx, cy) || Solid(x + 1, y, cx, cy) || Solid(x, y - 1, cx, cy) || Solid(x, y + 1, cx, cy))
                    pixels[y * Width + x] = c;
            }
    }

    public void SavePng(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var file = File.Create(path);
        file.Write([0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A]);

        var header = new byte[13];
        WriteBigEndian(header, 0, (uint)Width);
        WriteBigEndian(header, 4, (uint)Height);
        header[8] = 8; // bit depth
        header[9] = 6; // RGBA
        Chunk(file, "IHDR", header);

        using var raw = new MemoryStream();
        using (var z = new ZLibStream(raw, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            for (var y = 0; y < Height; y++)
            {
                z.WriteByte(0); // no filter
                for (var x = 0; x < Width; x++)
                {
                    var p = pixels[y * Width + x];
                    z.Write([p.R, p.G, p.B, p.A]);
                }
            }
        }
        Chunk(file, "IDAT", raw.ToArray());
        Chunk(file, "IEND", []);
    }

    static void Chunk(Stream s, string type, byte[] data)
    {
        var buf = new byte[4];
        WriteBigEndian(buf, 0, (uint)data.Length);
        s.Write(buf);
        var typed = new byte[4 + data.Length];
        for (var i = 0; i < 4; i++) typed[i] = (byte)type[i];
        data.CopyTo(typed, 4);
        s.Write(typed);
        WriteBigEndian(buf, 0, Crc32(typed));
        s.Write(buf);
    }

    static void WriteBigEndian(byte[] b, int at, uint v)
    {
        b[at] = (byte)(v >> 24);
        b[at + 1] = (byte)(v >> 16);
        b[at + 2] = (byte)(v >> 8);
        b[at + 3] = (byte)v;
    }

    static readonly uint[] CrcTable = Enumerable.Range(0, 256).Select(n =>
    {
        var c = (uint)n;
        for (var k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1;
        return c;
    }).ToArray();

    static uint Crc32(byte[] data)
    {
        var c = 0xFFFFFFFFu;
        foreach (var b in data) c = CrcTable[(c ^ b) & 0xFF] ^ (c >> 8);
        return c ^ 0xFFFFFFFFu;
    }
}
