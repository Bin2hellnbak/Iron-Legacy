using System;
using System.Linq;
using System.Speech.Recognition;
using System.Text;

// The game owns stdin. No open port, saved recordings or transcript files.
static class VoiceHost
{
    static SpeechRecognitionEngine engine;
    static Grammar wakeOnly, commandsGrammar, dictation;
    static void Gate(bool wake)
    {
        wakeOnly.Enabled = wake;
        commandsGrammar.Enabled = dictation.Enabled = !wake;
    }
    static volatile string capture;
    static readonly System.Threading.ManualResetEvent stopped = new System.Threading.ManualResetEvent(true);
    static readonly object gate = new object();

    internal static void Send(string line)
    {
        lock (gate) Console.WriteLine(line.Replace('\n',' ').Replace('\r',' '));
    }

    static SpeechRecognitionEngine Create()
    {
        var installed = SpeechRecognitionEngine.InstalledRecognizers()
            .First(r => r.Culture.TwoLetterISOLanguageName == "en");
        var recognizer = new SpeechRecognitionEngine(installed);
        var commands = new Choices("stop", "cancel", "land", "take off", "hover", "suit up",
            "open visor", "close visor", "mark here", "set waypoint", "clear waypoint",
            "hello", "voice check", "status", "help", "where am I", "how high am I", "how fast am I");
        var route = new GrammarBuilder { Culture = installed.Culture };
        route.Append(new Choices("fly me to", "fly to", "take me to", "mark", "set a waypoint to"));
        route.Append(new Choices("the nearest player", "the nearest pad", "the waypoint", "my waypoint",
            "home", "spawn", "the gantry", "the marina", "meridian", "tideway", "pad one",
            "pad two", "pad three", "pad four"));
        commands.Add(route);
        var grammar = new GrammarBuilder { Culture = installed.Culture };
        grammar.Append("Jarvis", 0, 1);
        grammar.Append(commands);
        var word = new GrammarBuilder { Culture = installed.Culture };
        word.Append("Jarvis");
        word.Append(commands, 0, 1);
        recognizer.LoadGrammar(wakeOnly = new Grammar(word));
        recognizer.LoadGrammar(commandsGrammar = new Grammar(grammar));
        recognizer.LoadGrammar(dictation = new DictationGrammar());
        Gate(false);
        // Send a coarse level meter only. Samples stay in Windows Speech.
        var meter = System.Diagnostics.Stopwatch.StartNew();
        recognizer.AudioLevelUpdated += (sender, e) => {
            string id = capture;
            if (wakeOnly.Enabled || id == null || meter.ElapsedMilliseconds < 80) return;
            meter.Restart();
            Send("level " + id + " " + e.AudioLevel);
        };
        recognizer.SpeechRecognized += (sender, e) => {
            string id = capture;
            if (id != null && e.Result.Confidence >= (wakeOnly.Enabled ? .68f : .53f))
                Send("heard " + id + " " + e.Result.Text);
        };
        recognizer.RecognizeCompleted += (sender, e) => {
            stopped.Set();
            if (e.Error != null && capture != null) Send("error Check your microphone and Windows speech settings.");
        };
        return recognizer;
    }

    static void Stop(bool finish)
    {
        if (!finish) capture = null;
        if (engine == null) return;
        if (finish) engine.RecognizeAsyncStop();
        else engine.RecognizeAsyncCancel();
        if (!stopped.WaitOne(1800)) throw new TimeoutException();
        engine.SetInputToNull();
        if (finish && capture != null) Send("ended " + capture);
        capture = null;
    }

    static int Main(string[] args)
    {
        Console.InputEncoding = Console.OutputEncoding = new UTF8Encoding(false);
        if (args.Length == 1 && args[0] == "--test")
        {
            using (var check = Create())
            {
                var result = check.EmulateRecognize("Jarvis fly me to the nearest player");
                if (result == null || !result.Text.Equals("Jarvis fly me to the nearest player", StringComparison.OrdinalIgnoreCase)) return 1;
                Send(result.Text);
                result = check.EmulateRecognize("Jarvis voice check");
                if (result == null || !result.Text.Equals("Jarvis voice check", StringComparison.OrdinalIgnoreCase)) return 1;
                Send(result.Text);
                Gate(true);
                if (check.EmulateRecognize("land") != null || check.EmulateRecognize("Jarvis") == null ||
                    check.EmulateRecognize("Jarvis status") == null) return 2;
                Gate(false);
                if (check.EmulateRecognize("status") == null) return 3;
                Send("Wake word and command gates passed");
                return 0;
            }
        }
        string line;
        while ((line = Console.ReadLine()) != null)
        {
            if (line == "install" || line.StartsWith("ask "))
            {
                LocalAnswers.Start(line);
                continue;
            }
            try
            {
                if (line.StartsWith("listen ") || line.StartsWith("wake "))
                {
                    if (engine == null) engine = Create();
                    Gate(line.StartsWith("wake "));
                    engine.SetInputToDefaultAudioDevice();
                    capture = line.Substring(line.IndexOf(' ') + 1);
                    stopped.Reset();
                    engine.RecognizeAsync(RecognizeMode.Multiple);
                    Send("ready " + capture);
                }
                else if (line == "finish" || line == "mute") Stop(line == "finish");
            }
            catch
            {
                capture = null;
                if (engine != null) engine.Dispose();
                engine = null;
                Send("error Check Windows microphone access and install English speech.");
            }
        }
        LocalAnswers.Close();
        if (engine != null) engine.Dispose();
        return 0;
    }
}
