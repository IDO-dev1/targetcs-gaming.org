namespace TargetCS_Gaming.org.Models;

public class SelfUpdateManifest
{
    public bool Enabled { get; set; }
    public string LatestVersion { get; set; } = "";
    public string DownloadUrl { get; set; } = "";

    /// <summary>SHA-256 of the new executable. Required; updates without it are refused.</summary>
    public string Sha256 { get; set; } = "";
    public string ReleaseNotes { get; set; } = "";
}
