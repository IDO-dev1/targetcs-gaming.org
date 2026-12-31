using System.Text.Json;
using TargetCS_Gaming.org.Helpers;
using TargetCS_Gaming.org.Models;

namespace TargetCS_Gaming.org.Services.Mods;

public sealed class InstalledFile
{
    public string RelativePath { get; set; } = "";

    /// <summary>"created" (the file did not exist before) or "replaced" (an original was backed up).</summary>
    public string Action { get; set; } = "";

    public string? BackupPath { get; set; }
    public string InstalledSha256 { get; set; } = "";
}

public sealed class InstalledMod
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Version { get; set; } = "";
    public string GameFolder { get; set; } = "";
    public string GameRoot { get; set; } = "";
    public string ArchiveSha256 { get; set; } = "";
    public string ArchiveFormat { get; set; } = "tar";
    public string CachedArchivePath { get; set; } = "";
    public bool Enabled { get; set; }
    public List<string> Conflicts { get; set; } = new();
    public List<InstalledFile> Files { get; set; } = new();
}

public sealed class InstallJournal
{
    public List<InstalledMod> Mods { get; set; } = new();
}

/// <summary>
/// Installs, disables, enables and removes mods. Every file change is recorded in a journal, so each
/// step can be reversed exactly. A file the user edited after install is left alone and reported.
/// </summary>
public sealed class ModInstaller
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly string _dataDirectory;
    private readonly string _journalPath;
    private readonly ModArchiveExtractor _extractor;

    public ModInstaller(string dataDirectory, ModArchiveExtractor? extractor = null)
    {
        _dataDirectory = dataDirectory;
        _journalPath = Path.Combine(dataDirectory, "installed-mods.json");
        _extractor = extractor ?? new ModArchiveExtractor();
    }

    public IReadOnlyList<InstalledMod> InstalledMods => LoadJournal().Mods;

    public InstalledMod Install(ModEntry mod, string verifiedArchivePath, string gameRoot)
    {
        var journal = LoadJournal();
        if (journal.Mods.Any(m => m.Id == mod.Id))
            throw new InvalidOperationException($"{mod.Name} is already installed.");

        var cachePath = Path.Combine(_dataDirectory, "cache", $"{mod.Id}-{mod.Version}.{mod.ArchiveFormat}");
        Directory.CreateDirectory(Path.GetDirectoryName(cachePath)!);
        File.Copy(verifiedArchivePath, cachePath, overwrite: true);

        var meta = new InstalledMod
        {
            Id = mod.Id,
            Name = mod.Name,
            Version = mod.Version,
            GameFolder = mod.GameFolder,
            GameRoot = gameRoot,
            ArchiveSha256 = mod.ArchiveSha256,
            ArchiveFormat = mod.ArchiveFormat,
            CachedArchivePath = cachePath,
            Enabled = true,
            Conflicts = mod.Conflicts,
        };

        try
        {
            ApplyArchive(journal, meta, cachePath, isNew: true);
            return meta;
        }
        catch
        {
            FileOps.TryDelete(cachePath);
            throw;
        }
    }

    /// <summary>Removes the mod's files but keeps it in the journal, so it can be enabled again.</summary>
    public IReadOnlyList<string> Disable(string id)
    {
        var journal = LoadJournal();
        var mod = Find(journal, id);
        if (!mod.Enabled)
            return Array.Empty<string>();

        var leftInPlace = RollBack(mod);
        mod.Files.Clear();
        mod.Enabled = false;
        SaveJournal(journal);
        return leftInPlace;
    }

    public void Enable(string id)
    {
        var journal = LoadJournal();
        var mod = Find(journal, id);
        if (mod.Enabled)
            return;

        if (!File.Exists(mod.CachedArchivePath))
            throw new FileNotFoundException("The mod archive is no longer on this computer. Install it again from the catalog.", mod.CachedArchivePath);

        if (!Hashing.Matches(mod.ArchiveSha256, Hashing.Sha256OfFile(mod.CachedArchivePath)))
            throw new InvalidDataException("The saved mod archive changed on disk, so it was not installed.");

        ApplyArchive(journal, mod, mod.CachedArchivePath, isNew: false);
    }

    /// <summary>Disables the mod, then forgets it and deletes its cached archive and backups.</summary>
    public IReadOnlyList<string> Uninstall(string id)
    {
        var leftInPlace = Disable(id);

        var journal = LoadJournal();
        var mod = Find(journal, id);
        journal.Mods.Remove(mod);
        SaveJournal(journal);

        FileOps.TryDelete(mod.CachedArchivePath);
        TryDeleteDirectory(Path.Combine(_dataDirectory, "backups", mod.Id));
        return leftInPlace;
    }

    private void ApplyArchive(InstallJournal journal, InstalledMod mod, string archivePath, bool isNew)
    {
        var gzip = mod.ArchiveFormat == "tar.gz";
        var stagingDirectory = Path.Combine(_dataDirectory, "staging", Guid.NewGuid().ToString("N"));

        try
        {
            var staged = _extractor.Extract(archivePath, gzip, stagingDirectory);
            var gameDirectory = Path.Combine(mod.GameRoot, mod.GameFolder);

            if (!File.Exists(Path.Combine(gameDirectory, "liblist.gam")))
                throw new DirectoryNotFoundException($"{mod.GameFolder} was not found in the game folder.");

            foreach (var file in staged)
            {
                if (!file.RelativePath.StartsWith(mod.GameFolder + "/", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException($"'{file.RelativePath}' is outside the mod's game folder ({mod.GameFolder}).");
            }

            CheckConflicts(journal, mod, staged);

            var applied = new List<InstalledFile>();
            try
            {
                foreach (var file in staged)
                {
                    var destination = ModPolicy.ResolveInside(mod.GameRoot, file.RelativePath);
                    EnsureSafeDestination(destination, mod.GameRoot);

                    var record = new InstalledFile { RelativePath = file.RelativePath };
                    applied.Add(record); // recorded first, so a failed copy is still rolled back

                    if (File.Exists(destination))
                    {
                        record.Action = "replaced";
                        record.BackupPath = BackupPathFor(mod.Id, file.RelativePath);
                        Directory.CreateDirectory(Path.GetDirectoryName(record.BackupPath)!);
                        File.Copy(destination, record.BackupPath, overwrite: true);
                    }
                    else
                    {
                        record.Action = "created";
                    }

                    Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                    CopyAtomic(file.StagedPath, destination);
                    record.InstalledSha256 = Hashing.Sha256OfFile(destination);
                }

                // Only update the in-memory entry once everything has succeeded and been saved.
                mod.Files = applied;
                mod.Enabled = true;
                if (isNew)
                    journal.Mods.Add(mod);
                SaveJournal(journal);
            }
            catch
            {
                RollBackRecords(applied, mod);
                if (isNew)
                    journal.Mods.Remove(mod);
                throw;
            }
        }
        finally
        {
            TryDeleteDirectory(stagingDirectory);
        }
    }

    private static void CheckConflicts(InstallJournal journal, InstalledMod mod, IReadOnlyList<StagedFile> staged)
    {
        foreach (var conflictId in mod.Conflicts)
        {
            if (journal.Mods.Any(m => m.Enabled && m.Id == conflictId))
                throw new InvalidOperationException($"{mod.Name} cannot be used together with an installed mod ({conflictId}).");
        }

        var owned = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var installed in journal.Mods.Where(m => m.Enabled))
        {
            foreach (var record in installed.Files)
                owned[record.RelativePath] = installed.Name;
        }

        foreach (var file in staged)
        {
            if (owned.TryGetValue(file.RelativePath, out var owner))
                throw new InvalidOperationException($"{file.RelativePath} is already provided by {owner}.");
        }
    }

    /// <summary>Refuses directories and symbolic links or junctions anywhere on the path inside the game folder.</summary>
    private static void EnsureSafeDestination(string destination, string gameRoot)
    {
        if (Directory.Exists(destination))
            throw new InvalidOperationException($"'{destination}' is a folder, so the file cannot be written there.");

        var current = destination;
        var rootFull = Path.GetFullPath(gameRoot).TrimEnd(Path.DirectorySeparatorChar);

        while (current != null && !string.Equals(current.TrimEnd(Path.DirectorySeparatorChar), rootFull, StringComparison.OrdinalIgnoreCase))
        {
            if (Directory.Exists(current) || File.Exists(current))
            {
                if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidOperationException($"'{current}' is a link, which is not allowed inside the game folder.");
            }

            current = Path.GetDirectoryName(current);
        }
    }

    private static void CopyAtomic(string source, string destination)
    {
        var temp = destination + ".modtmp";
        File.Copy(source, temp, overwrite: true);
        File.Move(temp, destination, overwrite: true);
    }

    private string BackupPathFor(string modId, string relativePath) =>
        Path.Combine(_dataDirectory, "backups", modId, relativePath.Replace('/', Path.DirectorySeparatorChar));

    /// <summary>Reverses a mod's changes. Returns files that were changed after install and left alone.</summary>
    private IReadOnlyList<string> RollBack(InstalledMod mod)
    {
        var leftInPlace = new List<string>();

        foreach (var record in mod.Files.AsEnumerable().Reverse())
        {
            var destination = ModPolicy.ResolveInside(mod.GameRoot, record.RelativePath);

            if (!File.Exists(destination) || Hashing.Sha256OfFile(destination) != record.InstalledSha256)
            {
                leftInPlace.Add(record.RelativePath);
                continue;
            }

            if (record.Action == "replaced" && record.BackupPath != null && File.Exists(record.BackupPath))
                CopyAtomic(record.BackupPath, destination);
            else
                File.Delete(destination);
        }

        return leftInPlace;
    }

    /// <summary>Rollback used when an install fails part way. The files were written by this install, so no hash check is needed.</summary>
    private void RollBackRecords(IEnumerable<InstalledFile> records, InstalledMod mod)
    {
        foreach (var record in records.Reverse())
        {
            try
            {
                var destination = ModPolicy.ResolveInside(mod.GameRoot, record.RelativePath);

                if (record.Action == "replaced" && record.BackupPath != null && File.Exists(record.BackupPath))
                    CopyAtomic(record.BackupPath, destination);
                else if (record.Action == "created")
                    FileOps.TryDelete(destination);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                AppLog.Warn($"Could not roll back {record.RelativePath}: {ex.Message}");
            }
        }

        TryDeleteDirectory(Path.Combine(_dataDirectory, "backups", mod.Id));
    }

    private static InstalledMod Find(InstallJournal journal, string id) =>
        journal.Mods.FirstOrDefault(m => m.Id == id)
        ?? throw new InvalidOperationException($"'{id}' is not installed.");

    private InstallJournal LoadJournal()
    {
        if (!File.Exists(_journalPath))
            return new InstallJournal();

        // A damaged journal is not replaced silently, because that would forget files that were changed.
        return JsonSerializer.Deserialize<InstallJournal>(File.ReadAllText(_journalPath))
            ?? throw new InvalidDataException("The mod journal is empty or damaged. Fix or remove installed-mods.json.");
    }

    private void SaveJournal(InstallJournal journal)
    {
        Directory.CreateDirectory(_dataDirectory);
        var temp = _journalPath + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(journal, JsonOptions));
        File.Move(temp, _journalPath, overwrite: true);
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
                Directory.Delete(path, recursive: true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
