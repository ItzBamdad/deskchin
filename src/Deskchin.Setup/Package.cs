using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading.Tasks;
namespace Deskchin.Setup;

/// <summary>
/// The files of one or more Deskchin builds, stored behind the end of the setup program.
/// Windows' own LZMS does the packing, so no other library is needed.
/// Order: setup program, packed blocks, index, position of the index (8 bytes), "DESKCHIN".
/// </summary>
sealed class Package
{
    const int Block = 32 << 20; const string Mark = "DESKCHIN";
    public const string Shared = "all";                    // goes with every processor: the uninstaller

    sealed class Part { public string Name = ""; public List<(string Name, long Size)> Files = new(); public List<(long At, int Packed, int Size)> Blocks = new(); public byte[] Hash = Array.Empty<byte>(); }
    readonly string _file; readonly List<Part> _parts = new();
    public string Version { get; private set; } = "";
    public IEnumerable<string> Builds => _parts.Where(p => p.Name != Shared).Select(p => p.Name);
    public long SizeOf(string build) => Both(build).Sum(p => p.Files.Sum(f => f.Size));
    IEnumerable<Part> Both(string build) => _parts.Where(p => p.Name == build || p.Name == Shared);

    Package(string file) => _file = file;

    /// <summary>Null when the program carries no files, which is how the uninstaller knows what it is.</summary>
    public static Package? Open(string program)
    {
        using var f = new BinaryReader(File.Open(program, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete)); if (f.BaseStream.Length < 64) return null;
        f.BaseStream.Position = f.BaseStream.Length - 16; var index = f.ReadInt64(); if (new string(f.ReadChars(8)) != Mark) return null;
        f.BaseStream.Position = index; var p = new Package(program) { Version = f.ReadString() };
        for (var n = f.ReadInt32(); n > 0; n--)
        {
            var part = new Part { Name = f.ReadString() }; for (var k = f.ReadInt32(); k > 0; k--) part.Files.Add((f.ReadString(), f.ReadInt64()));
            for (var k = f.ReadInt32(); k > 0; k--) part.Blocks.Add((f.ReadInt64(), f.ReadInt32(), f.ReadInt32())); part.Hash = f.ReadBytes(32); p._parts.Add(part);
        }
        return p;
    }

    /// <summary>Copies the setup program to <paramref name="target"/> with the given folders behind it.</summary>
    public static void Create(string program, string target, string version, IEnumerable<(string Build, string Folder)> builds)
    {
        File.Copy(program, target, true); using var f = new BinaryWriter(File.Open(target, FileMode.Append)); var parts = new List<Part>();
        foreach (var (build, folder) in builds)
        {
            var files = Directory.GetFiles(folder).OrderBy(x => x, StringComparer.Ordinal).ToList(); var part = new Part { Name = build }; using var all = new MemoryStream();
            foreach (var file in files) { var b = File.ReadAllBytes(file); part.Files.Add((Path.GetFileName(file), b.Length)); all.Write(b, 0, b.Length); }
            var raw = all.GetBuffer(); var length = (int)all.Length; using (var sha = SHA256.Create()) part.Hash = sha.ComputeHash(raw, 0, length);
            var packed = Enumerable.Range(0, (length + Block - 1) / Block).AsParallel().AsOrdered().Select(i => { var size = Math.Min(Block, length - i * Block); var b = new byte[size]; Buffer.BlockCopy(raw, i * Block, b, 0, size); return (Data: Lzms.Pack(b), size); }).ToList();
            foreach (var (data, size) in packed) { part.Blocks.Add((f.BaseStream.Position, data.Length, size)); f.Write(data); }
            parts.Add(part);
        }
        var index = f.BaseStream.Position; f.Write(version); f.Write(parts.Count);
        foreach (var p in parts)
        {
            f.Write(p.Name); f.Write(p.Files.Count); foreach (var (name, size) in p.Files) { f.Write(name); f.Write(size); }
            f.Write(p.Blocks.Count); foreach (var (at, n, size) in p.Blocks) { f.Write(at); f.Write(n); f.Write(size); } f.Write(p.Hash);
        }
        f.Write(index); f.Write(Mark.ToCharArray());
    }

    /// <summary>Unpacks one build into an empty folder and checks every byte. Returns the file names.</summary>
    public List<string> Unpack(string build, string folder, Action<double>? progress = null)
    {
        Directory.CreateDirectory(folder); var names = new List<string>(); double total = SizeOf(build), done = 0;
        using var f = File.Open(_file, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        foreach (var part in Both(build))
        {
            using var sha = SHA256.Create(); var files = new Queue<(string Name, long Size)>(part.Files); FileStream? to = null; long left = 0;
            try
            {
                foreach (var (at, packed, size) in part.Blocks)
                {
                    var b = new byte[packed]; f.Position = at; for (var n = 0; n < packed;) { var r = f.Read(b, n, packed - n); if (r == 0) throw new InvalidDataException(); n += r; }
                    var raw = Lzms.Unpack(b, size); sha.TransformBlock(raw, 0, size, null, 0);
                    for (var n = 0; n < size;)
                    {
                        while (left == 0) { to?.Dispose(); var next = files.Dequeue(); if (next.Name != Path.GetFileName(next.Name)) throw new InvalidDataException(); to = File.Create(Path.Combine(folder, next.Name)); left = next.Size; names.Add(next.Name); }
                        var take = (int)Math.Min(Math.Min(left, size - n), 1 << 20); to!.Write(raw, n, take); n += take; left -= take; done += take; progress?.Invoke(done / total);
                    }
                }
            }
            finally { to?.Dispose(); }
            foreach (var (name, _) in files) { File.Create(Path.Combine(folder, name)).Dispose(); names.Add(name); }        // empty files at the end
            sha.TransformFinalBlock(Array.Empty<byte>(), 0, 0); if (!sha.Hash.SequenceEqual(part.Hash)) throw new InvalidDataException();
        }
        return names;
    }
}

static class Lzms
{
    const uint Algorithm = 5, BlockSize = 1;
    [DllImport("cabinet.dll", SetLastError = true)] static extern bool CreateCompressor(uint algorithm, IntPtr alloc, out IntPtr h);
    [DllImport("cabinet.dll", SetLastError = true)] static extern bool SetCompressorInformation(IntPtr h, uint kind, ref uint value, UIntPtr size);
    [DllImport("cabinet.dll", SetLastError = true)] static extern bool Compress(IntPtr h, byte[] data, UIntPtr size, byte[]? to, UIntPtr room, out UIntPtr used);
    [DllImport("cabinet.dll")] static extern bool CloseCompressor(IntPtr h);
    [DllImport("cabinet.dll", SetLastError = true)] static extern bool CreateDecompressor(uint algorithm, IntPtr alloc, out IntPtr h);
    [DllImport("cabinet.dll", SetLastError = true)] static extern bool Decompress(IntPtr h, byte[] data, UIntPtr size, byte[] to, UIntPtr room, out UIntPtr used);
    [DllImport("cabinet.dll")] static extern bool CloseDecompressor(IntPtr h);

    public static byte[] Pack(byte[] data)
    {
        Check(CreateCompressor(Algorithm, IntPtr.Zero, out var h));
        try
        {
            var block = 32u << 20; Check(SetCompressorInformation(h, BlockSize, ref block, (UIntPtr)4)); var to = new byte[data.Length + (data.Length >> 4) + 4096];
            Check(Compress(h, data, (UIntPtr)data.Length, to, (UIntPtr)to.Length, out var used)); Array.Resize(ref to, (int)used); return to;
        }
        finally { CloseCompressor(h); }
    }
    public static byte[] Unpack(byte[] data, int size)
    {
        Check(CreateDecompressor(Algorithm, IntPtr.Zero, out var h));
        try { var to = new byte[size]; Check(Decompress(h, data, (UIntPtr)data.Length, to, (UIntPtr)size, out var used) && (int)used == size); return to; } finally { CloseDecompressor(h); }
    }
    static void Check(bool ok) { if (!ok) throw new InvalidDataException("LZMS " + Marshal.GetLastWin32Error()); }
}
