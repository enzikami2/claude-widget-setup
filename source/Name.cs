// "Hey, Claude": runs the small offline listener next door (wake/hear.py, Whisper) and passes on its wake-ups.
using System.Diagnostics;
static class Name
{
    public const double SURE = .30;                 // how sure Whisper must be, 0 to 1. Higher: fewer false alarms, more misses
    public static volatile bool On, Ready, Woke;
    // practice: for a few minutes, write down what it hears and do not wake
    static bool Practice { get { var f = new FileInfo(Path.Combine(home, "wake", "practice.txt")); return f.Exists && DateTime.UtcNow - f.LastWriteTimeUtc < TimeSpan.FromMinutes(5); } }
    static string home; static Process p;
    static string Switch => Path.Combine(home, "wake", "on.txt");
    public static void Start(string h) { home = h; On = File.Exists(Switch); new Thread(Keep) { IsBackground = true }.Start(); AppDomain.CurrentDomain.ProcessExit += (_, _) => Stop(); }
    public static void Flip() { On = !On; try { if (On) File.WriteAllText(Switch, "on"); else File.Delete(Switch); } catch { } if (!On) Stop(); }
    public static void Talk(bool on) { try { if (Ready) { p.StandardInput.WriteLine(on ? "talk on" : "talk off"); p.StandardInput.Flush(); } } catch { } }
    static void Stop() { Ready = false; try { p?.StandardInput.Close(); } catch { } try { p?.Kill(true); } catch { } }
    static void Keep()
    {
        while (true)
        {
            if (!On) { Thread.Sleep(300); continue; }
            try
            {
                p = Process.Start(new ProcessStartInfo(Path.Combine(home, ".venv", "Scripts", "python.exe"), "-u \"" + Path.Combine(home, "wake", "hear.py") + "\"") { RedirectStandardOutput = true, RedirectStandardInput = true, UseShellExecute = false, CreateNoWindow = true });
                if (!On) Stop();
                while (p.StandardOutput.ReadLine() is { } l)
                {
                    if (l == "ready") Ready = true;
                    else if (l.StartsWith("wake ")) { double c = double.Parse(l[5..], System.Globalization.CultureInfo.InvariantCulture); Ears.Note($"heard its name, {c:0.00} sure"); if (c >= SURE && !Practice) Woke = true; }
                    else if (l.StartsWith("voice ")) { Ears.Voice = float.Parse(l[6..], System.Globalization.CultureInfo.InvariantCulture); Ears.VoiceAt = Environment.TickCount64; }
                    else if (l.StartsWith("heard ") || l.StartsWith("unsure ") || l.StartsWith("problem ") || l.StartsWith("level ")) { if (Practice) Ears.Note("practice: " + l); }
                    else Ears.Note("name listener: " + l);
                }
            }
            catch (Exception e) { Ears.Note("name listener: " + e.Message); }
            Ready = false; if (On) Thread.Sleep(4000);      // microphone unplugged or changed: try again shortly
        }
    }
}
