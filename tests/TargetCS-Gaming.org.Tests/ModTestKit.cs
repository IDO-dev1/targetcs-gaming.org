using System.Formats.Tar;
using System.IO.Compression;
using TargetCS_Gaming.org.Helpers;
using TargetCS_Gaming.org.Models;

namespace TargetCS_Gaming.org.Tests;

/// <summary>Builds tar archives and a fake game folder for the mod tests.</summary>
internal static class ModTestKit
{
    public static string Tar(TempDir dir, string name, bool gzip, params (string Name, TarEntryType Type, byte[] Data)[] entries)
    {
        var path = dir.Combine(name);
        using (var file = File.Create(path))
        using (Stream output = gzip ? new GZipStream(file, CompressionLevel.Fastest) : file)
        using (var writer = new TarWriter(output, TarEntryFormat.Pax, leaveOpen: true))
        {
            foreach (var (entryName, type, data) in entries)
            {
                var entry = new PaxTarEntry(type, entryName);
                if (type is TarEntryType.RegularFile or TarEntryType.V7RegularFile)
                    entry.DataStream = new MemoryStream(data);
                if (type == TarEntryType.SymbolicLink)
                    entry.LinkName = "/etc/passwd";
                writer.WriteEntry(entry);
            }
        }
        return path;
    }

    public static (string Name, TarEntryType Type, byte[] Data) Entry(string name, string text) =>
        (name, TarEntryType.RegularFile, System.Text.Encoding.UTF8.GetBytes(text));

    public static string CreateGameRoot(TempDir dir)
    {
        var root = dir.Combine("Half-Life");
        Directory.CreateDirectory(Path.Combine(root, "cstrike", "sprites"));
        File.WriteAllText(Path.Combine(root, "cstrike", "liblist.gam"), "game \"Counter-Strike\"");
        return root;
    }

    public static ModEntry Mod(string id, string archivePath, params string[] conflicts) => new()
    {
        Id = id,
        Name = id.ToUpperInvariant(),
        Version = "1.0.0",
        GameFolder = "cstrike",
        ArchiveFormat = archivePath.EndsWith(".gz", StringComparison.OrdinalIgnoreCase) ? "tar.gz" : "tar",
        ArchiveSha256 = Hashing.Sha256OfFile(archivePath),
        Conflicts = conflicts.ToList(),
    };
}
