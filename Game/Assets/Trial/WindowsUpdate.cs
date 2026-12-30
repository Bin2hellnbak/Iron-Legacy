using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Titanium.Trial
{
    [Serializable]
    public sealed class ReleaseFiles
    {
        [Serializable]
        public sealed class Entry { public string path, hash; }
        public Entry[] entries;
        public string build;
        public long sourceTime;
    }

    // Only a whitelisted file set is copied into a fresh directory. Never unpack
    // an archive over the live player or copy arbitrary files from an old install.
    public static class WindowsUpdate
    {
        public const string Exe = "TitaniumMan.exe";
        public static bool ValidHash(string hash) => Regex.IsMatch(hash ?? "", @"\A[0-9A-F]{64}\z");
        public static bool ValidId(string name) => Regex.IsMatch(name ?? "", @"\A[a-zA-Z0-9][a-zA-Z0-9._-]{0,63}\z");

        public static string Digest(string path)
        {
            using var stream = File.OpenRead(path);
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
        }

        static void Require(bool condition)
        {
            if (!condition) throw new InvalidDataException("Update failed validation.");
        }

        static string SafeName(string name)
        {
            Require(!string.IsNullOrEmpty(name) && name.Length <= 220);
            foreach (var part in name.Split('/'))
                Require(part.Length > 0 && !part.EndsWith(".") && !part.EndsWith(" ") &&
                    part.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 &&
                    !part.Contains("\\") && !part.Contains(":") &&
                    !Regex.IsMatch(part, @"^(con|prn|aux|nul|com[0-9]|lpt[0-9])(\.|$)", RegexOptions.IgnoreCase));
            return name;
        }

        static Dictionary<string,string> Index(ReleaseFiles files)
        {
            Require(files != null && ValidId(files.build) && files.sourceTime > 0 &&
                files.entries != null && files.entries.Length > 0 && files.entries.Length <= 12000);
            var map = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            foreach (var f in files.entries)
            {
                Require(f != null && ValidHash(f.hash));
                map.Add(SafeName(f.path), f.hash);
            }
            Require(map.ContainsKey(Exe) && map.ContainsKey("UnityPlayer.dll") && map.ContainsKey("VERSION.txt") &&
                map.ContainsKey("TitaniumMan_Data/globalgamemanagers"));
            return map;
        }

        public static void Verify(string game, ReleaseFiles files)
        {
            var map = Index(files);
            Require(Directory.GetFiles(game, "*", SearchOption.AllDirectories).Length == map.Count);
            foreach (var file in map)
                Require(Digest(Path.Combine(game,file.Key)) == file.Value);
            string[] version = File.ReadAllLines(Path.Combine(game, "VERSION.txt"));
            Require(version.Length >= 3 && version[0] == files.build && version[2] == "SourceTime " + files.sourceTime);
        }

        public static void Stage(string source, string game, ReleaseFiles files, string archive,
            string expectedHash, bool patch)
        {
            Require(!Directory.Exists(game) && Digest(archive) == expectedHash);
            var remaining = Index(files);
            Directory.CreateDirectory(game);
            long budget = 2L * 1024 * 1024 * 1024;
            using var stream = File.OpenRead(archive);
            using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
            byte[] buffer = new byte[65536];
            foreach (var entry in zip.Entries)
            {
                var name = SafeName(entry.FullName.Replace('\\','/'));
                Require(remaining.Remove(name) && entry.Length <= budget);
                budget -= entry.Length;
                string file = Path.Combine(game,name);
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                using var input = entry.Open();
                using var output = new FileStream(file,FileMode.CreateNew,FileAccess.Write);
                long left = entry.Length;
                int count;
                while ((count = input.Read(buffer,0,buffer.Length)) != 0)
                {
                    left -= count;
                    Require(left >= 0);
                    output.Write(buffer,0,count);
                }
                Require(left == 0);
            }
            Require(patch || remaining.Count == 0);
            foreach (string name in remaining.Keys)
            {
                string file = Path.Combine(game,name);
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.Copy(Path.Combine(source,name),file);
            }
            Verify(game,files);
        }
    }
}
