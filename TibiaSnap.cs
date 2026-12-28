// TibiaSnap - press your hotkey (default End) in Tibia -> Tibia saves its OWN screenshot ->
// TibiaSnap shows it fullscreen so you can drag a box and copy the part you want.
//
// TibiaSnap only LOOKS at whether your hotkey is pressed (GetAsyncKeyState). It does
// not block, change or send any keys, and never reads from or touches the Tibia
// client. It only watches Tibia's screenshot folder for the new file.
//
// Written for the C# 5 compiler that ships with Windows (.NET Framework 4.x).

using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("TibiaSnap")]
[assembly: System.Reflection.AssemblyProduct("TibiaSnap")]
[assembly: System.Reflection.AssemblyVersion("1.6.5.0")]

namespace TibiaSnap
{
    // ======================================================================
    // What's new - newest first. Shown in a small window after an update.
    // ======================================================================
    static class ChangeLog
    {
        public static readonly string[][] Entries =
        {
            new string[] { "1.6.5",
                "Fix: after your key, only the screenshot of that key opens - not one of Tibia's automatic ones (level up, death, low health ...) that happens to come right then." },
            new string[] { "1.6.4",
                "snap.log notes how smooth dragging was (to find any lag that's left)." },
            new string[] { "1.6.3",
                "Dragging a selection is smoother: in the see-through viewer only the little size label is redrawn while you drag, not the whole marked area." },
            new string[] { "1.6.2",
                "Automatic updates wait until Tibia isn't the active window - nothing pops up while you play (\"Check for updates\" still works right away)." },
            new string[] { "1.6.1",
                "Small improvements." },
            new string[] { "1.6.0",
                "New (off by default, tray menu): \"Show TibiaTimers in screenshots\" - your timers, cards and pictures from TibiaTimers appear in the screenshot too (only while TibiaTimers is running).",
                "Selecting an area feels smooth again on big screens (no stutter when you start or stop dragging)." },
            new string[] { "1.5.12",
                "The screenshot window opens faster again on big screens (the picture is enlarged on all processor cores)." },
            new string[] { "1.5.11",
                "The screenshot window opens faster on big screens." },
            new string[] { "1.5.10",
                "Bug fixes.",
                "TibiaSnap notes how long each step of a screenshot takes in snap.log (settings folder), so slow moments can be traced." },
            new string[] { "1.5.9",
                "TibiaSnap gives Tibia priority for the CPU, so it can never slow the game down." },
            new string[] { "1.5.8",
                "Smoother." },
            new string[] { "1.5.7",
                "Smoother." },
            new string[] { "1.5.6",
                "Smoother." },
            new string[] { "1.5.5",
                "Bug fixes." },
            new string[] { "1.5.4",
                "Smoother." },
            new string[] { "1.5.3",
                "Bug fixes." },
            new string[] { "1.5.2",
                "Smoother." },
            new string[] { "1.5.1",
                "Small improvements." },
            new string[] { "1.5.0",
                "Right-click while dragging now only cancels the box. Right-click again (or without a box) closes the viewer.",
                "New: Ctrl + your screenshot key (e.g. Ctrl+End) opens your latest screenshot without taking a new one.",
                "See-through mode: the screenshot is now a bit grey and darker with a gold frame, so you can tell it apart from the live game. The area you mark stays in full colour.",
                "The hint at the top now sits on the screenshot itself instead of the top of the monitor." },
            new string[] { "1.4.3",
                "The area you're marking is now always fully solid (100%) - only the rest of the screenshot is see-through.",
                "Fixed the marked area sometimes showing up see-through.",
                "Custom see-through window fixed: text no longer gets cut off on scaled screens." },
            new string[] { "1.4.2",
                "Play mode is now the default: the screenshot opens see-through (40%), the marked area stays 100%, and your keys stay in Tibia. You can switch back to solid under tray > See-through viewer." },
            new string[] { "1.4.1",
                "See-through viewer now lines up exactly with your Tibia game window, so the screenshot sits right on top of the live game (it opens on the monitor Tibia is on)." },
            new string[] { "1.4.0",
                "New: see-through viewer (tray > See-through viewer). Watch your hunt through the screenshot while you crop.",
                "The area you're marking stays fully visible, the rest is see-through. What you copy is always the normal 100% screenshot.",
                "'Play mode' preset: screenshot at 40%, marked area 100%, and your keyboard stays in Tibia so your hotkeys keep working while you crop.",
                "Or set both values yourself under 'Custom...'." },
            new string[] { "1.3.0",
                "Opens a lot faster: no more slow folder scan on every key press, and the screenshot is prepared quicker.",
                "New: choose what happens when you press the key (tray > When I press the key): open the crop window, just copy the whole screenshot to your clipboard, or keep it for later so nothing pops up mid-hunt.",
                "Double-click the tray icon to crop your latest screenshot anytime.",
                "Small messages (like 'Copied') now show as a little box in the corner that never steals focus from Tibia, and can't be hidden by Windows notification settings." },
            new string[] { "1.2.0",
                "New built-in crop: drag a box over the screenshot and it's copied to your clipboard instantly. No more waiting for the Windows Snipping Tool.",
                "Enter or double-click copies the whole screenshot.",
                "Crops are also saved to Pictures\\TibiaSnap (you can turn that off in the tray menu).",
                "Choose which monitor the screenshot opens on (tray menu > Open on monitor).",
                "Much faster: new screenshots are picked up instantly and shown sharper on high-res / scaled screens.",
                "This 'What's new' window after updates :)",
                "\"Check for updates\" now always shows a popup with the result." },
            new string[] { "1.1.0",
                "Fixed the 'no new screenshot' warning showing up even though everything was set up right.",
                "TibiaSnap now updates itself." },
        };

        // all changes newer than 'from' (or just the newest version if from is null)
        public static string TextSince(Version from)
        {
            StringBuilder sb = new StringBuilder();
            Version fromN = from == null ? null : Updater.Normalize(from);
            foreach (string[] e in Entries)
            {
                Version v = Updater.Normalize(new Version(e[0]));
                if (fromN != null && v <= fromN) continue;
                sb.Append("v").Append(e[0]).Append("\r\n");
                for (int i = 1; i < e.Length; i++) sb.Append("  \u2022 ").Append(e[i]).Append("\r\n");
                sb.Append("\r\n");
                if (fromN == null) break;
            }
            return sb.ToString().TrimEnd();
        }

        public static string All()
        {
            return TextSince(new Version(0, 0));
        }
    }

    static class Program
    {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [DllImport("shcore.dll")] static extern int SetProcessDpiAwareness(int value);

        [STAThread]
        static void Main(string[] args)
        {
            try { System.Diagnostics.Process.GetCurrentProcess().PriorityClass = System.Diagnostics.ProcessPriorityClass.BelowNormal; } catch { }
            // real pixels on scaled (125%/150%) screens = sharp image, no Windows stretching
            try { SetProcessDpiAwareness(2); }        // per monitor (Win 8.1+)
            catch { try { SetProcessDPIAware(); } catch { } }

            int ai = Array.IndexOf(args, "--after-update");
            bool afterUpdate = ai >= 0;
            Version updatedFrom = null;
            if (afterUpdate && ai + 1 < args.Length)
            {
                Version v;
                if (Version.TryParse(args[ai + 1], out v)) updatedFrom = v;
            }

            bool created;
            using (Mutex m = new Mutex(true, "TibiaSnap_SingleInstance", out created))
            {
                if (!created)
                {
                    bool got = false;
                    if (afterUpdate)
                    {
                        // the old version is still closing - wait for it
                        try { got = m.WaitOne(15000); }
                        catch (AbandonedMutexException) { got = true; }
                    }
                    if (!got)
                    {
                        MessageBox.Show("TibiaSnap is already running (look in your tray).", "TibiaSnap");
                        return;
                    }
                }
                Updater.CleanupOld();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayApp(afterUpdate, updatedFrom));
            }
        }
    }

    // ======================================================================
    // Auto-update from GitHub Releases (github.com/AlexFrr/TibiaSnap)
    // ======================================================================
    static class Updater
    {
        public const string Repo = "AlexFrr/TibiaSnap";

        public static Version Current
        {
            get { return System.Reflection.Assembly.GetExecutingAssembly().GetName().Version; }
        }

        public static string CurrentText
        {
            get { Version v = Current; return v.Major + "." + v.Minor + "." + v.Build; }
        }

        static string ExePath { get { return Application.ExecutablePath; } }

        public static void CleanupOld()
        {
            string old = ExePath + ".old";
            for (int i = 0; i < 10 && File.Exists(old); i++)
            {
                try { File.Delete(old); }
                catch { Thread.Sleep(300); }
            }
        }

        public static Version Normalize(Version v)
        {
            return new Version(v.Major, v.Minor, Math.Max(v.Build, 0), Math.Max(v.Revision, 0));
        }

        public static bool TryGetNewer(out Version newVersion, out string url)
        {
            newVersion = null;
            url = null;

            System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072; // TLS 1.2
            string json;
            using (System.Net.WebClient wc = new System.Net.WebClient())
            {
                wc.Headers.Add("User-Agent", "TibiaSnap-Updater");
                wc.Headers.Add("Accept", "application/vnd.github+json");
                json = wc.DownloadString("https://api.github.com/repos/" + Repo + "/releases/latest");
            }

            Match tag = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"v?([0-9]+(\\.[0-9]+){1,3})\"");
            Match asset = Regex.Match(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]*/TibiaSnap\\.exe)\"", RegexOptions.IgnoreCase);
            if (!tag.Success || !asset.Success) return false;

            Version latest = Normalize(new Version(tag.Groups[1].Value));
            if (latest <= Normalize(Current)) return false;

            newVersion = latest;
            url = asset.Groups[1].Value;
            return true;
        }

        // Downloads the new exe, swaps it in and starts it. Caller exits the app after.
        public static void DownloadAndSwap(string url)
        {
            string exe = ExePath;
            string tmp = exe + ".new";
            string old = exe + ".old";

            System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072;
            using (System.Net.WebClient wc = new System.Net.WebClient())
            {
                wc.Headers.Add("User-Agent", "TibiaSnap-Updater");
                wc.DownloadFile(url, tmp);
            }

            byte[] head = new byte[2];
            long len;
            using (FileStream fs = File.OpenRead(tmp))
            {
                len = fs.Length;
                fs.Read(head, 0, 2);
            }
            if (len < 10000 || head[0] != 'M' || head[1] != 'Z')
            {
                File.Delete(tmp);
                throw new Exception("downloaded file doesn't look like TibiaSnap.exe");
            }

            if (File.Exists(old)) File.Delete(old);
            File.Move(exe, old);      // Windows allows renaming a running exe
            try { File.Move(tmp, exe); }
            catch { File.Move(old, exe); throw; }

            Process.Start(exe, "--after-update " + CurrentText);
        }
    }

    // ======================================================================
    // Settings (%APPDATA%\TibiaSnap\settings.ini)
    // ======================================================================
    // asks TibiaTimers (if it's running) for a picture of what it shows over Tibia - nothing happens without it
    static class TimersLink
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string cls, string title);
        [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr h, uint msg, IntPtr w, IntPtr l, uint flags, uint timeout, out IntPtr result);

        public static IntPtr Find() { try { return FindWindow(null, "TibiaTimers snap link"); } catch { return IntPtr.Zero; } }

        public static Bitmap Grab()
        {
            try
            {
                IntPtr h = Find();
                if (h == IntPtr.Zero) return null;
                Stopwatch sw = Stopwatch.StartNew();
                IntPtr r;
                SendMessageTimeout(h, 0x8000 + 77, IntPtr.Zero, IntPtr.Zero, 0x2 /* abort if hung */, 1500, out r);
                if (r != new IntPtr(1)) { SnapLog.Write("TibiaTimers didn't send its picture"); return null; }
                string f = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TibiaTimers", "snap_overlay.png");
                using (FileStream fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (Image im = Image.FromStream(fs))
                {
                    Bitmap b = new Bitmap(im);
                    SnapLog.Write("TibiaTimers picture in " + sw.ElapsedMilliseconds + " ms");
                    return b;
                }
            }
            catch (Exception ex) { SnapLog.Write("TibiaTimers picture failed: " + ex.Message); return null; }
        }
    }

    class Settings
    {
        public string Folder;
        public bool Enabled = true;
        public bool OwnViewer = true;
        public string CropMode = "builtin";   // builtin | snip | none
        public bool SaveCrops = true;
        public bool ObsOverlay = false;       // OBS Browser Source link
        public bool WithTimers = false;       // put what TibiaTimers shows (if it's running) into the screenshot
        public int ObsPort = 47812;
        public string OnPress = "viewer";     // viewer | copy | later
        public int ViewOpacity = 40;          // see-through viewer: whole screenshot %  (default = play mode)
        public int SelOpacity = 100;          // marked area %
        public bool KeepFocus = true;         // keyboard stays in Tibia while cropping
        public bool PlayDefaultApplied = false;
        public string Monitor = "mouse";      // mouse | primary | \\.\DISPLAYn
        public Keys HotkeyKey = Keys.End;
        public Keys HotkeyMods = Keys.None;

        public string HotkeyName
        {
            get { return new KeysConverter().ConvertToString(HotkeyKey | HotkeyMods); }
        }

        static string SettingsDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TibiaSnap"); }
        }
        static string SettingsFile
        {
            get { return Path.Combine(SettingsDir, "settings.ini"); }
        }
        public static string DefaultFolder
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    @"Tibia\packages\Tibia\screenshots");
            }
        }
        public static string CropsFolder
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "TibiaSnap"); }
        }

        public static Settings Load()
        {
            Settings s = new Settings();
            s.Folder = DefaultFolder;
            bool hasCropMode = false;
            bool legacyNoSnip = false;
            try
            {
                if (File.Exists(SettingsFile))
                {
                    foreach (string line in File.ReadAllLines(SettingsFile))
                    {
                        int i = line.IndexOf('=');
                        if (i <= 0) continue;
                        string key = line.Substring(0, i).Trim();
                        string val = line.Substring(i + 1).Trim();
                        int n;
                        if (key == "Folder" && val.Length > 0) s.Folder = val;
                        else if (key == "Enabled") s.Enabled = val == "1";
                        else if (key == "OwnViewer") s.OwnViewer = val == "1";
                        else if (key == "CropMode" && (val == "builtin" || val == "snip" || val == "none")) { s.CropMode = val; hasCropMode = true; }
                        else if (key == "AutoSnip") legacyNoSnip = val == "0";
                        else if (key == "SaveCrops") s.SaveCrops = val == "1";
                        else if (key == "ObsOverlay") s.ObsOverlay = val == "1";
                        else if (key == "ObsPort") { if (int.TryParse(val, out n) && n > 1024 && n < 65536) s.ObsPort = n; }
                        else if (key == "OnPress" && (val == "viewer" || val == "copy" || val == "later")) s.OnPress = val;
                        else if (key == "WithTimers") s.WithTimers = val.Trim() == "1";
                        else if (key == "ViewOpacity") { if (int.TryParse(val, out n)) s.ViewOpacity = Math.Max(10, Math.Min(100, n)); }
                        else if (key == "SelOpacity") { } // marked area is always 100% now
                        else if (key == "KeepFocus") s.KeepFocus = val == "1";
                        else if (key == "PlayDefaultApplied") s.PlayDefaultApplied = val == "1";
                        else if (key == "Monitor" && val.Length > 0) s.Monitor = val;
                        else if (key == "HotkeyKey") { if (int.TryParse(val, out n) && n > 0) s.HotkeyKey = (Keys)n; }
                        else if (key == "HotkeyMods") { if (int.TryParse(val, out n)) s.HotkeyMods = (Keys)n & Keys.Modifiers; }
                    }
                }
            }
            catch { }
            if (!hasCropMode && legacyNoSnip) s.CropMode = "none";
            // one time: older versions saved 'solid' as the default -> switch to play mode
            // (custom values someone picked themselves are kept)
            if (!s.PlayDefaultApplied)
            {
                if (s.ViewOpacity == 100 && s.SelOpacity == 100 && !s.KeepFocus)
                {
                    s.ViewOpacity = 40;
                    s.SelOpacity = 100;
                    s.KeepFocus = true;
                }
                s.PlayDefaultApplied = true;
                s.Save();
            }
            return s;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(SettingsDir);
                File.WriteAllLines(SettingsFile, new string[] {
                    "Folder=" + Folder,
                    "Enabled=" + (Enabled ? "1" : "0"),
                    "OwnViewer=" + (OwnViewer ? "1" : "0"),
                    "CropMode=" + CropMode,
                    "SaveCrops=" + (SaveCrops ? "1" : "0"),
                    "ObsOverlay=" + (ObsOverlay ? "1" : "0"),
                    "ObsPort=" + ObsPort,
                    "OnPress=" + OnPress,
                    "WithTimers=" + (WithTimers ? "1" : "0"),
                    "ViewOpacity=" + ViewOpacity,
                    "SelOpacity=" + SelOpacity,
                    "KeepFocus=" + (KeepFocus ? "1" : "0"),
                    "PlayDefaultApplied=" + (PlayDefaultApplied ? "1" : "0"),
                    "Monitor=" + Monitor,
                    "HotkeyKey=" + (int)HotkeyKey,
                    "HotkeyMods=" + (int)HotkeyMods
                });
            }
            catch { }
        }
    }

    // ======================================================================
    // Screenshot loaded + pre-scaled to the target monitor (done off the UI thread)
    // ======================================================================
    class PreparedImage : IDisposable
    {
        public Bitmap Original;      // full resolution, used for cropping
        public Bitmap Scaled;        // already fitted to the screen, so drawing is instant
        public Bitmap Dim;           // see-through: slightly grey + darker, so you can tell it apart from the live game
        public Rectangle ScreenBounds;
        public Rectangle ImageRect;  // where Scaled sits inside the window
        public float ScaleX, ScaleY;
        public string Path;

        // target = where to put the image inside 'screen' (e.g. exactly over Tibia's game area);
        // Rectangle.Empty = fit to the whole screen
        [ThreadStatic] public static Bitmap Overlay;   // TibiaTimers' picture to put on top (or null)

        public static void AddOverlayPublic(Bitmap b) { AddOverlay(b); }

        static void AddOverlay(Bitmap orig)
        {
            Bitmap o = Overlay;
            if (o == null || orig == null) return;
            try
            {
                using (Graphics g = Graphics.FromImage(orig))
                {
                    // Tibia saves its screenshot at the game's size; TibiaTimers drew at the window's size: stretch to fit
                    g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.DrawImage(o, new Rectangle(0, 0, orig.Width, orig.Height));
                }
            }
            catch { }
        }

        public static PreparedImage Load(string path, Rectangle screen, Rectangle target, bool makeDim)
        {
            Bitmap orig = null;
            Stopwatch sw = Stopwatch.StartNew();
            try
            {
                orig = LoadOriginal(path);
                AddOverlay(orig);
                long tRead = sw.ElapsedMilliseconds;

                int w, h;
                Rectangle imageRect;
                if (target.Width > 0 && target.Height > 0)
                {
                    w = target.Width;
                    h = target.Height;
                    imageRect = target;
                }
                else
                {
                    float fit = Math.Min((float)screen.Width / orig.Width, (float)screen.Height / orig.Height);
                    w = Math.Max(1, (int)Math.Round(orig.Width * fit));
                    h = Math.Max(1, (int)Math.Round(orig.Height * fit));
                    imageRect = new Rectangle((screen.Width - w) / 2, (screen.Height - h) / 2, w, h);
                }

                Bitmap scaled = null;
                if (w != orig.Width || h != orig.Height)
                {
                    try { scaled = ScaleFast(orig, w, h); } catch { scaled = null; }
                }
                if (scaled == null)
                {
                scaled = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
                using (Graphics g = Graphics.FromImage(scaled))
                using (ImageAttributes ia = new ImageAttributes())
                {
                    g.InterpolationMode = (w == orig.Width && h == orig.Height) ? InterpolationMode.NearestNeighbor
                        : InterpolationMode.Bilinear; // fast; crops still come from the full-res original
                    g.PixelOffsetMode = PixelOffsetMode.HighSpeed;
                    g.CompositingMode = CompositingMode.SourceCopy;
                    ia.SetWrapMode(WrapMode.TileFlipXY); // no dark edges
                    g.DrawImage(orig, new Rectangle(0, 0, w, h), 0, 0, orig.Width, orig.Height, GraphicsUnit.Pixel, ia);
                }
                }

                long tScale = sw.ElapsedMilliseconds;
                PreparedImage p = new PreparedImage();
                p.Original = orig;
                p.Scaled = scaled;
                if (makeDim) p.Dim = MakeDim(scaled);
                p.Timing = "read " + tRead + " ms, " + orig.Width + "x" + orig.Height + " -> " + w + "x" + h + " in " + (tScale - tRead) + " ms" +
                           (makeDim ? ", dimmed copy " + (sw.ElapsedMilliseconds - tScale) + " ms" : "");
                p.ScaleX = (float)w / orig.Width;
                p.ScaleY = (float)h / orig.Height;
                p.Path = path;
                p.ScreenBounds = screen;
                p.ImageRect = imageRect;
                return p;
            }
            catch
            {
                if (orig != null) orig.Dispose();
                throw;
            }
        }

        public string Timing = "";

        // bilinear resize straight on the pixels, on all cores (GDI+ took ~0.6 s for 2560x1369 -> 3840x2053)
        static Bitmap ScaleFast(Bitmap src, int w, int h)
        {
            int sw = src.Width, sh = src.Height;
            BitmapData sd = src.LockBits(new Rectangle(0, 0, sw, sh), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            int[] sp = new int[sw * sh];
            try { for (int y = 0; y < sh; y++) Marshal.Copy(new IntPtr(sd.Scan0.ToInt64() + (long)y * sd.Stride), sp, y * sw, sw); }
            finally { src.UnlockBits(sd); }
            int[] dp = new int[w * h];
            // source position of each column (16.16 fixed point, pixel centres lined up)
            int[] x0 = new int[w], fx = new int[w];
            for (int x = 0; x < w; x++)
            {
                double sx = (x + 0.5) * sw / w - 0.5;
                if (sx < 0) sx = 0;
                int ix = (int)sx; if (ix >= sw - 1) { ix = sw - 2; sx = sw - 1; }
                x0[x] = ix; fx[x] = (int)((sx - ix) * 256);
            }
            System.Threading.Tasks.Parallel.For(0, h, y =>
            {
                double sy = (y + 0.5) * sh / h - 0.5;
                if (sy < 0) sy = 0;
                int iy = (int)sy; if (iy >= sh - 1) { iy = sh - 2; sy = sh - 1; }
                int fy = (int)((sy - iy) * 256), gy = 256 - fy;
                int r0 = iy * sw, r1 = r0 + sw, o = y * w;
                for (int x = 0; x < w; x++)
                {
                    int a = sp[r0 + x0[x]], b = sp[r0 + x0[x] + 1], c = sp[r1 + x0[x]], d = sp[r1 + x0[x] + 1];
                    int f = fx[x], gx = 256 - f;
                    int px = 0;
                    for (int sh8 = 0; sh8 < 32; sh8 += 8)
                    {
                        int top = ((a >> sh8) & 255) * gx + ((b >> sh8) & 255) * f;
                        int bot = ((c >> sh8) & 255) * gx + ((d >> sh8) & 255) * f;
                        px |= (((top * gy + bot * fy) >> 16) & 255) << sh8;
                    }
                    dp[o + x] = px;
                }
            });
            // premultiplied: GDI+ draws this kind several times faster (the viewer redraws while you drag a selection);
            // a screenshot is fully opaque, so the pixel values are the same
            Bitmap dst = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            BitmapData dd = dst.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
            try { for (int y = 0; y < h; y++) Marshal.Copy(dp, y * w, new IntPtr(dd.Scan0.ToInt64() + (long)y * dd.Stride), w); }
            finally { dst.UnlockBits(dd); }
            return dst;
        }

        // 35% colour, 80% brightness - straight on the pixels, on all cores (GDI+'s colour matrix took long on big screens)
        static Bitmap MakeDim(Bitmap src)
        {
            try { return MakeDimFast(src); } catch { }
            return MakeDimSlow(src);
        }

        static Bitmap MakeDimFast(Bitmap src)
        {
            const float sat = 0.35f, bright = 0.80f;
            int w = src.Width, h = src.Height;
            Rectangle r = new Rectangle(0, 0, w, h);
            BitmapData d = src.LockBits(r, ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            int stride = d.Stride;
            byte[] px = new byte[stride * h];
            try { Marshal.Copy(d.Scan0, px, 0, px.Length); }
            finally { src.UnlockBits(d); }
            System.Threading.Tasks.Parallel.For(0, h, y =>
            {
                int i = y * stride;
                for (int x = 0; x < w; x++, i += 4)
                {
                    float b = px[i], g = px[i + 1], rr = px[i + 2];
                    float l = 0.299f * rr + 0.587f * g + 0.114f * b;
                    float nr = (l + (rr - l) * sat) * bright, ng = (l + (g - l) * sat) * bright, nb = (l + (b - l) * sat) * bright;
                    px[i] = (byte)(nb > 255 ? 255 : nb); px[i + 1] = (byte)(ng > 255 ? 255 : ng); px[i + 2] = (byte)(nr > 255 ? 255 : nr);
                }
            });
            Bitmap dim = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            BitmapData o = dim.LockBits(r, ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
            try { Marshal.Copy(px, 0, o.Scan0, Math.Min(px.Length, o.Stride * h)); }
            finally { dim.UnlockBits(o); }
            return dim;
        }

        static Bitmap MakeDimSlow(Bitmap src)
        {
            const float sat = 0.35f, bright = 0.80f;
            const float lr = 0.299f, lg = 0.587f, lb = 0.114f;
            float[][] m =
            {
                new float[] { ((1 - sat) * lr + sat) * bright, (1 - sat) * lr * bright, (1 - sat) * lr * bright, 0, 0 },
                new float[] { (1 - sat) * lg * bright, ((1 - sat) * lg + sat) * bright, (1 - sat) * lg * bright, 0, 0 },
                new float[] { (1 - sat) * lb * bright, (1 - sat) * lb * bright, ((1 - sat) * lb + sat) * bright, 0, 0 },
                new float[] { 0, 0, 0, 1, 0 },
                new float[] { 0, 0, 0, 0, 1 }
            };
            Bitmap dim = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(dim))
            using (ImageAttributes ia = new ImageAttributes())
            {
                ia.SetColorMatrix(new ColorMatrix(m));
                g.CompositingMode = CompositingMode.SourceCopy;
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.DrawImage(src, new Rectangle(0, 0, src.Width, src.Height), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel, ia);
            }
            return dim;
        }

        // full decode into memory, so the file isn't locked; throws while Tibia is still writing
        public static Bitmap LoadOriginal(string path)
        {
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (Image tmp = Image.FromStream(fs, false, false))   // no extra check pass: new Bitmap() reads it all anyway
                return new Bitmap(tmp);
        }

        public void Dispose()
        {
            if (Original != null) { Original.Dispose(); Original = null; }
            if (Scaled != null) { Scaled.Dispose(); Scaled = null; }
            if (Dim != null) { Dim.Dispose(); Dim = null; }
        }
    }

    // ======================================================================
    // Fullscreen viewer with built-in crop
    //   drag = copy that part, Enter / double-click = copy whole,
    //   Esc / right-click / middle-click = close
    // ======================================================================
    class ViewerForm : Form
    {
        readonly PreparedImage img;
        readonly bool cropEnabled;
        readonly bool showHint;
        readonly bool saveCrops;
        readonly Action<string> notify;
        readonly bool keepFocus;   // keyboard stays in Tibia while the viewer is open
        readonly bool seeThrough;  // some transparency is on
        readonly int selOpacity;
        SelWindow selWin;          // solid copy of the marked area, on top of the see-through viewer
        public SelWindow MarkedWindow { get { return selWin; } }

        bool dragging;
        bool hintVisible = true;
        Point dragStart;
        Rectangle sel = Rectangle.Empty;

        static readonly Font HintFont = new Font("Segoe UI", 10f);
        static readonly Font SizeFont = new Font("Segoe UI", 9f, FontStyle.Bold);
        static readonly SolidBrush Shade = new SolidBrush(Color.FromArgb(140, 0, 0, 0));
        static readonly SolidBrush PillBrush = new SolidBrush(Color.FromArgb(190, 20, 20, 24));
        static readonly Pen SelPen = new Pen(Color.FromArgb(255, 232, 178, 54), 2f);
        static readonly Pen FramePen = new Pen(Color.FromArgb(255, 232, 178, 54), 3f);

        const int WS_EX_NOACTIVATE = 0x08000000;

        protected override bool ShowWithoutActivation { get { return keepFocus; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                if (keepFocus) cp.ExStyle |= WS_EX_NOACTIVATE;
                return cp;
            }
        }

        public ViewerForm(PreparedImage img, string cropMode, bool saveCrops, Action<string> notify,
                          int viewOpacity, int selOpacity, bool keepFocus)
        {
            this.img = img;
            this.cropEnabled = cropMode == "builtin";
            this.showHint = cropMode != "snip"; // hint would end up in the Snipping Tool shot
            this.saveCrops = saveCrops;
            this.notify = notify;
            this.keepFocus = keepFocus;
            this.selOpacity = selOpacity;
            this.seeThrough = viewOpacity < 100 || selOpacity < 100;
            if (viewOpacity < 100) Opacity = viewOpacity / 100.0;

            Text = "TibiaSnap - " + System.IO.Path.GetFileName(img.Path);
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = img.ScreenBounds;
            BackColor = Color.Black;
            TopMost = true;
            KeyPreview = true;
            ShowInTaskbar = false;
            Cursor = cropEnabled ? Cursors.Cross : Cursors.Default;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque, true);
        }

        public int PaintCount;   // goes up whenever the viewer looks different (for OBS)
        bool rendering;

        // the viewer exactly as it looks on screen, drawn into any picture (for OBS)
        public void RenderTo(Graphics g)
        {
            rendering = true;
            try { OnPaint(new PaintEventArgs(g, ClientRectangle)); }
            finally { rendering = false; }
        }

        // while dragging: how long drawing takes (written to snap.log when you let go)
        long dragPaintTicks; int dragPaints, dragMoves;

        protected override void OnPaint(PaintEventArgs e)
        {
            long t0 = Stopwatch.GetTimestamp();
            try { PaintInner(e); }
            finally { if (dragging) { dragPaintTicks += Stopwatch.GetTimestamp() - t0; dragPaints++; } }
        }

        void PaintInner(PaintEventArgs e)
        {
            if (!rendering) PaintCount++;
            Graphics g = e.Graphics;
            Rectangle ir = img.ImageRect;

            // black bars + image (straight copy, already scaled)
            g.CompositingMode = CompositingMode.SourceCopy;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            using (Region bars = new Region(ClientRectangle))
            {
                bars.Exclude(ir);
                g.FillRegion(Brushes.Black, bars);
            }
            g.DrawImage(img.Dim ?? img.Scaled, ir);
            if (seeThrough)
            {
                g.CompositingMode = CompositingMode.SourceOver;
                g.PixelOffsetMode = PixelOffsetMode.Default;
                g.DrawRectangle(FramePen, ir.X + 1, ir.Y + 1, ir.Width - 3, ir.Height - 3); // "this is the screenshot" frame
            }

            g.CompositingMode = CompositingMode.SourceOver;
            g.PixelOffsetMode = PixelOffsetMode.Default;

            if (dragging && sel.Width > 0 && sel.Height > 0)
            {
                if (!seeThrough)
                {
                    // solid mode: darken everything outside the box
                    int W = ClientSize.Width, H = ClientSize.Height;
                    g.FillRectangle(Shade, 0, 0, W, sel.Top);
                    g.FillRectangle(Shade, 0, sel.Bottom, W, H - sel.Bottom);
                    g.FillRectangle(Shade, 0, sel.Top, sel.Left, sel.Height);
                    g.FillRectangle(Shade, sel.Right, sel.Top, W - sel.Right, sel.Height);
                    g.DrawRectangle(SelPen, sel.X, sel.Y, sel.Width - 1, sel.Height - 1);
                }
                // (see-through mode: the solid SelWindow on top shows the box + border)

                Rectangle src = ToSource(sel);
                DrawPill(g, src.Width + " x " + src.Height, SizeFont, new Point(sel.Left, sel.Bottom + 6), false);
            }
            else if (showHint && hintVisible)
            {
                string close = keepFocus ? "Right-click = close" : "Esc / right-click = close";
                string whole = keepFocus ? "Double-click = whole screenshot" : "Enter = whole screenshot";
                string hint = cropEnabled
                    ? "Drag to copy a part   \u00B7   " + whole + "   \u00B7   " + close
                    : (keepFocus ? "Double-click = copy screenshot" : "Enter = copy screenshot") + "   \u00B7   " + close;
                DrawPill(g, hint, HintFont, new Point(ir.X + ir.Width / 2, ir.Y + 18), true);
            }
        }

        void DrawPill(Graphics g, string text, Font font, Point at, bool centered)
        {
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            SizeF sz = g.MeasureString(text, font);
            float x = centered ? at.X - sz.Width / 2 - 10 : at.X;
            RectangleF r = new RectangleF(x, at.Y, sz.Width + 20, sz.Height + 8);
            g.FillRectangle(PillBrush, r);
            g.DrawString(text, font, Brushes.White, r.X + 10, r.Y + 4);
        }

        // ---- for OBS: a copy of what matters, written on every mouse move, read by OBS without waiting for this window ----
        public class ObsSnap { public bool Open, Marking, Hint, SeeThrough; public Rectangle Sel; public string Size = ""; public int W, H; public float Opacity = 1f; }
        readonly object obsLock = new object();
        ObsSnap obsSnap = new ObsSnap();

        void Snap()
        {
            ObsSnap n = new ObsSnap();
            n.Open = Visible && !IsDisposed;
            n.Marking = Marking;
            n.Hint = HintShown;
            n.SeeThrough = seeThrough;
            n.Sel = sel;
            n.Size = Marking ? SizeText : "";
            n.W = Width; n.H = Height;
            n.Opacity = (float)Opacity;
            lock (obsLock) obsSnap = n;
        }

        public ObsSnap GetSnap() { lock (obsLock) return obsSnap; }

        protected override void OnShown(EventArgs e) { base.OnShown(e); Snap(); }
        protected override void OnVisibleChanged(EventArgs e) { base.OnVisibleChanged(e); Snap(); }

        // ---- for OBS: the parts that change while you mark an area are sent separately (small), the screenshot itself stays ----
        public bool Marking { get { return dragging && sel.Width > 0 && sel.Height > 0; } }
        public Rectangle Selection { get { return sel; } }
        public bool SeeThrough { get { return seeThrough; } }
        public bool HintShown { get { return !Marking && showHint && hintVisible; } }

        // bars + screenshot + frame (+ the hint), without anything of the marking
        public void RenderBase(Graphics g) { RenderBase(g, HintShown); }

        public void RenderBase(Graphics g, bool withHint)
        {
            Rectangle ir = img.ImageRect;
            g.CompositingMode = CompositingMode.SourceCopy;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            using (Region bars = new Region(ClientRectangle))
            {
                bars.Exclude(ir);
                g.FillRegion(Brushes.Black, bars);
            }
            g.DrawImage(img.Dim ?? img.Scaled, ir);
            g.CompositingMode = CompositingMode.SourceOver;
            g.PixelOffsetMode = PixelOffsetMode.Default;
            if (seeThrough) g.DrawRectangle(FramePen, ir.X + 1, ir.Y + 1, ir.Width - 3, ir.Height - 3);
            if (withHint)
            {
                string close = keepFocus ? "Right-click = close" : "Esc / right-click = close";
                string whole = keepFocus ? "Double-click = whole screenshot" : "Enter = whole screenshot";
                string hint = cropEnabled
                    ? "Drag to copy a part   \u00B7   " + whole + "   \u00B7   " + close
                    : (keepFocus ? "Double-click = copy screenshot" : "Enter = copy screenshot") + "   \u00B7   " + close;
                DrawPill(g, hint, HintFont, new Point(ir.X + ir.Width / 2, ir.Y + 18), true);
            }
        }

        // the screenshot undimmed, as the marked area shows it (OBS cuts the marked part out of this)
        public void RenderPlain(Graphics g)
        {
            Rectangle ir = img.ImageRect;
            g.CompositingMode = CompositingMode.SourceCopy;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            using (Region bars = new Region(ClientRectangle))
            {
                bars.Exclude(ir);
                g.FillRegion(Brushes.Black, bars);
            }
            g.DrawImage(img.Scaled, ir);
            g.CompositingMode = CompositingMode.SourceOver;
            g.PixelOffsetMode = PixelOffsetMode.Default;
        }

        public string SizeText { get { Rectangle src = ToSource(sel); return src.Width + " x " + src.Height; } }

        // the little "123 x 45" size label under the marked area: its picture and where it goes
        public Bitmap RenderSizePill(out Rectangle where)
        {
            Rectangle src = ToSource(sel);
            string text = src.Width + " x " + src.Height;
            using (Bitmap tmp = new Bitmap(1, 1))
            using (Graphics tg = Graphics.FromImage(tmp))
            {
                SizeF sz = tg.MeasureString(text, SizeFont);
                where = new Rectangle(sel.Left, sel.Bottom + 6, (int)Math.Ceiling(sz.Width + 20), (int)Math.Ceiling(sz.Height + 8));
            }
            Bitmap b = new Bitmap(where.Width, where.Height, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.Clear(Color.Transparent);
                DrawPill(g, text, SizeFont, new Point(0, 0), false);
            }
            return b;
        }

        // screen selection -> pixels in the full-res screenshot
        Rectangle ToSource(Rectangle s)
        {
            Rectangle ir = img.ImageRect;
            int x1 = (int)Math.Floor((s.Left - ir.X) / img.ScaleX);
            int y1 = (int)Math.Floor((s.Top - ir.Y) / img.ScaleY);
            int x2 = (int)Math.Ceiling((s.Right - ir.X) / img.ScaleX);
            int y2 = (int)Math.Ceiling((s.Bottom - ir.Y) / img.ScaleY);
            x1 = Math.Max(0, Math.Min(x1, img.Original.Width));
            y1 = Math.Max(0, Math.Min(y1, img.Original.Height));
            x2 = Math.Max(0, Math.Min(x2, img.Original.Width));
            y2 = Math.Max(0, Math.Min(y2, img.Original.Height));
            return Rectangle.FromLTRB(x1, y1, x2, y2);
        }

        Rectangle MakeSel(Point a, Point b)
        {
            Rectangle r = Rectangle.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));
            return Rectangle.Intersect(r, img.ImageRect);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Right && dragging) { CancelDrag(); return; } // 1st right-click: drop the box
            if (e.Button == MouseButtons.Right || e.Button == MouseButtons.Middle) { Close(); return; }
            if (e.Button == MouseButtons.Left && cropEnabled && e.Clicks == 1)
            {
                dragging = true;
                hintVisible = false;
                dragStart = e.Location;
                sel = Rectangle.Empty;
                if (seeThrough && selWin == null)
                {
                    selWin = new SelWindow(img, selOpacity);
                    selWin.Owner = this; // always stays above the viewer
                }
                Invalidate(); // whole screen changes once (shade / hint gone)
                Snap();
            }
        }

        void CancelDrag()
        {
            dragging = false;
            sel = Rectangle.Empty;
            if (selWin != null) selWin.Hide();
            hintVisible = true;
            Invalidate();
            Snap();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!dragging) return;
            dragMoves++;
            Rectangle old = sel;
            sel = MakeSel(dragStart, e.Location);
            if (selWin != null)
                selWin.Place(sel, new Rectangle(Left + sel.X, Top + sel.Y, sel.Width, sel.Height));
            if (seeThrough)
            {
                // see-through: the box itself is the small window on top - here only the size label moves,
                // so only its old and new spot are redrawn (not the whole selected area of a 4K screen)
                Invalidate(new Rectangle(old.Left - 4, old.Bottom, 200, 50));
                Invalidate(new Rectangle(sel.Left - 4, sel.Bottom, 200, 50));
            }
            else
            {
                // only repaint the area that changed (+ room for the size label)
                Rectangle u = old.IsEmpty ? sel : sel.IsEmpty ? old : Rectangle.Union(old, sel);
                Invalidate(new Rectangle(u.X - 4, u.Y - 4, u.Width + 160, u.Height + 50));
            }
            Snap();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left || !dragging) return;
            dragging = false;
            if (dragMoves > 0)
                SnapLog.Write("drag: " + dragMoves + " mouse moves, " + dragPaints + " redraws, " +
                              (dragPaints > 0 ? (dragPaintTicks * 1000.0 / Stopwatch.Frequency / dragPaints).ToString("0.0") : "0") + " ms each");
            dragMoves = 0; dragPaints = 0; dragPaintTicks = 0;
            if (selWin != null) selWin.Hide();
            Snap();
            if (sel.Width >= 4 && sel.Height >= 4)
            {
                Rectangle src = ToSource(sel);
                if (src.Width > 0 && src.Height > 0)
                {
                    Finish(img.Original.Clone(src, PixelFormat.Format32bppArgb));
                    return;
                }
            }
            sel = Rectangle.Empty;
            Invalidate();
            Snap();
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button == MouseButtons.Left) CopyWhole();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) Close();
            else if (e.KeyCode == Keys.Enter || (e.Control && e.KeyCode == Keys.C)) CopyWhole();
        }

        void CopyWhole()
        {
            dragging = false;
            Finish(new Bitmap(img.Original));
        }

        // clipboard (as image + PNG for Discord etc.), then save in the background
        void Finish(Bitmap result)
        {
            if (selWin != null) selWin.Hide();
            Hide(); // get out of your way right away, copying can take a moment for big shots
            bool copied = ClipboardHelper.SetImage(result);
            Close();

            bool save = saveCrops;
            Action<string> n = notify;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                string msg = copied ? "Copied to clipboard" : "Couldn't use the clipboard";
                try
                {
                    if (save)
                    {
                        Directory.CreateDirectory(Settings.CropsFolder);
                        string file = System.IO.Path.Combine(Settings.CropsFolder,
                            "TibiaSnap_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff") + ".png");
                        result.Save(file, ImageFormat.Png);
                        msg += copied ? " + saved." : ", but saved it to Pictures\\TibiaSnap.";
                    }
                    else msg += ".";
                }
                catch (Exception ex) { msg += ". (Saving failed: " + ex.Message + ")"; }
                finally { result.Dispose(); }
                if (n != null) n(msg);
            });
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            lock (obsLock) obsSnap = new ObsSnap();   // closed: OBS stops showing it right away
            if (selWin != null && !selWin.IsDisposed) selWin.Close();
            img.Dispose();
            base.OnFormClosed(e);
        }
    }

    // The marked area, drawn in its own window so it can be less transparent (or solid)
    // than the rest of the see-through viewer. Click-through and never takes focus.
    class SelWindow : Form
    {
        const int WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000;
        readonly PreparedImage img;
        Rectangle sel;
        static readonly Pen Border = new Pen(Color.FromArgb(255, 232, 178, 54), 2f);

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | 0x8 /*WS_EX_TOPMOST*/;
                return cp;
            }
        }

        public SelWindow(PreparedImage img, int opacityPct)
        {
            this.img = img;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            BackColor = Color.Black;
            MinimumSize = new Size(1, 1);
            if (opacityPct < 100) Opacity = opacityPct / 100.0;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque, true);
        }

        [DllImport("user32.dll")]
        static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        const uint SWP_NOACTIVATE = 0x0010, SWP_SHOWWINDOW = 0x0040;

        // selClient = box inside the viewer, screenRect = same box in screen coordinates
        public void Place(Rectangle selClient, Rectangle screenRect)
        {
            sel = selClient;
            if (screenRect.Width < 2 || screenRect.Height < 2)
            {
                if (Visible) Hide();
                return;
            }
            if (!Visible)
            {
                Bounds = screenRect;
                Show();
            }
            // move + force it above the see-through viewer every time (topmost, no focus)
            SetWindowPos(Handle, HWND_TOPMOST, screenRect.X, screenRect.Y, screenRect.Width, screenRect.Height,
                SWP_NOACTIVATE | SWP_SHOWWINDOW);
            Invalidate();
            Update(); // paint now, not "sometime later"
        }

        public void RenderTo(Graphics g) { OnPaint(new PaintEventArgs(g, ClientRectangle)); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle ir = img.ImageRect;
            g.CompositingMode = CompositingMode.SourceCopy;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(img.Scaled, new Rectangle(0, 0, sel.Width, sel.Height),
                new Rectangle(sel.X - ir.X, sel.Y - ir.Y, sel.Width, sel.Height), GraphicsUnit.Pixel);
            g.CompositingMode = CompositingMode.SourceOver;
            g.PixelOffsetMode = PixelOffsetMode.Default;
            g.DrawRectangle(Border, 1, 1, ClientSize.Width - 2, ClientSize.Height - 2);
        }
    }

    // ======================================================================
    // Custom see-through settings
    // ======================================================================
    class SeeThroughForm : Form
    {
        public int ViewOpacity;
        public bool KeepFocus;
        readonly TrackBar viewBar;
        readonly Label viewLbl;
        readonly CheckBox focusBox;

        public SeeThroughForm(int view, bool keepFocus)
        {
            Text = "TibiaSnap - See-through viewer";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = true;
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9.5f);
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            // everything stacked top to bottom and sized by Windows -> nothing can overlap
            TableLayoutPanel t = new TableLayoutPanel();
            t.ColumnCount = 1;
            t.AutoSize = true;
            t.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            t.Padding = new Padding(14);
            t.Location = new Point(0, 0);

            Label info = new Label();
            info.AutoSize = true;
            info.MaximumSize = new Size(440, 0);
            info.Margin = new Padding(3, 3, 3, 12);
            info.Text = "How visible the screenshot is. Lower = you see more of Tibia behind it.\n" +
                        "The area you're marking is always shown at 100%, and what you copy is always the normal screenshot.";
            t.Controls.Add(info);

            viewLbl = new Label();
            viewLbl.AutoSize = true;
            viewLbl.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            t.Controls.Add(viewLbl);

            viewBar = new TrackBar();
            viewBar.Minimum = 2;   // 10%
            viewBar.Maximum = 20;  // 100%
            viewBar.TickFrequency = 2;
            viewBar.SmallChange = 1;
            viewBar.LargeChange = 2;
            viewBar.Value = Math.Max(2, Math.Min(20, (int)Math.Round(view / 5.0)));
            viewBar.Width = 440;
            viewBar.Margin = new Padding(3, 3, 3, 10);
            viewBar.ValueChanged += (s, e) => UpdateLabel();
            t.Controls.Add(viewBar);

            focusBox = new CheckBox();
            focusBox.AutoSize = true;
            focusBox.Text = "Keep my keyboard in Tibia while cropping (hotkeys keep working)";
            focusBox.Checked = keepFocus;
            focusBox.Margin = new Padding(3, 3, 3, 14);
            t.Controls.Add(focusBox);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.FlowDirection = FlowDirection.RightToLeft;
            buttons.AutoSize = true;
            buttons.Dock = DockStyle.Fill;
            buttons.Margin = new Padding(0);

            Button cancel = new Button();
            cancel.Text = "Cancel";
            cancel.AutoSize = true;
            cancel.MinimumSize = new Size(90, 30);
            cancel.DialogResult = DialogResult.Cancel;
            buttons.Controls.Add(cancel);

            Button ok = new Button();
            ok.Text = "Save";
            ok.AutoSize = true;
            ok.MinimumSize = new Size(90, 30);
            ok.DialogResult = DialogResult.OK;
            buttons.Controls.Add(ok);

            t.Controls.Add(buttons);
            Controls.Add(t);

            AcceptButton = ok;
            CancelButton = cancel;
            UpdateLabel();

            FormClosing += (s, e) =>
            {
                ViewOpacity = viewBar.Value * 5;
                KeepFocus = focusBox.Checked;
            };
        }

        void UpdateLabel()
        {
            viewLbl.Text = "Screenshot visibility: " + (viewBar.Value * 5) + "%";
        }
    }

    static class ClipboardHelper
    {
        // as a normal image + PNG (Discord etc. keep full quality). Must run on the UI thread.
        public static bool SetImage(Bitmap img)
        {
            for (int i = 0; i < 3; i++)
            {
                try
                {
                    DataObject d = new DataObject();
                    d.SetImage(img);
                    MemoryStream png = new MemoryStream();
                    img.Save(png, ImageFormat.Png);
                    d.SetData("PNG", false, png);
                    Clipboard.SetDataObject(d, true);
                    return true;
                }
                catch { Thread.Sleep(60); } // clipboard busy
            }
            return false;
        }
    }

    // ======================================================================
    // Small message box in the corner. Never takes focus away from Tibia and
    // can't be hidden by Windows notification settings / Do Not Disturb.
    // ======================================================================
    class Toast : Form
    {
        const int WS_EX_TOPMOST = 0x8, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000;
        static Toast current;
        readonly System.Windows.Forms.Timer life;

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
                return cp;
            }
        }

        // call on the UI thread
        public static void Popup(string text, bool warning)
        {
            if (current != null && !current.IsDisposed) current.Close();
            current = new Toast(text, warning);
            current.Show();
        }

        Toast(string text, bool warning)
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            BackColor = Color.FromArgb(28, 28, 32);
            Opacity = 0.94;

            Panel accent = new Panel();
            accent.Dock = DockStyle.Left;
            accent.Width = 5;
            accent.BackColor = warning ? Color.FromArgb(230, 90, 70) : Color.FromArgb(232, 178, 54);
            Controls.Add(accent);

            Label l = new Label();
            l.AutoSize = true;
            l.MaximumSize = new Size(420, 0);
            l.Font = new Font("Segoe UI", 10f);
            l.ForeColor = Color.White;
            l.Text = text;
            l.Location = new Point(16, 10);
            Controls.Add(l);

            Size pref = l.GetPreferredSize(new Size(420, 0));
            ClientSize = new Size(pref.Width + 32, pref.Height + 20);

            Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            Location = new Point(wa.Right - Width - 16, wa.Bottom - Height - 16);

            l.Click += (s, e) => Close();
            Click += (s, e) => Close();

            life = new System.Windows.Forms.Timer();
            life.Interval = warning ? 5000 : 2200;
            life.Tick += (s, e) => { life.Stop(); Close(); };
            life.Start();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            life.Stop();
            life.Dispose();
            base.OnFormClosed(e);
        }
    }

    // ======================================================================
    // "Press a key" window for choosing the hotkey
    // ======================================================================
    class HotkeyForm : Form
    {
        public Keys PickedKey = Keys.None;
        public Keys PickedMods = Keys.None;

        public HotkeyForm(string current)
        {
            Text = "TibiaSnap - Change hotkey";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = true;
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(400, 130);
            KeyPreview = true;

            Label hint = new Label();
            hint.Dock = DockStyle.Fill;
            hint.TextAlign = ContentAlignment.MiddleCenter;
            hint.Font = new Font("Segoe UI", 10f);
            hint.Text = "Now: " + current + "\n\nPress the key (or combo like Ctrl+F12) you use\nfor \"Take Screenshot\" in Tibia.\n\nEsc = cancel";
            Controls.Add(hint);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            Keys mods = keyData & Keys.Modifiers;

            if (key == Keys.Escape && mods == Keys.None)
            {
                DialogResult = DialogResult.Cancel;
                return true;
            }
            if (key == Keys.ControlKey || key == Keys.ShiftKey || key == Keys.Menu ||
                key == Keys.LWin || key == Keys.RWin || key == Keys.None)
                return true;

            PickedKey = key;
            PickedMods = mods;
            DialogResult = DialogResult.OK;
            return true;
        }
    }

    // ======================================================================
    // "What's new" window
    // ======================================================================
    class WhatsNewForm : Form
    {
        public WhatsNewForm(string title, string text)
        {
            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = true;
            AutoScaleMode = AutoScaleMode.Font;
            Font = new Font("Segoe UI", 10f);
            ClientSize = new Size(520, 340);

            TextBox box = new TextBox();
            box.Multiline = true;
            box.ReadOnly = true;
            box.ScrollBars = ScrollBars.Vertical;
            box.BorderStyle = BorderStyle.None;
            box.BackColor = SystemColors.Window;
            box.Text = text;
            box.Dock = DockStyle.Fill;

            Panel inner = new Panel();
            inner.Dock = DockStyle.Fill;
            inner.Padding = new Padding(14);
            inner.BackColor = SystemColors.Window;
            inner.Controls.Add(box);

            Button ok = new Button();
            ok.Text = "Nice";
            ok.Width = 100;
            ok.Height = 32;
            ok.DialogResult = DialogResult.OK;
            ok.Click += (s, e) => Close();

            FlowLayoutPanel bottom = new FlowLayoutPanel();
            bottom.Dock = DockStyle.Bottom;
            bottom.FlowDirection = FlowDirection.RightToLeft;
            bottom.Height = 48;
            bottom.Padding = new Padding(8);
            bottom.Controls.Add(ok);

            Controls.Add(inner);
            Controls.Add(bottom);
            AcceptButton = ok;
            Shown += (s, e) => { box.SelectionLength = 0; ok.Focus(); };
        }
    }

    // ======================================================================
    // Tray app
    // ======================================================================
    class TrayApp : ApplicationContext
    {
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vKey);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr hWnd, StringBuilder sb, int max);
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr handle);

        const int VK_SHIFT = 0x10, VK_CONTROL = 0x11, VK_MENU = 0x12;
        const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string AppName = "TibiaSnap";
        static readonly string[] ImageExts = { ".png", ".jpg", ".jpeg", ".bmp" };

        NotifyIcon tray;
        System.Windows.Forms.Timer keyTimer;
        System.Windows.Forms.Timer updateTimer;
        Control invoker; // to get back onto the UI thread
        Settings settings;

        ToolStripMenuItem enabledItem, viewerItem, saveCropsItem, autostartItem, hotkeyItem, openLatestItem;
        ToolStripMenuItem cropMenu, monitorMenu, pressMenu, seeMenu, seeOff, seePlay, seeCustom;

        ViewerForm currentViewer;
        bool keyWasDown;
        volatile bool busy;
        volatile bool updating;
        volatile string lastOpened;

        // folder watcher: tells us about the new screenshot the moment Tibia writes it
        FileSystemWatcher watcher;
        readonly object evLock = new object();
        string lastEventPath;
        DateTime lastEventUtc;
        readonly AutoResetEvent fileSignal = new AutoResetEvent(false);

        public TrayApp(bool afterUpdate, Version updatedFrom)
        {
            settings = Settings.Load();

            invoker = new Control();
            IntPtr forceHandle = invoker.Handle;

            tray = new NotifyIcon();
            tray.Icon = MakeIcon();
            tray.ContextMenuStrip = BuildMenu();
            tray.Visible = true;
            tray.DoubleClick += (s, e) => OpenLatestNow();
            UpdateTooltip();

            if (autostartItem.Checked) SetAutostart(true); // keep path current if the exe moved

            if (!Directory.Exists(settings.Folder))
            {
                MessageBox.Show(
                    "Couldn't find the Tibia screenshot folder here:\n\n" + settings.Folder +
                    "\n\nPick it in the next window. (If it doesn't exist yet, take one screenshot in Tibia first.)",
                    "TibiaSnap", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ChooseFolder();
            }
            SetupWatcher();
            ApplyObs();

            keyTimer = new System.Windows.Forms.Timer();
            keyTimer.Interval = 20;
            keyTimer.Tick += OnTick;
            keyTimer.Start();

            if (afterUpdate)
            {
                string notes = ChangeLog.TextSince(updatedFrom);
                // shown once Tibia isn't the active window (never pops up while you play)
                System.Windows.Forms.Timer wn = new System.Windows.Forms.Timer();
                wn.Interval = 3000;
                wn.Tick += (s2, e2) =>
                {
                    if (TibiaIsActive()) return;
                    wn.Stop(); wn.Dispose();
                    if (notes.Length > 0) new WhatsNewForm("TibiaSnap updated to v" + Updater.CurrentText + "!", notes).Show();
                    else ShowTip("Updated to v" + Updater.CurrentText + "!", ToolTipIcon.Info);
                };
                wn.Start();
            }
            else
                ShowTip("Running in your tray. Press " + settings.HotkeyName + " in Tibia to open the screenshot.", ToolTipIcon.Info);

            updateTimer = new System.Windows.Forms.Timer();
            updateTimer.Interval = 15000;
            updateTimer.Tick += (s, e) => { updateTimer.Interval = 3 * 60 * 60 * 1000; CheckForUpdates(false); };
            updateTimer.Start();
        }

        // ================= menu =================

        ContextMenuStrip menuCache;

        ContextMenuStrip BuildMenu()
        {
            if (menuCache != null) return menuCache;
            ContextMenuStrip menu = new ContextMenuStrip();

            ToolStripMenuItem title = new ToolStripMenuItem("TibiaSnap v" + Updater.CurrentText);
            title.Enabled = false;
            title.Font = new Font(title.Font, FontStyle.Bold);
            menu.Items.Add(title);
            menu.Items.Add(new ToolStripSeparator());

            enabledItem = new ToolStripMenuItem("Enabled");
            enabledItem.CheckOnClick = true;
            enabledItem.Checked = settings.Enabled;
            enabledItem.CheckedChanged += (s, e) => { settings.Enabled = enabledItem.Checked; settings.Save(); UpdateTooltip(); };
            menu.Items.Add(enabledItem);

            // crop mode
            cropMenu = new ToolStripMenuItem("Crop with");
            AddCropOption("Built-in crop (fast, copies to clipboard)", "builtin");
            AddCropOption("Windows Snipping Tool", "snip");
            AddCropOption("Nothing, just show the screenshot", "none");

            // what the hotkey does
            pressMenu = new ToolStripMenuItem("When I press the key");
            AddPressOption("Open the crop window (default)", "viewer");
            AddPressOption("Just copy the whole screenshot to clipboard", "copy");
            AddPressOption("Nothing pops up - crop later (double-click tray icon)", "later");
            menu.Items.Add(pressMenu);
            menu.Items.Add(cropMenu);

            // monitor (rebuilt every time the menu opens, in case monitors changed)
            monitorMenu = new ToolStripMenuItem("Open on monitor");
            monitorMenu.DropDownItems.Add("..."); // placeholder so the arrow shows
            menu.Items.Add(monitorMenu);

            // see-through viewer
            seeMenu = new ToolStripMenuItem("See-through viewer");
            seeOff = new ToolStripMenuItem("Off - solid (100% / 100%)");
            seeOff.Click += (s, e) => SetSeeThrough(100, 100, false);
            seePlay = new ToolStripMenuItem("Play mode (default) - see the game behind it (40% / marked 100%, keys stay in Tibia)");
            seePlay.Click += (s, e) => SetSeeThrough(PlayView, PlaySel, true);
            seeCustom = new ToolStripMenuItem("Custom...");
            seeCustom.Click += (s, e) =>
            {
                using (SeeThroughForm f = new SeeThroughForm(settings.ViewOpacity, settings.KeepFocus))
                    if (f.ShowDialog() == DialogResult.OK) SetSeeThrough(f.ViewOpacity, 100, f.KeepFocus);
            };
            seeMenu.DropDownItems.Add(seeOff);
            seeMenu.DropDownItems.Add(seePlay);
            seeMenu.DropDownItems.Add(seeCustom);
            menu.Items.Add(seeMenu);
            UpdateSeeChecks();
            menu.Opening += (s, e) => RebuildMonitorMenu();

            saveCropsItem = new ToolStripMenuItem("Also save crops to Pictures\\TibiaSnap");
            saveCropsItem.CheckOnClick = true;
            saveCropsItem.Checked = settings.SaveCrops;
            saveCropsItem.CheckedChanged += (s, e) => { settings.SaveCrops = saveCropsItem.Checked; settings.Save(); };
            menu.Items.Add(saveCropsItem);

            ToolStripMenuItem timersItem = new ToolStripMenuItem("Show TibiaTimers in screenshots");
            timersItem.CheckOnClick = true;
            timersItem.Checked = settings.WithTimers;
            timersItem.CheckedChanged += (s, e) =>
            {
                settings.WithTimers = timersItem.Checked; settings.Save();
                if (timersItem.Checked && TimersLink.Find() == IntPtr.Zero)
                    ShowTip("Switched on - it works while TibiaTimers is running (it isn't right now).", ToolTipIcon.Info);
            };
            menu.Items.Add(timersItem);

            viewerItem = new ToolStripMenuItem("Use TibiaSnap's fullscreen viewer");
            viewerItem.CheckOnClick = true;
            viewerItem.Checked = settings.OwnViewer;
            viewerItem.CheckedChanged += (s, e) => { settings.OwnViewer = viewerItem.Checked; settings.Save(); };
            menu.Items.Add(viewerItem);

            ToolStripMenuItem obsMenu = new ToolStripMenuItem("OBS");
            ToolStripMenuItem obsOn = new ToolStripMenuItem("Show the viewer in OBS (Browser Source link)");
            obsOn.CheckOnClick = true;
            obsOn.Checked = settings.ObsOverlay;
            obsOn.CheckedChanged += (s, e) =>
            {
                settings.ObsOverlay = obsOn.Checked; settings.Save(); ApplyObs();
                if (obsOn.Checked) ShowTip("OBS: Sources > + > Browser, paste the link (copied), set it to the size of your Tibia game area and place it over your Tibia capture.", ToolTipIcon.Info);
                if (obsOn.Checked) CopyObsLink();
            };
            obsMenu.DropDownItems.Add(obsOn);
            obsMenu.DropDownItems.Add("Copy OBS link", null, (s, e) => CopyObsLink());
            menu.Items.Add(obsMenu);

            autostartItem = new ToolStripMenuItem("Start with Windows");
            autostartItem.CheckOnClick = true;
            autostartItem.Checked = IsAutostartOn();
            autostartItem.CheckedChanged += (s, e) => SetAutostart(autostartItem.Checked);
            menu.Items.Add(autostartItem);

            menu.Items.Add(new ToolStripSeparator());
            hotkeyItem = new ToolStripMenuItem("", null, (s, e) => ChangeHotkey());
            menu.Items.Add(hotkeyItem);
            menu.Items.Add("Change screenshot folder...", null, (s, e) => ChooseFolder());
            menu.Items.Add("Open screenshot folder", null, (s, e) => OpenFolder());
            menu.Items.Add("Open saved crops", null, (s, e) => OpenCropsFolder());
            openLatestItem = new ToolStripMenuItem("Open latest screenshot", null, (s, e) => OpenLatestNow());
            menu.Items.Add(openLatestItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Check for updates", null, (s, e) => CheckForUpdates(true));
            menu.Items.Add("What's new", null, (s, e) => new WhatsNewForm("TibiaSnap - What's new", ChangeLog.All()).Show());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Exit", null, (s, e) => ExitApp());

            menuCache = menu;
            return menu;
        }

        void AddCropOption(string label, string value)
        {
            ToolStripMenuItem it = new ToolStripMenuItem(label);
            it.Checked = settings.CropMode == value;
            it.Click += (s, e) =>
            {
                settings.CropMode = value;
                settings.Save();
                foreach (ToolStripItem other in cropMenu.DropDownItems)
                {
                    ToolStripMenuItem mi = other as ToolStripMenuItem;
                    if (mi != null) mi.Checked = mi == it;
                }
            };
            cropMenu.DropDownItems.Add(it);
        }

        const int PlayView = 40, PlaySel = 100;

        void SetSeeThrough(int view, int sel, bool keep)
        {
            settings.ViewOpacity = view;
            settings.SelOpacity = sel;
            settings.KeepFocus = keep;
            settings.Save();
            UpdateSeeChecks();
        }

        void UpdateSeeChecks()
        {
            bool off = settings.ViewOpacity == 100 && settings.SelOpacity == 100 && !settings.KeepFocus;
            bool play = settings.ViewOpacity == PlayView && settings.SelOpacity == PlaySel && settings.KeepFocus;
            seeOff.Checked = off;
            seePlay.Checked = play;
            seeCustom.Checked = !off && !play;
            seeCustom.Text = seeCustom.Checked
                ? "Custom... (" + settings.ViewOpacity + "%, marked area 100%" + (settings.KeepFocus ? ", keys stay in Tibia" : "") + ")"
                : "Custom...";
        }

        void AddPressOption(string label, string value)
        {
            ToolStripMenuItem it = new ToolStripMenuItem(label);
            it.Checked = settings.OnPress == value;
            it.Click += (s, e) =>
            {
                settings.OnPress = value;
                settings.Save();
                foreach (ToolStripItem other in pressMenu.DropDownItems)
                {
                    ToolStripMenuItem mi = other as ToolStripMenuItem;
                    if (mi != null) mi.Checked = mi == it;
                }
            };
            pressMenu.DropDownItems.Add(it);
        }

        void RebuildMonitorMenu()
        {
            monitorMenu.DropDownItems.Clear();
            Screen[] all = Screen.AllScreens;
            bool savedExists = settings.Monitor == "mouse" || settings.Monitor == "primary";
            foreach (Screen sc in all) if (sc.DeviceName == settings.Monitor) savedExists = true;

            AddMonitorOption("Monitor with the mouse (default)", "mouse", !savedExists);
            AddMonitorOption("Main monitor", "primary", false);
            monitorMenu.DropDownItems.Add(new ToolStripSeparator());
            for (int i = 0; i < all.Length; i++)
            {
                Screen sc = all[i];
                string label = "Monitor " + (i + 1) + "   (" + sc.Bounds.Width + " x " + sc.Bounds.Height + (sc.Primary ? ", main" : "") + ")";
                AddMonitorOption(label, sc.DeviceName, false);
            }
        }

        void AddMonitorOption(string label, string value, bool forceCheck)
        {
            ToolStripMenuItem it = new ToolStripMenuItem(label);
            it.Checked = forceCheck || settings.Monitor == value;
            it.Click += (s, e) => { settings.Monitor = value; settings.Save(); };
            monitorMenu.DropDownItems.Add(it);
        }

        static Rectangle TargetScreenBounds(string mode)
        {
            if (mode == "primary") return Screen.PrimaryScreen.Bounds;
            if (mode != "mouse")
                foreach (Screen s in Screen.AllScreens)
                    if (s.DeviceName == mode) return s.Bounds;
            return Screen.FromPoint(Cursor.Position).Bounds;
        }

        // ================= hotkey =================

        void OnTick(object sender, EventArgs e)
        {
            bool down = IsDown((int)settings.HotkeyKey);
            bool pressed = down && !keyWasDown && settings.Enabled;
            if (pressed && ModifiersMatch(LatestMods) && TibiaIsActive())
            {
                // Ctrl + your key: open the latest screenshot without taking a new one
                RememberTibiaArea();
                OpenLatestNow();
            }
            else if (pressed && !busy && ModifiersMatch(settings.HotkeyMods) && TibiaIsActive())
            {
                busy = true;
                DateTime pressedUtc = DateTime.UtcNow;
                string folder = settings.Folder;
                RememberTibiaArea();
                Rectangle screen, target;
                GetPlacement(out screen, out target);
                bool withTimers = settings.WithTimers;
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    // TibiaTimers' timers / cards / pictures right now (nothing if it isn't running)
                    PreparedImage.Overlay = withTimers ? TimersLink.Grab() : null;
                    WaitAndOpen(folder, pressedUtc, screen, target);
                });
            }
            keyWasDown = down;
        }

        // ---- lining the see-through viewer up with the game ----

        [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr hWnd, out RECT r);
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr hWnd, ref POINT p);

        Rectangle lastTibiaArea = Rectangle.Empty; // Tibia's game area on screen at the last key press

        // only asks Windows where the Tibia window's inside area is (like any window manager does)
        void RememberTibiaArea()
        {
            try
            {
                IntPtr h = GetForegroundWindow();
                RECT r;
                if (h == IntPtr.Zero || !GetClientRect(h, out r)) return;
                POINT p = new POINT();
                if (!ClientToScreen(h, ref p)) return;
                int w = r.Right - r.Left, ht = r.Bottom - r.Top;
                if (w > 50 && ht > 50) lastTibiaArea = new Rectangle(p.X, p.Y, w, ht);
            }
            catch { }
        }

        bool SeeThroughActive
        {
            get { return settings.CropMode != "snip" && (settings.ViewOpacity < 100 || settings.SelOpacity < 100); }
        }

        // see-through: put the screenshot exactly over Tibia's game area so it lines up.
        // solid: fit it to the chosen monitor like before.
        void GetPlacement(out Rectangle screen, out Rectangle target)
        {
            target = Rectangle.Empty;
            if (SeeThroughActive && !lastTibiaArea.IsEmpty)
            {
                screen = Screen.FromRectangle(lastTibiaArea).Bounds;
                target = new Rectangle(lastTibiaArea.X - screen.X, lastTibiaArea.Y - screen.Y,
                                       lastTibiaArea.Width, lastTibiaArea.Height);
                return;
            }
            screen = TargetScreenBounds(settings.Monitor);
        }

        static bool TibiaIsActive()
        {
            IntPtr h = GetForegroundWindow();
            if (h == IntPtr.Zero) return false;

            StringBuilder sb = new StringBuilder(256);
            GetWindowText(h, sb, sb.Capacity);
            if (!sb.ToString().StartsWith("Tibia", StringComparison.OrdinalIgnoreCase)) return false;

            uint pid;
            GetWindowThreadProcessId(h, out pid);
            try
            {
                using (Process p = Process.GetProcessById((int)pid))
                    return p.ProcessName.Equals("client", StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        static bool IsDown(int vk)
        {
            return (GetAsyncKeyState(vk) & 0x8000) != 0;
        }

        // hotkey + Ctrl (or + Shift if your hotkey already uses Ctrl)
        Keys LatestMods
        {
            get
            {
                Keys m = settings.HotkeyMods;
                return (m & Keys.Control) == 0 ? m | Keys.Control : m | Keys.Shift;
            }
        }

        string LatestName
        {
            get { return new KeysConverter().ConvertToString(settings.HotkeyKey | LatestMods); }
        }

        bool ModifiersMatch(Keys m)
        {
            return IsDown(VK_CONTROL) == ((m & Keys.Control) != 0)
                && IsDown(VK_SHIFT) == ((m & Keys.Shift) != 0)
                && IsDown(VK_MENU) == ((m & Keys.Alt) != 0);
        }

        void ChangeHotkey()
        {
            using (HotkeyForm f = new HotkeyForm(settings.HotkeyName))
            {
                keyTimer.Stop();
                if (f.ShowDialog() == DialogResult.OK)
                {
                    settings.HotkeyKey = f.PickedKey;
                    settings.HotkeyMods = f.PickedMods;
                    settings.Save();
                    UpdateTooltip();
                    ShowTip("Hotkey is now " + settings.HotkeyName + ".\nSet Tibia's \"Take Screenshot\" to the same key!", ToolTipIcon.Info);
                }
                keyWasDown = true; // ignore the key still being held
                keyTimer.Start();
            }
        }

        // ================= finding + opening the screenshot =================

        void SetupWatcher()
        {
            if (watcher != null)
            {
                watcher.EnableRaisingEvents = false;
                watcher.Dispose();
                watcher = null;
            }
            if (!Directory.Exists(settings.Folder)) return;
            try
            {
                FileSystemWatcher w = new FileSystemWatcher(settings.Folder);
                w.IncludeSubdirectories = true;
                w.NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.CreationTime;
                w.InternalBufferSize = 64 * 1024;
                w.Created += (s, e) => OnFileEvent(e.FullPath);
                w.Changed += (s, e) => OnFileEvent(e.FullPath);
                w.Renamed += (s, e) => OnFileEvent(e.FullPath);
                w.EnableRaisingEvents = true;
                watcher = w;
            }
            catch { watcher = null; } // falls back to scanning
        }

        void OnFileEvent(string path)
        {
            if (Array.IndexOf(ImageExts, Path.GetExtension(path).ToLowerInvariant()) < 0) return;
            lock (evLock)
            {
                lastEventPath = path;
                lastEventUtc = DateTime.UtcNow;
            }
            fileSignal.Set();
        }

        // Finds the screenshot for this key press: any image written from 3s before
        // the press on (Tibia can be faster than us), except the one opened last time.
        void WaitAndOpen(string folder, DateTime pressedUtc, Rectangle screen, Rectangle target)
        {
            try
            {
                DateTime threshold = pressedUtc.AddSeconds(-3);
                DateTime deadline = DateTime.UtcNow.AddSeconds(15);
                // the watcher is instant; scanning the whole folder is slow with lots of
                // screenshots, so only do it as a fallback (right away only if there's no watcher)
                DateTime nextScan = watcher != null ? DateTime.UtcNow.AddMilliseconds(1500) : DateTime.UtcNow;
                string found = null;

                while (found == null && DateTime.UtcNow < deadline)
                {
                    lock (evLock)
                    {
                        if (lastEventPath != null && lastEventUtc >= threshold && !AutoShot(lastEventPath) &&
                            !string.Equals(lastEventPath, lastOpened, StringComparison.OrdinalIgnoreCase) &&
                            File.Exists(lastEventPath))
                            found = lastEventPath;
                    }
                    if (found != null) break;

                    if (DateTime.UtcNow >= nextScan)
                    {
                        DateTime t;
                        string f = NewestImage(folder, out t);
                        if (f != null && t >= threshold && !AutoShot(f) && !string.Equals(f, lastOpened, StringComparison.OrdinalIgnoreCase))
                        {
                            found = f;
                            break;
                        }
                        nextScan = DateTime.UtcNow.AddMilliseconds(watcher != null ? 1500 : 250);
                    }
                    fileSignal.WaitOne(15);
                }

                if (found == null) return; // nothing new (e.g. Tibia ignored the key) - stay quiet
                SnapLog.Write("screenshot found " + (int)(DateTime.UtcNow - pressedUtc).TotalMilliseconds + " ms after the key: " + Path.GetFileName(found));

                lastOpened = found;
                OpenImage(found, screen, target, settings.OnPress);
            }
            catch (Exception ex)
            {
                ShowTip("Something went wrong: " + ex.Message, ToolTipIcon.Error);
            }
            finally
            {
                busy = false;
            }
        }

        // worker thread. mode: viewer | copy | later
        void OpenImage(string path, Rectangle screen, Rectangle target, string mode)
        {
            if (mode == "later")
            {
                ShowTip("Screenshot saved - double-click the tray icon to crop it.", ToolTipIcon.Info);
                return;
            }

            if (mode == "copy")
            {
                Bitmap bmp = null;
                Exception lastErr = null;
                for (int i = 0; i < 120 && bmp == null; i++) // Tibia may still be writing it
                {
                    try { bmp = PreparedImage.LoadOriginal(path); PreparedImage.AddOverlayPublic(bmp); }
                    catch (Exception ex) { lastErr = ex; Thread.Sleep(25); }
                }
                if (bmp == null) throw new Exception("couldn't read the screenshot (" + (lastErr != null ? lastErr.Message : "?") + ")");
                invoker.BeginInvoke((Action)(() =>
                {
                    bool ok = ClipboardHelper.SetImage(bmp);
                    bmp.Dispose();
                    ShowTip(ok ? "Screenshot copied to clipboard" : "Couldn't use the clipboard", ToolTipIcon.Info);
                }));
                return;
            }

            if (!settings.OwnViewer)
            {
                WaitUntilWritten(path);
                Process.Start(path); // default image viewer
                if (settings.CropMode == "snip") { Thread.Sleep(700); StartSnip(); }
                return;
            }

            PreparedImage p = null;
            Exception last = null;
            Stopwatch lw = Stopwatch.StartNew();
            int tries = 0;
            for (int i = 0; i < 120 && p == null; i++) // Tibia may still be writing it
            {
                tries++;
                try { p = PreparedImage.Load(path, screen, target, SeeThroughActive); }
                catch (Exception ex) { last = ex; Thread.Sleep(25); }
            }
            if (p == null) throw new Exception("couldn't read the screenshot (" + (last != null ? last.Message : "?") + ")");
            SnapLog.Write("loaded in " + lw.ElapsedMilliseconds + " ms (" + (tries == 1 ? "first try" : tries + " tries - Tibia was still writing it") + "): " + p.Timing);

            invoker.BeginInvoke((Action)(() => ShowViewer(p)));
        }

        void ShowViewer(PreparedImage p)
        {
            Stopwatch sw = Stopwatch.StartNew();
            try
            {
                if (currentViewer != null && !currentViewer.IsDisposed) currentViewer.Close();
                // the Snipping Tool would capture Tibia as black through a see-through viewer
                bool snip = settings.CropMode == "snip";
                int viewOp = snip ? 100 : settings.ViewOpacity;
                int selOp = snip ? 100 : settings.SelOpacity;
                bool keep = !snip && settings.KeepFocus;

                currentViewer = new ViewerForm(p, settings.CropMode, settings.SaveCrops,
                    msg => ShowTip(msg, ToolTipIcon.Info), viewOp, selOp, keep);
                if (settings.CropMode == "snip")
                    currentViewer.Shown += (s, e) =>
                    {
                        System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
                        t.Interval = 120; // let it paint once
                        t.Tick += (s2, e2) => { t.Stop(); t.Dispose(); StartSnip(); };
                        t.Start();
                    };
                ViewerForm made = currentViewer;
                made.FormClosed += (s, e) => { if (currentViewer == made) currentViewer = null; };
                currentViewer.Show();
                if (!keep) currentViewer.Activate();
                SnapLog.Write("viewer open in " + sw.ElapsedMilliseconds + " ms");
            }
            catch (Exception ex)
            {
                p.Dispose();
                ShowTip("Couldn't open the screenshot: " + ex.Message, ToolTipIcon.Error);
            }
        }

        static void StartSnip()
        {
            try { Process.Start("ms-screenclip:"); } catch { }
        }

        void OpenLatestNow()
        {
            DateTime unused;
            string f = NewestImage(settings.Folder, out unused);
            if (f == null) { ShowTip("No screenshots in that folder yet.", ToolTipIcon.Info); return; }
            lastOpened = f;
            Rectangle screen, target;
            GetPlacement(out screen, out target);
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try { OpenImage(f, screen, target, "viewer"); }
                catch (Exception ex) { ShowTip("Something went wrong: " + ex.Message, ToolTipIcon.Error); }
            });
        }

        // Tibia's own automatic screenshots ("..._LevelUp.png", "..._DeathPvP.png", "..._LowHealth.png" ...) -
        // your key press only means the "..._Hotkey.png" one
        static bool AutoShot(string path)
        {
            System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(Path.GetFileNameWithoutExtension(path ?? ""), "^\\d{4}-\\d{2}-\\d{2}_\\d+_.+_([A-Za-z]+)$");
            return m.Success && !string.Equals(m.Groups[1].Value, "Hotkey", StringComparison.OrdinalIgnoreCase);
        }

        static string NewestImage(string folder, out DateTime newestTime)
        {
            newestTime = DateTime.MinValue;
            try
            {
                DirectoryInfo dir = new DirectoryInfo(folder);
                if (!dir.Exists) return null;
                string newest = null;
                foreach (FileInfo fi in dir.EnumerateFiles("*", SearchOption.AllDirectories))
                {
                    if (Array.IndexOf(ImageExts, fi.Extension.ToLowerInvariant()) < 0) continue;
                    DateTime t = fi.CreationTimeUtc > fi.LastWriteTimeUtc ? fi.CreationTimeUtc : fi.LastWriteTimeUtc;
                    if (t >= newestTime) { newestTime = t; newest = fi.FullName; }
                }
                return newest;
            }
            catch { return null; }
        }

        static void WaitUntilWritten(string path)
        {
            long last = -1;
            for (int i = 0; i < 40; i++)
            {
                long size = -1;
                try
                {
                    using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                        size = fs.Length;
                }
                catch { }
                if (size > 0 && size == last) return;
                last = size;
                Thread.Sleep(50);
            }
        }

        // ================= folders =================

        void ChooseFolder()
        {
            using (FolderBrowserDialog dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Pick your Tibia screenshot folder";
                if (Directory.Exists(settings.Folder)) dlg.SelectedPath = settings.Folder;
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    settings.Folder = dlg.SelectedPath;
                    settings.Save();
                    UpdateTooltip();
                    SetupWatcher();
                }
            }
        }

        void OpenFolder()
        {
            if (Directory.Exists(settings.Folder)) Process.Start("explorer.exe", "\"" + settings.Folder + "\"");
            else ShowTip("That folder doesn't exist. Use \"Change screenshot folder...\".", ToolTipIcon.Warning);
        }

        void OpenCropsFolder()
        {
            try
            {
                Directory.CreateDirectory(Settings.CropsFolder);
                Process.Start("explorer.exe", "\"" + Settings.CropsFolder + "\"");
            }
            catch (Exception ex) { ShowTip("Couldn't open it: " + ex.Message, ToolTipIcon.Warning); }
        }

        // ================= auto update =================

        void CheckForUpdates(bool manual)
        {
            if (updating) return;
            updating = true;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    Version v;
                    string url;
                    if (!Updater.TryGetNewer(out v, out url))
                    {
                        if (manual) ShowBox("You're on the newest version (v" + Updater.CurrentText + ").", MessageBoxIcon.Information);
                        return;
                    }
                    // automatic updates never happen while you're playing: wait until Tibia isn't the active window
                    if (!manual) while (TibiaIsActive()) Thread.Sleep(20000);
                    ShowTip("Updating to v" + v.Major + "." + v.Minor + "." + v.Build + "...", ToolTipIcon.Info);
                    Updater.DownloadAndSwap(url);
                    invoker.BeginInvoke((Action)ExitApp); // the new version is starting
                }
                catch (UnauthorizedAccessException)
                {
                    if (manual) ShowBox("Can't update here - move TibiaSnap.exe to a normal folder (not Program Files).", MessageBoxIcon.Warning);
                }
                catch (System.Net.WebException ex)
                {
                    System.Net.HttpWebResponse r = ex.Response as System.Net.HttpWebResponse;
                    if (manual && r != null && r.StatusCode == System.Net.HttpStatusCode.NotFound)
                        ShowBox("No release found on GitHub yet (github.com/" + Updater.Repo + ").\nThe repo has to exist, be public, and have a release with TibiaSnap.exe.", MessageBoxIcon.Warning);
                    else if (manual)
                        ShowBox("Update check failed: " + ex.Message, MessageBoxIcon.Warning);
                }
                catch (Exception ex)
                {
                    if (manual) ShowBox("Update check failed: " + ex.Message, MessageBoxIcon.Warning);
                }
                finally
                {
                    updating = false;
                }
            });
        }

        // ================= autostart =================

        static bool IsAutostartOn()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                    return k != null && k.GetValue(AppName) != null;
            }
            catch { return false; }
        }

        void SetAutostart(bool on)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKeyPath))
                {
                    if (on) k.SetValue(AppName, "\"" + Application.ExecutablePath + "\"");
                    else if (k.GetValue(AppName) != null) k.DeleteValue(AppName);
                }
            }
            catch (Exception ex)
            {
                ShowTip("Couldn't change autostart: " + ex.Message, ToolTipIcon.Error);
            }
        }

        // ================= UI helpers =================

        void ShowTip(string text, ToolTipIcon icon)
        {
            bool warn = icon == ToolTipIcon.Warning || icon == ToolTipIcon.Error;
            Action a = () => Toast.Popup(text, warn);
            if (invoker.InvokeRequired) invoker.BeginInvoke(a);
            else a();
        }

        // a real popup - can't be hidden by Do Not Disturb like tray notifications
        void ShowBox(string text, MessageBoxIcon icon)
        {
            invoker.BeginInvoke((Action)(() =>
                MessageBox.Show(text, "TibiaSnap", MessageBoxButtons.OK, icon,
                    MessageBoxDefaultButton.Button1, MessageBoxOptions.DefaultDesktopOnly)));
        }

        void UpdateTooltip()
        {
            string t = settings.Enabled ? "TibiaSnap - " + settings.HotkeyName + " in Tibia opens screenshot" : "TibiaSnap - paused";
            if (tray != null) tray.Text = t.Length > 63 ? t.Substring(0, 63) : t;
            if (hotkeyItem != null) hotkeyItem.Text = "Change hotkey (now: " + settings.HotkeyName + ")...";
            if (openLatestItem != null) openLatestItem.Text = "Open latest screenshot (" + LatestName + " in Tibia)";
        }

        // ---- OBS: the open screenshot viewer as a Browser Source (transparent when nothing is open) ----
        readonly OverlayServer obsServer = new OverlayServer();

        void ApplyObs()
        {
            if (settings.ObsOverlay)
            {
                obsServer.Port = settings.ObsPort;
                obsServer.Title = "TibiaSnap";
                obsServer.Frame = null;
                obsServer.State = () =>
                {
                    // the viewer thread only draws the picture (quick); squeezing it into a JPEG happens here, in the background
                    string js = null;
                    System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, Bitmap>> fresh = null;
                    try { invoker.Invoke((Action)(() => js = ViewerState(out fresh))); } catch { }
                    EncodeFresh(fresh);
                    return js;
                };
                obsServer.State2 = () => { try { return ViewerState2(); } catch { return null; } };
                obsServer.Box = k => { byte[] b; lock (obsPng) return obsPng.TryGetValue(k, out b) ? b : null; };
                obsServer.Start();
                if (!obsServer.Running) ShowTip(obsServer.Status, ToolTipIcon.Warning);
            }
            else obsServer.Stop();
        }

        void CopyObsLink()
        {
            try { Clipboard.SetText("http://127.0.0.1:" + settings.ObsPort + "/"); ShowTip("OBS link copied: http://127.0.0.1:" + settings.ObsPort + "/", ToolTipIcon.Info); }
            catch { }
        }

        // OBS gets the viewer as 2 pictures: the screenshot (made once per viewer) and the marked area (only when it changes)
        readonly System.Collections.Generic.Dictionary<string, byte[]> obsPng = new System.Collections.Generic.Dictionary<string, byte[]>();
        readonly System.Collections.Generic.Dictionary<string, string> obsVer = new System.Collections.Generic.Dictionary<string, string>();

        DateTime obsViewAt = DateTime.MinValue;

        // squeeze the new pictures into PNGs (in the background, never on the viewer's thread)
        void EncodeFresh(System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, Bitmap>> fresh)
        {
            if (fresh != null)
                        foreach (System.Collections.Generic.KeyValuePair<string, Bitmap> kv in fresh)
                            using (Bitmap bm = kv.Value)
                            {
                                byte[] png;
                                if (kv.Key.StartsWith("view") && freshOpacity < 0.999f)
                                    using (Bitmap o = new Bitmap(bm.Width, bm.Height, PixelFormat.Format32bppArgb))
                                    {
                                        // as see-through as the viewer on your screen, baked into the picture
                                        using (Graphics g = Graphics.FromImage(o))
                                        using (ImageAttributes ia = new ImageAttributes())
                                        {
                                            ColorMatrix cm = new ColorMatrix();
                                            cm.Matrix33 = freshOpacity;
                                            ia.SetColorMatrix(cm);
                                            g.DrawImage(bm, new Rectangle(0, 0, bm.Width, bm.Height), 0, 0, bm.Width, bm.Height, GraphicsUnit.Pixel, ia);
                                        }
                                        png = OverlayServer.Png(o);
                                    }
                                else png = OverlayServer.Png(bm);
                                lock (obsPng) obsPng[kv.Key] = png;
                            }
        }
        volatile float freshOpacity = 1f;

        static byte[] solidPng(Color c)
        {
            using (Bitmap b = new Bitmap(1, 1, PixelFormat.Format32bppArgb)) { b.SetPixel(0, 0, c); return OverlayServer.Png(b); }
        }

        void AddPiece(StringBuilder sb, string k, string v, int x, int y, int w, int h)
        {
            sb.Append(",{\"k\":\"").Append(k).Append("\",\"v\":\"").Append(v).Append("\",\"x\":").Append(x).Append(",\"y\":").Append(y)
              .Append(",\"w\":").Append(w).Append(",\"h\":").Append(h).Append('}');
        }

        // newer OBS page: the marked area is cut out of a clean copy of the screenshot (no pictures while you drag).
        // Runs on the web server's thread and only reads the viewer's notes - it only asks the viewer to draw when a picture is missing.
        string ViewerState2()
        {
            ViewerForm v = currentViewer;
            ViewerForm.ObsSnap sn = v != null ? v.GetSnap() : null;
            if (v == null || v.IsDisposed || sn == null || !sn.Open || sn.W < 10 || sn.H < 10)
            {
                lock (obsPng) { obsPng.Clear(); obsVer.Clear(); }
                return "{\"w\":0,\"h\":0,\"boxes\":[]}";
            }
            string id = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(v).ToString();
            string want = sn.Hint ? "h" : "n", have;
            string vk = "view" + id + want, pk = "plain" + id;
            bool needView, needPlain;
            lock (obsPng)
            {
                foreach (string k in new System.Collections.Generic.List<string>(obsPng.Keys))
                    if ((k.StartsWith("view") || k.StartsWith("plain")) && !k.StartsWith("view" + id) && !k.StartsWith("plain" + id)) { obsPng.Remove(k); obsVer.Remove(k); }
                // both versions (with / without the hint) are made once when the viewer opens - not again when
                // you start / stop dragging (that made the viewer stutter right as you began to select)
                needView = !obsVer.TryGetValue(vk, out have) || have != want;
                needPlain = sn.SeeThrough && !obsVer.ContainsKey(pk);
                for (int i = 1; i <= 4; i++)
                {
                    if (!obsPng.ContainsKey("shade" + i)) obsPng["shade" + i] = solidPng(Color.FromArgb(140, 0, 0, 0));
                    if (!obsPng.ContainsKey("gold" + i)) obsPng["gold" + i] = solidPng(Color.FromArgb(255, 232, 178, 54));
                }
            }
            if (needView || needPlain)
            {
                float scale = Math.Min(1f, 1920f / sn.W);
                int bw = Math.Max(1, (int)(sn.W * scale)), bh = Math.Max(1, (int)(sn.H * scale));
                System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, Bitmap>> fresh = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, Bitmap>>();
                try
                {
                    invoker.Invoke((Action)(() =>
                    {
                        if (v.IsDisposed) return;
                        if (needView)
                            foreach (bool hint in new bool[] { true, false })
                            {
                                Bitmap vb = new Bitmap(bw, bh, PixelFormat.Format24bppRgb);
                                using (Graphics vg = Graphics.FromImage(vb)) { vg.ScaleTransform(scale, scale); v.RenderBase(vg, hint); }
                                fresh.Add(new System.Collections.Generic.KeyValuePair<string, Bitmap>("view" + id + (hint ? "h" : "n"), vb));
                            }
                        if (needPlain)
                        {
                            Bitmap pb = new Bitmap(bw, bh, PixelFormat.Format24bppRgb);
                            using (Graphics pg = Graphics.FromImage(pb)) { pg.ScaleTransform(scale, scale); v.RenderPlain(pg); }
                            fresh.Add(new System.Collections.Generic.KeyValuePair<string, Bitmap>(pk, pb));
                        }
                    }));
                }
                catch { }
                freshOpacity = sn.Opacity;
                Stopwatch ew = Stopwatch.StartNew();
                EncodeFresh(fresh);
                SnapLog.Write("OBS picture made in " + ew.ElapsedMilliseconds + " ms (" + (needView ? "view " : "") + (needPlain ? "plain" : "") + ")");
                lock (obsPng)
                {
                    if (needView) { obsVer["view" + id + "h"] = "h"; obsVer["view" + id + "n"] = "n"; }
                    if (needPlain) obsVer[pk] = "1";
                }
            }

            StringBuilder sb = new StringBuilder();
            sb.Append("{\"w\":").Append(sn.W).Append(",\"h\":").Append(sn.H).Append(",\"boxes\":[");
            sb.Append("{\"k\":\"").Append(vk).Append("\",\"v\":\"").Append(want).Append("\",\"x\":0,\"y\":0,\"w\":").Append(sn.W).Append(",\"h\":").Append(sn.H).Append('}');
            Rectangle sel = sn.Sel;
            if (sn.Marking && sel.Width > 0 && sel.Height > 0)
            {
                if (sn.SeeThrough)
                    sb.Append(",{\"k\":\"").Append(pk).Append("\",\"v\":\"1\",\"x\":0,\"y\":0,\"w\":").Append(sn.W).Append(",\"h\":").Append(sn.H)
                      .Append(",\"c\":[").Append(sel.X).Append(',').Append(sel.Y).Append(',').Append(sel.Width).Append(',').Append(sel.Height).Append("]}");
                else
                {
                    AddPiece(sb, "shade1", "1", 0, 0, sn.W, sel.Top);
                    AddPiece(sb, "shade2", "1", 0, sel.Bottom, sn.W, sn.H - sel.Bottom);
                    AddPiece(sb, "shade3", "1", 0, sel.Top, sel.Left, sel.Height);
                    AddPiece(sb, "shade4", "1", sel.Right, sel.Top, sn.W - sel.Right, sel.Height);
                }
                AddPiece(sb, "gold1", "1", sel.X, sel.Y, sel.Width, 2);
                AddPiece(sb, "gold2", "1", sel.X, sel.Bottom - 2, sel.Width, 2);
                AddPiece(sb, "gold3", "1", sel.X, sel.Y, 2, sel.Height);
                AddPiece(sb, "gold4", "1", sel.Right - 2, sel.Y, 2, sel.Height);
                sb.Append(",{\"k\":\"pill\",\"t\":\"").Append(sn.Size).Append("\",\"x\":").Append(sel.Left).Append(",\"y\":").Append(sel.Bottom + 6).Append('}');
            }
            sb.Append("]}");
            return sb.ToString();
        }

        string ViewerState(out System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, Bitmap>> fresh)
        {
            fresh = null;
            ViewerForm v = currentViewer;
            if (v == null || v.IsDisposed || !v.Visible || v.Width < 10 || v.Height < 10)
            {
                lock (obsPng) { obsPng.Clear(); obsVer.Clear(); }
                return "{\"w\":0,\"h\":0,\"boxes\":[]}";
            }
            fresh = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, Bitmap>>();
            float scale = Math.Min(1f, 1920f / v.Width);   // OBS shows it at most 1920 wide anyway
            StringBuilder sb = new StringBuilder();
            sb.Append("{\"w\":").Append(v.Width).Append(",\"h\":").Append(v.Height).Append(",\"boxes\":[");

            // 1) the screenshot itself - only made again when the hint shows / hides, never while you drag
            string vk = "view" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(v);
            string want = v.HintShown ? "h" : "n";
            string have;
            bool need;
            lock (obsPng) need = !obsVer.TryGetValue(vk, out have) || have != want;
            if (need)
            {
                int bw = Math.Max(1, (int)(v.Width * scale)), bh = Math.Max(1, (int)(v.Height * scale));
                Bitmap vb = new Bitmap(bw, bh, PixelFormat.Format24bppRgb);
                using (Graphics vg = Graphics.FromImage(vb))
                {
                    vg.ScaleTransform(scale, scale);
                    v.RenderBase(vg);
                }
                fresh.Add(new System.Collections.Generic.KeyValuePair<string, Bitmap>(vk, vb));
                lock (obsPng)
                {
                    foreach (string k in new System.Collections.Generic.List<string>(obsVer.Keys)) if (k.StartsWith("view") && k != vk) { obsPng.Remove(k); obsVer.Remove(k); }
                    obsVer[vk] = want;
                }
                have = want;
            }
            freshOpacity = (float)v.Opacity;
            sb.Append("{\"k\":\"").Append(vk).Append("\",\"v\":\"").Append(have).Append("\",\"x\":0,\"y\":0,\"w\":").Append(v.Width).Append(",\"h\":").Append(v.Height).Append('}');

            // 2) while marking: the small changing pieces
            if (v.Marking)
            {
                Rectangle sel = v.Selection;
                lock (obsPng)
                    for (int i = 1; i <= 4; i++)
                    {
                        if (!obsPng.ContainsKey("shade" + i)) obsPng["shade" + i] = solidPng(Color.FromArgb(140, 0, 0, 0));
                        if (!obsPng.ContainsKey("gold" + i)) obsPng["gold" + i] = solidPng(Color.FromArgb(255, 232, 178, 54));
                    }
                if (!v.SeeThrough)
                {
                    // solid mode: darken around the box + gold border (stretched 1-pixel pictures, nothing to redraw)
                    int W = v.Width, H = v.Height;
                    AddPiece(sb, "shade1", "1", 0, 0, W, sel.Top);
                    AddPiece(sb, "shade2", "1", 0, sel.Bottom, W, H - sel.Bottom);
                    AddPiece(sb, "shade3", "1", 0, sel.Top, sel.Left, sel.Height);
                    AddPiece(sb, "shade4", "1", sel.Right, sel.Top, W - sel.Right, sel.Height);
                    AddPiece(sb, "gold1", "1", sel.X, sel.Y, sel.Width, 2);
                    AddPiece(sb, "gold2", "1", sel.X, sel.Bottom - 2, sel.Width, 2);
                    AddPiece(sb, "gold3", "1", sel.X, sel.Y, 2, sel.Height);
                    AddPiece(sb, "gold4", "1", sel.Right - 2, sel.Y, 2, sel.Height);
                }
                // size label (tiny)
                Rectangle pr;
                Bitmap pill = v.RenderSizePill(out pr);
                string pv = pr.X + "_" + pr.Y + "_" + pr.Width;
                fresh.Add(new System.Collections.Generic.KeyValuePair<string, Bitmap>("pill", pill));
                AddPiece(sb, "pill", Math.Abs(pv.GetHashCode()).ToString(), pr.X, pr.Y, pr.Width, pr.Height);
            }

            // 3) see-through mode: the solid marked area on top (made again at most ~6 times a second)
            if (v.SeeThrough)
            {
                {
                    // see-through mode: the solid marked area (made again at most ~6 times a second)
                    SelWindow sw = v.MarkedWindow;
                    if (sw != null && !sw.IsDisposed && sw.Visible && sw.Width > 0 && sw.Height > 0)
                    {
                        string sv = sw.Left + "_" + sw.Top + "_" + sw.Width + "_" + sw.Height;
                        lock (obsPng) need = !obsVer.TryGetValue("sel", out have);
                        if (need || (have != sv && (DateTime.UtcNow - obsViewAt).TotalMilliseconds > 160))
                        {
                            float ss = Math.Min(1f, scale);
                            Bitmap sbm = new Bitmap(Math.Max(1, (int)(sw.Width * ss)), Math.Max(1, (int)(sw.Height * ss)), PixelFormat.Format24bppRgb);
                            using (Graphics sg = Graphics.FromImage(sbm)) { sg.ScaleTransform(ss, ss); sw.RenderTo(sg); }
                            fresh.Add(new System.Collections.Generic.KeyValuePair<string, Bitmap>("sel", sbm));
                            lock (obsPng) obsVer["sel"] = sv;
                            have = sv;
                            obsViewAt = DateTime.UtcNow;
                        }
                        // show the last picture at its last size, so it never looks stretched while you drag
                        string[] p = have.Split('_');
                        AddPiece(sb, "sel", Math.Abs(have.GetHashCode()).ToString(), int.Parse(p[0]) - v.Left, int.Parse(p[1]) - v.Top, int.Parse(p[2]), int.Parse(p[3]));
                    }
                }
            }
            sb.Append("]}");
            return sb.ToString();
        }

        void ExitApp()
        {
            keyTimer.Stop();
            obsServer.Stop();
            if (updateTimer != null) updateTimer.Stop();
            if (watcher != null) { watcher.EnableRaisingEvents = false; watcher.Dispose(); }
            tray.Visible = false;
            tray.Dispose();
            ExitThread();
        }

        static Icon MakeIcon()
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (SolidBrush body = new SolidBrush(Color.FromArgb(232, 178, 54)))
                {
                    g.FillRectangle(body, 10, 5, 11, 6);
                    g.FillRectangle(body, 2, 9, 28, 19);
                }
                using (SolidBrush lens = new SolidBrush(Color.FromArgb(35, 35, 40)))
                    g.FillEllipse(lens, 9, 11, 14, 14);
                using (SolidBrush glass = new SolidBrush(Color.FromArgb(110, 195, 255)))
                    g.FillEllipse(glass, 12, 14, 8, 8);
                using (SolidBrush flash = new SolidBrush(Color.White))
                    g.FillRectangle(flash, 24, 12, 3, 3);

                IntPtr h = bmp.GetHicon();
                Icon tmp = Icon.FromHandle(h);
                Icon result = (Icon)tmp.Clone();
                tmp.Dispose();
                DestroyIcon(h);
                return result;
            }
        }
    }
}

// how long each step of a screenshot takes (%APPDATA%\TibiaSnap\snap.log) - to find where lag comes from
static class SnapLog
{
    public static void Write(string line)
    {
        try
        {
            string dir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TibiaSnap");
            System.IO.Directory.CreateDirectory(dir);
            string f = System.IO.Path.Combine(dir, "snap.log");
            System.IO.FileInfo fi = new System.IO.FileInfo(f);
            if (fi.Exists && fi.Length > 200000) System.IO.File.Delete(f);
            System.IO.File.AppendAllText(f, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + "  " + line + Environment.NewLine);
        }
        catch { }
    }
}
