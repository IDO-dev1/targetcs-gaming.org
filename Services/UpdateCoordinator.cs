using TargetCS_Gaming.org.Helpers;
using TargetCS_Gaming.org.Models;

namespace TargetCS_Gaming.org.Services;

public sealed record MenuChange(string GameName, string GameRoot, string TargetPath, string DownloadUrl);

/// <summary>Everything an update would do, computed before anything is written. Used for the preview.</summary>
public sealed class UpdatePlan
{
    public required IReadOnlyList<MenuChange> Menus { get; init; }
    public required IReadOnlyList<ServerEntry> NewServers { get; init; }
    public string? ServerBrowserPath { get; init; }
    public IReadOnlyList<string> Skipped { get; init; } = Array.Empty<string>();

    public bool IsEmpty => Menus.Count == 0 && NewServers.Count == 0;

    public string Summary()
    {
        var lines = new List<string>();

        foreach (var menu in Menus)
            lines.Add($"- Update the {menu.GameName} game menu");

        if (NewServers.Count > 0)
        {
            lines.Add($"- Add {NewServers.Count} server(s):");
            foreach (var server in NewServers)
                lines.Add($"    {server.Name} ({server.Address})");
        }

        foreach (var skipped in Skipped)
            lines.Add($"(skipped) {skipped}");

        return lines.Count == 0 ? "Nothing to change." : string.Join(Environment.NewLine, lines);
    }
}

public sealed record ApplyResult(IReadOnlyList<string> MenusUpdated, int ServersAdded, IReadOnlyList<string> Errors)
{
    public bool Succeeded => Errors.Count == 0;
}

public class UpdateCoordinator
{
    private readonly FileUpdater _files;
    private readonly FavoriteManager _favorites;

    public UpdateCoordinator(FileUpdater files, FavoriteManager favorites)
    {
        _files = files;
        _favorites = favorites;
    }

    public UpdatePlan BuildPlan(
        UpdateManifest manifest,
        string? cs16Root,
        string? czeroRoot,
        string? serverBrowserPath,
        IEnumerable<ServerEntry> selectedServers)
    {
        var menus = new List<MenuChange>();
        var skipped = new List<string>();

        AddMenu(menus, skipped, "CS 1.6", cs16Root, manifest.Cs16);
        AddMenu(menus, skipped, "Condition Zero", czeroRoot, manifest.Czero);

        var newServers = new List<ServerEntry>();
        var selected = selectedServers.ToList();

        if (selected.Count > 0)
        {
            if (serverBrowserPath != null && File.Exists(serverBrowserPath))
                newServers = _favorites.PendingAdditions(serverBrowserPath, selected).ToList();
            else
                skipped.Add("The saved server list was not found.");
        }

        return new UpdatePlan
        {
            Menus = menus,
            NewServers = newServers,
            ServerBrowserPath = serverBrowserPath,
            Skipped = skipped
        };
    }

    private static void AddMenu(List<MenuChange> menus, List<string> skipped, string gameName, string? root, GameUpdate? update)
    {
        if (update == null || string.IsNullOrWhiteSpace(update.GameMenuUrl) || root == null)
            return;

        if (!GameDetector.IsValidModFolder(root))
        {
            skipped.Add($"{gameName} folder is missing liblist.gam, so it was not updated.");
            return;
        }

        menus.Add(new MenuChange(gameName, root, Path.Combine(root, "resource", "GameMenu.res"), update.GameMenuUrl));
    }

    /// <summary>
    /// Downloads every menu first. If any download fails, nothing in the game folder is touched.
    /// </summary>
    public async Task<ApplyResult> ApplyAsync(UpdatePlan plan, string tempDirectory, CancellationToken cancellationToken = default)
    {
        var errors = new List<string>();
        var updated = new List<string>();
        var staged = new List<(MenuChange Change, string Downloaded)>();

        try
        {
            foreach (var change in plan.Menus)
            {
                var file = await _files.DownloadFileAsync(change.DownloadUrl, tempDirectory, cancellationToken);
                staged.Add((change, file));
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            foreach (var item in staged)
                FileOps.TryDelete(item.Downloaded);

            errors.Add($"Download failed, nothing was changed: {ex.Message}");
            return new ApplyResult(updated, 0, errors);
        }

        foreach (var (change, file) in staged)
        {
            try
            {
                if (File.Exists(change.TargetPath))
                    _files.Backup(change.TargetPath);

                _files.Replace(file, change.TargetPath);
                updated.Add(change.GameName);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                errors.Add($"{change.GameName} menu could not be updated: {ex.Message}");
            }
            finally
            {
                FileOps.TryDelete(file);
            }
        }

        var added = 0;
        if (plan.ServerBrowserPath != null && plan.NewServers.Count > 0)
        {
            try
            {
                _favorites.Backup(plan.ServerBrowserPath);
                added = _favorites.AddServers(plan.ServerBrowserPath, plan.NewServers);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                errors.Add($"Server list could not be updated: {ex.Message}");
            }
        }

        return new ApplyResult(updated, added, errors);
    }
}
