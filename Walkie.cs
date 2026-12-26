// Walkie: the "line open" sign and cut-off button for the phone call into Claude.
// It never records or stores sound. It reads only a loudness level and flips the cable's mute.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumerator { }
[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDeviceEnumerator { int EnumAudioEndpoints(int flow, int state, out IMMDeviceCollection list); }
[ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDeviceCollection { int GetCount(out int n); int Item(int i, out IMMDevice d); }
[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDevice {
    int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o);
    int OpenPropertyStore(int access, out IPropertyStore s);
}
[ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IPropertyStore { int GetCount(out int n); int GetAt(int i, out PropKey k); int GetValue(ref PropKey k, out PropVar v); }
[StructLayout(LayoutKind.Sequential)] struct PropKey { public Guid id; public int pid; }
[StructLayout(LayoutKind.Sequential)] struct PropVar { public short vt, a, b, c; public IntPtr p; public IntPtr q; }
[ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioEndpointVolume {
    int _1(); int _2(); int _3(); int _4(); int _5(); int _6(); int _7(); int _8(); int _9(); int _10(); int _11();
    int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, IntPtr ctx);
    int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
}
[ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioMeterInformation { int GetPeakValue(out float peak); }

class Endpoint {
    readonly IAudioEndpointVolume vol; readonly IAudioMeterInformation meter;
    public readonly string Name;
    Endpoint(IMMDevice d, string name) {
        Name = name; object o;
        Guid v = typeof(IAudioEndpointVolume).GUID, m = typeof(IAudioMeterInformation).GUID;
        Marshal.ThrowExceptionForHR(d.Activate(ref v, 23, IntPtr.Zero, out o)); vol = (IAudioEndpointVolume)o;
        Marshal.ThrowExceptionForHR(d.Activate(ref m, 23, IntPtr.Zero, out o)); meter = (IAudioMeterInformation)o;
    }
    public bool Muted {
        get { bool b; Marshal.ThrowExceptionForHR(vol.GetMute(out b)); return b; }
        set { Marshal.ThrowExceptionForHR(vol.SetMute(value, IntPtr.Zero)); }
    }
    public float Peak { get { float f; Marshal.ThrowExceptionForHR(meter.GetPeakValue(out f)); return f; } }

    static IEnumerable<KeyValuePair<string, IMMDevice>> Active(int flow) {
        IMMDeviceCollection list; int n;
        Marshal.ThrowExceptionForHR(((IMMDeviceEnumerator)new MMDeviceEnumerator()).EnumAudioEndpoints(flow, 1, out list));
        list.GetCount(out n);
        for (int i = 0; i < n; i++) {
            IMMDevice d; IPropertyStore s; PropVar v; list.Item(i, out d); d.OpenPropertyStore(0, out s);
            var k = new PropKey { id = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), pid = 14 };
            s.GetValue(ref k, out v);
            yield return new KeyValuePair<string, IMMDevice>(Marshal.PtrToStringUni(v.p) ?? "", d);
        }
    }
    // flow 0 = playing devices, 1 = recording devices. Exactly one match, or nothing: never guess a device.
    public static Endpoint Find(int flow, string part) {
        if (string.IsNullOrWhiteSpace(part)) return null;
        Endpoint hit = null;
        foreach (var e in Active(flow))
            if (e.Key.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0) {
                if (hit != null) return null;
                hit = new Endpoint(e.Value, e.Key);
            }
        return hit;
    }
    public static IEnumerable<string> Names(int flow) { foreach (var e in Active(flow)) yield return e.Key; }
}

class Walkie : Form {
    [DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint f);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc p, IntPtr l);
    delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);

    readonly Label sign = new Label(), info = new Label();
    readonly Button go = new Button();
    readonly System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer();
    string link; readonly Endpoint phone, claude; readonly bool trial;
    DateTime cutAt = DateTime.MinValue; IntPtr closing = IntPtr.Zero;
    HashSet<IntPtr> before; IntPtr call = IntPtr.Zero;
    bool open; DateTime lastPhone, lastClaude;

    static string Cfg(string key) {
        string f = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "walkie.local.txt");
        if (File.Exists(f)) foreach (var l in File.ReadAllLines(f))
            if (l.StartsWith(key + "=")) return l.Substring(key.Length + 1).Trim();
        return "";
    }
    static HashSet<IntPtr> ChromeWindows() {
        var set = new HashSet<IntPtr>();
        EnumWindows((h, l) => {
            var c = new StringBuilder(64); GetClassName(h, c, 64);
            if (IsWindowVisible(h) && c.ToString() == "Chrome_WidgetWin_1") set.Add(h);
            return true;
        }, IntPtr.Zero);
        return set;
    }
    static string Title(IntPtr h) { var s = new StringBuilder(256); GetWindowText(h, s, 256); return s.ToString(); }

    Walkie() {
        link = Cfg("link"); phone = Endpoint.Find(1, Cfg("phone")); claude = Endpoint.Find(0, Cfg("claude"));
        trial = Cfg("phone") == "" && Cfg("claude") == "";   // no cables: laptop speaker and mic carry the sound
        Text = "Walkie"; TopMost = true; FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
        ClientSize = new Size(300, 150); StartPosition = FormStartPosition.Manual; Font = new Font("Segoe UI", 10);
        Location = new Point(Screen.PrimaryScreen.WorkingArea.Right - 330, 20);
        sign.SetBounds(0, 0, 300, 54); sign.TextAlign = ContentAlignment.MiddleCenter; sign.Font = new Font("Segoe UI", 15, FontStyle.Bold);
        info.SetBounds(12, 58, 276, 42);
        go.SetBounds(12, 104, 276, 36); go.FlatStyle = FlatStyle.Flat;
        go.Click += (s, e) => { if (open) Cut(); else if (!HasLink) PasteLink(); else OpenLine(); };
        Controls.AddRange(new Control[] { sign, info, go });
        FormClosing += (s, e) => Cut();
        tick.Interval = 250; tick.Tick += (s, e) => Tick(); tick.Start();
        if (phone != null) phone.Muted = true;   // shut until the line is opened
        Draw();
    }
    bool HasLink { get { return link.StartsWith("https://meet.google.com/"); } }
    bool Ready { get { return trial || (phone != null && claude != null); } }
    void PasteLink() {
        var t = Clipboard.GetText().Trim();
        if (t.StartsWith("meet.google.com/")) t = "https://" + t;
        if (!System.Text.RegularExpressions.Regex.IsMatch(t, "^https://meet\\.google\\.com/[a-z]{3}-[a-z]{4}-[a-z]{3}$")) {
            info.Text = "Copy your Google Meet link first, then click here again."; return;
        }
        var f = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "walkie.local.txt");
        var keep = new List<string>();
        if (File.Exists(f)) foreach (var l in File.ReadAllLines(f)) if (!l.StartsWith("link=")) keep.Add(l);
        keep.Add("link=" + t); File.WriteAllLines(f, keep.ToArray());
        link = t; Clipboard.Clear(); Draw();
    }
    void OpenLine() {
        if (!Ready || !HasLink) return;
        before = ChromeWindows(); call = IntPtr.Zero; lastPhone = lastClaude = DateTime.MinValue;
        Process.Start(new ProcessStartInfo("chrome.exe", "--new-window --app=\"" + link + "\"") { UseShellExecute = true });
        if (phone != null) phone.Muted = false;
        open = true;
        SetThreadExecutionState(0x80000001);     // keep the PC awake while the line is open
        Draw();
    }
    void Cut() {
        if (phone != null) phone.Muted = true;   // first: Claude stops hearing the phone at once
        if (call != IntPtr.Zero && IsWindow(call)) { PostMessage(call, 0x0010, IntPtr.Zero, IntPtr.Zero); closing = call; cutAt = DateTime.Now; }
        call = IntPtr.Zero; open = false; SetThreadExecutionState(0x80000000); Draw();
    }
    void Tick() {
        if (closing != IntPtr.Zero) {   // never claim the line is closed while the call window is still up
            if (!IsWindow(closing)) closing = IntPtr.Zero;
            else if ((DateTime.Now - cutAt).TotalSeconds > 2) {
                sign.Text = "CLOSE THE CALL WINDOW"; sign.BackColor = Color.FromArgb(190, 30, 30);
                info.Text = "Chrome did not close the call. Close it by hand."; return;
            }
            if (!open) Draw();
        }
        if (!open) return;
        if (call == IntPtr.Zero) {
            foreach (var h in ChromeWindows()) if (!before.Contains(h) && Title(h).Contains("Meet")) { call = h; break; }
        } else if (!IsWindow(call)) { Cut(); return; }   // call window closed: shut the line too
        if (phone != null && phone.Peak > 0.01f) lastPhone = DateTime.Now;
        if (claude != null && claude.Peak > 0.01f) lastClaude = DateTime.Now;
        Draw();
    }
    static string Ago(DateTime t) {
        if (t == DateTime.MinValue) return "not yet";
        var s = (int)(DateTime.Now - t).TotalSeconds;
        return s < 2 ? "now" : s < 60 ? s + " s ago" : s / 60 + " min ago";
    }
    void Draw() {
        bool heard = open && lastPhone != DateTime.MinValue;
        sign.Text = !open ? "Line closed" : heard ? "PHONE CONNECTED" : "Line open";
        sign.BackColor = !open ? Color.FromArgb(60, 64, 72) : heard ? Color.FromArgb(190, 30, 30) : Color.FromArgb(178, 106, 0);
        sign.ForeColor = Color.White;
        info.Text = open && trial ? "Trial: laptop speaker and mic carry the call.\nThe call window shows who is on." : open ? "Phone heard: " + Ago(lastPhone) + "\nClaude heard: " + Ago(lastClaude)
            : !Ready ? "Sound cable not found. Check walkie.local.txt." : !HasLink ? "Copy your Google Meet link, then click below." : "The phone can't reach Claude.";
        go.Text = open ? "Cut off" : HasLink ? "Open line" : "Paste link"; go.Enabled = open || Ready;
    }
    [STAThread] static void Main(string[] a) {
        if (a.Length > 0 && a[0] == "--devices") {   // writes device names, for setup and tests
            var o = new List<string>();
            foreach (var n in Endpoint.Names(0)) o.Add("play   " + n);
            foreach (var n in Endpoint.Names(1)) o.Add("record " + n);
            File.WriteAllLines(a[1], o.ToArray()); return;
        }
        bool first; using (new Mutex(true, "WalkieOneOnly", out first)) { if (first) Application.Run(new Walkie()); }
    }
}
