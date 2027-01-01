using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Titanium.Trial
{
    // Opt-in packaged-player check. It never reads or changes a player's record.
    public sealed class SmokeCheck : MonoBehaviour
    {
        bool failed;
        void OnEnable() => Application.logMessageReceived += CheckLog;
        void OnDisable() => Application.logMessageReceived -= CheckLog;

        void CheckLog(string message, string trace, LogType type)
        {
            if (type is LogType.Error or LogType.Exception or LogType.Assert) failed = true;
        }

        static void CheckMigration()
        {
            string root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;
            try
            {
                string source = Directory.CreateDirectory(Path.Combine(root, "old")).FullName;
                string target = Directory.CreateDirectory(Path.Combine(root, "new")).FullName;
                Directory.CreateDirectory(Path.Combine(source, "Voice"));
                File.WriteAllText(Path.Combine(source, "Voice", "pain1.wav"), "voice");
                File.WriteAllText(Path.Combine(source, "trial-v1.txt"), "12");
                File.WriteAllText(Path.Combine(source, "armour.txt"), "blue");
                File.WriteAllText(Path.Combine(target, "armour.txt"), "red");
                File.WriteAllText(Path.Combine(source, "unrelated"), "skip");
                LegacyProfile.CopyMissing(source, target);
                LegacyProfile.CopyMissing(source, target);
                Require(File.ReadAllText(Path.Combine(target, "Voice", "pain1.wav")) == "voice" &&
                    File.ReadAllText(Path.Combine(target, "trial-v1.txt")) == "12" &&
                    File.ReadAllText(Path.Combine(target, "armour.txt")) == "red" &&
                    File.ReadAllText(Path.Combine(source, "armour.txt")) == "blue" &&
                    !File.Exists(Path.Combine(target, "unrelated")), "profile migration");
            }
            finally { Directory.Delete(root, true); }
        }

        IEnumerator Start()
        {
            yield return null;
            var player = GetComponent<TrialPlayer>();
            Course run = player.Run;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
            yield return null;
            yield return null;
            bool moved = run.State == Phase.Running && run.Position.x > Course.Start.x;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            yield return null;
            yield return null;
            bool paused = run.State == Phase.Paused;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            InputSystem.RemoveDevice(keyboard);
            try
            {
                Require(Application.productName == "Iron Legacy" && Application.companyName == "Iron Legacy", "player identity");
                CheckMigration();
                Require(moved && paused && run.State == Phase.Ready, $"keyboard input (move {moved}, pause {paused}, reset {run.State})");
                Require(run.State == Phase.Ready && player.BuildId != "development", "build and startup");
                CheckUpdates();
                player.Advance(Vector2.right, 0.1f);
                Require(run.State == Phase.Running && run.Position.x > Course.Start.x, "movement");
                run.Pause();
                Vector2 atPause = run.Position;
                player.Advance(Vector2.up, 1);
                Require(run.Position == atPause && run.State == Phase.Paused, "pause");
                run.Pause();
                for (int frame = 0; frame < 720 && run.State == Phase.Running; frame++)
                    player.Advance(Course.Gates[run.Passed] - run.Position, 1f / 60f);
                Require(run.State == Phase.Finished && run.Passed == 3, "finish");
                run.Reset();
                Require(run.State == Phase.Ready && run.Passed == 0 && run.Elapsed == 0, "restart");
                player.Advance(Vector2.down, Course.Limit + 1);
                Require(run.State == Phase.Expired, "timeout");
                run.Reset();
                string testPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".txt");
                try
                {
                    TrialPlayer.SaveRecord(testPath, 6.9f);
                    TrialPlayer.SaveRecord(testPath, 5.2f);
                    Require(Mathf.Approximately(TrialPlayer.LoadRecord(testPath), 5.2f), "record round trip");
                }
                finally { if (File.Exists(testPath)) File.Delete(testPath); }
            }
            catch (Exception ex) { Debug.LogException(ex); failed = true; }
            yield return null;
            if (!failed) Debug.Log("TM_SMOKE_PASS " + GetComponent<TrialPlayer>().BuildId);
            Application.Quit(failed ? 1 : 0);
        }

        static void CheckUpdates()
        {
            const string sha = "0123456789abcdef0123456789abcdef01234567";
            string hash = new string('A',64);
            string json = "{\"version\":\"v1.2.3\",\"commit\":\"" + sha + "\",\"sourceTime\":12,\"patchFrom\":\"old\"," +
                "\"fullName\":\"IronLegacy-Win64-v1.2.3.zip\",\"fullHash\":\"" + hash +
                "\",\"patchHash\":\"" + hash + "\",\"inventoryHash\":\"" + hash + "\"}";
            Require(UpdateNotice.Message(json.Replace(hash,""), "old","other", 11) == null, "missing hashes");
            Require(UpdateNotice.Message(json.Replace("IronLegacy-Win64-","../"), "old","other", 11) == null, "bad asset path");
            Require(UpdateNotice.Message(json, "old", "other", 11)?.Contains("small patch") == true, "patch notice");
            Require(UpdateNotice.Message(json, "older", "other", 11)?.Contains("full game") == true, "full update");
            Require(UpdateNotice.Message(json, "old", sha, 10) == null, "identical commit");
            Require(UpdateNotice.Message(json, "old", "other", 14) == null, "no downgrade");
            Require(UpdateNotice.Message(null, "old", "other", 11) == null, "offline");
            Require(UpdateNotice.Message("{}", "old", "other", 11) == null, "invalid manifest");
        }

        static void Require(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("Smoke check failed at " + label);
        }
    }
}
