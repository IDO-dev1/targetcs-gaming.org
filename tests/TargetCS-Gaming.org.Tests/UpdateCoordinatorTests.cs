using TargetCS_Gaming.org.Models;
using TargetCS_Gaming.org.Services;
using Xunit;

namespace TargetCS_Gaming.org.Tests;

public class UpdateCoordinatorTests
{
    private static UpdateManifest Manifest(string menuUrl) => new()
    {
        Version = "1",
        Cs16 = new GameUpdate { GameMenuUrl = menuUrl }
    };

    private static UpdateCoordinator Coordinator() => new(new FileUpdater(), new FavoriteManager());

    [Fact]
    public void PlanSkipsFoldersWithoutLiblist()
    {
        using var dir = new TempDir();
        var plan = Coordinator().BuildPlan(Manifest("https://example.com/m.res"), dir.Root, null, null, Array.Empty<ServerEntry>());

        Assert.Empty(plan.Menus);
        Assert.Single(plan.Skipped);
        Assert.True(plan.IsEmpty);
    }

    [Fact]
    public void PlanListsMenuForValidFolder()
    {
        using var dir = new TempDir();
        File.WriteAllText(dir.Combine("liblist.gam"), "x");

        var plan = Coordinator().BuildPlan(Manifest("https://example.com/m.res"), dir.Root, null, null, Array.Empty<ServerEntry>());

        Assert.Single(plan.Menus);
        Assert.Contains("CS 1.6", plan.Summary());
    }

    [Fact]
    public async Task FailedDownloadLeavesGameFolderUntouched()
    {
        using var dir = new TempDir();
        File.WriteAllText(dir.Combine("liblist.gam"), "x");
        Directory.CreateDirectory(dir.Combine("resource"));
        File.WriteAllText(dir.Combine("resource", "GameMenu.res"), "keep me");

        var plan = Coordinator().BuildPlan(Manifest("http://example.com/m.res"), dir.Root, null, null, Array.Empty<ServerEntry>());
        var result = await Coordinator().ApplyAsync(plan, dir.Combine("tmp"));

        Assert.False(result.Succeeded);
        Assert.Equal("keep me", File.ReadAllText(dir.Combine("resource", "GameMenu.res")));
    }

    [Fact]
    public async Task ApplyAddsServersToFavorites()
    {
        using var dir = new TempDir();
        var browser = dir.Combine("ServerBrowser.vdf");
        File.WriteAllText(browser, "\"ServerBrowser\"\n{\n}\n");

        var selected = new[] { new ServerEntry { Name = "S", Address = "3.3.3.3:27015" } };
        var plan = Coordinator().BuildPlan(new UpdateManifest { Version = "1" }, null, null, browser, selected);
        var result = await Coordinator().ApplyAsync(plan, dir.Combine("tmp"));

        Assert.True(result.Succeeded);
        Assert.Equal(1, result.ServersAdded);
        Assert.Contains("3.3.3.3:27015", File.ReadAllText(browser));
        Assert.Single(BackupStore.History(browser));
    }
}
