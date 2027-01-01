using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Titanium.Trial
{
    internal static class LegacyProfile
    {
        const string Migrated = "IronLegacy.ProfileImported.v1";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Import()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (Application.isBatchMode || Array.Exists(Environment.GetCommandLineArgs(), arg => arg == "-tmSmoke") ||
                PlayerPrefs.HasKey(Migrated)) return;
            try
            {
                string target = Application.persistentDataPath;
                var localLow = Directory.GetParent(target)?.Parent;
                if (localLow == null) return;
                CopyMissing(Path.Combine(localLow.FullName, "Titanium Man", "Titanium Man"), target);
                foreach (string option in new[] { "Sync", "Fullscreen", "Width", "Height" })
                    CopyPreference("Harbor.Display." + option);
                PlayerPrefs.SetInt(Migrated, 1);
                PlayerPrefs.Save();
            }
            catch (Exception e)
            {
                Debug.LogWarning("Profile import incomplete. Will retry next launch. " + e.GetType().Name);
            }
#endif
        }

        internal static void CopyMissing(string source, string target)
        {
            if (!Directory.Exists(source)) return;
            Copy("armour.txt");
            Copy("trial-v1.txt");
            for (int i = 1; i <= 6; i++) Copy(Path.Combine("Voice", $"pain{i}.wav"));

            void Copy(string name)
            {
                string from = Path.Combine(source, name);
                string to = Path.Combine(target, name);
                if (File.Exists(to) || !File.Exists(from)) return;
                Directory.CreateDirectory(Path.GetDirectoryName(to));
                File.Copy(from, to, false);
            }
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        static extern int RegGetValue(IntPtr hive, string path, string name, uint flags,
            IntPtr type, out int value, ref uint size);

        static void CopyPreference(string key)
        {
            if (PlayerPrefs.HasKey(key)) return;
            // Windows PlayerPrefs may append a case-sensitive hash to the key.
            uint hash = 5381;
            foreach (char c in key) hash = unchecked(hash * 33 ^ c);
            foreach (string name in new[] { key + "_h" + hash, key })
            {
                uint bytes = sizeof(int);
                if (RegGetValue(new IntPtr(unchecked((int)0x80000001)), @"Software\Titanium Man\Titanium Man",
                    name, 0x10, IntPtr.Zero, out int value, ref bytes) != 0) continue;
                PlayerPrefs.SetInt(key, value);
                return;
            }
        }
#endif
    }
}
