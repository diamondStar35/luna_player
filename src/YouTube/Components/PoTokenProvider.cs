using System.IO.Compression;
using LunaPlayer.Configuration;

namespace LunaPlayer.YouTube.Components;

/// <summary>Install matching bgutil plugin and script releases. Keep the plugin outside yt-dlp's
/// automatic search paths so disabling it takes effect without removing files.</summary>
internal sealed class PoTokenProvider(string directory)
{
    private const string Version = "2.0.2";
    private const string Repository = "Brainicism/bgutil-ytdlp-pot-provider";
    private const string PluginName = "bgutil-ytdlp-pot-provider.zip";
    private const string PluginHash = "A26B980BF6D8E8400D8F21445DAA4D8381BF6183D20F0BE309391F86B31E27EF";
    private const string SourceHash = "DF68EE6210E4960757BCEAE298927FB2EBD4D5CD9D390F9FF3A8287B0D2D1054";
    internal static PoTokenProvider Local { get; } = new(Utils.Directory);

    internal string Root { get; } = Path.GetFullPath(Path.Combine(directory, "pot", Version));
    internal string Server => Path.Combine(Root, "server");
    internal string Plugins => Path.Combine(Root, "plugins");
    internal string Extractors => Path.Combine(Plugins, "bgutil", "yt_dlp_plugins", "extractor");
    private string Script => Path.Combine(Server, "src", "generate_once.ts");
    private string Canvas => Path.Combine(Server, "node_modules", "canvas", "build", "Release", "canvas.node");
    internal bool Installed => File.Exists(Path.Combine(Extractors, "getpot_bgutil_script.py"))
        && File.Exists(Path.Combine(Extractors, "getpot_bgutil.py")) && File.Exists(Script) && File.Exists(Canvas);

    internal void AddOptions(List<string> arguments, bool enabled)
    {
        if (!enabled || !Installed)
            return;
        // yt-dlp runs in the player directory. A relative server_home also avoids interpreting
        // commas or semicolons in the installation folder as extractor argument separators.
        var serverHome = Path.GetRelativePath(directory, Server).Replace('\\', '/');
        arguments.AddRange(["--plugin-dirs", Plugins, "--extractor-args",
            $"youtubepot-bgutilscript:server_home={serverHome}"]);
    }

    internal void Install(Installer installer, string deno, Action<string, long, long> report, CancellationToken token)
    {
        const string name = $"bgutil {Version}";
        var source = Path.Combine(Root, "source.zip");
        installer.Fetch($"https://codeload.github.com/{Repository}/zip/refs/tags/{Version}", source,
            (got, size) => report(name, got, size), token, SourceHash);
        try
        {
            // Deno creates links in node_modules. Install in the final location and publish the
            // plugin only after all dependencies have been installed successfully.
            using var archive = ZipFile.OpenRead(source);
            const string project = $"bgutil-ytdlp-pot-provider-{Version}/";
            archive.GetEntry(project + "LICENSE")!.ExtractToFile(Path.Combine(Root, "LICENSE"), overwrite: true);
            const string prefix = project + "server/";
            foreach (var entry in archive.Entries)
            {
                token.ThrowIfCancellationRequested();
                if (!entry.FullName.StartsWith(prefix, StringComparison.Ordinal) || entry.Name.Length == 0)
                    continue;
                var path = Path.GetFullPath(entry.FullName[prefix.Length..], Server);
                if (!path.StartsWith(Server + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException(entry.FullName);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                entry.ExtractToFile(path, overwrite: true);
            }
        }
        finally { File.Delete(source); }

        report($"{name} (Deno)", 0, 0);
        InstallDependencies(deno, token);
        if (!File.Exists(Script) || !File.Exists(Canvas))
            throw new InvalidDataException("Incomplete bgutil installation. Check Deno and npm connectivity.");
        var plugin = Path.Combine(Root, PluginName);
        installer.Fetch($"https://github.com/{Repository}/releases/download/{Version}/{PluginName}", plugin,
            (got, size) => report(name, got, size), token, PluginHash);
        try
        {
            using var archive = ZipFile.OpenRead(plugin);
            InstallScriptPlugin(archive, token);
        }
        finally { File.Delete(plugin); }
    }

    internal void InstallScriptPlugin(ZipArchive archive, CancellationToken token)
    {
        // The HTTP provider probes localhost on every invocation. Luna uses the Deno script only.
        Directory.CreateDirectory(Extractors);
        foreach (var module in new[] { "getpot_bgutil.py", "getpot_bgutil_script.py" })
        {
            token.ThrowIfCancellationRequested();
            var entry = archive.GetEntry($"yt_dlp_plugins/extractor/{module}")
                ?? throw new InvalidDataException($"Missing bgutil module {module}.");
            var destination = Path.Combine(Extractors, module);
            var scratch = Paths.TemporaryFor(destination);
            try
            {
                entry.ExtractToFile(scratch, overwrite: true);
                File.Move(scratch, destination, overwrite: true);
            }
            finally { File.Delete(scratch); }
        }
    }

    private void InstallDependencies(string deno, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        using var process = Utils.Start(deno,
            ["install", "--quiet", "--prod", "--frozen", "--allow-scripts=npm:canvas"], Server);
        using var abort = token.Register(() => Client.Runner.Stop(process));
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit((int)TimeSpan.FromMinutes(10).TotalMilliseconds))
        {
            Client.Runner.Stop(process);
            throw new TimeoutException("Deno timed out installing bgutil.");
        }
        token.ThrowIfCancellationRequested();
        var detail = error.GetAwaiter().GetResult().Trim();
        output.GetAwaiter().GetResult();
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"Deno (bgutil) exited with code {process.ExitCode}.\n{detail}");
    }
}
