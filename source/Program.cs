// Claude as a floating desktop widget: see-through, always on top, no box.
// It reads ../state.json, which the voice scripts write. It sends nothing anywhere.
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

unsafe static class W
{
    // ---- Windows ----
    [StructLayout(LayoutKind.Sequential)] struct WC { public uint size, style; public nint proc; public int a, b; public nint inst, icon, cursor, brush, menu, name, small; }
    [StructLayout(LayoutKind.Sequential)] struct P { public int x, y; }
    [StructLayout(LayoutKind.Sequential)] struct RC { public int l, t, r, b; }
    [StructLayout(LayoutKind.Sequential)] struct MSG { public nint h; public uint m; public nint w, l; public uint t; public P p; public uint x; }
    [StructLayout(LayoutKind.Sequential)] struct BB { public uint flags; public int enable; public nint rgn; public int max; }
    [StructLayout(LayoutKind.Sequential)] struct MI { public uint size; public RC mon, work; public uint flags; }
    [StructLayout(LayoutKind.Sequential)] struct PFD { public ushort size, ver; public uint flags; public byte type, color, r, rs, g, gs, b, bs, alpha, ash, acc, ar, ag, ab, aa, depth, stencil, aux, layer, res; public uint lm, vm, dm; }
    delegate nint Proc(nint h, uint m, nint w, nint l);
    const string U = "user32", G = "gdi32", O = "opengl32";
    [DllImport(U)] static extern ushort RegisterClassExW(ref WC c);
    [DllImport(U, CharSet = CharSet.Unicode)] static extern nint CreateWindowExW(uint ex, string c, string t, uint s, int x, int y, int w, int h, nint p, nint m, nint i, nint z);
    [DllImport(U)] static extern nint DefWindowProcW(nint h, uint m, nint w, nint l);
    [DllImport(U)] static extern bool PeekMessageW(out MSG m, nint h, uint a, uint b, uint r);
    [DllImport(U)] static extern nint DispatchMessageW(ref MSG m);
    [DllImport(U)] static extern bool ShowWindow(nint h, int c);
    [DllImport(U)] static extern bool SetWindowPos(nint h, nint a, int x, int y, int w, int g, uint f);
    [DllImport(U)] static extern nint GetWindowLongPtrW(nint h, int i);
    [DllImport(U)] static extern nint SetWindowLongPtrW(nint h, int i, nint v);
    [DllImport(U)] static extern bool SetLayeredWindowAttributes(nint h, uint k, byte a, uint f);
    [DllImport(U)] static extern bool GetCursorPos(out P p);
    [DllImport(U)] static extern nint SetCapture(nint h);
    [DllImport(U)] static extern bool ReleaseCapture();
    [DllImport(U)] static extern nint GetDC(nint h);
    [DllImport(U)] static extern uint GetDpiForWindow(nint h);
    [DllImport(U)] static extern bool SetProcessDpiAwarenessContext(nint c);
    [DllImport(U)] static extern nint LoadCursorW(nint i, nint n);
    [DllImport(U)] static extern nint MonitorFromPoint(P p, uint f);
    [DllImport(U)] static extern bool GetMonitorInfoW(nint m, ref MI i);
    [DllImport(U)] static extern nint CreatePopupMenu();
    [DllImport(U, CharSet = CharSet.Unicode)] static extern bool AppendMenuW(nint m, uint f, nint id, string t);
    [DllImport(U)] static extern int TrackPopupMenu(nint m, uint f, int x, int y, int r, nint h, nint z);
    [DllImport(U)] static extern bool DestroyMenu(nint m);
    [DllImport(U)] static extern bool SetForegroundWindow(nint h);
    [DllImport(U)] static extern nint GetForegroundWindow();
    [DllImport(U)] static extern bool IsWindow(nint h);
    [DllImport(U)] static extern bool IsIconic(nint h);
    [DllImport(U)] static extern void keybd_event(byte k, byte s, uint f, nint x);
    [DllImport("dwmapi")] static extern int DwmEnableBlurBehindWindow(nint h, ref BB b);
    [DllImport("winmm")] static extern uint timeBeginPeriod(uint p);
    [DllImport(G)] static extern nint CreateRectRgn(int a, int b, int c, int d);
    [DllImport(G)] static extern int ChoosePixelFormat(nint d, ref PFD p);
    [DllImport(G)] static extern bool SetPixelFormat(nint d, int f, ref PFD p);
    [DllImport(G)] static extern bool SwapBuffers(nint d);
    // ---- OpenGL ----
    [DllImport(O)] static extern nint wglCreateContext(nint d);
    [DllImport(O)] static extern bool wglMakeCurrent(nint d, nint c);
    [DllImport(O)] static extern nint wglGetProcAddress([MarshalAs(UnmanagedType.LPStr)] string n);
    [DllImport(O)] static extern void glViewport(int x, int y, int w, int h);
    [DllImport(O)] static extern void glClearColor(float r, float g, float b, float a);
    [DllImport(O)] static extern void glClear(uint m);
    [DllImport(O)] static extern void glEnable(uint c);
    [DllImport(O)] static extern void glBlendFunc(uint a, uint b);
    [DllImport(O)] static extern void glDrawArrays(uint m, int f, int c);
    static delegate* unmanaged<uint, uint> createShader; static delegate* unmanaged<uint, int, byte**, int*, void> shaderSource;
    static delegate* unmanaged<uint, void> compileShader, linkProgram, useProgram, bindVao, enableAttrib;
    static delegate* unmanaged<uint, uint, int*, void> getShaderiv; static delegate* unmanaged<uint, int, int*, byte*, void> shaderLog;
    static delegate* unmanaged<uint> createProgram; static delegate* unmanaged<uint, uint, void> attach, bindBuffer;
    static delegate* unmanaged<int, uint*, void> genVao, genBuffers; static delegate* unmanaged<uint, nint, void*, uint, void> bufferData;
    static delegate* unmanaged<uint, int, uint, byte, int, nint, void> attribPointer; static delegate* unmanaged<uint, byte*, int> uniformLoc;
    static delegate* unmanaged<int, float, void> u1; static delegate* unmanaged<int, float, float, void> u2; static delegate* unmanaged<int, int, float*, void> u1v, u2v;
    static nint F(string n) { var p = wglGetProcAddress(n); if (p == 0) throw new Exception("missing " + n); return p; }

    const int N = 12, DOTS = 16000;
    const string COMMON = """
#version 330
uniform float half_,hear;uniform vec2 tilt;uniform float T,think,loud,twist,R,spin,gone;uniform vec2 ray[12];uniform float hist[32];
float wave(float r){float x=clamp(r*20.,0.,30.);int i=int(x);return mix(hist[i],hist[i+1],fract(x));}

""";
    const string VQ = "#version 330\nvoid main(){vec2 q=vec2(gl_VertexID==1?3.:-1.,gl_VertexID==2?3.:-1.);gl_Position=vec4(q,0,1);}";
    const string FQ = COMMON + """
out vec4 o;
uniform float ear,drop,ink,kick,steps,prog,progOn,starN,birth;uniform vec2 star[24];
float hash(vec2 p){p=fract(p*vec2(123.34,456.21));p+=dot(p,p+45.32);return fract(p.x*p.y);}
float noise(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+vec2(1,1)),f.x),f.y);}
float fbm(vec2 p){float v=0.,a=.5;for(int i=0;i<4;i++){v+=a*noise(p);p=mat2(1.6,1.2,-1.2,1.6)*p;a*=.5;}return v;}
float burst(vec2 p,float w){
  float r=length(p),a=twist*r*r;p=mat2(cos(a),sin(a),-sin(a),cos(a))*p;float d=1e3;
  for(int i=0;i<12;i++){vec2 k=vec2(cos(ray[i].x),sin(ray[i].x));float L=ray[i].y,t=clamp(dot(p,k),0.,L);
    float bend=.05*sin(T*.7+float(i)*2.4+t*3.)*t;
    float e=length(p-k*t-vec2(-k.y,k.x)*bend)-w*(.55+.5*t/L)*(1.-.35*smoothstep(.88,1.,t/L));
    float h=clamp(.5+.5*(d-e)/.05,0.,1.);d=mix(d,e,h)-.05*h*(1.-h);}
  return d;}
const float SHADE=.50;                      // 0 none, 1 solid
float line(float x,float w){float px=1./R;return smoothstep(w+px,w-px*.3,abs(x));}
float seg(float a,float s,float l){return step(mod(a-s,6.2832),l);}
void main(){
  vec2 p=(gl_FragCoord.xy-half_)/R;float far=length(p);
  if(far>1.74){o=vec4(0);return;}
  vec3 c=vec3(0);float solid=0.;
  for(int l=0;l<4;l++){float z=float(l)/3.;vec2 pp=p*(1.12-.12*z)-tilt*(z-.5)*.34;
    float d=burst(pp,.044+.012*z+.016*wave(length(pp)));
    float edge=smoothstep(.014,0.,abs(d)),fill=smoothstep(.006,-.008,d),rim=exp(min(d,0.)*52.);
    vec3 col=mix(mix(vec3(.62,.20,.12),vec3(1.,.56,.36),z),mix(vec3(.10,.30,.55),vec3(.45,.82,1.),z),hear);
    c+=col*(fill*(.05+.10*z+rim*(.10+.26*z))+edge*(.12+.42*z*z));solid=max(solid,fill*(.25+.35*z));
    if(l==3){c+=mix(vec3(.95,.36,.18),vec3(.20,.55,.95),hear)*exp(-max(d,0.)*8.)*(.15+.34*loud+.06*think)*smoothstep(1.7,1.1,far);
      c+=vec3(1.,.80,.62)*exp(-dot(pp,pp)*34.)*(.34+.6*loud);}}
  float a=atan(p.y,p.x),px=1./R;
  // ink: it curls outward from the heart, wider while there is work to do
  float sw=T*.05+twist*.35*far;vec2 ip=mat2(cos(sw),sin(sw),-sin(sw),cos(sw))*p;
  vec2 wq=vec2(fbm(ip*1.7+T*.05),fbm(ip*1.7+7.3-T*.04));float f=fbm(ip*2.1+wq*2.4-normalize(p+1e-4)*T*.05);
  float reach=.95+.45*ink;float cloud=smoothstep(reach+.30,reach-.75,far+(f-.5)*1.5);
  float curl=smoothstep(.10,.0,abs(f-.5))*cloud;
  vec3 inkc=mix(vec3(.020,.030,.085),vec3(.13,.20,.46),curl*(.35+.65*ink));
  // one star for every reply finished today, joined up in order
  vec3 sky=vec3(0);
  for(int i=0;i<24;i++){if(float(i)>=starN)break;vec2 q=p-star[i];float d=length(q),nu=float(i)>starN-1.5?birth:0.;
    float tw=.75+.25*sin(T*(1.1+.13*float(i))+float(i)*4.);
    sky+=vec3(.80,.92,1.)*(1.5*smoothstep(2.6/R+.028+.03*nu,0.,d)*tw+(.28+.7*nu)*exp(-d*mix(20.,7.,nu)));
    if(i>0){vec2 b=star[i-1]-star[i];float h=clamp(dot(q,b)/dot(b,b),0.,1.);sky+=vec3(.45,.68,.9)*line(length(q-b*h),.003)*.60;}}
  c+=sky*(1.-solid);
  // your message: a drop falls in, and rings run outward
  if(drop<3.){float ft=drop/.55;
    if(ft<1.){vec2 q=p-vec2(0,1.55*(1.-ft*ft));q.x/=1.-.45*smoothstep(-.02,.20,q.y);float d=length(q*vec2(1,q.y>0.?.55:1.))-.095;
      c=mix(c,vec3(.10,.17,.42),smoothstep(.012,-.012,d));c+=vec3(.55,.75,1.)*(smoothstep(.02,0.,abs(d))*.8+exp(-max(d,0.)*16.)*.25)+smoothstep(.03,0.,length(q-vec2(-.025,.02)))*.8;}
    else{float e=drop-.55;for(int j=0;j<3;j++){float rr=(e-float(j)*.16)*1.15;if(rr>0.)c+=vec3(.50,.74,1.)*line(far-rr,.006)*exp(-e*1.5)*(.9-.25*float(j))*smoothstep(1.65,1.2,rr);}}}
  // listening: rings gather inward
  if(hear>.01)for(int j=0;j<3;j++){float u=fract(T*.45+float(j)/3.);c+=vec3(.45,.82,1.)*line(far-mix(1.25,.12,u),.006)*hear*sin(u*3.14159)*.8;}
  // the voice ring: newest sound at the top, running down both sides
  float up=abs(mod(a-1.5708+3.14159,6.28318)-3.14159)/3.14159*30.;int k=int(min(up,30.));float v=mix(hist[k],hist[k+1],fract(up));
  float cell=a/6.28318*180.,id=floor(cell),bar=smoothstep(.30,.18,abs(fract(cell)-.5));
  float h=.007+v*.10*(.45+.55*abs(sin(id*2.3+T*3.)));
  c+=vec3(.93,.58,.44)*bar*smoothstep(px,-px,abs(far-1.26)-h)*(.35+.6*min(1.,loud+think*.2));
  // the microphone is on and listening for its name
  {vec2 q=p-vec2(0,-1.37);float d=length(q),b=.75+.25*sin(T*2.);c=mix(c,vec3(0),ear*smoothstep(.085,.06,d));c+=vec3(.35,.80,1.)*ear*b*(smoothstep(.042+px,.042-px,d)+.35*exp(-d*22.));}
  // cold glass
  vec2 g=p+tilt*.05;float gr=length(g),ga=atan(g.y,g.x)+spin;vec3 blue=vec3(.63,.86,.95);
  float arcs=max(max(seg(ga,.1,1.05),seg(ga,1.5,.35)),max(seg(ga,2.5,1.1),seg(ga,4.4,1.2)));
  c+=blue*(line(gr-1.45,.012)*arcs*.38+line(gr-1.49,.003)*(seg(ga,.1,1.05)+seg(ga,2.5,1.1))*.8);
  float glass=line(gr-1.45,.012)*arcs*.35;
  // one bead for every step finished on this job; the newest flares
  float cw=mod(1.5708-a,6.28318)/6.28318*48.,bi=floor(cw);vec2 bc=vec2((fract(cw)-.5)*6.28318*1.37/48.,far-1.37);
  float bead=smoothstep(.030+px,.030-px,length(bc)),n48=mod(steps-1.,48.)+1.;
  c+=vec3(1.,.62,.42)*bead*think*(bi<n48&&steps>0.?1.+kick*(bi==n48-1.?1.5:0.):.13);
  // real progress, when a job knows how far along it is
  c+=blue*line(far-1.58,.006)*progOn*.28;
  if(mod(1.5708-a,6.28318)<prog*6.28318)c+=vec3(1.,.66,.42)*(line(far-1.58,.016)+exp(-abs(far-1.58)*40.)*.25)*progOn;
  // not connected: all the color drains away. The blue dot keeps its own, because the microphone is still on
  float grey=gone*smoothstep(.07,.13,length(p-vec2(0,-1.37)));c=min(c,vec3(1));
  c=mix(c,vec3(.80,.86,.92)*dot(c,vec3(.40,.42,.18))*.80,grey);inkc=mix(inkc,vec3(dot(inkc,vec3(.33))),grey);float A=max(max(c.r,max(c.g,c.b)),max(solid,glass));
  // a soft round shade behind it all, so it reads over a busy desktop; it fades to nothing, so there is no box
  float round_=1.-smoothstep(.95,1.72,far),shade=SHADE*round_;float deep=cloud*(.22+.38*ink)*smoothstep(1.72,1.3,far);float all=1.-(1.-shade)*(1.-deep);
  vec3 back=vec3(.012,.035,.055)*shade*(1.-deep)+inkc*deep*1.6;
  o=vec4(c+(1.-A)*back,A+(1.-A)*all);
}
""";
    const string VD = COMMON + """
layout(location=0) in vec4 a;layout(location=1) in vec2 b;out float al;out float hot;out float cool;
void main(){int i=int(a.x);float t=fract(a.y+T*(.03+.05*b.x+.09*think)),L=ray[i].y,r=t*L*(1.18+.5*b.y),w=wave(r);
  float ang=ray[i].x+a.z*(.10+.42*smoothstep(.8,1.6,r/L)+.10*w)/(.35+r)*.5-twist*r*r;
  ang+=.10*sin(T*.8+r*5.+b.x*6.28)*smoothstep(.2,1.4,r);r+=w*.10*b.y;
  vec3 p=vec3(cos(ang)*r,sin(ang)*r,a.w*.24*(1.+r));p.xy+=tilt*p.z*1.1;float s=1./(1.-p.z*.35);vec2 q=p.xy*s;
  gl_Position=vec4(q*R/half_,0,1);gl_PointSize=max(1.4,(1.3+2.4*b.y*b.y*b.y+1.6*w)*s*R/230.);
  al=smoothstep(0.,.12,t)*smoothstep(1.,.55,t)*(.35+.65*b.x)*(.42+.75*w+.25*think)*mix(.35,1.,smoothstep(0.,.35,r))*smoothstep(1.72,1.4,length(q));
  cool=hear;hot=smoothstep(1.05,.1,r)+w*.5;}
""";
    const string FD = "#version 330\nin float al;in float hot;in float cool;uniform float gone;out vec4 o;void main(){float k=smoothstep(.5,.05,length(gl_PointCoord-.5))*al;vec3 c=mix(vec3(.95,.40,.24),vec3(1.,.83,.66),clamp(hot,0.,1.));c=mix(mix(c,c.bgr,cool),vec3(.80,.86,.92)*dot(c,vec3(.40,.42,.18))*.45,gone)*k;o=vec4(c,max(c.r,c.b));}";

    static uint Prog(string v, string f)
    {
        var p = createProgram();
        foreach (var (t, s) in new[] { (0x8B31u, v), (0x8B30u, f) })
        {
            var h = createShader(t); var b = Encoding.ASCII.GetBytes(s + "\0"); int ok;
            fixed (byte* q = b) { byte* z = q; shaderSource(h, 1, &z, null); }
            compileShader(h); getShaderiv(h, 0x8B81, &ok);
            if (ok == 0) { var log = new byte[2000]; int n; fixed (byte* q = log) shaderLog(h, 2000, &n, q); throw new Exception(Encoding.ASCII.GetString(log, 0, n)); }
            attach(p, h);
        }
        linkProgram(p); return p;
    }
    static int Loc(uint p, string n) { fixed (byte* b = Encoding.ASCII.GetBytes(n + "\0")) return uniformLoc(p, b); }

    // ---- the widget ----
    static readonly string Home = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", ".."));
    static readonly string Save = Path.Combine(Home, "widget", "place.json");
    static nint win; static double X, Y, VX, VY; static int size = 400; static bool held, quit, through; static P grab; static long grabbed;
    static RC Work() { var m = new MI { size = (uint)sizeof(MI) }; GetMonitorInfoW(MonitorFromPoint(new P { x = (int)X + size / 2, y = (int)Y + size / 2 }, 2), ref m); return m.work; }
    static void Resize(double k) { int s = Math.Clamp((int)(size * k), 160, 1100); X += (size - s) / 2.0; Y += (size - s) / 2.0; size = s; Place(); Remember(); }
    static void Place() => SetWindowPos(win, -1, (int)Math.Round(X), (int)Math.Round(Y), size, size, 0x10);
    static void Remember() { try { File.WriteAllText(Save, JsonSerializer.Serialize(new[] { X, Y, size })); } catch { } }

    // ---- click to talk: bring up Claude Code's window and press Space there, which starts or sends dictation ----
    static double hearFrom = -999, lastTap = -99, pressAt = -1; static nint target; static P down; static long downAt;
    // Hands a Space straight to Claude Code's own console, so its window can stay behind others, or minimized
    [StructLayout(LayoutKind.Sequential)] struct KEY { public ushort type, pad; public int down; public ushort repeat, vk, scan, ch; public uint ctrl; }
    [DllImport("kernel32", SetLastError = true)] static extern bool AttachConsole(uint pid);
    [DllImport("kernel32")] static extern bool FreeConsole();
    [DllImport("kernel32")] static extern bool SetConsoleCtrlHandler(nint h, bool add);
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] static extern nint CreateFileW(string n, uint a, uint s, nint z, uint d, uint f, nint t);
    [DllImport("kernel32", SetLastError = true)] static extern bool WriteConsoleInputW(nint h, KEY* k, uint n, out uint done);
    [DllImport("kernel32")] static extern bool CloseHandle(nint h);
    static bool Hand(string file = "claude.txt", ushort vk = 0x20, ushort scan = 0x39)
    {
        try
        {
            uint pid = uint.Parse(File.ReadAllText(Path.Combine(Home, file)));
            if (file == "claude.txt" && !Ears.IsClaudeCode(pid)) return false;              // that session has ended
            if (!AttachConsole(pid)) { Ears.Note("could not reach the console: " + Marshal.GetLastWin32Error()); return false; }
            SetConsoleCtrlHandler(0, true); bool ok = false; nint h = CreateFileW("CONIN$", 0xC0000000, 3, 0, 3, 0, 0);
            if (h != -1) { var k = stackalloc KEY[2]; for (int i = 0; i < 2; i++) k[i] = new KEY { type = 1, down = 1 - i, repeat = 1, vk = vk, scan = scan, ch = vk }; ok = WriteConsoleInputW(h, k, 2, out uint n) && n == 2; CloseHandle(h); }
            FreeConsole(); return ok;
        }
        catch { return false; }
    }
    [DllImport("winmm", CharSet = CharSet.Unicode)] static extern bool PlaySoundW(string f, nint m, uint flags);
    // Is Claude Code there to talk to, and is there an internet connection? Looked at once a second. If not, the widget turns grey
    static volatile bool Gone, Closed;
    static bool IsClosed() { try { return !Ears.IsClaudeCode(uint.Parse(File.ReadAllText(Path.Combine(Home, "claude.txt")))); } catch { return true; } }
    static void Watch()
    {
        dynamic net = null; try { net = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("DCB00C01-570F-4A9B-8D69-199FDBA5723B"))); } catch { }
        for (int misses = 0; ; Thread.Sleep(1000))
        {
            bool closed = IsClosed(), online = true; try { if (net != null) online = net.IsConnectedToInternet; } catch { }
            misses = closed || !online ? misses + 1 : 0; Closed = closed && misses > 1; bool gone = misses > 1;      // twice in a row, so one odd look doesn't flicker
            if (gone != Gone) { Gone = gone; Ears.Note(gone ? closed ? "not connected: Claude Code is closed" : "not connected: no internet" : "connected"); }
        }
    }
    static void Wake() { try { Process.Start(new ProcessStartInfo("wt.exe", $"-d \"{Path.GetDirectoryName(Home)}\" cmd /c \"{Path.Combine(Home, "open.cmd")}\"") { UseShellExecute = true }); } catch (Exception e) { Ears.Note("could not open Claude: " + e.Message); } }
    static double quietFrom;                                        // since when Claude has not been talking, so it never wakes itself
    static void Called()
    {
        if (mode == "talking" && Now - at < sound.Length / 40.0 + 1.2) quietFrom = Now + .3;
        if (!Name.Woke) return; Name.Woke = false;
        if (Hearing || Now < quietFrom || Now - lastTap < 2) return;
        try { if (!Ears.IsClaudeCode(uint.Parse(File.ReadAllText(Path.Combine(Home, "claude.txt"))))) { Ears.Note("Claude Code is not open"); return; } } catch { return; }
        PlaySoundW(Path.Combine(Home, "wake", "chime.wav"), 0, 0x20003); Tap();
    }
    // After Claude asks something: listen for a moment. Also keeps the voice quiet while you talk, and sends very short answers.
    const double WAIT = 4; static bool asked; static double nudgeAt = -1, flagAt = -9, overAt = -9;
    static string Over() { try { return File.ReadAllText(Path.Combine(Home, "over.txt")).Trim(); } catch { return ""; } }
    // Stop listening and throw away what was heard. Esc only while the microphone is open, so it can never interrupt Claude's work
    static void Drop() { asked = again = false; expectAt = pressAt = nudgeAt = -1; hearFrom = -999; Ears.Send = false; if (Ears.Live) Ears.Note(Hand("claude.txt", 0x1B, 1) ? "stopped by you, nothing sent" : "could not stop listening"); }
    static double expectAt = -1; static bool again;
    static void Say(string t)
    {
        try { var i = new System.Diagnostics.ProcessStartInfo(Path.Combine(Home, ".venv", "Scripts", "python.exe")) { CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Home }; i.ArgumentList.Add("speak.py"); i.ArgumentList.Add("say"); i.ArgumentList.Add(t); System.Diagnostics.Process.Start(i); } catch { }
    }
    static void Manners()
    {
        Ears.Turn.Asked = asked; bool open = Hearing || pressAt > 0; string flag = Path.Combine(Home, "listening.txt");
        if (open && Now - flagAt > .3) { flagAt = Now; try { File.WriteAllText(flag, "open"); } catch { } }
        if (!open && flagAt > 0) { flagAt = -9; try { File.Delete(flag); } catch { } }
        if (Now - overAt > .15)
        {
            overAt = Now;
            if (new FileInfo(Path.Combine(Home, "ask.txt")) is { Exists: true } q)
            {
                bool late = DateTime.UtcNow - q.LastWriteTimeUtc > TimeSpan.FromSeconds(5); try { q.Delete(); } catch { return; }
                if (!open && !late) { asked = true; Ears.Note("asked a question, listening"); Tap(); }
            }
        }
        // The microphone should be open by now. If it isn't, words were waiting in the terminal, and the Space was typed after them: take it back, try once more, then say so
        if (expectAt > 0 && Ears.Live) { expectAt = -1; again = false; }
        if (expectAt > 0 && Now > expectAt)
        {
            expectAt = -1; Hand("claude.txt", 0x08, 0x0E); Ears.Note("the microphone did not open");
            if (!again) { again = true; quiet = true; pressAt = Now + .4; }
            else { again = false; hearFrom = -999; if (!asked) Say("I can't listen yet. There are unsent words in the terminal. Send them or clear them, then call me again."); asked = false; }
        }
        // nobody answered: cancel, which sends nothing
        if (asked && Ears.Live && Ears.OpenFor > (Ears.Heard ? 9 : WAIT) && Ears.Spoken < .25f) { asked = false; hearFrom = -999; Ears.Note(Hand("claude.txt", 0x1B, 1) ? "no answer, stopped listening" : "could not stop listening"); }
        // Claude Code leaves answers under three words unsent. Enter, but only while Claude's turn is still over, so it can never land on a permission question
        if (nudgeAt > 0 && Now > nudgeAt) { nudgeAt = -1; if (!open && Over() != "") { Hand("claude.txt", 0x0D, 0x1C); Ears.Note("short answer, pressed Enter"); } }
    }
    static bool wasLive;
    // the truth from Windows once it has been seen to work; until then, or just after a click, trust the click
    static bool Hearing => Ears.Live && !Ears.Broken || Now - hearFrom < (Ears.Proven && !Ears.Broken ? 1.5 : 120);
    static void Auto()
    {
        if (Ears.Live != wasLive) { wasLive = Ears.Live; if (wasLive) try { File.WriteAllText(Path.Combine(Home, "now.txt"), "stop"); sound = []; } catch { } }
        if (!Ears.Send) return; Ears.Send = false; if (!Ears.Live || Ears.Broken) return;
        if (Hand()) { hearFrom = -999; asked = false; nudgeAt = Now + 2.6; Ears.Note("sent"); return; }
        try { target = (nint)long.Parse(File.ReadAllText(Path.Combine(Home, "terminal.txt"))); } catch { return; }
        if (!IsWindow(target)) { Ears.Note("Claude Code's window was not found"); return; }
        // you may be looking at another window while you talk: bring Claude Code up, send, then give you yours back
        var front = GetForegroundWindow(); if (front != target) { back = front; Raise(); } sendAt = Now + (front == target ? 0 : .2);
    }
    static nint back; static double sendAt = -1, backAt = -1;
    static void Raise()
    {
        if (IsIconic(target)) ShowWindow(target, 9);
        if (!SetForegroundWindow(target) || GetForegroundWindow() != target) { keybd_event(0xE8, 0, 0, 0); keybd_event(0xE8, 0, 2, 0); SetForegroundWindow(target); }
    }
    static void Finish()
    {
        if (backAt > 0 && Now > backAt) { backAt = -1; if (IsWindow(back) && GetForegroundWindow() == target) SetForegroundWindow(back); back = 0; }
        if (sendAt < 0 || Now < sendAt) return; sendAt = -1;
        if (!Ears.Live) { back = 0; return; }                       // you sent it yourself in the meantime
        if (GetForegroundWindow() != target) { Ears.Note("could not bring Claude Code to the front"); back = 0; return; }
        hearFrom = -999; keybd_event(0x20, 0x39, 0, 0); keybd_event(0x20, 0x39, 2, 0); Ears.Note(back != 0 ? "sent, from another window" : "sent"); if (back != 0) backAt = Now + .7;
    }
    static void Tap()
    {
        if (Now - lastTap < .5) return; lastTap = Now; if (IsClosed()) { Ears.Note("Claude Code is not open"); return; }
        try { target = (nint)long.Parse(File.ReadAllText(Path.Combine(Home, "terminal.txt"))); } catch { target = 0; }
        try { File.WriteAllText(Path.Combine(Home, "now.txt"), "stop"); } catch { }     // stop talking, so the microphone doesn't hear it
        sound = [];
        quiet = true; pressAt = Now + .25; return;
    }
    static bool quiet;
    static void TapInFront()          // the old way, kept in case the console cannot be reached
    {
        if (IsIconic(target)) ShowWindow(target, 9);
        if (!SetForegroundWindow(target)) { keybd_event(0xE8, 0, 0, 0); keybd_event(0xE8, 0, 2, 0); SetForegroundWindow(target); }
        if (!IsWindow(target)) { hearFrom = -999; return; }
        pressAt = Now + .18;
    }
    static void Press()
    {
        if (pressAt < 0 || Now < pressAt) return; pressAt = -1;
        if (quiet) { quiet = false; bool opening = !Ears.Live; if (Hand()) { if (opening) expectAt = Now + 2; hearFrom = Ears.Live || Now - hearFrom < 120 && !Ears.Proven ? -999 : Now; return; } TapInFront(); return; }
        if (GetForegroundWindow() != target) { hearFrom = -999; return; }               // never type into any other window
        keybd_event(0x20, 0x39, 0, 0); keybd_event(0x20, 0x39, 2, 0);
        hearFrom = Ears.Live || Now - hearFrom < 120 && !Ears.Proven ? -999 : Now;
    }

    static nint Handle(nint h, uint m, nint w, nint l)
    {
        switch (m)
        {
            case 0x21: return 3;                                    // never take the keyboard from another program
            case 0x201: held = true; VX = VY = 0; GetCursorPos(out grab); down = grab; downAt = Stopwatch.GetTimestamp(); grabbed = Stopwatch.GetTimestamp(); SetCapture(h); return 0;
            case 0x200:
                if (held)
                {
                    GetCursorPos(out var c); long n = Stopwatch.GetTimestamp(); double s = Math.Max(.004, (n - grabbed) / (double)Stopwatch.Frequency);
                    double dx = c.x - grab.x, dy = c.y - grab.y; X += dx; Y += dy; VX = VX * .6 + dx / s * .4; VY = VY * .6 + dy / s * .4; grab = c; grabbed = n; Place();
                }
                return 0;
            case 0x202:
                held = false; ReleaseCapture(); if ((Stopwatch.GetTimestamp() - grabbed) / (double)Stopwatch.Frequency > .08) VX = VY = 0; Remember();
                GetCursorPos(out var up); if (Math.Abs(up.x - down.x) + Math.Abs(up.y - down.y) < 8 && (Stopwatch.GetTimestamp() - downAt) / (double)Stopwatch.Frequency < .5) { VX = VY = 0; Tap(); }
                return 0;
            case 0x20A: Resize((short)(w >> 16) > 0 ? 1.1 : 1 / 1.1); return 0;
            case 0x205:
                var menu = CreatePopupMenu(); if (Closed) AppendMenuW(menu, 0, 8, "Open Claude (not connected)"); else AppendMenuW(menu, 0, 5, Hearing ? "Send what I said" : "Talk to Claude"); if (Hearing) AppendMenuW(menu, 0, 7, "Stop listening, don't send"); AppendMenuW(menu, Name.On ? 8u : 0u, 6, "Listen for \"Hey, Claude\""); AppendMenuW(menu, 0x800, 0, null); AppendMenuW(menu, 0, 1, "Bigger"); AppendMenuW(menu, 0, 2, "Smaller"); AppendMenuW(menu, Plain ? 0u : 8u, 9, "Show today's stars"); if (File.Exists(Path.Combine(Home, "bigscreen.cmd"))) AppendMenuW(menu, 0, 3, "Open the big screen"); AppendMenuW(menu, 0x800, 0, null); AppendMenuW(menu, 0, 4, "Close");
                GetCursorPos(out var p); SetForegroundWindow(h); int id = TrackPopupMenu(menu, 0x100, p.x, p.y, 0, h, 0); DestroyMenu(menu);
                if (id == 1) Resize(1.25); if (id == 2) Resize(.8); if (id == 4) quit = true; if (id == 5) Tap(); if (id == 6) Name.Flip(); if (id == 7) Drop(); if (id == 8) Wake(); if (id == 9) Stars();
                if (id == 3) Process.Start(new ProcessStartInfo(Path.Combine(Home, "bigscreen.cmd")) { UseShellExecute = true, WindowStyle = ProcessWindowStyle.Hidden });
                return 0;
            case 0x10: quit = true; return 0;
        }
        return DefWindowProcW(h, m, w, l);
    }

    static int steps; static double stepAt, prog, progAt, dropAt = -99, birthAt = -99; static bool progressing; static int stars; static string day = "";
    // the clean look: today's stars are still counted, just not drawn
    static bool Plain = File.Exists(Path.Combine(Home, "widget", "plain.txt"));
    static void Stars() { Plain = !Plain; try { var f = Path.Combine(Home, "widget", "plain.txt"); if (Plain) File.WriteAllText(f, "no stars"); else File.Delete(f); } catch { } }
    static readonly string Sky = Path.Combine(Home, "widget", "stars.json");
    static double Now => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0;
    static void ReadWork()
    {
        try { var f = new FileInfo(Path.Combine(Home, "steps.txt")); steps = f.Exists ? (int)f.Length : 0; stepAt = f.Exists && steps > 0 ? new DateTimeOffset(f.LastWriteTimeUtc).ToUnixTimeMilliseconds() / 1000.0 : 0; } catch { }
        try
        {
            var p = Path.Combine(Home, "progress.json"); if (!File.Exists(p)) { progressing = false; return; }
            using var d = JsonDocument.Parse(File.ReadAllText(p)); var r = d.RootElement; prog = Math.Clamp(r.GetProperty("part").GetDouble(), 0, 1); progAt = r.GetProperty("at").GetDouble();
            progressing = Now - progAt < (prog >= 1 ? 4 : 900);         // full: hold a moment, then fade. Silent for 15 minutes: assume it stopped
        }
        catch { }
    }
    static void Today()
    {
        var d = DateTime.Now.ToString("yyyy-MM-dd"); if (d == day) return; day = d; stars = 0;
        try { using var j = JsonDocument.Parse(File.ReadAllText(Sky)); if (j.RootElement.GetProperty("day").GetString() == d) stars = j.RootElement.GetProperty("stars").GetInt32(); } catch { }
    }
    static string mode = "idle"; static double at; static float[] sound = [];
    static void Read()
    {
        try
        {
            using var f = new FileStream(Path.Combine(Home, "state.json"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var d = JsonDocument.Parse(f); var r = d.RootElement; double t = r.GetProperty("at").GetDouble(); if (t == at) return;
            string was = mode; double before = at;
            sound = r.TryGetProperty("loud", out var a) ? a.EnumerateArray().Select(x => x.GetSingle()).ToArray() : []; mode = r.GetProperty("mode").GetString(); at = t;
            if (before > 0 && mode == "thinking") { dropAt = Now; hearFrom = -999; }
            if (before > 0 && was == "thinking" && mode != "thinking") { Today(); stars++; birthAt = Now; File.WriteAllText(Sky, JsonSerializer.Serialize(new { day, stars })); }
        }
        catch { }                                                   // being written this instant: try again next time
    }

    static void Main()
    {
        using var one = new Mutex(true, "ClaudeWidget", out bool first); if (!first) return;
        if (Environment.GetCommandLineArgs().Contains("--duck")) { File.WriteAllText(Path.Combine(Home, "widget", "check.txt"), Ears.DuckTest(Home)); return; }
        if (Environment.GetCommandLineArgs().Contains("--hand")) { File.WriteAllText(Path.Combine(Home, "widget", "check.txt"), $"{Hand("handtest.txt")} {Hand("handtest.txt", 0x1B, 1)} {Hand("handtest.txt", 0x0D, 0x1C)} {Hand("handtest.txt", 0x08, 0x0E)}"); return; }
        if (Environment.GetCommandLineArgs().Contains("--check")) { File.WriteAllText(Path.Combine(Home, "widget", "check.txt"), Ears.Check()); return; }
        try { Ears.Start(Home); Name.Start(Home); Gone = Closed = IsClosed(); new Thread(Watch) { IsBackground = true }.Start(); Run(); } catch (Exception e) { File.WriteAllText(Path.Combine(Home, "widget", "error.txt"), e.ToString()); }
    }

    static void Run()
    {
        SetProcessDpiAwarenessContext(-4); timeBeginPeriod(1);
        Proc proc = Handle; var name = Marshal.StringToHGlobalUni("ClaudeWidget");
        var wc = new WC { size = (uint)sizeof(WC), style = 0x20, proc = Marshal.GetFunctionPointerForDelegate(proc), name = name, cursor = LoadCursorW(0, 32649) };
        RegisterClassExW(ref wc);
        win = CreateWindowExW(0x08000000 | 0x80 | 0x8 | 0x80000, "ClaudeWidget", "Claude", 0x80000000, 0, 0, size, size, 0, 0, 0, 0);
        SetLayeredWindowAttributes(win, 0, 255, 2);
        size = (int)(400 * GetDpiForWindow(win) / 96.0); var wa = Work(); X = wa.r - size - 20; Y = wa.b - size - 20;
        try { var s = JsonSerializer.Deserialize<double[]>(File.ReadAllText(Save)); X = s[0]; Y = s[1]; size = (int)s[2]; wa = Work(); X = Math.Clamp(X, wa.l - size / 4, wa.r - size * .75); Y = Math.Clamp(Y, wa.t - size / 4, wa.b - size * .75); } catch { }
        var bb = new BB { flags = 3, enable = 1, rgn = CreateRectRgn(0, 0, -1, -1) }; DwmEnableBlurBehindWindow(win, ref bb);
        var dc = GetDC(win); var pf = new PFD { size = (ushort)sizeof(PFD), ver = 1, flags = 0x8000 | 4 | 0x20 | 1, color = 32, alpha = 8 };
        SetPixelFormat(dc, ChoosePixelFormat(dc, ref pf), ref pf); wglMakeCurrent(dc, wglCreateContext(dc));

        createShader = (delegate* unmanaged<uint, uint>)F("glCreateShader"); shaderSource = (delegate* unmanaged<uint, int, byte**, int*, void>)F("glShaderSource");
        compileShader = (delegate* unmanaged<uint, void>)F("glCompileShader"); linkProgram = (delegate* unmanaged<uint, void>)F("glLinkProgram"); useProgram = (delegate* unmanaged<uint, void>)F("glUseProgram");
        bindVao = (delegate* unmanaged<uint, void>)F("glBindVertexArray"); enableAttrib = (delegate* unmanaged<uint, void>)F("glEnableVertexAttribArray");
        getShaderiv = (delegate* unmanaged<uint, uint, int*, void>)F("glGetShaderiv"); shaderLog = (delegate* unmanaged<uint, int, int*, byte*, void>)F("glGetShaderInfoLog");
        createProgram = (delegate* unmanaged<uint>)F("glCreateProgram"); attach = (delegate* unmanaged<uint, uint, void>)F("glAttachShader"); bindBuffer = (delegate* unmanaged<uint, uint, void>)F("glBindBuffer");
        genVao = (delegate* unmanaged<int, uint*, void>)F("glGenVertexArrays"); genBuffers = (delegate* unmanaged<int, uint*, void>)F("glGenBuffers"); bufferData = (delegate* unmanaged<uint, nint, void*, uint, void>)F("glBufferData");
        attribPointer = (delegate* unmanaged<uint, int, uint, byte, int, nint, void>)F("glVertexAttribPointer"); uniformLoc = (delegate* unmanaged<uint, byte*, int>)F("glGetUniformLocation");
        u1 = (delegate* unmanaged<int, float, void>)F("glUniform1f"); u2 = (delegate* unmanaged<int, float, float, void>)F("glUniform2f");
        u1v = (delegate* unmanaged<int, int, float*, void>)F("glUniform1fv"); u2v = (delegate* unmanaged<int, int, float*, void>)F("glUniform2fv");
        ((delegate* unmanaged<int, int>)F("wglSwapIntervalEXT"))(0);

        uint A = Prog(VQ, FQ), B = Prog(VD, FD), va, vb; genVao(1, &va); bindVao(va); genBuffers(1, &vb); bindBuffer(0x8892, vb);
        var rnd = new Random(7); var data = new float[DOTS * 6];
        for (int i = 0; i < DOTS; i++) { int k = i * 6; data[k] = i % N; data[k + 1] = rnd.NextSingle(); data[k + 2] = (rnd.NextSingle() + rnd.NextSingle() - 1) * 1.6f; data[k + 3] = rnd.NextSingle() * 2 - 1; data[k + 4] = rnd.NextSingle(); data[k + 5] = rnd.NextSingle(); }
        fixed (float* q = data) bufferData(0x8892, data.Length * 4, q, 0x88E4);
        enableAttrib(0); attribPointer(0, 4, 0x1406, 0, 24, 0); enableAttrib(1); attribPointer(1, 2, 0x1406, 0, 24, 16);
        string[] names = ["half_", "R", "tilt", "T", "think", "loud", "twist", "spin", "ray", "hist", "hear", "gone"];
        var la = names.Select(n => Loc(A, n)).ToArray(); var lb = names.Select(n => Loc(B, n)).ToArray();
        var ue = new[] { "drop", "ink", "kick", "steps", "prog", "progOn", "starN", "birth", "star", "ear" }.Select(n => Loc(A, n)).ToArray();
        // where the stars sit: a loose wandering path round the outside of the burst
        var sky = new float[48]; for (int i = 0; i < 24; i++) { double g = i * 2.4 * .42 + .9, d = 1.12 + .16 * Math.Sin(i * 2.9) + (i % 3 == 1 ? -.22 : 0); sky[i * 2] = (float)(Math.Cos(g) * d); sky[i * 2 + 1] = (float)(Math.Sin(g) * d); }
        glEnable(0x8642); glEnable(0x8861); glEnable(0xBE2); glBlendFunc(1, 1); glClearColor(0, 0, 0, 0);

        float[] off = [.05f, -.07f, .04f, .09f, -.05f, .02f, -.08f, .06f, .03f, -.06f, .08f, -.03f], len = [.98f, .80f, .92f, .74f, 1, .84f, .90f, .78f, .97f, .82f, .88f, .76f];
        var rays = new float[N * 2]; var hist = new float[32]; double t = 0, acc = 0, look = 0; int lastSteps = 0; float ear = 0, hear = 0, kick = 0, rot = 0, ink = 0, shown = 0, bar = 0; float gone = Gone ? 1 : 0, think = 0, loud = 0, twist = 0, spin = 0, tx = 0, ty = 0;
        Place(); ShowWindow(win, 4); var clock = Stopwatch.StartNew(); double old = 0;
        while (!quit)
        {
            while (PeekMessageW(out var m, 0, 0, 0, 1)) DispatchMessageW(ref m);
            double now = clock.Elapsed.TotalSeconds, gap = mode == "idle" && !held && !Hearing && Math.Abs(VX) + Math.Abs(VY) < 1 ? 1 / 40.0 : 1 / 60.0;
            if (now - old < gap - .0005) { Thread.Sleep(1); continue; }
            float dt = (float)Math.Min(.05, now - old); old = now; gone += ((Gone ? 1 : 0) - gone) * (1 - MathF.Exp(-dt * 2.2f)); t += dt * (1 - .8f * gone);
            if (now - look > .05) { look = now; Read(); ReadWork(); Today(); }
            float Ease(float k) => 1 - MathF.Exp(-dt * k);
            double wall = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0 - at;
            Manners(); Called(); Press(); Auto(); Finish(); hear += ((Hearing ? 1 : 0) - hear) * Ease(5);
            bool thinking = !Gone && (mode == "thinking" ? Now - Math.Max(at, stepAt) < 900 : mode == "idle" && stepAt > at + 1 && Now - stepAt < 60);
            if (steps > lastSteps) kick = 1; lastSteps = steps; kick *= MathF.Exp(-dt * 2.4f); int n = (int)(wall * 40);
            float want = mode == "talking" && n >= 0 && n < sound.Length ? sound[n] : Ears.Live && !Ears.Broken ? Math.Min(.8f, Ears.Level * 2.2f) : 0;
                        think += ((thinking ? 1 : 0) - think) * Ease(2.2f); loud += (want - loud) * Ease(want > loud ? 30 : 11);
            twist += (think * (1 + .35f * (float)Math.Sin(t * .9)) - twist) * Ease(2); spin += dt * (.05f + think * .5f + loud * .25f);
            // slow and calm at rest; working is vigorous, and every finished step gives a shove
            rot = (rot + dt * (1 - .8f * gone) * (.10f + think * (.75f + .35f * (float)Math.Sin(t * 1.3)) + kick * think * 2.2f + loud * .12f)) % MathF.Tau;
            ink += ((thinking && Now - dropAt > .5 ? 1 : 0) - ink) * Ease(thinking ? 1.6f : .5f); shown += ((progressing ? 1 : 0) - shown) * Ease(3); bar += ((float)prog - bar) * Ease(4);
            for (acc += dt; acc > 1 / 60.0; acc -= 1 / 60.0) { Array.Copy(hist, 0, hist, 1, 31); hist[0] = loud; }

            // thrown: glide, and bounce off the edges of the desktop
            if (!held && Math.Abs(VX) + Math.Abs(VY) > 4)
            {
                X += VX * dt; Y += VY * dt; float f = MathF.Exp(-dt * 2.6f); VX *= f; VY *= f; wa = Work(); double e = size * .17;
                if (X < wa.l - e && VX < 0 || X + size > wa.r + e && VX > 0) VX *= -.6; if (Y < wa.t - e && VY < 0 || Y + size > wa.b + e && VY > 0) VY *= -.6;
                Place(); if (Math.Abs(VX) + Math.Abs(VY) <= 4) { VX = VY = 0; Remember(); }
            }
            // clicks pass straight through everywhere except on the burst itself
            GetCursorPos(out var c); double cx = c.x - X - size / 2.0, cy = c.y - Y - size / 2.0, R = size / 2.0 / 1.75; bool pass = !held && Math.Sqrt(cx * cx + cy * cy) > R * 1.05;
            if (pass != through) { through = pass; var ex = GetWindowLongPtrW(win, -20); SetWindowLongPtrW(win, -20, pass ? ex | 0x20 : ex & ~0x20); }
            // a slow drift of its own, so it has depth without chasing the mouse
            tx = .16f * (float)Math.Sin(t * .31); ty = .16f * (float)Math.Cos(t * .23);

            for (int i = 0; i < N; i++)
            {
                rays[i * 2] = i * MathF.Tau / N + off[i] + .05f * (float)Math.Sin(t * .43 + i * 2.1) + rot;
                rays[i * 2 + 1] = len[i] * (1.02f + .035f * (float)Math.Sin(t * 1.25) + .045f * (float)Math.Sin(t * (.7 + .11 * i) + i * 1.7) + kick * think * .13f + think * .07f * (float)Math.Sin(t * 5.2 + i * 2.3) + loud * (.10f + .30f * (float)Math.Abs(Math.Sin(i * 2.7 + t * 5))) - think * .10f - hear * (.16f + .04f * (float)Math.Sin(t * 2.8)));
            }
            glViewport(0, 0, size, size); glClear(0x4000);
            for (int k = 0; k < 2; k++)
            {
                useProgram(k == 0 ? A : B); var u = k == 0 ? la : lb;
                u1(u[0], size / 2f); u1(u[1], (float)R); u2(u[2], tx, ty); u1(u[3], (float)t); u1(u[4], think); u1(u[5], loud); u1(u[6], twist); u1(u[7], spin); u1(u[10], hear); u1(u[11], gone);
                fixed (float* q = rays) u2v(u[8], N, q); fixed (float* q = hist) u1v(u[9], 32, q);
                if (k == 0)
                {
                    u1(ue[0], (float)Math.Min(9, Now - dropAt)); u1(ue[1], ink); u1(ue[9], ear += ((Name.Ready ? 1 : 0) - ear) * Ease(4)); u1(ue[2], kick); u1(ue[3], steps); u1(ue[4], bar); u1(ue[5], shown);
                    u1(ue[6], Plain ? 0 : Math.Min(stars, 24)); u1(ue[7], MathF.Exp(-(float)Math.Min(60, Now - birthAt) * 1.1f)); fixed (float* q = sky) u2v(ue[8], 24, q);
                }
                glDrawArrays(k == 0 ? 4u : 0u, 0, k == 0 ? 3 : DOTS);
            }
            SwapBuffers(dc);
        }
        Remember(); GC.KeepAlive(proc);
    }
}
