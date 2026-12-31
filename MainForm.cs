using TargetCS_Gaming.org.Helpers;
using TargetCS_Gaming.org.Models;
using TargetCS_Gaming.org.Services;

namespace TargetCS_Gaming.org;

public partial class MainForm : Form
{
    private const string ManifestUrl = "https://dashboard.targetcs-gaming.org/app/manifest.json";
    private const int MaxLogLines = 300;
    private const int ServerStatusConcurrency = 4;

    private readonly GameDetector _detector = new();
    private readonly FileUpdater _fileUpdater = new();
    private readonly ManifestService _manifestService = new();
    private readonly FavoriteManager _favoriteManager = new();
    private readonly ThemeManager _themeManager = new();
    private readonly FastDlService _fastDlService = new();
    private readonly StartupManager _startupManager = new();
    private readonly SettingsService _settingsService = new();
    private readonly SelfUpdateService _selfUpdateService = new();
    private readonly UpdateCoordinator _coordinator;

    private UpdateManifest? _manifest;
    private AppSettings _settings = new();

    // Row N of the server list always corresponds to _serverRows[N].
    private List<ServerEntry> _serverRows = new();

    private string? _halfLifeRoot;
    private string? _cs16Root;
    private string? _czeroRoot;
    private bool _busy;

    private readonly bool _silentMode;
    private readonly bool _startupMode;
    private readonly bool _exitAfterUpdate;

    public MainForm(bool silentMode = false, bool startupMode = false, bool exitAfterUpdate = false)
    {
        _silentMode = silentMode;
        _startupMode = startupMode;
        _exitAfterUpdate = exitAfterUpdate;
        _coordinator = new UpdateCoordinator(_fileUpdater, _favoriteManager);

        InitializeComponent();
        Shown += MainForm_Shown;
    }

    private async void MainForm_Shown(object? sender, EventArgs e)
    {
        _settings = _settingsService.Load();

        if (_silentMode)
        {
            Visible = false;
            ShowInTaskbar = false;
            Opacity = 0;
        }

        DetectGames();
        await LoadManifestAsync();
        await ApplyThemeAsync();
        ApplyStartupSettings();
        await CheckSelfUpdateAsync();
        await RunSilentUpdateIfNeededAsync();
    }

    // ----- Game detection -------------------------------------------------

    private void DetectGames()
    {
        SetStatus("Checking your game installation...");

        var halfLife = _detector.DetectHalfLife();
        if (halfLife == null)
        {
            ClearGameRoots();
            SetStatus("Game installation was not found automatically.");
            return;
        }

        ApplyGameRoots(halfLife);
        SetStatus("Game check complete.");
    }

    private void ApplyGameRoots(string halfLifeRoot)
    {
        _halfLifeRoot = halfLifeRoot;

        var cs = Path.Combine(halfLifeRoot, "cstrike");
        var czero = Path.Combine(halfLifeRoot, "czero");

        _cs16Root = GameDetector.IsValidModFolder(cs) ? cs : null;
        _czeroRoot = GameDetector.IsValidModFolder(czero) ? czero : null;

        lblCsStatus.Text = _cs16Root != null ? "CS 1.6: Found" : "CS 1.6: Not found";
        lblCzeroStatus.Text = _czeroRoot != null ? "Condition Zero: Found" : "Condition Zero: Not found";
    }

    private void ClearGameRoots()
    {
        _halfLifeRoot = null;
        _cs16Root = null;
        _czeroRoot = null;
        lblCsStatus.Text = "CS 1.6: Not detected";
        lblCzeroStatus.Text = "Condition Zero: Not detected";
    }

    // ----- Manifest, servers and status -----------------------------------

    private async Task LoadManifestAsync()
    {
        try
        {
            SetStatus("Loading community data...");

            _manifest = await _manifestService.DownloadAsync(ManifestUrl);
            PopulateServers();

            SetStatus("Community data loaded.");
            _ = RefreshServerStatusAsync();
        }
        catch (Exception ex)
        {
            SetStatus("Could not load community data.");
            LogDetail(ex.Message);
        }
    }

    private void PopulateServers()
    {
        if (_manifest == null)
            return;

        // Keep the user's unchecked servers unchecked across refreshes.
        var previouslyUnchecked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < _serverRows.Count && i < clbServers.Items.Count; i++)
        {
            if (!clbServers.GetItemChecked(i))
                previouslyUnchecked.Add(_serverRows[i].Address);
        }

        _serverRows = _manifest.Servers.ToList();
        clbServers.Items.Clear();

        foreach (var server in _serverRows)
            clbServers.Items.Add(server.Name, !previouslyUnchecked.Contains(server.Address));
    }

    private List<ServerEntry> SelectedServers()
    {
        var result = new List<ServerEntry>();

        for (var i = 0; i < clbServers.Items.Count && i < _serverRows.Count; i++)
        {
            if (clbServers.GetItemChecked(i))
                result.Add(_serverRows[i]);
        }

        return result;
    }

    private async Task RefreshServerStatusAsync()
    {
        try
        {
            using var gate = new SemaphoreSlim(ServerStatusConcurrency);
            var rows = _serverRows.ToList();
            await Task.WhenAll(rows.Select(row => CheckServerAsync(row, gate)));
        }
        catch (Exception ex)
        {
            AppLog.Warn($"Server status check failed: {ex.Message}");
        }
    }

    private async Task CheckServerAsync(ServerEntry row, SemaphoreSlim gate)
    {
        if (!Validation.TryParseServerAddress(row.Address, out var host, out var port))
            return;

        ServerStatus? status;
        await gate.WaitAsync();
        try
        {
            status = await ServerStatusService.QueryAsync(host, port, TimeSpan.FromSeconds(2));
        }
        finally
        {
            gate.Release();
        }

        // The list may have been reloaded while we waited; only update the row we queried.
        var index = _serverRows.FindIndex(r => ReferenceEquals(r, row));
        if (index < 0 || index >= clbServers.Items.Count)
            return;

        var text = status == null
            ? "offline"
            : $"{status.Players}/{status.MaxPlayers} players, {status.Map}";

        SetItemLabel(index, $"{row.Name}   [{text}]");
    }

    private void SetItemLabel(int index, string text)
    {
        var wasChecked = clbServers.GetItemChecked(index);
        clbServers.Items[index] = text;
        clbServers.SetItemChecked(index, wasChecked);
    }

    // ----- Theme and startup ----------------------------------------------

    private async Task ApplyThemeAsync()
    {
        if (_manifest?.Theme == null)
            return;

        try
        {
            var image = await _themeManager.GetThemeBackgroundAsync(_manifest.Theme);

            if (image != null)
            {
                var previous = BackgroundImage;
                BackgroundImage = image;
                BackgroundImageLayout = ImageLayout.Stretch;
                previous?.Dispose();
            }

            var accent = _themeManager.ParseAccentColor(_manifest.Theme.AccentColor);
            lblTitle.ForeColor = accent;
            btnAddServers.BackColor = accent;
            btnAddServers.ForeColor = Color.Black;

            _settings.LastThemeName = _manifest.Theme.Name;
            _settingsService.Save(_settings);
        }
        catch (Exception ex)
        {
            LogDetail($"Theme error: {ex.Message}");
        }
    }

    /// <summary>
    /// The manifest can only suggest auto-start. The user is asked once, and their answer is kept locally.
    /// </summary>
    private void ApplyStartupSettings()
    {
        try
        {
            var suggested = _manifest?.Startup.AutoStart == true;

            if (suggested && !_settings.AutoStartPromptAnswered && !_silentMode && !_startupMode)
            {
                var answer = MessageBox.Show(
                    "Start TargetCS-Gaming.org when Windows starts, so your server list stays up to date?",
                    "TargetCS-Gaming.org",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                _settings.AutoStartPromptAnswered = true;
                _settings.AutoStartEnabled = answer == DialogResult.Yes;
                _settingsService.Save(_settings);
            }

            // Until the user has answered, leave the Run entry alone: versions before this one
            // may have set it, and a silent launch must not remove it before the user is asked.
            if (!_settings.AutoStartPromptAnswered)
                return;

            if (_settings.AutoStartEnabled)
                _startupManager.EnableStartup(Application.ExecutablePath);
            else
                _startupManager.DisableStartup();
        }
        catch (Exception ex)
        {
            LogDetail($"Startup setting error: {ex.Message}");
        }
    }

    // ----- App self-update ------------------------------------------------

    private async Task CheckSelfUpdateAsync()
    {
        try
        {
            var update = _manifest?.SelfUpdate;
            if (update == null || !update.Enabled)
                return;

            if (!SelfUpdateService.IsNewVersionAvailable(AppInfo.VersionString, update.LatestVersion))
                return;

            if (string.Equals(_settings.DeclinedSelfUpdateVersion, update.LatestVersion, StringComparison.OrdinalIgnoreCase))
                return;

            SetStatus("A new app version is available.");

            var downloaded = await _selfUpdateService.DownloadUpdateAsync(update.DownloadUrl, update.Sha256);

            if (_silentMode)
            {
                _settings.LastSelfUpdateVersion = update.LatestVersion;
                _settingsService.Save(_settings);
                _selfUpdateService.LaunchUpdaterAndExit(downloaded);
                return;
            }

            var notes = string.IsNullOrWhiteSpace(update.ReleaseNotes)
                ? string.Empty
                : "\n\n" + Truncate(update.ReleaseNotes, 1000);

            var answer = MessageBox.Show(
                $"Version {update.LatestVersion} is available.{notes}\n\nUpdate now?",
                "TargetCS-Gaming.org",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Information);

            if (answer == DialogResult.Yes)
            {
                _settings.LastSelfUpdateVersion = update.LatestVersion;
                _settingsService.Save(_settings);
                _selfUpdateService.LaunchUpdaterAndExit(downloaded);
            }
            else
            {
                _settings.DeclinedSelfUpdateVersion = update.LatestVersion;
                _settingsService.Save(_settings);
                FileOps.TryDelete(downloaded);
                SetStatus("Update postponed.");
            }
        }
        catch (Exception ex)
        {
            LogDetail($"Self-update error: {ex.Message}");
            AppLog.Error("Self-update failed", ex);
        }
    }

    // ----- Community update -----------------------------------------------

    private async Task RunSilentUpdateIfNeededAsync()
    {
        if (!_silentMode && !_startupMode)
            return;

        if (_manifest == null)
            return;

        if (string.Equals(_settings.LastManifestVersion, _manifest.Version, StringComparison.OrdinalIgnoreCase))
        {
            SetStatus("No new community update found.");

            if (_exitAfterUpdate)
                Close();

            return;
        }

        SetStatus("New community update found.");
        await RunUpdateAsync(interactive: false, closeWhenDone: true);
    }

    private async void btnAddServers_Click(object sender, EventArgs e)
    {
        await RunUpdateAsync(interactive: true, closeWhenDone: false);
    }

    private async Task RunUpdateAsync(bool interactive, bool closeWhenDone)
    {
        if (_manifest == null)
        {
            if (interactive)
            {
                MessageBox.Show("Community data is not loaded yet.", "TargetCS-Gaming.org",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            return;
        }

        if (_busy)
            return;

        SetBusy(true);
        try
        {
            var browser = _halfLifeRoot == null ? null : _detector.FindServerBrowserFromHalfLife(_halfLifeRoot);
            var plan = _coordinator.BuildPlan(_manifest, _cs16Root, _czeroRoot, browser, SelectedServers());

            if (plan.IsEmpty)
            {
                SetStatus("Nothing to change.");
                _settings.LastManifestVersion = _manifest.Version;
                _settingsService.Save(_settings);

                if (interactive)
                {
                    MessageBox.Show(plan.Summary(), "TargetCS-Gaming.org",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }

                if (closeWhenDone || _exitAfterUpdate)
                    Close();

                return;
            }

            if (interactive)
            {
                // Preview: nothing is written until the user confirms.
                var answer = MessageBox.Show(
                    $"These changes will be made:\n\n{plan.Summary()}\n\nContinue?",
                    "TargetCS-Gaming.org",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (answer != DialogResult.Yes)
                {
                    SetStatus("Update cancelled. Nothing was changed.");
                    return;
                }
            }

            SetStatus("Applying community content...");
            var result = await _coordinator.ApplyAsync(plan, AppPaths.TempDirectory);

            foreach (var error in result.Errors)
            {
                LogDetail(error);
                AppLog.Warn(error);
            }

            if (result.Succeeded)
            {
                _settings.LastManifestVersion = _manifest.Version;
                _settingsService.Save(_settings);
            }

            var summary = BuildResultSummary(result);
            SetStatus(summary);

            if (interactive)
            {
                MessageBox.Show(
                    result.Succeeded ? summary : "The update could not be completed. See the activity log for details.",
                    "TargetCS-Gaming.org",
                    MessageBoxButtons.OK,
                    result.Succeeded ? MessageBoxIcon.Information : MessageBoxIcon.Error);
            }

            if (closeWhenDone || _exitAfterUpdate)
                Close();
        }
        catch (Exception ex)
        {
            SetStatus("Something went wrong.");
            LogDetail(ex.Message);
            AppLog.Error("Community update failed", ex);

            if (interactive)
            {
                MessageBox.Show("The update could not be completed.", "TargetCS-Gaming.org",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            if (closeWhenDone || _exitAfterUpdate)
                Close();
        }
        finally
        {
            SetBusy(false);
        }
    }

    private static string BuildResultSummary(ApplyResult result)
    {
        if (!result.Succeeded)
            return "Finished with errors.";

        if (result.ServersAdded == 0 && result.MenusUpdated.Count == 0)
            return "Everything is already up to date.";

        var parts = new List<string>();
        if (result.MenusUpdated.Count > 0)
            parts.Add($"menus updated: {string.Join(", ", result.MenusUpdated)}");
        if (result.ServersAdded > 0)
            parts.Add($"{result.ServersAdded} server(s) added");

        return "Done: " + string.Join("; ", parts) + ".";
    }

    // ----- Other buttons --------------------------------------------------

    private async void btnRefresh_Click(object sender, EventArgs e)
    {
        if (_busy)
            return;

        SetBusy(true);
        try
        {
            _settings = _settingsService.Load();
            DetectGames();
            await LoadManifestAsync();
            await ApplyThemeAsync();
            ApplyStartupSettings();
            await CheckSelfUpdateAsync();
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void btnBrowse_Click(object sender, EventArgs e)
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Select your Half-Life / CS 1.6 installation folder."
        };

        if (dialog.ShowDialog() != DialogResult.OK)
            return;

        ApplyGameRoots(dialog.SelectedPath);
        SetStatus("Game folder selected.");
    }

    private async void btnFastDl_Click(object sender, EventArgs e)
    {
        if (_manifest?.FastDl == null)
            return;

        if (!_manifest.FastDl.Enabled || string.IsNullOrWhiteSpace(_manifest.FastDl.BaseUrl))
        {
            MessageBox.Show("FastDL is not available right now.", "TargetCS-Gaming.org",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var reachable = await _fastDlService.IsReachableAsync(_manifest.FastDl.BaseUrl);

        if (!reachable)
        {
            MessageBox.Show("FastDL server is not reachable.", "TargetCS-Gaming.org",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _fastDlService.OpenInBrowser(_manifest.FastDl.BaseUrl);
    }

    private void btnRestoreCs_Click(object sender, EventArgs e) => RestoreMenu("CS 1.6", _cs16Root, undo: false);

    private void btnRestoreCzero_Click(object sender, EventArgs e) => RestoreMenu("Condition Zero", _czeroRoot, undo: false);

    private void btnUndoCs_Click(object sender, EventArgs e) => RestoreMenu("CS 1.6", _cs16Root, undo: true);

    private void btnUndoCzero_Click(object sender, EventArgs e) => RestoreMenu("Condition Zero", _czeroRoot, undo: true);

    private void RestoreMenu(string gameName, string? gameRoot, bool undo)
    {
        try
        {
            if (gameRoot == null)
                throw new InvalidOperationException($"{gameName} was not found.");

            var target = Path.Combine(gameRoot, "resource", "GameMenu.res");

            if (undo)
                _fileUpdater.UndoLast(target);
            else
                _fileUpdater.Restore(target);

            var message = undo
                ? $"{gameName} menu went back to the previous version."
                : $"{gameName} menu restored to the original.";

            SetStatus(message);
            MessageBox.Show(message, "TargetCS-Gaming.org", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            AppLog.Error($"Menu restore failed ({gameName})", ex);
            MessageBox.Show(ex.Message, "Restore failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ----- Helpers --------------------------------------------------------

    private void SetBusy(bool busy)
    {
        _busy = busy;
        btnAddServers.Enabled = !busy;
        btnRefresh.Enabled = !busy;
    }

    private void SetStatus(string text)
    {
        if (InvokeRequired)
        {
            Invoke(() => SetStatus(text));
            return;
        }

        lblStatus.Text = text;
        AppendLog(text);
        AppLog.Info(text);
    }

    private void LogDetail(string text)
    {
        if (InvokeRequired)
        {
            Invoke(() => LogDetail(text));
            return;
        }

        AppendLog($"Details: {text}");
    }

    private void AppendLog(string line)
    {
        txtLog.AppendText(line + Environment.NewLine);

        var lines = txtLog.Lines;
        if (lines.Length > MaxLogLines)
            txtLog.Text = string.Join(Environment.NewLine, lines[^MaxLogLines..]) + Environment.NewLine;

        txtLog.SelectionStart = txtLog.TextLength;
        txtLog.ScrollToCaret();
    }

    private static string Truncate(string value, int max) =>
        value.Length <= max ? value : value[..max] + "...";
}
