// SpacedeskViewerFix: oculta el boton "X" que parpadea en spacedesk Viewer a pantalla completa.
// No modifica spacedesk: oculta el boton, lo aparta y lo restaura al salir de pantalla
// completa. Plan B: agranda el Viewer en modo ventana hasta que la imagen cubra la pantalla. Compatible con el compilador incluido en Windows (C# 5).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

static class Native
{
    public delegate bool EnumProc(IntPtr h, IntPtr l);
    public delegate void WinEventProc(IntPtr hook, uint ev, IntPtr h, int idObj, int idChild, uint thread, uint time);

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)]
    public struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)]
    public struct MONITORINFO { public int Size; public RECT Monitor; public RECT Work; public uint Flags; }

    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32.dll")] public static extern bool EnumChildWindows(IntPtr h, EnumProc p, IntPtr l);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsHungAppWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr h, ref POINT p);
    [DllImport("user32.dll")] public static extern IntPtr MonitorFromWindow(IntPtr h, uint flags);
    [DllImport("user32.dll")] public static extern bool GetMonitorInfo(IntPtr m, ref MONITORINFO mi);
    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr h, uint f);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", SetLastError = true)] public static extern int SetWindowRgn(IntPtr h, IntPtr rgn, bool redraw);
    [DllImport("user32.dll")] public static extern int GetWindowRgn(IntPtr h, IntPtr rgn);
    [DllImport("gdi32.dll")] public static extern IntPtr CreateRectRgn(int a, int b, int c, int d);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr o);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] public static extern IntPtr SetWinEventHook(uint a, uint b, IntPtr mod, WinEventProc p, uint pid, uint tid, uint flags);
    [DllImport("user32.dll")] public static extern bool UnhookWinEvent(IntPtr h);
    [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool ScreenToClient(IntPtr h, ref POINT p);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int t, uint flags);
    [DllImport("user32.dll")] public static extern bool RedrawWindow(IntPtr h, ref RECT r, IntPtr rgn, uint flags);
    [DllImport("kernel32.dll")] public static extern IntPtr OpenProcess(uint a, bool i, int pid);
    [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern bool QueryFullProcessImageName(IntPtr p, int f, StringBuilder s, ref int n);
}

static class Log
{
    static string path;
    static int lines;
    const int MaxLines = 1500;

    public static string FilePath { get { return path; } }

    public static void Init()
    {
        string[] dirs = {
            AppDomain.CurrentDomain.BaseDirectory,
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SpacedeskViewerFix") };
        foreach (string d in dirs)
        {
            try
            {
                Directory.CreateDirectory(d);
                string p = Path.Combine(d, "registro.txt");
                // Conserva el registro de la sesion anterior.
                if (File.Exists(p)) File.Copy(p, Path.Combine(d, "registro-anterior.txt"), true);
                File.WriteAllText(p, "", Encoding.UTF8);
                path = p;
                return;
            }
            catch (Exception) { }
        }
    }

    public static void Write(string s)
    {
        if (path == null || lines >= MaxLines) return;
        lines++;
        try { File.AppendAllText(path, DateTime.Now.ToString("HH:mm:ss.fff") + "  " + s + "\r\n", Encoding.UTF8); }
        catch (Exception) { }
    }
}

class HotkeyWindow : NativeWindow
{
    public Action<int> Pressed;
    public HotkeyWindow() { CreateHandle(new CreateParams()); }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x0312 && Pressed != null) Pressed(m.WParam.ToInt32());
        base.WndProc(ref m);
    }
}

class Saved
{
    public IntPtr Region;
    public Native.POINT Pos; // posicion original dentro de su ventana
}

class App : ApplicationContext
{
    // Tamano maximo del boton respecto a la pantalla. El resto de ventanas no se toca.
    const double MaxW = 0.35, MaxH = 0.15;
    const int NULLREGION = 1;
    const int WS_CAPTION = 0x00C00000;
    const int Away = -3000; // fuera de la vista, dentro de su propia ventana

    readonly Dictionary<IntPtr, Saved> hidden = new Dictionary<IntPtr, Saved>();
    readonly Dictionary<int, bool> pidIsViewer = new Dictionary<int, bool>();
    readonly Dictionary<int, IntPtr> hooks = new Dictionary<int, IntPtr>();
    readonly HashSet<string> logged = new HashSet<string>();
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    readonly Native.WinEventProc eventProc; // referencia viva: la usa Windows
    readonly HotkeyWindow keys = new HotkeyWindow();
    readonly NotifyIcon tray = new NotifyIcon();
    readonly MenuItem toggleItem;

    bool enabled = true, scanning, reportedNone;
    IntPtr fullscreen = IntPtr.Zero;
    DateTime fullscreenSince, lastProcessScan = DateTime.MinValue;
    int hiddenThisSession;

    // Plan B
    IntPtr bigFrame = IntPtr.Zero;
    Native.RECT bigOld;
    bool bigWasMaximized;
    int bigTries;

    public App()
    {
        Log.Write("SpacedeskViewerFix 1.0 iniciado. " + Environment.OSVersion.VersionString +
            (Environment.Is64BitOperatingSystem ? " 64 bits" : " 32 bits") + ", pantalla " + Screen.PrimaryScreen.Bounds);

        toggleItem = new MenuItem("Ocultar la X (Ctrl+Alt+H)", delegate { Toggle(); });
        toggleItem.Checked = true;
        tray.Icon = SystemIcons.Shield;
        tray.Text = "Spacedesk Viewer Fix";
        tray.ContextMenu = new ContextMenu(new MenuItem[] {
            toggleItem,
            new MenuItem("Pantalla completa sin X (Ctrl+Alt+F)", delegate { ToggleBig(); }),
            new MenuItem("Cerrar spacedesk Viewer (Ctrl+Alt+Q)", delegate { CloseViewer(); }),
            new MenuItem("Abrir registro", delegate { OpenLog(); }),
            new MenuItem("-"),
            new MenuItem("Salir", delegate { ExitThread(); }) });
        tray.Visible = true;

        keys.Pressed = delegate(int id) { if (id == 1) Toggle(); else if (id == 2) CloseViewer(); else ToggleBig(); };
        const uint ctrlAltNoRepeat = 0x4003;
        if (!Native.RegisterHotKey(keys.Handle, 1, ctrlAltNoRepeat, (uint)Keys.H)) Log.Write("Aviso: Ctrl+Alt+H ya esta en uso.");
        if (!Native.RegisterHotKey(keys.Handle, 2, ctrlAltNoRepeat, (uint)Keys.Q)) Log.Write("Aviso: Ctrl+Alt+Q ya esta en uso.");

        if (!Native.RegisterHotKey(keys.Handle, 3, ctrlAltNoRepeat, (uint)Keys.F)) Log.Write("Aviso: Ctrl+Alt+F ya esta en uso.");

        eventProc = OnShow;
        timer.Tick += delegate { Scan(); };
        timer.Interval = 1000;
        timer.Start();
        Scan();
    }

    void OnShow(IntPtr hook, uint ev, IntPtr h, int idObj, int idChild, uint thread, uint time)
    {
        if (idObj == 0 && h != IntPtr.Zero) Scan(); // idObj 0 = la propia ventana
    }

    // ---- Procesos del Viewer ----

    static bool CheckViewer(Process p)
    {
        string name = p.ProcessName.ToLowerInvariant();
        if (name == "spacedeskviewerfix" || name == "spacedeskservice" || name == "spacedeskservicetray" || name == "spacedeskconsole") return false;
        if (name.Contains("spacedesk")) return true;
        IntPtr hp = Native.OpenProcess(0x1000, false, p.Id); // solo consulta basica
        if (hp == IntPtr.Zero) return false;
        try
        {
            StringBuilder sb = new StringBuilder(1024);
            int n = sb.Capacity;
            if (!Native.QueryFullProcessImageName(hp, 0, sb, ref n)) return false;
            string path = sb.ToString().ToLowerInvariant();
            return path.Contains("\\datronicsoft\\") && path.Contains("viewer");
        }
        finally { Native.CloseHandle(hp); }
    }

    void RefreshProcesses()
    {
        if ((DateTime.UtcNow - lastProcessScan).TotalMilliseconds < 900) return;
        lastProcessScan = DateTime.UtcNow;

        HashSet<int> alive = new HashSet<int>();
        foreach (Process p in Process.GetProcesses())
        {
            using (p)
            {
                alive.Add(p.Id);
                if (pidIsViewer.ContainsKey(p.Id)) continue;
                bool viewer = false;
                try { viewer = CheckViewer(p); } catch (Exception) { }
                pidIsViewer[p.Id] = viewer;
                if (!viewer) continue;
                Log.Write("Viewer detectado: " + p.ProcessName + " (pid " + p.Id + ")");
                // EVENT_OBJECT_SHOW: aviso inmediato cuando el Viewer muestra una ventana.
                hooks[p.Id] = Native.SetWinEventHook(0x8002, 0x8002, IntPtr.Zero, eventProc, (uint)p.Id, 0, 0);
            }
        }
        foreach (int pid in new List<int>(pidIsViewer.Keys))
        {
            if (alive.Contains(pid)) continue;
            pidIsViewer.Remove(pid);
            IntPtr hook;
            if (!hooks.TryGetValue(pid, out hook)) continue;
            if (hook != IntPtr.Zero) Native.UnhookWinEvent(hook);
            hooks.Remove(pid);
            Log.Write("Viewer cerrado (pid " + pid + ")");
        }
    }

    // ---- Ventanas ----

    static bool GetMonitor(IntPtr h, out Native.RECT r)
    {
        Native.MONITORINFO mi = new Native.MONITORINFO();
        mi.Size = Marshal.SizeOf(typeof(Native.MONITORINFO));
        bool ok = Native.GetMonitorInfo(Native.MonitorFromWindow(h, 2), ref mi);
        r = mi.Monitor;
        return ok;
    }

    // Pantalla completa = el area util cubre el monitor entero (una ventana maximizada normal no lo hace).
    static bool IsFullscreen(IntPtr h)
    {
        if (!Native.IsWindowVisible(h) || Native.IsIconic(h)) return false;
        Native.RECT m, c;
        if (!GetMonitor(h, out m) || !Native.GetClientRect(h, out c)) return false;
        Native.POINT o = new Native.POINT();
        Native.ClientToScreen(h, ref o);
        const int tol = 2;
        return o.X <= m.L + tol && o.Y <= m.T + tol && o.X + c.R >= m.R - tol && o.Y + c.B >= m.B - tol;
    }

    static string ClassOf(IntPtr h)
    {
        StringBuilder sb = new StringBuilder(256);
        Native.GetClassName(h, sb, sb.Capacity);
        return sb.ToString();
    }

    static bool IsButtonLike(IntPtr h, Native.RECT mon)
    {
        Native.RECT r;
        if (!Native.GetWindowRect(h, out r)) return false;
        int w = r.R - r.L, t = r.B - r.T;
        if (w < 4 || t < 4) return false;
        if (w > (mon.R - mon.L) * MaxW || t > (mon.B - mon.T) * MaxH) return false;
        if (r.R <= mon.L || r.L >= mon.R || r.B <= mon.T || r.T >= mon.B) return false;
        return ClassOf(h).ToLowerInvariant().Contains("button");
    }

    void Describe(IntPtr h, bool child, bool candidate)
    {
        Native.RECT r;
        Native.GetWindowRect(h, out r);
        string s = (child ? "interna " : "externa ") + "clase=" + ClassOf(h) +
            " tam=" + (r.R - r.L) + "x" + (r.B - r.T) + " pos=" + r.L + "," + r.T +
            " estilo=0x" + Native.GetWindowLong(h, -16).ToString("X8") +
            " ex=0x" + Native.GetWindowLong(h, -20).ToString("X8") + (candidate ? "  <- se oculta" : "");
        if (logged.Count < 400 && logged.Add(s)) Log.Write("Ventana " + s);
    }

    static bool HasEmptyRegion(IntPtr h)
    {
        IntPtr tmp = Native.CreateRectRgn(0, 0, 0, 0);
        int kind = Native.GetWindowRgn(h, tmp);
        Native.DeleteObject(tmp);
        return kind == NULLREGION;
    }

    void Hide(IntPtr h)
    {
        IntPtr root = Native.GetAncestor(h, 2), parent = Native.GetAncestor(h, 1);
        if (Native.IsHungAppWindow(root)) return;
        Native.RECT r;
        if (!Native.GetWindowRect(h, out r)) return;
        if (!hidden.ContainsKey(h))
        {
            Saved s = new Saved();
            s.Region = Native.CreateRectRgn(0, 0, 0, 0);
            if (Native.GetWindowRgn(h, s.Region) == 0) { Native.DeleteObject(s.Region); s.Region = IntPtr.Zero; }
            s.Pos.X = r.L; s.Pos.Y = r.T;
            Native.ScreenToClient(parent, ref s.Pos);
            hidden[h] = s;
        }
        // Tres medidas a la vez: sin area, oculto y apartado. Si el Viewer deshace una, quedan las otras.
        if (!HasEmptyRegion(h))
        {
            IntPtr empty = Native.CreateRectRgn(0, 0, 0, 0);
            if (Native.SetWindowRgn(h, empty, true) == 0) Native.DeleteObject(empty);
        }
        Native.ShowWindow(h, 0);
        bool moved = Native.SetWindowPos(h, IntPtr.Zero, Away, Away, 0, 0, 0x0001 | 0x0004 | 0x0010);
        hiddenThisSession++;
        if (hiddenThisSession <= 5)
        {
            // Borra lo que el boton ya hubiera pintado.
            Native.POINT p = new Native.POINT();
            Native.ClientToScreen(root, ref p);
            Native.RECT area = new Native.RECT();
            area.L = r.L - p.X; area.T = r.T - p.Y; area.R = r.R - p.X; area.B = r.B - p.Y;
            Native.RedrawWindow(root, ref area, IntPtr.Zero, 0x0001 | 0x0004 | 0x0080);
        }
        if (hiddenThisSession <= 20)
            Log.Write("Ocultada: clase=" + ClassOf(h) + " movida=" + moved + " visible=" + Native.IsWindowVisible(h) +
                " padre=" + ClassOf(parent));
    }

    // show: volver a mostrarla. Al salir de pantalla completa no, porque de eso se encarga el Viewer.
    void RestoreAll(bool show)
    {
        foreach (KeyValuePair<IntPtr, Saved> kv in hidden)
        {
            IntPtr h = kv.Key;
            bool alive = Native.IsWindow(h);
            if (!alive || Native.SetWindowRgn(h, kv.Value.Region, true) == 0)
            {
                if (kv.Value.Region != IntPtr.Zero) Native.DeleteObject(kv.Value.Region);
            }
            if (!alive) continue;
            Native.RECT r;
            Native.GetWindowRect(h, out r);
            Native.POINT p = new Native.POINT();
            p.X = r.L; p.Y = r.T;
            Native.ScreenToClient(Native.GetAncestor(h, 1), ref p);
            if (p.X == Away && p.Y == Away)
                Native.SetWindowPos(h, IntPtr.Zero, kv.Value.Pos.X, kv.Value.Pos.Y, 0, 0, 0x0001 | 0x0004 | 0x0010);
            if (show) Native.ShowWindow(h, 8);
        }
        hidden.Clear();
    }

    void ForgetDeadWindows()
    {
        foreach (IntPtr h in new List<IntPtr>(hidden.Keys))
        {
            if (Native.IsWindow(h)) continue;
            if (hidden[h].Region != IntPtr.Zero) Native.DeleteObject(hidden[h].Region);
            hidden.Remove(h);
        }
    }

    // ---- Plan B: modo ventana agrandado hasta que la imagen cubre el monitor ----

    static IntPtr VideoOf(IntPtr frame)
    {
        IntPtr best = IntPtr.Zero;
        long bestArea = 0;
        Native.EnumChildWindows(frame, delegate(IntPtr c, IntPtr l)
        {
            Native.RECT r;
            if (!Native.IsWindowVisible(c) || !Native.GetWindowRect(c, out r)) return true;
            long a = (long)(r.R - r.L) * (r.B - r.T);
            if (a > bestArea) { bestArea = a; best = c; }
            return true;
        }, IntPtr.Zero);
        return best;
    }

    void ToggleBig()
    {
        if (bigFrame != IntPtr.Zero) { EndBig(); return; }
        IntPtr frame = IntPtr.Zero;
        long area = 0;
        foreach (IntPtr h in ViewerWindows())
        {
            Native.RECT r;
            if (Native.IsIconic(h) || ClassOf(h) == "#32770") continue;
            if ((Native.GetWindowLong(h, -16) & WS_CAPTION) != WS_CAPTION || !Native.GetWindowRect(h, out r)) continue;
            long a = (long)(r.R - r.L) * (r.B - r.T);
            if (a > area) { area = a; frame = h; }
        }
        if (frame == IntPtr.Zero || VideoOf(frame) == IntPtr.Zero)
        {
            Log.Write("Plan B: no hay un Viewer en modo ventana.");
            tray.ShowBalloonTip(5000, "Spacedesk Viewer Fix", "Pon primero el Viewer conectado en modo ventana, no a pantalla completa.", ToolTipIcon.Info);
            return;
        }
        bigWasMaximized = Native.IsZoomed(frame);
        if (bigWasMaximized) Native.ShowWindow(frame, 9);
        Native.GetWindowRect(frame, out bigOld);
        bigFrame = frame;
        bigTries = 0;
        Log.Write("Plan B: activado.");
        AlignBig();
        Native.SetForegroundWindow(frame);
    }

    void AlignBig()
    {
        if (bigFrame == IntPtr.Zero) return;
        if (!Native.IsWindow(bigFrame)) { bigFrame = IntPtr.Zero; Log.Write("Plan B: el Viewer se cerro."); return; }
        if (Native.IsIconic(bigFrame) || Native.IsHungAppWindow(bigFrame) || bigTries >= 30) return;
        Native.RECT m, v, f;
        if (!GetMonitor(bigFrame, out m) || !Native.GetWindowRect(VideoOf(bigFrame), out v)) return;
        if (v.L == m.L && v.T == m.T && v.R == m.R && v.B == m.B) return;
        Native.GetWindowRect(bigFrame, out f);
        bigTries++;
        // Bordes, titulo, menu y barra de estado quedan fuera del monitor. 0x0400: sin limite de tamano.
        int x = m.L - (v.L - f.L), y = m.T - (v.T - f.T);
        int w = (m.R - m.L) + (f.R - f.L) - (v.R - v.L), t = (m.B - m.T) + (f.B - f.T) - (v.B - v.T);
        Native.SetWindowPos(bigFrame, new IntPtr(-1), x, y, w, t, 0x0010 | 0x0400);
        Native.GetWindowRect(VideoOf(bigFrame), out v);
        Log.Write("Plan B: imagen en " + v.L + "," + v.T + " tam=" + (v.R - v.L) + "x" + (v.B - v.T));
    }

    void EndBig()
    {
        IntPtr f = bigFrame;
        bigFrame = IntPtr.Zero;
        if (f == IntPtr.Zero || !Native.IsWindow(f)) return;
        Native.SetWindowPos(f, new IntPtr(-2), bigOld.L, bigOld.T, bigOld.R - bigOld.L, bigOld.B - bigOld.T, 0x0010);
        if (bigWasMaximized) Native.ShowWindow(f, 3);
        Log.Write("Plan B: desactivado.");
    }

    List<IntPtr> ViewerWindows()
    {
        List<IntPtr> tops = new List<IntPtr>();
        Native.EnumWindows(delegate(IntPtr h, IntPtr l)
        {
            uint pid;
            bool viewer;
            Native.GetWindowThreadProcessId(h, out pid);
            if (pidIsViewer.TryGetValue((int)pid, out viewer) && viewer && Native.IsWindowVisible(h)) tops.Add(h);
            return true;
        }, IntPtr.Zero);
        return tops;
    }

    void Scan()
    {
        if (scanning) return; // un aviso puede llegar mientras se cambia una ventana
        scanning = true;
        try
        {
            RefreshProcesses();
            AlignBig();
            List<IntPtr> tops = hooks.Count > 0 ? ViewerWindows() : new List<IntPtr>();
            IntPtr fs = tops.Find(IsFullscreen);

            if (fs == IntPtr.Zero)
            {
                if (fullscreen != IntPtr.Zero)
                    Log.Write("Fin de pantalla completa. Veces ocultada: " + hiddenThisSession);
                fullscreen = IntPtr.Zero;
                RestoreAll(false);
                timer.Interval = hooks.Count > 0 ? 300 : 1000;
                return;
            }
            if (fullscreen == IntPtr.Zero)
            {
                fullscreenSince = DateTime.UtcNow;
                hiddenThisSession = 0;
                reportedNone = false;
                Log.Write("Viewer a pantalla completa.");
            }
            fullscreen = fs;
            timer.Interval = 100;
            ForgetDeadWindows();

            Native.RECT mon;
            if (!GetMonitor(fs, out mon)) return;
            List<IntPtr> targets = new List<IntPtr>();
            foreach (IntPtr h in tops)
            {
                bool full = IsFullscreen(h);
                Describe(h, false, false);
                if (!full) continue;
                Native.EnumChildWindows(h, delegate(IntPtr c, IntPtr l)
                {
                    if (!Native.IsWindowVisible(c)) return true;
                    bool cc = IsButtonLike(c, mon);
                    Describe(c, true, cc);
                    if (cc) targets.Add(c);
                    return true;
                }, IntPtr.Zero);
            }
            if (enabled) foreach (IntPtr h in targets) Hide(h);

            if (enabled && bigFrame == IntPtr.Zero && !reportedNone && hiddenThisSession == 0 && (DateTime.UtcNow - fullscreenSince).TotalSeconds > 10)
            {
                reportedNone = true;
                Log.Write("AVISO: 10 s a pantalla completa sin encontrar ningun boton. " +
                    "Si la X se ve, esta dibujada dentro de la imagen y este metodo no puede quitarla.");
            }
        }
        catch (Exception ex)
        {
            if (logged.Add(ex.Message)) Log.Write("ERROR: " + ex);
        }
        finally { scanning = false; }
    }

    // ---- Acciones ----

    void Toggle()
    {
        enabled = !enabled;
        toggleItem.Checked = enabled;
        Log.Write(enabled ? "Ocultar: activado" : "Ocultar: desactivado");
        if (!enabled) RestoreAll(true);
        Scan();
    }

    void CloseViewer()
    {
        List<IntPtr> targets = new List<IntPtr>();
        if (fullscreen != IntPtr.Zero) targets.Add(fullscreen);
        else targets = ViewerWindows();
        Log.Write("Cerrar Viewer solicitado (" + targets.Count + " ventanas)");
        foreach (IntPtr h in targets) Native.PostMessage(h, 0x0010, IntPtr.Zero, IntPtr.Zero); // WM_CLOSE
    }

    static void OpenLog()
    {
        if (Log.FilePath == null) return;
        try { Process.Start("notepad.exe", "\"" + Log.FilePath + "\""); } catch (Exception) { }
    }

    protected override void ExitThreadCore()
    {
        timer.Stop();
        EndBig();
        RestoreAll(fullscreen != IntPtr.Zero);
        foreach (IntPtr k in hooks.Values) if (k != IntPtr.Zero) Native.UnhookWinEvent(k);
        Native.UnregisterHotKey(keys.Handle, 1);
        Native.UnregisterHotKey(keys.Handle, 2);
        Native.UnregisterHotKey(keys.Handle, 3);
        tray.Visible = false;
        Log.Write("SpacedeskViewerFix cerrado.");
        base.ExitThreadCore();
    }
}

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        // "/salir" pide a la copia en marcha que restaure todo y termine (lo usa el instalador).
        bool quit = args.Length > 0 && args[0] == "/salir";
        bool first;
        EventWaitHandle stop;
        try { stop = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\SpacedeskViewerFix_Salir", out first); }
        catch (UnauthorizedAccessException) { return; } // ya funciona una copia como administrador
        using (stop)
        {
            if (quit) { if (!first) stop.Set(); return; }
            if (!first) return; // ya esta funcionando
            Native.SetProcessDPIAware();
            Log.Init();
            App app = new App();
            System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
            t.Interval = 300;
            t.Tick += delegate { if (stop.WaitOne(0)) { t.Stop(); app.ExitThread(); } };
            t.Start();
            Application.Run(app);
        }
    }
}
