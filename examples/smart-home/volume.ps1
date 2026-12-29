# Volumes in Windows' mixer.   volume.ps1                  show the main volume and each app's
#                              volume.ps1 APP 0-100       set one app (APP is its program name, such as msedge), or "main"
param([string]$app,[int]$to=-1)
Add-Type -TypeDefinition @'
using System;using System.Collections.Generic;using System.Diagnostics;using System.Runtime.InteropServices;
[ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]class Dv{}
[Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface IDv{void a();[PreserveSig]int Def(int f,int r,out ID d);}
[Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface ID{[PreserveSig]int Act(ref Guid i,int c,IntPtr p,[MarshalAs(UnmanagedType.IUnknown)]out object o);}
[Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface IM{void a();void b();[PreserveSig]int S(out IL l);}
[Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface IL{[PreserveSig]int C(out int n);[PreserveSig]int G(int i,[MarshalAs(UnmanagedType.IUnknown)]out object s);}
[Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface IS{[PreserveSig]int St(out int s);void b();void c();void d();void e();void f();void g();void h();void i();void j();void k();[PreserveSig]int Pid(out uint p);}
[Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface IV{[PreserveSig]int Set(float v,ref Guid c);[PreserveSig]int Get(out float v);}
[Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface IE{void a();void b();void c();void d();[PreserveSig]int Set(float v,ref Guid g);void f();[PreserveSig]int Get(out float v);}
public static class Vol{static T A<T>(){ID d;((IDv)new Dv()).Def(0,1,out d);object o;Guid g=typeof(T).GUID;d.Act(ref g,23,IntPtr.Zero,out o);return (T)o;}
public static string Go(string app,int to){Guid z=Guid.Empty;var r=new List<string>();float v;var m=A<IE>();if(app=="main"&&to>=0)m.Set(to/100f,ref z);m.Get(out v);r.Add("main "+Math.Round(v*100));IL l;A<IM>().S(out l);int n;l.C(out n);for(int i=0;i<n;i++){object o;l.G(i,out o);uint p;int s;((IS)o).Pid(out p);((IS)o).St(out s);string k;try{k=Process.GetProcessById((int)p).ProcessName;}catch{continue;}if(k=="Idle")k="system sounds";if(k==app&&to>=0)((IV)o).Set(to/100f,ref z);((IV)o).Get(out v);r.Add(k+" "+Math.Round(v*100)+(s==1?" (playing)":""));}return string.Join("\n",r);}}
'@
if($to -gt 100){'0 to 100 only';exit 1}; [Vol]::Go($app,$to)
