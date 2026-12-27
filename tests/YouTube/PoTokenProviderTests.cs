using System.IO.Compression;
using LunaPlayer.Tests.Infrastructure;
using LunaPlayer.YouTube.Components;

namespace LunaPlayer.Tests.YouTube;

[TestClass, TestCategory("Unit")]
public sealed class PoTokenProviderTests
{
    [TestMethod]
    public void OnlyAnEnabledCompleteProviderAddsTheDenoScriptPlugin()
    {
        using var workspace = new Workspace();
        var provider = new PoTokenProvider(Path.Combine(workspace.Root, "Player, portable"));
        var arguments = new List<string>();
        provider.AddOptions(arguments, true);
        Assert.IsEmpty(arguments);

        using var zip = PluginArchive(workspace, withScript: true);
        provider.InstallScriptPlugin(zip, CancellationToken.None);
        Assert.IsFalse(File.Exists(Path.Combine(provider.Extractors, "getpot_bgutil_http.py")));
        workspace.File(Path.Combine(provider.Server, "src", "generate_once.ts"));
        Assert.IsFalse(provider.Installed);
        workspace.File(Path.Combine(provider.Server, "node_modules", "canvas", "build", "Release", "canvas.node"));
        Assert.IsTrue(provider.Installed);

        provider.AddOptions(arguments, false);
        Assert.IsEmpty(arguments);
        provider.AddOptions(arguments, true);
        CollectionAssert.AreEqual(new[] { "--plugin-dirs", provider.Plugins, "--extractor-args",
            $"youtubepot-bgutilscript:server_home=pot/{Path.GetFileName(provider.Root)}/server" }, arguments);
    }

    [TestMethod]
    public void PartialAndCancelledInstallsCanBeRetried()
    {
        using var workspace = new Workspace();
        var provider = new PoTokenProvider(workspace.Root);
        using var incomplete = PluginArchive(workspace, withScript: false);
        Assert.ThrowsExactly<InvalidDataException>(() => provider.InstallScriptPlugin(incomplete, CancellationToken.None));
        Assert.IsFalse(provider.Installed);
        using var zip = PluginArchive(workspace, withScript: true);
        Assert.ThrowsExactly<OperationCanceledException>(() => provider.InstallScriptPlugin(zip, new CancellationToken(true)));
        Assert.IsFalse(provider.Installed);
        provider.InstallScriptPlugin(zip, CancellationToken.None);
        Assert.HasCount(2, Directory.GetFiles(provider.Extractors));
    }

    private static ZipArchive PluginArchive(Workspace workspace, bool withScript)
    {
        var path = Path.Combine(workspace.Root, $"{withScript}.zip");
        using (var archive = ZipFile.Open(path, ZipArchiveMode.Create))
        {
            archive.CreateEntry("yt_dlp_plugins/extractor/getpot_bgutil.py");
            archive.CreateEntry("yt_dlp_plugins/extractor/getpot_bgutil_http.py");
            if (withScript) archive.CreateEntry("yt_dlp_plugins/extractor/getpot_bgutil_script.py");
        }
        return ZipFile.OpenRead(path);
    }
}
