// While you talk to Claude, turns down every other program that is making sound, then puts each one back where it was.
using System.Diagnostics;
using System.Runtime.InteropServices;
static class Duck
{
    const float LOW = .12f;                             // how much is left while you talk
    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IVolume { [PreserveSig] int Set(float v, nint c); [PreserveSig] int Get(out float v); }
    static readonly List<(IVolume v, uint pid, float was)> low = [];
    static string file; static readonly object gate = new();

    // if the widget was closed in the middle of listening, put the volumes back
    public static void Start(string home, Func<object> devices) { file = Path.Combine(home, "widget", "turned-down.txt"); if (!File.Exists(file)) return; try { var was = File.ReadAllLines(file).Select(x => x.Split(' ')).ToDictionary(x => x[0], x => float.Parse(x[1], System.Globalization.CultureInfo.InvariantCulture)); foreach (var (v, pid) in All((Ears.IDevices)devices())) if (was.TryGetValue(Key(pid), out float w) && v.Get(out float n) == 0 && n < w) v.Set(w, 0); File.Delete(file); } catch (Exception e) { Ears.Note("volumes: " + e.Message); } }
    static string Key(uint pid) { try { return Process.GetProcessById((int)pid).ProcessName.Replace(' ', '_'); } catch { return "?"; } }
    static IEnumerable<(IVolume, uint)> All(Ears.IDevices all, bool active = false)
    {
        if (all.Default(0, 1, out var d) != 0) yield break; var m = Ears.Open<Ears.IManager>(d); if (m == null || m.Sessions(out var l) != 0) yield break; l.Count(out int n);
        for (int i = 0; i < n; i++) if (l.Get(i, out var o) == 0 && o is Ears.ISession s && o is IVolume v && s.Pid(out uint p) >= 0 && p != 0 && (!active || s.State(out int st) >= 0 && st == 1)) yield return (v, p);
    }
    public static string Test(string home, object all) { file = Path.Combine(home, "widget", "turned-down.txt"); string See() => string.Join(" ", All((Ears.IDevices)all, true).Select(x => { x.Item1.Get(out float v); return Key(x.Item2) + "=" + v.ToString("0.00"); })); string a = See(); Down(all); string b = See(); Thread.Sleep(400); Up(); return $"before {a}\nwhile  {b}\nafter  {See()}\nfile left behind: {File.Exists(file)}"; }
    public static void Down(object all)
    {
        lock (gate) try
        {
            Up(); foreach (var (v, pid) in All((Ears.IDevices)all, true)) { if (Ears.IsClaudeCode(pid) || Key(pid).StartsWith("python")) continue; if (v.Get(out float was) == 0 && was > .02f) low.Add((v, pid, was)); }
            if (low.Count == 0) return; File.WriteAllLines(file, low.Select(x => Key(x.pid) + " " + x.was.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            for (int k = 1; k <= 5; k++) { foreach (var x in low) x.v.Set(x.was * (1 + (LOW - 1) * k / 5f), 0); Thread.Sleep(18); }
            Ears.Note("turned down " + string.Join(", ", low.Select(x => Key(x.pid)).Distinct()));
        } catch (Exception e) { Ears.Note("volumes: " + e.Message); }
    }
    public static void Up()
    {
        lock (gate) { if (low.Count == 0) return; for (int k = 1; k <= 6; k++) { foreach (var x in low) try { x.v.Set(x.was * (LOW + (1 - LOW) * k / 6f), 0); } catch { } Thread.Sleep(20); } low.Clear(); try { File.Delete(file); } catch { } }
    }
}
