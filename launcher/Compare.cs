using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Indiana
{
    class ExternalScaler : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
        delegate bool EnumProc(IntPtr h, IntPtr l);
        [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc f, IntPtr l);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int ht, uint f);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int c);
        [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte sc, uint f, UIntPtr e);

        string cfg, cur = "";
        Process proc;
        bool owned;
        Size saved;
        bool zoomed;
        public bool Pending;
        public bool Active { get { return cur != ""; } }

        public ExternalScaler(string cfgPath) { cfg = cfgPath; }

        public static bool Is(string id) { return id == "magpie" || id == "lossless"; }

        static IntPtr GameWindow()
        {
            IntPtr found = IntPtr.Zero;
            var pids = new HashSet<uint>();
            foreach (var p in Process.GetProcessesByName("scummvm"))
            {
                try { if (string.Equals(p.MainModule.FileName, Game.Engine, StringComparison.OrdinalIgnoreCase)) pids.Add((uint)p.Id); }
                catch (Exception) { }
                p.Dispose();
            }
            EnumWindows((h, l) =>
            {
                uint pid; GetWindowThreadProcessId(h, out pid);
                if (!pids.Contains(pid) || !IsWindowVisible(h)) return true;
                var sb = new StringBuilder(32); GetClassName(h, sb, 32);
                if (sb.ToString() != "SDL_app") return true;
                found = h; return false;
            }, IntPtr.Zero);
            return found;
        }

        static void Focus(IntPtr h)
        {
            keybd_event(0x12, 0, 0, UIntPtr.Zero);
            SetForegroundWindow(h);
            keybd_event(0x12, 0, 2, UIntPtr.Zero);
        }

        static void Resize(IntPtr h, int w, int ht)
        {
            RECT wr, cr; GetWindowRect(h, out wr); GetClientRect(h, out cr);
            SetWindowPos(h, IntPtr.Zero, 0, 0, w + (wr.R - wr.L) - cr.R, ht + (wr.B - wr.T) - cr.B, 0x0002 | 0x0004 | 0x0010);
        }

        public static string FindLossless()
        {
            var cands = new List<string> { Path.Combine(Game.Home, @"external\lossless\LosslessScaling.exe") };
            var steam = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
            if (steam != null)
            {
                steam = steam.Replace('/', '\\');
                cands.Add(Path.Combine(steam, @"steamapps\common\Lossless Scaling\LosslessScaling.exe"));
                string vdf = Path.Combine(steam, @"steamapps\libraryfolders.vdf");
                if (File.Exists(vdf))
                    foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\""))
                        cands.Add(Path.Combine(m.Groups[1].Value.Replace(@"\\", @"\"), @"steamapps\common\Lossless Scaling\LosslessScaling.exe"));
            }
            return cands.FirstOrDefault(File.Exists);
        }

        public void Apply(string id)
        {
            if (!Is(id)) id = "";
            if (id == cur && !Pending) return;
            Stop();
            cur = id; Pending = false;
            if (id == "") return;

            IntPtr h = GameWindow();
            if (h == IntPtr.Zero) { Pending = true; return; }

            string exe = id == "magpie" ? Path.Combine(Game.Home, @"external\magpie\Magpie.exe") : FindLossless();
            if (exe == null || !File.Exists(exe))
            {
                MessageBox.Show(id == "lossless" ? Lang.T("missingLossless") : Lang.T("missingMagpie"), Lang.T("externalTitle"));
                return;
            }

            zoomed = IsZoomed(h);
            if (zoomed) ShowWindow(h, 9);
            RECT cr; GetClientRect(h, out cr);
            saved = new Size(cr.R, cr.B);
            Resize(h, 320, 240);

            var running = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(exe));
            if (running.Length > 0) { proc = running[0]; owned = false; }
            else
            {
                if (id == "magpie") FixMagpiePath(Path.GetDirectoryName(exe));
                proc = Process.Start(new ProcessStartInfo(exe, id == "magpie" ? "-t" : "") {
                    WorkingDirectory = Path.GetDirectoryName(exe), UseShellExecute = false });
                owned = true;
            }
            string which = id;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                Thread.Sleep(owned ? 2500 : 300);
                if (cur != which) return;
                Focus(h);
                if (which == "lossless")
                {
                    Thread.Sleep(500);
                    // Lossless Scaling default hotkey: Ctrl+Alt+S
                    byte[] k = { 0x11, 0x12, 0x53 };
                    foreach (var v in k) keybd_event(v, 0, 0, UIntPtr.Zero);
                    Thread.Sleep(60);
                    foreach (var v in k.Reverse()) keybd_event(v, 0, 2, UIntPtr.Zero);
                }
            });
        }

        static void FixMagpiePath(string dir)
        {
            string f = Path.Combine(dir, @"config\config.json");
            if (!File.Exists(f)) return;
            string t = File.ReadAllText(f, Encoding.UTF8);
            string want = "\"pathRule\": \"" + Game.Engine.Replace("\\", "\\\\") + "\"";
            string n = Regex.Replace(t, "\"pathRule\":\\s*\"[^\"]*scummvm\\.exe\"", m => want, RegexOptions.IgnoreCase);
            if (n != t) File.WriteAllText(f, n, new UTF8Encoding(false));
        }

        void Stop()
        {
            if (proc != null)
            {
                try { if (owned && !proc.HasExited) { proc.Kill(); proc.WaitForExit(2000); } } catch (Exception) { }
                proc.Dispose(); proc = null;
            }
            if (saved.Width > 0)
            {
                IntPtr h = GameWindow();
                if (h != IntPtr.Zero)
                {
                    Resize(h, saved.Width, saved.Height);
                    if (zoomed) ShowWindow(h, 3);
                }
                else
                {
                    try
                    {
                        var ini = new Ini(cfg);
                        ini.Set("scummvm", "last_window_width", saved.Width);
                        ini.Set("scummvm", "last_window_height", saved.Height);
                        ini.Save();
                    }
                    catch (IOException) { }
                }
                saved = Size.Empty;
            }
        }

        public void Dispose() { cur = ""; Stop(); }
    }

    static class AiNative
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern IntPtr LoadLibraryEx(string f, IntPtr h, uint flags);
        [DllImport("kernel32.dll", CharSet = CharSet.Ansi)]
        static extern IntPtr GetProcAddress(IntPtr m, string n);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate IntPtr ModelFn(byte[] dir, byte[] id);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate double RunFn(IntPtr m, byte[] rgb, byte[] rgba);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void FreeFn(IntPtr m);

        public static readonly string[] Models = { "anime4k", "fsrcnn", "realesrgan_lite", "realesrgan", "ultrasharp", "pixelperfect", "fatalpixels", "dedither" };

        static T Fn<T>(IntPtr m, string n) where T : class
        {
            return (T)(object)Marshal.GetDelegateForFunctionPointer(GetProcAddress(m, n), typeof(T));
        }

        static byte[] U(string s) { return Encoding.UTF8.GetBytes(s + "\0"); }

        public static void Render(byte[] rgb, string outDir, Action<string> progress)
        {
            string dir = Path.Combine(Game.Home, "models");
            IntPtr lib = LoadLibraryEx(Path.Combine(dir, "rmai.dll"), IntPtr.Zero, 8);
            if (lib == IntPtr.Zero) throw new IOException("rmai.dll을 불러오지 못했어");
            var model = Fn<ModelFn>(lib, "rmai_model");
            var run = Fn<RunFn>(lib, "rmai_run");
            var free = Fn<FreeFn>(lib, "rmai_free");
            Directory.CreateDirectory(outDir);
            foreach (var f in Directory.GetFiles(outDir, "*.png")) File.Delete(f);

            var rgba = new byte[1280 * 800 * 4];
            for (int y = 0; y < 800; y++)
                for (int x = 0; x < 1280; x++)
                {
                    int s = ((y / 4) * 320 + x / 4) * 3, d = (y * 1280 + x) * 4;
                    rgba[d] = rgb[s]; rgba[d + 1] = rgb[s + 1]; rgba[d + 2] = rgb[s + 2]; rgba[d + 3] = 255;
                }
            Save(rgba, Path.Combine(outDir, "off.png"));
            foreach (var id in Models)
            {
                progress(id);
                IntPtr m = model(U(dir), U(id));
                if (m == IntPtr.Zero) continue;
                if (run(m, rgb, rgba) >= 0) Save(rgba, Path.Combine(outDir, id + ".png"));
                free(m);
            }
        }

        static void Save(byte[] rgba, string path)
        {
            var bgra = new byte[rgba.Length];
            for (int i = 0; i < rgba.Length; i += 4)
            {
                bgra[i] = rgba[i + 2]; bgra[i + 1] = rgba[i + 1]; bgra[i + 2] = rgba[i]; bgra[i + 3] = 255;
            }
            using (var b = new Bitmap(1280, 800, PixelFormat.Format32bppRgb))
            {
                var bd = b.LockBits(new Rectangle(0, 0, 1280, 800), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
                Marshal.Copy(bgra, 0, bd.Scan0, bgra.Length);
                b.UnlockBits(bd);
                b.Save(path, ImageFormat.Png);
            }
        }
    }

    class CompareForm : Form
    {
        string root = Path.Combine(Game.Home, "compare");
        ComboBox scene, left, right, zoom;
        CheckBox grid;
        Canvas canvas;
        Label status;
        Button capture;
        Dictionary<string, Bitmap> imgs = new Dictionary<string, Bitmap>();
        Dictionary<string, string> times = new Dictionary<string, string>();
        List<Opt> models = new List<Opt>();
        public Action<string> Use;
        public Func<string, bool> Dump;

        class Canvas : Control
        {
            public CompareForm F;
            public float Split = 0.5f;
            public PointF Center = new PointF(640, 400);
            Point drag; bool panning;
            public Canvas() { DoubleBuffered = true; ResizeRedraw = true; BackColor = Color.FromArgb(24, 24, 24); }

            RectangleF View()
            {
                float z = F.Zoom();
                if (z <= 0) z = Math.Min(Width / 1280f, Height / 960f);
                float w = 1280 * z, h = 960 * z;
                if (w <= Width && h <= Height) return new RectangleF((Width - w) / 2, (Height - h) / 2, w, h);
                return new RectangleF(Width / 2f - Center.X * z, Height / 2f - Center.Y * 1.2f * z, w, h);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.InterpolationMode = F.Zoom() > 1 ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBilinear;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                if (F.grid.Checked) { PaintGrid(g); return; }
                var v = View();
                Bitmap a = F.Img(F.left), b = F.Img(F.right);
                if (b != null) g.DrawImage(b, v);
                float sx = v.X + v.Width * Split;
                if (a != null)
                {
                    g.SetClip(new RectangleF(v.X, v.Y, sx - v.X, v.Height));
                    g.DrawImage(a, v);
                    g.ResetClip();
                }
                using (var p = new Pen(Color.FromArgb(255, 214, 120), 2)) g.DrawLine(p, sx, v.Y, sx, v.Bottom);
                Badge(g, F.Caption(F.left), Math.Max(4, v.X + 4), Math.Max(4, v.Y + 4), false);
                Badge(g, F.Caption(F.right), Math.Min(Width - 4, v.Right - 4), Math.Max(4, v.Y + 4), true);
            }

            void Badge(Graphics g, string t, float x, float y, bool rightAlign)
            {
                var s = g.MeasureString(t, Font);
                if (rightAlign) x -= s.Width + 8;
                using (var br = new SolidBrush(Color.FromArgb(190, 0, 0, 0))) g.FillRectangle(br, x, y, s.Width + 8, s.Height + 4);
                g.DrawString(t, Font, Brushes.White, x + 4, y + 2);
            }

            public List<KeyValuePair<Opt, Rectangle>> Cells = new List<KeyValuePair<Opt, Rectangle>>();
            void PaintGrid(Graphics g)
            {
                Cells.Clear();
                var list = F.models.Where(m => F.imgs.ContainsKey(m.Id)).ToList();
                if (list.Count == 0) return;
                int cols = (int)Math.Ceiling(Math.Sqrt(list.Count * (Width / (float)Math.Max(1, Height)) * 0.75));
                cols = Math.Max(1, cols);
                int rows = (list.Count + cols - 1) / cols;
                int cw = Width / cols, ch = Height / rows;
                float z = Math.Max(1, F.Zoom());
                for (int i = 0; i < list.Count; i++)
                {
                    var r = new Rectangle((i % cols) * cw + 2, (i / cols) * ch + 2, cw - 4, ch - 4);
                    float sw = 1280 / z, sh = sw * (r.Height / (float)r.Width) / 1.2f;
                    if (sh > 800) { sh = 800; sw = sh * 1.2f * r.Width / r.Height; }
                    float sx = Math.Max(0, Math.Min(1280 - sw, Center.X - sw / 2)), sy = Math.Max(0, Math.Min(800 - sh, Center.Y - sh / 2));
                    g.DrawImage(F.imgs[list[i].Id], r, new RectangleF(sx, sy, sw, sh), GraphicsUnit.Pixel);
                    g.SetClip(r);
                    Badge(g, F.Caption(list[i]), r.X + 2, r.Y + 2, false);
                    g.ResetClip();
                    Cells.Add(new KeyValuePair<Opt, Rectangle>(list[i], r));
                }
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                Focus();
                if (F.grid.Checked)
                {
                    foreach (var c in Cells)
                        if (c.Value.Contains(e.Location))
                        {
                            if (e.Button == MouseButtons.Right) F.left.SelectedItem = c.Key;
                            else { F.right.SelectedItem = c.Key; F.grid.Checked = false; }
                        }
                    return;
                }
                if (e.Button == MouseButtons.Right) { panning = true; drag = e.Location; return; }
                OnMouseMove(e);
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                if (panning)
                {
                    float z = View().Width / 1280f;
                    Center = new PointF(Math.Max(0, Math.Min(1280, Center.X - (e.X - drag.X) / z)), Math.Max(0, Math.Min(800, Center.Y - (e.Y - drag.Y) / z / 1.2f)));
                    drag = e.Location; Invalidate();
                }
                else if (e.Button == MouseButtons.Left && !F.grid.Checked)
                {
                    var v = View();
                    Split = Math.Max(0, Math.Min(1, (e.X - v.X) / v.Width));
                    Invalidate();
                }
            }

            protected override void OnMouseUp(MouseEventArgs e) { panning = false; }

            protected override void OnMouseDoubleClick(MouseEventArgs e)
            {
                if (F.grid.Checked) return;
                var v = View();
                Center = new PointF((e.X - v.X) / v.Width * 1280, (e.Y - v.Y) / v.Height * 800);
                F.zoom.SelectedIndex = F.zoom.SelectedIndex == 0 ? 2 : 0;
            }

            protected override void OnMouseWheel(MouseEventArgs e)
            {
                int i = F.zoom.SelectedIndex + (e.Delta > 0 ? 1 : -1);
                if (!F.grid.Checked && F.zoom.SelectedIndex == 0 && e.Delta > 0)
                {
                    var v = View();
                    Center = new PointF((e.X - v.X) / v.Width * 1280, (e.Y - v.Y) / v.Height * 800);
                }
                F.zoom.SelectedIndex = Math.Max(0, Math.Min(F.zoom.Items.Count - 1, i));
            }
        }

        static readonly float[] Zooms = { 0, 1, 2, 3, 4 };

        public CompareForm(string current)
        {
            Text = Lang.T("compareTitle");
            Font = new Font(Lang.En ? "Segoe UI" : "Malgun Gothic", 9.5f);
            AutoScaleMode = AutoScaleMode.None;
            using (var g = CreateGraphics()) dpi = g.DpiX / 96f;
            var wa = Screen.PrimaryScreen.WorkingArea;
            Size = new Size(Math.Min(wa.Width, S(1400)), Math.Min(wa.Height, S(1000)));
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;

            string tf = Path.Combine(root, "times.txt");
            if (File.Exists(tf))
                foreach (var l in File.ReadAllLines(tf)) { var kv = l.Split('='); if (kv.Length == 2) times[kv[0]] = kv[1]; }

            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6), WrapContents = true };
            scene = Box(170); left = Box(260); right = Box(260); zoom = Box(70);
            string sf = Path.Combine(root, "scenes.txt");
            if (File.Exists(sf))
                foreach (var l in File.ReadAllLines(sf, Encoding.UTF8)) { var kv = l.Split('='); if (kv.Length == 2) scene.Items.Add(new Opt(kv[0], kv[1])); }
            if (Directory.Exists(Path.Combine(root, "live"))) scene.Items.Add(new Opt("live", Lang.T("liveScene")));
            foreach (var o in Settings.Upscales)
                if (o.Id != "text" && o.Id != "lossless")
                {
                    string n = Regex.Replace(o.Name, @" \((AI|무거움|외부)[^)]*\)$", "");
                    if (o.Id == "magpie") n = "Magpie (CuNNy)";
                    models.Add(new Opt(o.Id, n));
                }
            left.Items.AddRange(models.ToArray()); right.Items.AddRange(models.ToArray());
            left.SelectedIndex = 0;
            right.SelectedItem = models.FirstOrDefault(m => m.Id == current && m.Id != "off") ?? models.First(m => m.Id == "realesrgan");
            zoom.Items.AddRange(new object[] { Lang.T("fit"), "1x", "2x", "3x", "4x" });
            zoom.SelectedIndex = 0;
            grid = new CheckBox { Text = Lang.T("showAll"), AutoSize = true, Margin = new Padding(8, 6, 3, 3) };
            var use = new Button { Text = Lang.T("applyRight"), AutoSize = true };
            capture = new Button { Text = Lang.T("capture"), AutoSize = true };
            var folder = new Button { Text = Lang.T("folder"), AutoSize = true };
            bar.Controls.AddRange(new Control[] { L(Lang.T("scene")), scene, L(Lang.T("left")), left, L(Lang.T("right")), right, L(Lang.T("zoom")), zoom, grid, use, capture, folder });

            canvas = new Canvas { F = this, Dock = DockStyle.Fill };
            status = new Label { Dock = DockStyle.Bottom, Height = S(26), AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(6, 0, 0, 0),
                Text = Lang.T("compareHelp") };
            Controls.Add(canvas); Controls.Add(bar); Controls.Add(status);
            Theme.Apply(this);

            scene.SelectedIndexChanged += (o, e) => LoadScene();
            left.SelectedIndexChanged += (o, e) => canvas.Invalidate();
            right.SelectedIndexChanged += (o, e) => canvas.Invalidate();
            zoom.SelectedIndexChanged += (o, e) => canvas.Invalidate();
            grid.CheckedChanged += (o, e) => canvas.Invalidate();
            use.Click += (o, e) => { if (Use != null) Use(((Opt)right.SelectedItem).Id); };
            capture.Click += (o, e) => CaptureLive();
            folder.Click += (o, e) => Process.Start("explorer.exe", "\"" + root + "\"");
            KeyDown += (o, e) =>
            {
                if (ActiveControl is ComboBox) return;
                if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Left)
                {
                    int n = right.Items.Count;
                    right.SelectedIndex = (right.SelectedIndex + (e.KeyCode == Keys.Right ? 1 : n - 1)) % n;
                    e.Handled = true;
                }
            };
            Shown += (o, e) => { capture.Visible = Dump != null; canvas.Focus(); };
            FormClosed += (o, e) => Clear();
            if (scene.Items.Count > 0) scene.SelectedIndex = 0;
        }

        float dpi = 1;
        int S(int v) { return (int)(v * dpi); }
        ComboBox Box(int w) { return new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = S(w), MaxDropDownItems = 20 }; }
        static Label L(string t) { return new Label { Text = t, AutoSize = true, Margin = new Padding(6, 6, 2, 0) }; }

        float Zoom() { return Zooms[Math.Max(0, zoom.SelectedIndex)]; }
        Bitmap Img(ComboBox c) { Bitmap b; var o = c.SelectedItem as Opt; return o != null && imgs.TryGetValue(o.Id, out b) ? b : null; }
        string Caption(ComboBox c) { return Caption((Opt)c.SelectedItem); }
        string Caption(Opt o)
        {
            string t;
            if (!imgs.ContainsKey(o.Id)) return o.Name + Lang.T("missingScene");
            return times.TryGetValue(o.Id, out t) ? o.Name + "  " + t + "ms" : o.Name;
        }

        void Clear() { foreach (var b in imgs.Values) b.Dispose(); imgs.Clear(); }

        void LoadScene()
        {
            Clear();
            var s = scene.SelectedItem as Opt;
            if (s == null) return;
            string d = Path.Combine(root, s.Id);
            foreach (var m in models)
            {
                string f = Path.Combine(d, m.Id + ".png");
                if (!File.Exists(f)) continue;
                using (var ms = new MemoryStream(File.ReadAllBytes(f)))
                using (var im = Image.FromStream(ms))
                    imgs[m.Id] = new Bitmap(im);
            }
            canvas.Invalidate();
        }

        void CaptureLive()
        {
            if (Dump == null) return;
            string ppm = Path.Combine(Path.GetTempPath(), "rm_frame_" + Guid.NewGuid().ToString("N") + ".ppm");
            if (!Dump(ppm)) return;
            capture.Enabled = false;
            status.Text = Lang.T("capturing");
            string outDir = Path.Combine(root, "live");
            Clear(); canvas.Invalidate();
            var th = new Thread(() =>
            {
                string err = null;
                try
                {
                    for (int i = 0; i < 50 && !(File.Exists(ppm) && new FileInfo(ppm).Length >= 192000); i++) Thread.Sleep(100);
                    Thread.Sleep(100);
                    var all = File.ReadAllBytes(ppm);
                    File.Delete(ppm);
                    var rgb = new byte[320 * 200 * 3];
                    Array.Copy(all, all.Length - rgb.Length, rgb, 0, rgb.Length);
                    AiNative.Render(rgb, outDir, id => Ui(() => status.Text = Lang.T("rendering") + id));
                }
                catch (Exception ex) { err = ex.Message; }
                Ui(() =>
                {
                    capture.Enabled = true;
                    status.Text = err == null ? Lang.T("captured") : Lang.T("failed") + err;
                    var live = scene.Items.Cast<Opt>().FirstOrDefault(o => o.Id == "live");
                    if (live == null) { live = new Opt("live", Lang.T("liveScene")); scene.Items.Add(live); }
                    if (scene.SelectedItem == live) LoadScene(); else scene.SelectedItem = live;
                });
            });
            th.IsBackground = true;
            th.Start();
        }

        void Ui(Action a) { if (!IsDisposed && IsHandleCreated) BeginInvoke(a); }
    }
}
