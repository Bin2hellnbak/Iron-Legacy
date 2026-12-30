using System;
using System.Collections;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;

namespace Titanium.Trial
{
    // Only a release created by the project's release workflow supplies this file.
    public static class UpdateNotice
    {
        public const string Releases = "https://github.com/Bin2hellnbak/Titanium-Man/releases/latest";

        [Serializable]
        sealed class Release
        {
            public string version = "";
            public string commit = "";
            public string patchFrom = "";
            public long sourceTime = 0;
        }

        public static string Message(string json, string localId, string commit, long sourceTime)
        {
            if (string.IsNullOrEmpty(json) || json.Length > 1024 || sourceTime <= 0) return null;
            Release latest;
            try { latest = JsonUtility.FromJson<Release>(json); }
            catch (ArgumentException) { return null; }
            if (latest == null || latest.sourceTime <= sourceTime || latest.commit == commit ||
                !Regex.IsMatch(latest.commit ?? "", "^[0-9a-f]{40}$") ||
                !Regex.IsMatch(latest.version ?? "", @"^v[0-9]{1,5}\.[0-9]{1,5}\.[0-9]{1,5}$")) return null;
            string action = latest.patchFrom == localId ? "View small patch" : "View release";
            return $"Update {latest.version} available   /   {action}";
        }

        public static IEnumerator Check(string[] lines, Action<string> notify)
        {
            if (lines.Length < 3 || !lines[1].StartsWith("Commit ") ||
                !lines[2].StartsWith("SourceTime ") || !long.TryParse(lines[2].Substring(11), out var time))
                yield break;
            using var request = UnityWebRequest.Get(Releases + "/download/update.json");
            request.timeout = 5;
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success || request.downloadedBytes > 1024) yield break;
            string message = Message(request.downloadHandler.text, lines[0], lines[1].Substring(7), time);
            if (message != null) notify(message);
        }
    }
}
