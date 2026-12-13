using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

class Box : NativeWindow {
    public Box() {
        CreateParams cp = new CreateParams();
        cp.Caption = "olkDockHelper";
        CreateHandle(cp);
    }
    protected override void WndProc(ref Message m) {
        if (m.Msg == 0x4A) {
            Prog.CDS c = (Prog.CDS)Marshal.PtrToStructure(m.LParam, typeof(Prog.CDS));
            string s = Marshal.PtrToStringUni(c.ptr, c.len / 2).TrimEnd('\0');
            Prog.cmd(s);
            m.Result = (IntPtr)1;
            return;
        }
        base.WndProc(ref m);
    }
}

class Prog {
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] static extern IntPtr SetProcessDpiAwarenessContext(IntPtr v);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool BringWindowToTop(IntPtr h);
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);
    [DllImport("user32.dll")] static extern bool AttachThreadInput(uint a, uint b, bool on);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int n);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out R r);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int cx, int cy, uint f);
    [DllImport("user32.dll")] static extern bool RedrawWindow(IntPtr h, IntPtr r, IntPtr rgn, uint f);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string c, string t);
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, ref CDS l);
    [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint a, uint b, IntPtr m, EvProc p, uint pid, uint tid, uint f);
    [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr h);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint c);
    [DllImport("user32.dll")] static extern void keybd_event(byte k, byte s, uint f, UIntPtr e);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out R r, int size);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int size);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);

    delegate void EvProc(IntPtr hook, uint ev, IntPtr h, int obj, int child, uint th, uint t);
    delegate bool EnumProc(IntPtr h, IntPtr l);

    [StructLayout(LayoutKind.Sequential)] public struct R { public int L, T, Rt, B; }
    [StructLayout(LayoutKind.Sequential)] public struct CDS { public IntPtr data; public int len; public IntPtr ptr; }

    static IntPtr ff, o;
    static int w0, h0, fw0, fh0;
    static bool on, dragging;
    static int bl, bt, br, bb;
    static uint ffPid;
    static IntPtr hook1, hook2, fgHook;
    static EvProc fgProc = onFg;
    static EvProc ffProc = onFf;
    static Box box;
    static Mutex mtx;
    static System.Windows.Forms.Timer tm, beat;
    static int ticks, after;
    static int settle = -1, focusIn = -1, life;

    [STAThread]
    static void Main(string[] args) {
        try { SetProcessDpiAwarenessContext((IntPtr)(-4)); } catch { SetProcessDPIAware(); }

        string a = "olk:show";
        if (args.Length > 0) a = args[0];

        bool first;
        mtx = new Mutex(true, "olkDockThing", out first);
        if (!first) {
            for (int i = 0; i < 30; i++) {
                IntPtr hh = FindWindow(null, "olkDockHelper");
                if (hh != IntPtr.Zero) {
                    // pass our "firefox just launched me" focus rights on to the helper
                    AllowSetForegroundWindow(-1);
                    send(hh, a);
                    return;
                }
                Thread.Sleep(100);
            }
            return;
        }
        if (a.Contains("hide")) return;

        box = new Box();
        fgHook = SetWinEventHook(3, 3, IntPtr.Zero, fgProc, 0, 0, 0);

        beat = new System.Windows.Forms.Timer();
        beat.Interval = 100;
        beat.Tick += (s, e) => onBeat();
        beat.Start();

        cmd(a);
        Application.Run();
    }

    static void send(IntPtr hh, string s) {
        CDS c = new CDS();
        c.ptr = Marshal.StringToHGlobalUni(s);
        c.len = (s.Length + 1) * 2;
        SendMessage(hh, 0x4A, IntPtr.Zero, ref c);
        Marshal.FreeHGlobal(c.ptr);
    }

    public static void cmd(string s) {
        s = s.Replace("olk:", "").Trim('/', ' ', '"');
        string[] p = s.Split('/');
        if (p[0] == "hide") {
            on = false;
            hide();
            return;
        }
        grabFf();
        int tw, th;
        if (p.Length >= 3 && int.TryParse(p[1], out tw) && int.TryParse(p[2], out th) && IsWindow(ff)) {
            R fr = frame(ff);
            w0 = tw;
            h0 = th;
            fw0 = fr.Rt - fr.L;
            fh0 = fr.B - fr.T;
        }
        on = true;
        show(true);
    }

    static string title(IntPtr hh) {
        StringBuilder sb = new StringBuilder(512);
        GetWindowText(hh, sb, 512);
        return sb.ToString();
    }

    static string cls(IntPtr hh) {
        StringBuilder sb = new StringBuilder(256);
        GetClassName(hh, sb, 256);
        return sb.ToString();
    }

    static bool isFf(IntPtr hh) {
        return hh != IntPtr.Zero && cls(hh) == "MozillaWindowClass" && IsWindowVisible(hh) && title(hh).Length > 0;
    }

    static bool ourTab() {
        string s = title(ff);
        return s == "Outlook" || s.StartsWith("Outlook —") || s.StartsWith("Outlook -");
    }

    static R frame(IntPtr hh) {
        R r;
        if (DwmGetWindowAttribute(hh, 9, out r, Marshal.SizeOf(typeof(R))) != 0) GetWindowRect(hh, out r);
        return r;
    }

    static void grabFf() {
        IntPtr f = GetForegroundWindow();
        if (!isFf(f)) {
            if (IsWindow(ff)) return;
            f = IntPtr.Zero;
            EnumWindows((hh, l) => {
                if (isFf(hh)) { f = hh; return false; }
                return true;
            }, IntPtr.Zero);
        }
        if (f == IntPtr.Zero || f == ff) return;
        ff = f;

        uint pid;
        GetWindowThreadProcessId(ff, out pid);
        if (pid != ffPid) {
            if (hook1 != IntPtr.Zero) UnhookWinEvent(hook1);
            if (hook2 != IntPtr.Zero) UnhookWinEvent(hook2);
            ffPid = pid;
            hook1 = SetWinEventHook(0x8001, 0x800C, IntPtr.Zero, ffProc, pid, 0, 0);
            hook2 = SetWinEventHook(0x0A, 0x17, IntPtr.Zero, ffProc, pid, 0, 0);
        }
    }

    static IntPtr findOlk() {
        Process[] ps = Process.GetProcessesByName("olk");
        foreach (Process p in ps) {
            if (p.MainWindowHandle != IntPtr.Zero) return p.MainWindowHandle;
        }
        uint[] pids = new uint[ps.Length];
        for (int i = 0; i < ps.Length; i++) pids[i] = (uint)ps[i].Id;
        IntPtr found = IntPtr.Zero;
        EnumWindows((hh, l) => {
            uint pid;
            GetWindowThreadProcessId(hh, out pid);
            if (Array.IndexOf(pids, pid) < 0) return true;
            if (GetWindow(hh, 4) != IntPtr.Zero) return true;
            if (title(hh).Contains("Outlook")) { found = hh; return false; }
            return true;
        }, IntPtr.Zero);
        return found;
    }

    static void show(bool focus) {
        if (!IsWindow(o)) o = findOlk();
        if (o == IntPtr.Zero) { launch(); return; }
        if (!IsWindow(ff) || w0 <= 0 || h0 <= 0) return;

        // turn off the minimize/restore animation for outlook only
        int yes = 1;
        DwmSetWindowAttribute(o, 3, ref yes, 4);
        if (IsIconic(ff)) return;

        if (IsZoomed(o) || IsIconic(o) || !IsWindowVisible(o)) ShowWindow(o, 9);
        place();
        if (focus) activate(o);
        settle = 3;
    }

    static void hide() {
        if (IsWindow(o) && IsWindowVisible(o) && !IsIconic(o)) ShowWindow(o, 7);
    }

    static void activate(IntPtr hh) {
        if (GetForegroundWindow() == hh) return;
        IntPtr fg = GetForegroundWindow();
        uint d;
        uint them = GetWindowThreadProcessId(fg, out d);
        uint me = GetCurrentThreadId();
        bool att = them != 0 && them != me && AttachThreadInput(me, them, true);
        BringWindowToTop(hh);
        SetForegroundWindow(hh);
        if (att) AttachThreadInput(me, them, false);

        if (GetForegroundWindow() != hh) {
            // last resort, windows lets whoever sent the last keypress steal focus
            keybd_event(0x12, 0, 0, UIntPtr.Zero);
            keybd_event(0x12, 0, 2, UIntPtr.Zero);
            SetForegroundWindow(hh);
        }
    }

    static void place() {
        if (!IsWindow(o) || !IsWindow(ff) || w0 <= 0) return;
        int sz = Marshal.SizeOf(typeof(R));
        R fr = frame(ff);

        // content area grows/shrinks by however much the firefox window did since the tab last told us its size
        int w = Math.Max(300, w0 + (fr.Rt - fr.L) - fw0);
        int h = Math.Max(200, h0 + (fr.B - fr.T) - fh0);

        if (IsWindowVisible(o) && !IsIconic(o)) {
            R wr, vr;
            GetWindowRect(o, out wr);
            if (DwmGetWindowAttribute(o, 9, out vr, sz) == 0) {
                bl = vr.L - wr.L;
                bt = vr.T - wr.T;
                br = wr.Rt - vr.Rt;
                bb = wr.B - vr.B;
            }
        }

        SetWindowPos(o, IntPtr.Zero, fr.Rt - w - bl, fr.B - h - bt, w + bl + br, h + bt + bb, 0x0014);
    }

    static void nudge() {
        if (!IsWindow(o) || IsIconic(o) || !IsWindowVisible(o)) return;
        // outlook sometimes goes white after a big resize, wiggling it 1px makes it repaint
        R r;
        GetWindowRect(o, out r);
        SetWindowPos(o, IntPtr.Zero, 0, 0, r.Rt - r.L + 1, r.B - r.T, 0x0016);
        SetWindowPos(o, IntPtr.Zero, 0, 0, r.Rt - r.L, r.B - r.T, 0x0016);
        RedrawWindow(o, IntPtr.Zero, IntPtr.Zero, 0x0001 | 0x0004 | 0x0080 | 0x0100 | 0x0400);
    }

    static void launch() {
        if (tm != null) return;
        try { Process.Start("olk.exe"); } catch { return; }
        ticks = 0;
        after = -1;
        tm = new System.Windows.Forms.Timer();
        tm.Interval = 100;
        tm.Tick += (s, e) => {
            ticks++;
            if (after < 0) {
                IntPtr f = findOlk();
                if (f != IntPtr.Zero) {
                    o = f;
                    after = 0;
                    if (on) show(true); else hide();
                } else if (ticks > 150) stopTm();
            } else {
                after++;
                if (on) place();
                if (after > 30) { stopTm(); if (on) nudge(); }
            }
        };
        tm.Start();
    }

    static void stopTm() {
        tm.Stop();
        tm.Dispose();
        tm = null;
    }

    static void bye() {
        if (IsWindow(o)) PostMessage(o, 0x0010, IntPtr.Zero, IntPtr.Zero);
        Application.Exit();
    }

    static void onBeat() {
        if (settle > 0) {
            settle--;
            if (settle == 0) {
                settle = -1;
                if (on && !dragging) { place(); nudge(); }
            }
        }

        if (focusIn > 0) {
            focusIn--;
            if (focusIn == 0) {
                focusIn = -1;
                // still holding the mouse (dragging firefox around), dont steal focus yet
                if (dragging || (GetAsyncKeyState(0x01) & 0x8000) != 0) { focusIn = 2; return; }
                if (on && GetForegroundWindow() == ff && ourTab()) show(true);
            }
        }

        life++;
        if (life >= 10) {
            life = 0;
            if (ff != IntPtr.Zero && (!IsWindow(ff) || !IsWindowVisible(ff))) bye();
        }
    }

    static void onFg(IntPtr hook, uint ev, IntPtr hh, int obj, int child, uint th, uint t) {
        // firefox got clicked while on the outlook tab, give it a moment in case its a click on another tab
        if (hh == ff && on) focusIn = 2;
    }

    static void onFf(IntPtr hook, uint ev, IntPtr hh, int obj, int child, uint th, uint t) {
        if (hh != ff || obj != 0 || child != 0) return;

        if (ev == 0x8001 || ev == 0x8003) { bye(); return; }
        if (ev == 0x0A) { dragging = true; focusIn = -1; return; }
        if (ev == 0x0B) {
            dragging = false;
            if (on && ourTab()) show(true);
            return;
        }
        if (ev == 0x16) { hide(); return; }
        if (ev == 0x17) { if (on) show(true); return; }
        if (ev == 0x800B) {
            if (on && IsWindowVisible(o) && !IsIconic(o)) { place(); settle = 3; }
            return;
        }
        if (ev == 0x800C) {
            bool mine = ourTab();
            if (!mine && on) { on = false; hide(); }
            else if (mine && !on && w0 > 0) { on = true; show(true); }
        }
    }
}
