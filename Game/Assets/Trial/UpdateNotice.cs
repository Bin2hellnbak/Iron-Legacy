using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using static Titanium.Trial.WindowsUpdate;

namespace Titanium.Trial
{
    // Startup fetches only a small manifest. Installation always requires player input.
    public sealed class UpdateNotice
    {
        const string Releases = "https://github.com/Bin2hellnbak/Iron-Legacy/releases";
        static string Root => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Iron Legacy", "Updates");
        static string Receipt => Path.Combine(Root,"selected.txt");
        const string Catalog = "inventory.json";
        const string Game = "Game";

        [Serializable]
        sealed class Release
        {
            public string version = "", commit = "", patchFrom = "", fullName = "";
            public string inventoryHash = "", fullHash = "", patchHash = "";
            public long sourceTime = 0;
        }

        Release offer;
        string localId, localCommit;
        long localTime;
        public bool Checking { get; private set; }
        public string Status { get; private set; } = "";
        readonly Action<string> show;
        public bool Busy { get; private set; }

        public UpdateNotice(Action<string> display) => show = display;

        static Release Parse(string json)
        {
            if (string.IsNullOrEmpty(json) || json.Length > 1024) return null;
            Release latest;
            try { latest = JsonUtility.FromJson<Release>(json); }
            catch (ArgumentException) { return null; }
            if (latest == null || latest.sourceTime <= 0 ||
                !Regex.IsMatch(latest.commit ?? "", @"\A[0-9a-f]{40}\z") ||
                !Regex.IsMatch(latest.version ?? "", @"\Av[0-9]{1,5}\.[0-9]{1,5}\.[0-9]{1,5}\z") ||
                !Regex.IsMatch(latest.fullName ?? "", @"\AIronLegacy-Win64-[a-zA-Z0-9._-]{1,64}\.zip\z") ||
                !ValidHash(latest.inventoryHash) || !ValidHash(latest.fullHash)) return null;
            return latest;
        }

        static Release Read(string json,string commit,long sourceTime)
        {
            var release = Parse(json);
            return release!=null && sourceTime>0 && release.sourceTime>sourceTime &&
                release.commit!=commit ? release : null;
        }

        static bool HasPatch(Release r, string id) => ValidId(id) && r.patchFrom == id && ValidHash(r.patchHash);
        public static string Message(string json, string localId, string commit, long sourceTime)
        {
            var r = Read(json, commit, sourceTime);
            return r == null ? null : r.version + (HasPatch(r, localId) ? " · small patch" : " · full game") + "    Update & restart";
        }

        // Opening an old shortcut should return to the version the player selected.
        // The old launcher adds -tmStay after resolving its own cache. The migration
        // build still has to check the new cache on subsequent launches.
        static bool LegacyInstall()
        {
            string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Titanium Man", "Updates") + Path.DirectorySeparatorChar;
            string data = Path.GetFullPath(Application.dataPath);
            return Path.GetFileName(data).Equals("TitaniumMan_Data", StringComparison.OrdinalIgnoreCase) &&
                data.StartsWith(root, StringComparison.OrdinalIgnoreCase);
        }

        public async void Check(string[] lines)
        {
            if (lines.Length < 3 || !lines[1].StartsWith("Commit ") ||
                !lines[2].StartsWith("SourceTime ") || !long.TryParse(lines[2].Substring(11), out var time))
                return;
            localId = lines[0];
            localCommit = lines[1].Substring(7);
            localTime = time;
            if (!Array.Exists(Environment.GetCommandLineArgs(), a => (a == "-tmStay" && !LegacyInstall()) || a == "-tmTrial") &&
                File.Exists(Receipt))
            {
                try
                {
                    string chosen = File.ReadAllText(Receipt).Trim();
                    if (ValidHash(chosen))
                    {
                        string installed = Path.Combine(Root,chosen);
                        var files = Load(installed,chosen);
                        if (files.sourceTime > time)
                        {
                            string folder = Path.Combine(installed,Game);
                            await Task.Run(() => Verify(folder,files));
                            if (StartPlayer(folder)) return;
                        }
                    }
                }
                catch (Exception) { Debug.LogWarning("Previous update unavailable. Keeping this copy."); }
            }
            Retry();
        }

        public async void Retry()
        {
            if (Checking || Busy || offer != null) return;
            if (localTime<=0) { Status="No build information available."; return; }
            Checking=true;
            try
            {
                for (int attempt=0;attempt<2;attempt++)
                {
                    Status=attempt==0 ? "Contacting GitHub…" : "Connection interrupted. Retrying…";
                    using var request = UnityWebRequest.Get(Releases + "/latest/download/iron-legacy.json");
                    request.timeout = 30;
                    request.SetRequestHeader("Cache-Control","no-cache");
                    var op = request.SendWebRequest();
                    while (!op.isDone)
                    {
                        if (request.downloadedBytes > 1024) { request.Abort(); break; }
                        await Task.Yield();
                    }
                    // A main-branch build can precede the first renamed release.
                    if (request.responseCode == 404)
                    {
                        Status="No Iron Legacy update published yet.";
                        return;
                    }
                    if (request.result!=UnityWebRequest.Result.Success || request.downloadedBytes>1024) continue;
                    string json = request.downloadHandler.text;
                    if (Parse(json)==null) break;
                    offer = Read(json,localCommit,localTime);
                    if (offer!=null) show(Message(json,localId,localCommit,localTime));
                    else Status="No newer release available.";
                    return;
                }
                Status="Couldn't check for updates. Try again.";
            }
            catch (Exception) { Status="Couldn't check for updates. Try again."; }
            finally { Checking=false; }
        }

        static ReleaseFiles Load(string directory, string hash)
        {
            string path = Path.Combine(directory,Catalog);
            if (new FileInfo(path).Length > 4*1024*1024 || Digest(path) != hash) throw new InvalidDataException();
            return JsonUtility.FromJson<ReleaseFiles>(File.ReadAllText(path));
        }

        async Task Download(string name, string file, ulong max, string status)
        {
            using var request = UnityWebRequest.Get(Releases + "/download/" + offer.version + "/" + name);
            request.downloadHandler = new DownloadHandlerFile(file) { removeFileOnAbort = true };
            request.timeout = 180;
            var op = request.SendWebRequest();
            int previous = -1;
            while (!op.isDone)
            {
                if (request.downloadedBytes > max) { request.Abort(); throw new InvalidDataException(); }
                int percent = (int)(request.downloadProgress * 100);
                if (percent != previous) show(status + "   " + percent + "%");
                previous = percent;
                await Task.Yield();
            }
            if (request.result != UnityWebRequest.Result.Success || request.downloadedBytes > max)
                throw new IOException("Unable to download the requested release.");
        }

        static bool StartPlayer(string folder)
        {
            var info = new System.Diagnostics.ProcessStartInfo(Path.Combine(folder,Exe))
                { WorkingDirectory = folder, UseShellExecute = false };
            using var process = System.Diagnostics.Process.Start(info);
            if (process == null) return false;
            Application.Quit();
            return true;
        }

        async Task Prepare(string work, ReleaseFiles files, bool patch)
        {
            string name = patch ? "Patch-from-" + localId + "-to-" + offer.version + ".zip" : offer.fullName;
            string archive = Path.Combine(work,"package.zip");
            await Download(name,archive,1024UL*1024*1024,patch ? "Downloading patch" : "Downloading game");
            show("Checking game files…");
            string source = Path.GetFullPath(Path.Combine(Application.dataPath,".."));
            await Task.Run(() => Stage(source,Path.Combine(work,Game),files,archive,
                patch ? offer.patchHash : offer.fullHash,patch));
            File.Delete(archive);
        }

        public async void Install()
        {
            if (offer == null || Busy || Application.isEditor) return;
            Busy = true;
            string work = Path.Combine(Root,"pending-" + Guid.NewGuid().ToString("N"));
            try
            {
                string final = Path.Combine(Root,offer.inventoryHash);
                string folder = Path.Combine(final,Game);
                if (Directory.Exists(final))
                {
                    var installed = Load(final,offer.inventoryHash);
                    await Task.Run(() => Verify(folder,installed));
                }
                else
                {
                    Directory.CreateDirectory(work);
                    await Download("iron-legacy-inventory.json",Path.Combine(work,Catalog),4*1024*1024,"Checking update");
                    var files = Load(work,offer.inventoryHash);
                    if (files.sourceTime != offer.sourceTime) throw new InvalidDataException();
                    bool patch = HasPatch(offer,localId);
                    try { await Prepare(work,files,patch); }
                    catch (Exception) when (patch)
                    {
                        // A missing or modified baseline needs the standalone player.
                        string staged = Path.Combine(work,Game);
                        if (Directory.Exists(staged)) Directory.Delete(staged,true);
                        File.Delete(Path.Combine(work,"package.zip"));
                        await Prepare(work,files,false);
                    }
                    Directory.Move(work,final);
                }
                string[] version = File.ReadAllLines(Path.Combine(folder,"VERSION.txt"));
                if (version[1] != "Commit " + offer.commit) throw new InvalidDataException();
                show("Verified. Restarting…");
                if (!StartPlayer(folder)) throw new IOException();
                File.WriteAllText(Receipt,offer.inventoryHash);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Update stopped (" + ex.GetType().Name + "). Current copy preserved.");
                show("Update failed. Click to retry");
                Busy = false;
            }
            finally
            {
                try { if (Directory.Exists(work)) Directory.Delete(work,true); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }
}
