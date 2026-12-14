using System.Buffers.Binary;
using System.IO.Compression;
namespace Deskchin.Render;

/// <summary>Writes Windows .ico files: plain bitmaps up to 128 px, PNG above that.</summary>
public static class IcoFile
{
    public static byte[] Write(IEnumerable<Picture> pictures)
    {
        var all = pictures.OrderBy(p => p.Width).ToList(); var data = all.Select(p => p.Width > 128 ? Png(p) : Bitmap(p)).ToList();
        using var ms = new MemoryStream(); using var w = new BinaryWriter(ms); w.Write((short)0); w.Write((short)1); w.Write((short)all.Count);
        var at = 6 + 16 * all.Count;
        for (var i = 0; i < all.Count; i++)
        {
            w.Write((byte)(all[i].Width >= 256 ? 0 : all[i].Width)); w.Write((byte)(all[i].Height >= 256 ? 0 : all[i].Height)); w.Write((short)0);
            w.Write((short)1); w.Write((short)32); w.Write(data[i].Length); w.Write(at); at += data[i].Length;
        }
        foreach (var d in data) w.Write(d);
        return ms.ToArray();
    }

    static byte[] Bitmap(Picture p)
    {
        int n = p.Width, h = p.Height, stride = (n + 31) / 32 * 4; using var ms = new MemoryStream(); using var w = new BinaryWriter(ms);
        w.Write(40); w.Write(n); w.Write(h * 2); w.Write((short)1); w.Write((short)32); w.Write(0); w.Write(n * h * 4 + stride * h); w.Write(0); w.Write(0); w.Write(0); w.Write(0);
        for (var y = h - 1; y >= 0; y--) w.Write(p.Bgra, y * n * 4, n * 4);
        for (var y = h - 1; y >= 0; y--) { var row = new byte[stride]; for (var x = 0; x < n; x++) if (p.Bgra[(y * n + x) * 4 + 3] == 0) row[x / 8] |= (byte)(0x80 >> (x % 8)); w.Write(row); }
        return ms.ToArray();
    }

    public static byte[] Png(Picture p)
    {
        using var ms = new MemoryStream(); ms.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        var head = new byte[13]; BinaryPrimitives.WriteInt32BigEndian(head, p.Width); BinaryPrimitives.WriteInt32BigEndian(head.AsSpan(4), p.Height); head[8] = 8; head[9] = 6; Chunk(ms, "IHDR", head);
        using var body = new MemoryStream();
        using (var z = new ZLibStream(body, CompressionLevel.Optimal, true))
            for (var y = 0; y < p.Height; y++)
            {
                var row = new byte[1 + p.Width * 4];
                for (var x = 0; x < p.Width; x++) { var s = (y * p.Width + x) * 4; row[1 + x * 4] = p.Bgra[s + 2]; row[2 + x * 4] = p.Bgra[s + 1]; row[3 + x * 4] = p.Bgra[s]; row[4 + x * 4] = p.Bgra[s + 3]; }
                z.Write(row);
            }
        Chunk(ms, "IDAT", body.ToArray()); Chunk(ms, "IEND", []);
        return ms.ToArray();
    }

    static void Chunk(Stream s, string type, byte[] data)
    {
        Span<byte> n = stackalloc byte[4]; BinaryPrimitives.WriteInt32BigEndian(n, data.Length); s.Write(n);
        var tagged = System.Text.Encoding.ASCII.GetBytes(type).Concat(data).ToArray(); s.Write(tagged);
        var crc = 0xFFFFFFFFu; foreach (var b in tagged) { crc ^= b; for (var k = 0; k < 8; k++) crc = (crc & 1) != 0 ? 0xEDB88320u ^ (crc >> 1) : crc >> 1; }
        BinaryPrimitives.WriteUInt32BigEndian(n, ~crc); s.Write(n);
    }
}
