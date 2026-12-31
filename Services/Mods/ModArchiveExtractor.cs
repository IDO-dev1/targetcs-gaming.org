using System.Formats.Tar;
using System.IO.Compression;

namespace TargetCS_Gaming.org.Services.Mods;

public sealed record StagedFile(string RelativePath, string StagedPath, long Size);

/// <summary>
/// Reads a .tar or .tar.gz into a staging folder. Anything unexpected aborts the whole extraction.
/// Only plain files are accepted: links, devices and special entries are refused.
/// </summary>
public sealed class ModArchiveExtractor
{
    public int MaxEntries { get; init; } = 2000;
    public long MaxFileBytes { get; init; } = 50L * 1024 * 1024;
    public long MaxTotalBytes { get; init; } = 500L * 1024 * 1024;

    /// <summary>Extracts into stagingDirectory. The caller deletes that folder when finished, even after an error.</summary>
    public IReadOnlyList<StagedFile> Extract(string archivePath, bool gzip, string stagingDirectory)
    {
        Directory.CreateDirectory(stagingDirectory);

        var staged = new List<StagedFile>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        long totalBytes = 0;
        var entryCount = 0;

        using var file = File.OpenRead(archivePath);
        using Stream source = gzip ? new GZipStream(file, CompressionMode.Decompress) : file;
        using var tar = new TarReader(source, leaveOpen: true);

        TarEntry? entry;
        while ((entry = tar.GetNextEntry(copyData: false)) != null)
        {
            if (++entryCount > MaxEntries)
                throw new InvalidDataException("The mod has too many files.");

            if (entry.EntryType == TarEntryType.Directory)
                continue;

            if (entry.EntryType is not (TarEntryType.RegularFile or TarEntryType.V7RegularFile))
                throw new InvalidDataException($"Refused '{entry.Name}': only plain files are allowed (no links or devices).");

            if (!ModPolicy.TryValidatePath(entry.Name, out var relativePath, out var reason))
                throw new InvalidDataException($"Refused '{entry.Name}': {reason}.");

            if (!seen.Add(relativePath))
                throw new InvalidDataException($"The archive contains '{relativePath}' more than once.");

            if (entry.Length > MaxFileBytes)
                throw new InvalidDataException($"'{relativePath}' is larger than allowed.");

            var target = ModPolicy.ResolveInside(stagingDirectory, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);

            // Count the real bytes as we copy, rather than trusting the size in the header.
            long written = 0;
            // The entry's data stream belongs to TarReader, which reads its position when advancing,
            // so it must not be disposed here.
            var data = entry.DataStream ?? throw new InvalidDataException($"'{relativePath}' has no data.");
            using (var output = File.Create(target))
            {
                var buffer = new byte[81920];
                int read;
                while ((read = data.Read(buffer, 0, buffer.Length)) > 0)
                {
                    written += read;
                    totalBytes += read;

                    if (written > MaxFileBytes || totalBytes > MaxTotalBytes)
                        throw new InvalidDataException("The mod is larger than allowed once unpacked.");

                    output.Write(buffer, 0, read);
                }
            }

            staged.Add(new StagedFile(relativePath, target, written));
        }

        if (staged.Count == 0)
            throw new InvalidDataException("The archive contains no usable files.");

        return staged;
    }
}
