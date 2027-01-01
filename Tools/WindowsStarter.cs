using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Windows.Forms;
using Titanium.Trial;

[assembly: System.Reflection.AssemblyTitle("Iron Legacy")]
[assembly: System.Reflection.AssemblyProduct("Iron Legacy")]
[assembly: System.Reflection.AssemblyCompany("Iron Legacy")]

// Standalone Windows entry point. Use the game's own inventory and verifier.
// The starter never downloads, replaces or deletes a player.
internal static class WindowsStarter
{
    private const string Stay = "-tmStay";

    internal static string ResolvePlayer(string install, string updates, string[] args)
    {
        string bundled = Path.Combine(install, "Player");
        if (Array.Exists(args, arg => arg == Stay || arg == "-tmTrial")) return bundled;
        try
        {
            string receipt = Path.Combine(updates, "selected.txt");
            if (!File.Exists(receipt) || new FileInfo(receipt).Length > 256) return bundled;
            string chosen = File.ReadAllText(receipt).Trim();
            if (!WindowsUpdate.ValidHash(chosen)) return bundled;

            string directory = Path.Combine(updates, chosen);
            string path = Path.Combine(directory, "inventory.json");
            if (new FileInfo(path).Length > 4 * 1024 * 1024) return bundled;
            using var stream = File.OpenRead(path);
            if (WindowsUpdate.Digest(path) != chosen) return bundled;
            var parser = new DataContractJsonSerializer(typeof(ReleaseFiles));
            var files = (ReleaseFiles)parser.ReadObject(stream);

            string[] version = File.ReadAllLines(Path.Combine(bundled, "VERSION.txt"));
            const string prefix = "SourceTime ";
            if (version.Length < 3 || !version[2].StartsWith(prefix, StringComparison.Ordinal) ||
                !long.TryParse(version[2].Substring(prefix.Length), out long time) || time <= 0 ||
                files.sourceTime <= time) return bundled;

            string game = Path.Combine(directory, "Game");
            WindowsUpdate.Verify(game, files);
            return game;
        }
        catch (Exception)
        {
            // An incomplete, damaged or inaccessible update cannot block play.
            return bundled;
        }
    }

    // Escape a Windows argument, including quotes and trailing backslashes.
    internal static string Arguments(string[] args)
    {
        var text = new StringBuilder(Stay);
        foreach (string arg in args)
        {
            if (arg == Stay) continue;
            text.Append(" \"");
            int slashes = 0;
            foreach (char c in arg)
            {
                if (c == '\\') { slashes++; continue; }
                text.Append('\\', c == '"' ? slashes * 2 + 1 : slashes).Append(c);
                slashes = 0;
            }
            text.Append('\\', slashes * 2).Append('"');
        }
        return text.ToString();
    }

    static int Main(string[] args)
    {
        string install = AppDomain.CurrentDomain.BaseDirectory;
        string updates = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Iron Legacy", "Updates");
        string player = ResolvePlayer(install, updates, args);
        try
        {
            // Resolve once, before Unity draws any UI. -tmStay skips only
            // the old redirect. Normal online checks and installs still run.
            var start = new ProcessStartInfo(Path.Combine(player, WindowsUpdate.Exe), Arguments(args))
            {
                WorkingDirectory = player,
                UseShellExecute = false
            };
            using var process = Process.Start(start);
            if (process == null) throw new IOException();
            return 0;
        }
        catch (Exception)
        {
            MessageBox.Show("Could not start Iron Legacy. Check that the Player folder is next to this launcher.",
                "Iron Legacy", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }
}
