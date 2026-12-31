using TargetCS_Gaming.org.Services.Mods;
using Xunit;

namespace TargetCS_Gaming.org.Tests;

public class ModPolicyTests
{
    [Fact]
    public void AllowsAssetFiles()
    {
        // Single-theory helper: each allowed path must validate.
        foreach (var path in new[] { "cstrike/sprites/hud.spr", "czero/sound/ambient/wind.wav", "cstrike/models/player/x/x.mdl", "cstrike/gfx/env/sky.tga", "cstrike/maps/de_new.bsp" })
            Assert.True(ModPolicy.TryValidatePath(path, out _, out _));
    }

    [Fact]
    public void RefusesCodeConfigAndMenuFiles()
    {
        foreach (var path in new[]
        {
            "cstrike/dlls/evil.dll", "cstrike/evil.exe", "cstrike/liblist.gam",
            "cstrike/cfg/autoexec.cfg", "cstrike/resource/GameMenu.res", "cstrike/sprites/x.exe",
        })
        {
            Assert.False(ModPolicy.TryValidatePath(path, out _, out _));
        }
    }

    [Fact]
    public void RefusesTraversalAbsoluteAndOddPaths()
    {
        foreach (var path in new[]
        {
            "../cstrike/sprites/x.spr", "cstrike/../../x.spr", "/cstrike/sprites/x.spr",
            "C:/cstrike/sprites/x.spr", "cstrike\\sprites\\x.spr", "cstrike/sprites/./x.spr",
            "./cstrike/sprites/x.spr", "cstrike//sprites/x.spr", "valve/sprites/x.spr",
            "cstrike/sprites/CON.spr", "cstrike/sprites/x.spr.", "cstrike/sprites/x.spr ",
            "cstrike/sprites/x.spr\0", "cstrike/sprites",
        })
        {
            Assert.False(ModPolicy.TryValidatePath(path, out _, out _));
        }
    }

    [Fact]
    public void ResolveInsideRejectsEscapes()
    {
        using var dir = new TempDir();
        var root = dir.Combine("Half-Life");

        Assert.Throws<InvalidDataException>(() => ModPolicy.ResolveInside(root, "../evil.spr"));
        Assert.StartsWith(Path.GetFullPath(root), ModPolicy.ResolveInside(root, "cstrike/sprites/a.spr"));
    }
}
