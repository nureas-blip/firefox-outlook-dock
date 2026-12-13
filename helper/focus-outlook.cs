using System;
using System.Diagnostics;
using System.IO;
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
        if (m.Msg == 0x8001) {
            Prog.snapFf((byte)m.WParam.ToInt32(), m.LParam != IntPtr.Zero);
            return;
        }
        if (m.Msg == 0x8002) {
            Prog.sawKey(m.WParam.ToInt32(), m.LParam.ToInt32());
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
    [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id, KbProc p, IntPtr mod, uint tid);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string n);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr SetTimer(IntPtr h, IntPtr id, uint ms, IntPtr fn);
    [DllImport("user32.dll")] static extern int GetMessage(out MSG m, IntPtr h, uint a, uint b);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h, uint f);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(PT p, uint f);
    [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr m, ref MI i);

    delegate void EvProc(IntPtr hook, uint ev, IntPtr h, int obj, int child, uint th, uint t);
    delegate bool EnumProc(IntPtr h, IntPtr l);
    delegate IntPtr KbProc(int code, IntPtr w, IntPtr l);

    [StructLayout(LayoutKind.Sequential)] public struct R { public int L, T, Rt, B; }
    [StructLayout(LayoutKind.Sequential)] public struct CDS { public IntPtr data; public int len; public IntPtr ptr; }
    [StructLayout(LayoutKind.Sequential)] struct KB { public uint vk, scan, flags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Sequential)] struct PT { public int x, y; }
    [StructLayout(LayoutKind.Sequential)] struct MI { public int cb; public R mon; public R work; public uint flags; }
    [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr hwnd; public uint message; public IntPtr wParam, lParam; public uint time; public int x, y; }

    static IntPtr ff, o;
    static int w0, h0, fw0, fh0;
    static bool on, dragging;
    static int bl, bt, br, bb;
    static uint ffPid;
    static IntPtr hook1, hook2, fgHook;
    static EvProc fgProc = onFg;
    static EvProc ffProc = onFf;
    static KbProc kbProc = onKey;
    static IntPtr kbHook;
    static EvProc olkProc = onOlk;
    static IntPtr olkHook;
    static uint oPid;
    static R lastSpot;
    static int fixes;
    static volatile bool winHeld, shiftHeld, ateArrow;
    static R ffTarget;
    static int ffRedo = -1;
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

        if (debug) try { File.WriteAllText(logPath, ""); } catch { }
        log("helper started");
        box = new Box();
        fgHook = SetWinEventHook(3, 3, IntPtr.Zero, fgProc, 0, 0, 0);
        // warm these up so windows doesnt drop the keyboard hook for being slow on the first key
        System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(typeof(Prog).GetMethod("onKey", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).MethodHandle);
        Marshal.SizeOf(typeof(KB));
        Thread kt = new Thread(kbThread);
        kt.IsBackground = true;
        kt.Start();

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
        // tab sends a new size when firefox gets unmaximized mid drag, dont yank focus then
        bool busy = mouseDown();
        // only grab focus if firefox or outlook is in front, otherwise its just a resize (snap assist etc)
        IntPtr fg = GetForegroundWindow();
        bool mine = fg == ff || olkInFront();
        show(!busy && mine);
        if (busy && mine) focusIn = 2;
    }

    static bool mouseDown() {
        return dragging || (GetAsyncKeyState(0x01) & 0x8000) != 0;
    }

    static bool winDown() {
        return (GetAsyncKeyState(0x5B) & 0x8000) != 0 || (GetAsyncKeyState(0x5C) & 0x8000) != 0;
    }

    static IntPtr onKey(int code, IntPtr w, IntPtr l) {
        if (code < 0) return CallNextHookEx(kbHook, code, w, l);
        KB k = (KB)Marshal.PtrToStructure(l, typeof(KB));
        int msg = w.ToInt32();
        bool down = msg == 0x100 || msg == 0x104;
        bool up = msg == 0x101 || msg == 0x105;

        // keep track of win/shift ourselves, asking windows mid-press sometimes says win isnt held yet
        if (k.vk == 0x5B || k.vk == 0x5C) {
            if (down) { winHeld = true; ateArrow = false; }
            if (up) {
                winHeld = false;
                // we ate an arrow this press so windows thinks win was tapped alone and would open start,
                // tap ctrl right as win comes up (real release still goes through, so win cant get stuck)
                if (ateArrow) {
                    ateArrow = false;
                    keybd_event(0x11, 0, 0, UIntPtr.Zero);
                    keybd_event(0x11, 0, 2, UIntPtr.Zero);
                }
            }
        }
        if (k.vk == 0xA0 || k.vk == 0xA1 || k.vk == 0x10) { if (down) shiftHeld = true; if (up) shiftHeld = false; }

        bool arrow = k.vk >= 0x25 && k.vk <= 0x28;
        bool fake = (k.flags & 0x10) != 0;
        if (!arrow || fake || !(winHeld || winDown())) return CallNextHookEx(kbHook, code, w, l);

        if (on && IsWindow(o) && olkInFront()) {
            if (down) {
                PostMessage(box.Handle, 0x8002, (IntPtr)k.vk, (IntPtr)1);
                bool shift = shiftHeld || (GetAsyncKeyState(0x10) & 0x8000) != 0;
                PostMessage(box.Handle, 0x8001, (IntPtr)k.vk, (IntPtr)(shift ? 1 : 0));
            }
            // eat it so outlook doesnt snap, firefox gets it instead
            ateArrow = true;
            return (IntPtr)1;
        }
        if (down) PostMessage(box.Handle, 0x8002, (IntPtr)k.vk, (IntPtr)0);
        return CallNextHookEx(kbHook, code, w, l);
    }

    static string logPath = Path.Combine(Path.GetTempPath(), "olk-dock.log");
    // only log if theres a debug.txt next to the exe
    static bool debug = File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "debug.txt"));

    static void log(string s) {
        if (!debug) return;
        try { File.AppendAllText(logPath, DateTime.Now.ToString("HH:mm:ss.fff") + "  " + s + "\r\n"); } catch { }
    }

    public static void sawKey(int vk, int caught) {
        uint pid;
        GetWindowThreadProcessId(GetForegroundWindow(), out pid);
        log("win+arrow " + vk + (caught == 1 ? " CAUGHT" : " missed") + "  on=" + on + " frontPid=" + pid + " olkPid=" + oPid + " ffMax=" + IsZoomed(ff));
    }

    // keyboard hook gets its own thread so its never stuck waiting on the rest of the helper,
    // windows silently unplugs hooks that answer too slow
    static void kbThread() {
        hookIt();
        SetTimer(IntPtr.Zero, IntPtr.Zero, 10000, IntPtr.Zero);
        MSG m;
        while (GetMessage(out m, IntPtr.Zero, 0, 0) > 0) {
            // re-hook every 10s in case it got dropped anyway
            if (m.message == 0x0113) hookIt();
        }
    }

    static void hookIt() {
        if (kbHook != IntPtr.Zero) UnhookWindowsHookEx(kbHook);
        kbHook = SetWindowsHookEx(13, kbProc, GetModuleHandle(null), 0);
    }

    // outlook's active window isnt always the main one so check by process instead
    static bool olkInFront() {
        uint pid;
        GetWindowThreadProcessId(GetForegroundWindow(), out pid);
        return pid != 0 && pid == oPid;
    }

    static void watchOlk() {
        uint pid;
        GetWindowThreadProcessId(o, out pid);
        if (pid == 0 || pid == oPid) return;
        oPid = pid;
        if (olkHook != IntPtr.Zero) UnhookWinEvent(olkHook);
        olkHook = SetWinEventHook(0x800B, 0x800B, IntPtr.Zero, olkProc, pid, 0, 0);
    }

    static void onOlk(IntPtr hook, uint ev, IntPtr hh, int obj, int child, uint th, uint t) {
        if (hh != o || obj != 0 || child != 0 || !on || IsIconic(o)) return;
        R r;
        GetWindowRect(o, out r);
        // something other than us moved outlook (snap, drag, etc), put it back in a sec
        if (r.L != lastSpot.L || r.T != lastSpot.T || r.Rt != lastSpot.Rt || r.B != lastSpot.B) log("outlook moved by something else");
        // fixes cap is so we dont fight outlook forever if its min size wont fit
        if ((r.L != lastSpot.L || r.T != lastSpot.T || r.Rt != lastSpot.Rt || r.B != lastSpot.B) && fixes < 3) settle = 2;
    }

    // re-sending win+arrow kept landing on outlook, so just do what windows would do to firefox ourselves
    public static void snapFf(byte vk, bool shift) {
        if (!IsWindow(ff)) return;
        bool max = IsZoomed(ff);
        R work = workOf(MonitorFromWindow(ff, 2));
        log("snapping firefox ourselves, vk=" + vk + " shift=" + shift + " max=" + max);

        if (vk == 0x26) {
            if (!max) ShowWindow(ff, 3);
            return;
        }
        if (vk == 0x28) {
            ShowWindow(ff, max ? 9 : 6);
            return;
        }
        bool left = vk == 0x25;

        if (shift) {
            IntPtr m2 = nextMon(work, left);
            if (m2 == IntPtr.Zero) return;
            R w2 = workOf(m2);
            if (max) ShowWindow(ff, 9);
            R fr = frame(ff);
            int fw = Math.Min(fr.Rt - fr.L, w2.Rt - w2.L);
            int fh = Math.Min(fr.B - fr.T, w2.B - w2.T);
            R v;
            v.L = Math.Max(w2.L, Math.Min(w2.L + (fr.L - work.L), w2.Rt - fw));
            v.T = Math.Max(w2.T, Math.Min(w2.T + (fr.T - work.T), w2.B - fh));
            v.Rt = v.L + fw;
            v.B = v.T + fh;
            putFf(v);
            if (max) ShowWindow(ff, 3);
            else recheck(v);
            return;
        }

        R target = half(work, left);
        if (!max && near(frame(ff), target)) {
            // already snapped that side, hop to the next monitor like windows does
            IntPtr m2 = nextMon(work, left);
            if (m2 == IntPtr.Zero) return;
            target = half(workOf(m2), !left);
        }
        if (max) ShowWindow(ff, 9);
        putFf(target);
        recheck(target);
    }

    // firefox sometimes finishes un-maximizing after we moved it and jumps back, so check again in a bit
    static void recheck(R target) {
        ffTarget = target;
        ffRedo = 5;
    }

    static R workOf(IntPtr mon) {
        MI mi = new MI();
        mi.cb = Marshal.SizeOf(typeof(MI));
        GetMonitorInfo(mon, ref mi);
        return mi.work;
    }

    static IntPtr nextMon(R work, bool left) {
        PT p;
        p.y = (work.T + work.B) / 2;
        p.x = left ? work.L - 20 : work.Rt + 20;
        return MonitorFromPoint(p, 0);
    }

    static R half(R w, bool left) {
        R h = w;
        int mid = w.L + (w.Rt - w.L) / 2;
        if (left) h.Rt = mid; else h.L = mid;
        return h;
    }

    static bool near(R a, R b) {
        return Math.Abs(a.L - b.L) < 10 && Math.Abs(a.T - b.T) < 10 && Math.Abs(a.Rt - b.Rt) < 10 && Math.Abs(a.B - b.B) < 10;
    }

    static void putFf(R vis) {
        // firefox's real window is a bit bigger than what u see (invisible borders), pad for that
        R wr;
        GetWindowRect(ff, out wr);
        R fr = frame(ff);
        int l = fr.L - wr.L, t = fr.T - wr.T, r = wr.Rt - fr.Rt, b = wr.B - fr.B;
        SetWindowPos(ff, IntPtr.Zero, vis.L - l, vis.T - t, vis.Rt - vis.L + l + r, vis.B - vis.T + t + b, 0x0014);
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
        watchOlk();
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

    static void activate(IntPtr hh, bool alt = true) {
        if (GetForegroundWindow() == hh) return;
        IntPtr fg = GetForegroundWindow();
        uint d;
        uint them = GetWindowThreadProcessId(fg, out d);
        uint me = GetCurrentThreadId();
        bool att = them != 0 && them != me && AttachThreadInput(me, them, true);
        BringWindowToTop(hh);
        SetForegroundWindow(hh);
        if (att) AttachThreadInput(me, them, false);

        if (alt && GetForegroundWindow() != hh) {
            // last resort, windows lets whoever sent the last keypress steal focus.
            // used to tap alt here but that put outlook/firefox in menu mode, 0xE8 is an unused key so nothing reacts to it
            keybd_event(0xE8, 0, 0, UIntPtr.Zero);
            keybd_event(0xE8, 0, 2, UIntPtr.Zero);
            SetForegroundWindow(hh);
            log("focus needed the fallback, worked=" + (GetForegroundWindow() == hh));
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

        R spot;
        spot.L = fr.Rt - w - bl;
        spot.T = fr.B - h - bt;
        spot.Rt = spot.L + w + bl + br;
        spot.B = spot.T + h + bt + bb;
        if (spot.L != lastSpot.L || spot.T != lastSpot.T || spot.Rt != lastSpot.Rt || spot.B != lastSpot.B) fixes = 0;
        lastSpot = spot;
        SetWindowPos(o, IntPtr.Zero, lastSpot.L, lastSpot.T, w + bl + br, h + bt + bb, 0x0014);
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
                if (mouseDown()) { settle = 2; }
                else if (on) {
                    if (IsZoomed(o)) ShowWindow(o, 9);
                    place();
                    nudge();
                    // only count it as a failed fix if outlook refused to go where we put it
                    R r;
                    GetWindowRect(o, out r);
                    if (r.L == lastSpot.L && r.T == lastSpot.T && r.Rt == lastSpot.Rt && r.B == lastSpot.B) fixes = 0;
                    else fixes++;
                }
            }
        }

        if (focusIn > 0) {
            focusIn--;
            if (focusIn == 0) {
                focusIn = -1;
                // still holding the mouse (dragging firefox around), dont steal focus yet
                if (mouseDown()) { focusIn = 2; return; }
                if (on && GetForegroundWindow() == ff && ourTab()) show(true);
            }
        }

        if (ffRedo > 0) {
            ffRedo--;
            if (ffRedo == 3 || ffRedo == 0) {
                if (mouseDown()) ffRedo = -1;
                else if (IsWindow(ff) && !IsZoomed(ff) && !IsIconic(ff) && !near(frame(ff), ffTarget)) {
                    log("firefox drifted back, putting it again");
                    putFf(ffTarget);
                }
                if (ffRedo == 0) ffRedo = -1;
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
        if (ev == 0x0A) {
            // user grabbed firefox, drop any pending snap re-checks so we dont move it mid drag
            dragging = true;
            focusIn = -1;
            ffRedo = -1;
            log("firefox drag start");
            return;
        }
        if (ev == 0x0B) {
            dragging = false;
            log("firefox drag end");
            // let windows finish the move before grabbing focus
            if (on && ourTab()) { show(false); focusIn = 2; }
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
