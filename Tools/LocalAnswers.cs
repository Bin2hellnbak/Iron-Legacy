using System;
using System.IO;
using System.IO.Compression;
using System.Diagnostics;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

static class LocalAnswers
{
    static readonly string profile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        @"AppData\LocalLow\Iron Legacy\Iron Legacy\Assistant\qwen15-b13893");
    static readonly object gate = new object();
    static Process worker;
    static int busy;
    static bool closed;

    internal static void Close()
    {
        lock (gate)
        {
            closed = true;
            if (worker != null && !worker.HasExited) worker.Kill();
        }
    }

    internal static void Start(string line)
    {
        if (Interlocked.Exchange(ref busy, 1) != 0)
        {
            VoiceHost.Send("busy Please wait for the current request.");
            return;
        }
        Task.Run(() => {
            bool install = line == "install";
            try
            {
                Directory.CreateDirectory(profile);
                var engine = Asset("engine.zip", "https://github.com/ggml-org/llama.cpp/releases/download/b13893/llama-b13893-bin-win-cpu-x64.zip",
                    "a1370bbf70799f6469c7043873229d652dcae6a14424cc788b14fdc9bbb2e903", install);
                var model = Asset("assistant.gguf", "https://huggingface.co/Qwen/Qwen2.5-1.5B-Instruct-GGUF/resolve/91cad51170dc346986eccefdc2dd33a9da36ead9/qwen2.5-1.5b-instruct-q4_k_m.gguf",
                    "6a1a2eb6d15622bf3c96857206351ba97e1af16c30d7a74ee38970e434e9407e", install);
                if (install) VoiceHost.Send("installed");
                else VoiceHost.Send("answer " + Answer(engine, model, line.Substring(4)));
            }
            catch
            {
                VoiceHost.Send(install ? "failed Download failed. Check space and network, then retry."
                    : "failed Local AI unavailable. Check or repair the installation in Settings.");
            }
            finally { Interlocked.Exchange(ref busy, 0); }
        });
    }

    static bool Matches(string file, string hash)
    {
        if (!File.Exists(file)) return false;
        using (var reader = File.OpenRead(file))
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(reader)).Replace("-", "").ToLowerInvariant() == hash;
    }

    static string Asset(string name, string url, string hash, bool install)
    {
        string file = Path.Combine(profile, name);
        if (Matches(file, hash)) return file;
        if (!install) throw new InvalidDataException();
        string part = file + "." + Guid.NewGuid().ToString("N");
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
        try
        {
            var request = WebRequest.CreateHttp(url);
            using (var response = request.GetResponse())
            using (var input = response.GetResponseStream())
            using (var output = new FileStream(part, FileMode.CreateNew, FileAccess.Write))
            {
                byte[] bytes = new byte[131072];
                int count, last = -1;
                while ((count = input.Read(bytes, 0, bytes.Length)) > 0)
                {
                    output.Write(bytes, 0, count);
                    int mb = (int)(output.Length / 1000000);
                    if (mb != last) VoiceHost.Send("progress " + name + "   " + mb + " MB");
                    last = mb;
                }
            }
            if (!Matches(part, hash)) throw new InvalidDataException();
            if (File.Exists(file)) File.Replace(part, file, null);
            else File.Move(part, file);
            return file;
        }
        finally { File.Delete(part); }
    }

    static string Answer(string engine, string model, string question)
    {
        string dir = Directory.CreateDirectory(Path.Combine(profile, Guid.NewGuid().ToString("N"))).FullName;
        const string exe = "llama-completion.exe";
        try
        {
            using (var archive = ZipFile.OpenRead(engine))
                foreach (var item in archive.Entries)
                    if (item.Name == exe || item.Name.EndsWith(".dll"))
                        item.ExtractToFile(Path.Combine(dir, item.Name));
            var start = new ProcessStartInfo(Path.Combine(dir, exe),
                "-m \"" + model + "\" --offline -cnv -st --no-display-prompt --no-warmup --simple-io " +
                "-n 110 -t 4 -c 2048 -sys \"You are Jarvis, a game copilot. Answer in two short plain sentences. " +
                "You cannot take actions or access live data. Admit uncertainty.\"")
            {
                WorkingDirectory = dir, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden,
                UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardInput = true,
                RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8
            };
            using (var process = new Process { StartInfo = start })
            {
                lock (gate)
                {
                    if (closed) throw new OperationCanceledException();
                    process.Start();
                    worker = process;
                }
                try
                {
                    process.BeginErrorReadLine();
                    var output = process.StandardOutput.ReadToEndAsync();
                    var bytes = Encoding.UTF8.GetBytes(question.Replace("<|", "") + "\n");
                    process.StandardInput.BaseStream.Write(bytes, 0, bytes.Length);
                    process.StandardInput.Close();
                    if (!process.WaitForExit(75000) || process.ExitCode != 0) throw new IOException();
                    string reply = output.Result.Replace("[end of text]", "").Trim(' ', '\r', '\n', '>');
                    if (reply.Length == 0) throw new InvalidDataException();
                    return reply.Substring(0, Math.Min(reply.Length, 420));
                }
                finally
                {
                    lock (gate)
                    {
                        if (!process.HasExited) process.Kill();
                        worker = null;
                    }
                }
            }
        }
        finally { Directory.Delete(dir, true); }
    }
}
