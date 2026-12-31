namespace TargetCS_Gaming.org.Models;

/// <summary>One mod listed in the catalog. The archive itself is hosted on a separate server.</summary>
public class ModEntry
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Version { get; set; } = "";
    public string Author { get; set; } = "";
    public string License { get; set; } = "";
    public string Description { get; set; } = "";

    public string ArchiveUrl { get; set; } = "";
    public string ArchiveSha256 { get; set; } = "";

    /// <summary>"tar" or "tar.gz".</summary>
    public string ArchiveFormat { get; set; } = "tar";

    /// <summary>"cstrike" or "czero".</summary>
    public string GameFolder { get; set; } = "cstrike";

    public List<string> Conflicts { get; set; } = new();

    /// <summary>"compatible", "check-server-rules" or "unknown". Shown to the user before install.</summary>
    public string ServerCompatibility { get; set; } = "unknown";
}

public class ModCatalog
{
    public int SchemaVersion { get; set; } = 1;
    public List<ModEntry> Mods { get; set; } = new();
}
