namespace TargetCS_Gaming.org.Models;

public class AppSettings
{
    public string LastManifestVersion { get; set; } = "";
    public string LastThemeName { get; set; } = "";
    public string LastSelfUpdateVersion { get; set; } = "";
    public string DeclinedSelfUpdateVersion { get; set; } = "";

    /// <summary>Local choice: the remote manifest can only suggest auto-start, never enable it.</summary>
    public bool AutoStartEnabled { get; set; }
    public bool AutoStartPromptAnswered { get; set; }
}
