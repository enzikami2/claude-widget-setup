// Asks Windows two things only: does Claude Code have the microphone open, and how loud is it.
// It never opens the microphone, and never hears or stores any sound.
using System.Diagnostics;
using System.Runtime.InteropServices;

static class Ears
{
    public const double SILENCE = 1.3;                  // seconds of quiet, after you have spoken, before it sends
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Devices { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IDevices { void a(); [PreserveSig] int Default(int flow, int role, out IDevice d); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IDevice { [PreserveSig] int Activate(ref Guid id, int ctx, nint p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IManager { void a(); void b(); [PreserveSig] int Sessions(out IList l); }
    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IList { [PreserveSig] int Count(out int n); [PreserveSig] int Get(int i, [MarshalAs(UnmanagedType.IUnknown)] out object s); }
    [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface ISession { [PreserveSig] int State(out int s); void b(); void c(); void d(); void e(); void f(); void g(); void h(); void i(); void j(); void k(); [PreserveSig] int Pid(out uint p); }
    [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMeter { [PreserveSig] int Peak(out float p); }

    public static volatile bool Live, Proven, Send, Broken; public static volatile float Level, Spoken; static long since;
    public static double OpenFor => Live ? (Stopwatch.GetTimestamp() - Interlocked.Read(ref since)) / (double)Stopwatch.Frequency : 0;
    public static volatile bool Heard; public static volatile float Voice; public static long VoiceAt = -99999;     // from the voice detector in wake/hear.py
    static string log = ""; 
    public static void Note(string t) { try { if (new FileInfo(log) is { Exists: true, Length: > 60000 }) File.Delete(log); File.AppendAllText(log, $"{DateTime.Now:HH:mm:ss.f} {t}\n"); } catch { } }

    // the command-line Claude Code, not the Claude desktop app, which has the same file name
    public static bool IsClaudeCode(uint pid)
    {
        bool k;
        try { k = Process.GetProcessById((int)pid).MainModule.FileName.EndsWith(@"\.local\bin\claude.exe", StringComparison.OrdinalIgnoreCase); } catch { k = false; }
        return k;
    }

    public static void Start(string home)
    {
        log = Path.Combine(home, "widget", "ears.log");
        new Thread(() => { while (true) { try { Listen(); } catch (Exception e) { Note("trouble: " + e.Message); Thread.Sleep(3000); } } }) { IsBackground = true }.Start();
    }

    internal static T Open<T>(IDevice d) where T : class { var id = typeof(T).GUID; return d.Activate(ref id, 23, 0, out var o) == 0 ? (T)o : null; }

    static void Listen()
    {
        try { Turn.You = Math.Min(.55f, float.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(log), "you.txt")), System.Globalization.CultureInfo.InvariantCulture)); } catch { } var all = (IDevices)new Devices(); Duck.Start(Path.GetDirectoryName(Path.GetDirectoryName(log)), () => all); IMeter meter = null; double look = -1; var clock = Stopwatch.StartNew(); var turn = new Turn(); int seen = -1, tries = 0;
        while (true)
        {
            double now = clock.Elapsed.TotalSeconds;
            if (now - look > .25)
            {
                look = now; bool live = false; IDevice hit = null; int total = 0;
                foreach (int role in new[] { 0, 2 })
                {
                    if (all.Default(1, role, out var d) != 0) continue;
                    var m = Open<IManager>(d); if (m == null || m.Sessions(out var l) != 0) continue; l.Count(out int n); total += n;
                    for (int i = 0; i < n && !live; i++) if (l.Get(i, out var o) == 0 && o is ISession s && s.State(out int st) >= 0 && st == 1 && s.Pid(out uint p) >= 0 && IsClaudeCode(p)) { live = true; hit = d; }
                    if (live) break;
                }
                if (seen < 0) { seen = total; Note($"ready, {total} programs have used the microphone"); }
                if (live != Live) { Note(live ? "microphone open" : "microphone closed"); meter = live ? Open<IMeter>(hit) : null; turn = new Turn(); if (live) Proven = true; Name.Talk(live); if (live) Duck.Down(all); else Duck.Up(); Broken = false; tries = 0; Spoken = 0; Interlocked.Exchange(ref since, Stopwatch.GetTimestamp()); Live = live; Level = 0; }
            }
            if (Live && meter != null)
            {
                meter.Peak(out float p); Level = p; bool sure = Environment.TickCount64 - VoiceAt < 600; bool full = turn.Hear(p, now, sure ? Voice : -1); Spoken = (float)turn.Spoke; Heard = turn.Any >= .12;
                if (full) { Note($"sending: loudest {turn.Top:0.000}, room {turn.Room:0.000}, limit {turn.Limit:0.000}, spoke {turn.Spoke:0.0}s{(sure ? $", by voice, near {turn.Near:0.00}, softly {turn.Soft:0.0}s" : "")}"); if (sure) { Turn.You = Math.Clamp(Turn.You + (turn.Top - Turn.You) * .15f, .3f, .55f); try { File.WriteAllText(Path.Combine(Path.GetDirectoryName(log), "you.txt"), Turn.You.ToString(System.Globalization.CultureInfo.InvariantCulture)); } catch { } } Send = true; }
                if (turn.SentAt > 0 && now - turn.SentAt > 4 && !Broken) { if (++tries < 3) { Note("still open, trying again"); turn.SentAt = now; Send = true; } else { Broken = true; Note("gave up for this message only"); } }
            }
            Thread.Sleep(Live ? 25 : 60);
        }
    }

    // One turn of talking: learns the quiet level of the room, waits for a voice, then for silence.
    public class Turn
    {
        public float Room = .01f, Top; public static volatile bool Asked; public double Spoke, Soft, SentAt, Any; double anyAt = -1; const double PATIENT = 3.5; double last = -1, voice = -1, strong = -1; float soft;
        // a voice much quieter than the person at this PC is the television, or somebody across the room
        public static float You = .55f; public float Near => Math.Max(Top * .35f, You * .30f);
        public float Limit => Math.Max(.015f, Math.Max(Room * 3, Top * .10f));
        public bool Hear(float p, double now, float talk = -1)          // talk: how likely it is a voice, or -1 to go by loudness
        {
            double dt = last < 0 ? 0 : Math.Min(.1, now - last); last = now;
            soft = Math.Max(p, soft * (float)Math.Exp(-dt * 12));
            Room = p < Room ? Room + (p - Room) * .2f : Math.Min(.05f, Room + (float)dt * .002f); Top = Math.Max(Top, p);
            if (talk >= 0 ? talk > .5f && soft > Near : soft > Limit) { Spoke += dt; voice = strong = now; }
            // a quieter voice may be the end of their sentence, or the television: wait for it, but only for so long
            else if (talk > .5f && soft > Math.Max(.03f, Room * 2) && strong >= 0 && now - strong < PATIENT) { voice = now; Soft += dt; }
            // just after a question, a short soft "yes" is an answer too
            if (talk > .5f && soft > Math.Max(.03f, Room * 2)) { Any += dt; anyAt = now; }
            if (Asked && SentAt == 0 && Spoke < .35 && Any >= .12 && now - anyAt >= SILENCE) { SentAt = now; return true; }
            if (SentAt > 0 || Spoke < .35 || now - voice < SILENCE) return false;
            SentAt = now; return true;
        }
    }

    public static string DuckTest(string home) { log = Path.Combine(home, "widget", "test.log"); return Duck.Test(home, new Devices()); }
    public static string Check()
    {
        var r = new Random(3); var o = new List<string>();
        void Try(string name, Func<double, float> level, double secs) { var t = new Turn(); double at = -1; for (double s = 0; s < secs; s += .025) if (t.Hear(level(s), s)) { at = s; break; } o.Add($"{name}: {(at < 0 ? "never sent" : $"sent at {at:0.0}s")}"); }
        float Quiet(float k) => k * (.5f + r.NextSingle()); float Voice(double s, float k) => k * (.35f + .65f * (float)Math.Abs(Math.Sin(s * 9)));
        Try("silence only, 20s", s => Quiet(.006f), 20);
        Try("talk 1-4s", s => s is > 1 and < 4 ? Voice(s, .3f) : Quiet(.006f), 12);
        Try("talk 1-3s, think 1.3s, talk to 7s", s => s is > 1 and < 3 or > 4.3 and < 7 ? Voice(s, .3f) : Quiet(.006f), 14);
        Try("quiet speaker, noisy fan, 1-4s", s => s is > 1 and < 4 ? Voice(s, .12f) : Quiet(.02f), 12);
        Try("one bump of the desk at 2s", s => s is > 2 and < 2.1 ? .8f : Quiet(.006f), 15);
        void With(string name, Func<double, (float, float)> f, double secs) { var t = new Turn(); double at = -1; for (double s = 0; s < secs; s += .025) { var (l, v) = f(s); if (t.Hear(l, s, v)) { at = s; break; } } o.Add($"{name}: {(at < 0 ? $"never sent, counted {t.Spoke:0.0}s" : $"sent at {at:0.0}s")}"); }
        With("you 1-4s, television talking all along", s => s is > 1 and < 4 ? (Voice(s, .55f), .9f) : (Voice(s, .15f), .9f), 20);
        With("quiet you 1-2s, television all along", s => s is > 1 and < 2 ? (Voice(s, .30f), .9f) : (Voice(s, .10f), .9f), 20);
        With("you 1-2s, then softly to 5s (must be after 5)", s => s is > 1 and < 2 ? (Voice(s, .8f), .9f) : s is >= 2 and < 5 ? (Voice(s, .14f), .9f) : (Quiet(.015f), .05f), 20);
        With("loud, soft, loud, soft to 9s (must be after 9)", s => s is > 1 and < 9 ? (Voice(s, (int)(s / 2) % 2 == 0 ? .8f : .14f), .9f) : (Quiet(.015f), .05f), 20);
        Turn.Asked = true;
        With("asked: a soft quick yes at 2s", s => s is > 2 and < 2.3 ? (.12f, .9f) : (Quiet(.012f), .05f), 9);
        With("asked: nobody answers", s => (Quiet(.012f), .05f), 9);
        With("asked: only the television", s => (Voice(s, .15f), .9f), 9);
        With("asked: a longer answer 1-4s", s => s is > 1 and < 4 ? (Voice(s, .55f), .9f) : (Quiet(.012f), .05f), 9);
        Turn.Asked = false;
        With("only the television", s => (Voice(s, .15f), .9f), 20);
        With("you 1-4s, vacuum", s => s is > 1 and < 4 ? (Voice(s, .5f) + .2f, .9f) : (.25f * (.7f + .3f * r.NextSingle()), .05f), 20);
        return string.Join("\n", o);
    }
}
