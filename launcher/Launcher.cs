using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace Indiana
{
    class Edition
    {
        public string Id, Name, DataDir, Language;
        public override string ToString() { return Id == "ko" ? Lang.T("koEdition") : Lang.T("enEdition"); }
    }

    class SaveSlot
    {
        public int Slot;
        public string File, Title;
        public DateTime Modified;
        public int PlaySeconds;

        public override string ToString()
        {
            string label = Slot == 0 ? Lang.T("auto") : Slot.ToString("00");
            string play = PlaySeconds > 0 ? string.Format("  ·  " + Lang.T("playTime") + " {0}:{1:00}", PlaySeconds / 3600, PlaySeconds / 60 % 60) : "";
            return string.Format("[{0}]  {1}   ({2:yyyy-MM-dd HH:mm}){3}", label, Title, Modified, play);
        }
    }

    static class Game
    {
        public static readonly string Root = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
        // Published layout keeps fonts, shaders, models, and profiles at the repo root.
        public static readonly string Home = Root;
        public static readonly string Engine = File.Exists(Path.Combine(Home, @"engine-rm\scummvm.exe"))
            ? Path.Combine(Home, @"engine-rm\scummvm.exe") : Path.Combine(Home, @"engine\scummvm.exe");
        const string Target = "atlantis";

        static string FirstExisting(params string[] dirs)
        {
            foreach (string d in dirs)
                if (Directory.Exists(d) && File.Exists(Path.Combine(d, "ATLANTIS.000"))) return d;
            return dirs[0];
        }

        public static readonly Edition[] Editions = {
            new Edition { Id = "ko", Name = "한글판", DataDir = FirstExisting(Path.Combine(Root, @"games\atlantis-ko"), Path.Combine(Root, "Indiana4K_Win")), Language = "ko" },
            new Edition { Id = "en", Name = "영어판", DataDir = FirstExisting(Path.Combine(Root, @"games\atlantis-en"), Path.Combine(Root, @"Indiana_Jones_and_the_Fate_of_Atlantis_1992\indy4")), Language = "en" },
        };

        public static string Profile(Edition e) { return Path.Combine(Home, "profiles", e.Id); }
        public static string Saves(Edition e) { return Path.Combine(Profile(e), "saves"); }
        public static string Sessions(Edition e) { return Path.Combine(Profile(e), "sessions"); }
        public static string Config(Edition e) { return Path.Combine(Profile(e), "scummvm.ini"); }
        public static string Legacy(Edition e) { return Path.Combine(Profile(e), "legacy"); }

        public static void Setup(Edition e)
        {
            if (!File.Exists(Engine)) throw new FileNotFoundException(Lang.T("missingEngine") + Engine);
            if (!File.Exists(Path.Combine(e.DataDir, "ATLANTIS.000"))) throw new FileNotFoundException(e + Lang.T("missingGame") + e.DataDir);

            Directory.CreateDirectory(Saves(e));
            Directory.CreateDirectory(Sessions(e));
            Directory.CreateDirectory(Path.Combine(Profile(e), "screenshots"));

            if (!File.Exists(Config(e)))
            {
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                int scale = Math.Max(2, Math.Min(4, Math.Min((wa.Width - 40) / 320, (wa.Height - 80) / 240)));
                string ini = string.Join("\r\n", new[] {
                    "[scummvm]",
                    "gui_language=" + Lang.GuiLanguage,
                    "gui_theme=scummremastered",
                    "fullscreen=false",
                    "aspect_ratio=true",
                    "filtering=false",
                    "scaler=normal",
                    "stretch_mode=fit_force_aspect",
                    "music_driver=adlib",
                    "autosave_period=300",
                    "subtitles=true",
                    "speech_mute=false",
                    "talkspeed=60",
                    "last_window_width=" + 320 * scale,
                    "last_window_height=" + 240 * scale,
                    "savepath=" + Saves(e),
                    "screenshotpath=" + Path.Combine(Profile(e), "screenshots"),
                    "lastselectedgame=" + Target,
                    "",
                    "[" + Target + "]",
                    "engineid=scumm",
                    "gameid=atlantis",
                    "description=Indiana Jones and the Fate of Atlantis (" + e.Id + ")",
                    "path=" + e.DataDir,
                    "language=" + e.Language,
                    "platform=pc",
                    "extra=CD",
                    "subtitles=true",
                    "speech_mute=false",
                    "original_gui=false",
                    "copy_protection=false",
                    ""
                });
                File.WriteAllText(Config(e), ini, new UTF8Encoding(false));
            }
            else
            {
                // Keep stored paths valid if the project folder was moved.
                string raw = File.ReadAllText(Config(e), Encoding.UTF8);
                string ini = Regex.Replace(raw, @"(?m)^gui_language=[^\r\n]*", "gui_language=" + Lang.GuiLanguage);
                string fixedIni = Regex.Replace(ini, @"(?m)^path=[^\r\n]*", m => "path=" + e.DataDir);
                fixedIni = Regex.Replace(fixedIni, @"(?m)^savepath=[^\r\n]*", m => "savepath=" + Saves(e));
                fixedIni = Regex.Replace(fixedIni, @"(?m)^screenshotpath=[^\r\n]*", m => "screenshotpath=" + Path.Combine(Profile(e), "screenshots"));
                if (fixedIni != raw) File.WriteAllText(Config(e), fixedIni, new UTF8Encoding(false));
            }

            if (e.Id == "ko" && !Directory.Exists(Legacy(e))) ImportLegacy(e);
            if (Engine.Contains(@"\engine-rm\")) Settings.Load(Config(e)).Save(Config(e));
        }

        static void ImportLegacy(Edition e)
        {
            string tmp = Legacy(e) + ".tmp";
            Directory.CreateDirectory(tmp);
            foreach (string f in Directory.GetFiles(e.DataDir, "atlantis.*"))
            {
                string ext = Path.GetExtension(f).ToLowerInvariant();
                if (Regex.IsMatch(ext, @"^\.[sc]\d\d$") || ext == ".iq")
                    File.Copy(f, Path.Combine(tmp, Path.GetFileName(f)), true);
            }

            // Slot 0 is reserved for ScummVM autosaves, so legacy saves start at 1.
            // atlantis.c99 is the game's internal temporary state and lacks iMUSE data.
            int next = 1;
            foreach (string f in Directory.GetFiles(tmp, "atlantis.s??").OrderBy(x => x))
            {
                byte[] data = ReadSave(f);
                if (data == null) continue;
                while (File.Exists(SlotPath(e, next))) next++;
                if (next > 99) break;
                byte[] name = Encoding.UTF8.GetBytes(Lang.T("legacySave"));
                Array.Clear(data, 12, 32);
                Array.Copy(name, 0, data, 12, Math.Min(name.Length, 31));
                string dst = SlotPath(e, next++);
                File.WriteAllBytes(dst, data);
                File.SetLastWriteTime(dst, File.GetLastWriteTime(f));
            }

            string iq = Path.Combine(tmp, "atlantis.iq");
            string iqDst = Path.Combine(Saves(e), "atlantis.iq");
            if (File.Exists(iq) && !File.Exists(iqDst)) File.Copy(iq, iqDst);

            Directory.Move(tmp, Legacy(e));
        }

        static string SlotPath(Edition e, int slot) { return Path.Combine(Saves(e), string.Format("{0}.s{1:00}", Target, slot)); }

        static byte[] ReadSave(string path)
        {
            try
            {
                byte[] raw = File.ReadAllBytes(path);
                if (raw.Length > 2 && raw[0] == 0x1f && raw[1] == 0x8b)
                {
                    using (var gz = new GZipStream(new MemoryStream(raw), CompressionMode.Decompress))
                    using (var ms = new MemoryStream())
                    {
                        gz.CopyTo(ms);
                        raw = ms.ToArray();
                    }
                }
                if (raw.Length < 44 || Encoding.ASCII.GetString(raw, 0, 4) != "SCVM") return null;
                return raw;
            }
            catch (Exception) { return null; }
        }

        static int BE(byte[] b, int o) { return (b[o] << 24) | (b[o + 1] << 16) | (b[o + 2] << 8) | b[o + 3]; }

        public static List<SaveSlot> ListSaves(Edition e)
        {
            var list = new List<SaveSlot>();
            foreach (string f in Directory.GetFiles(Saves(e), Target + ".s??"))
            {
                int slot;
                if (!int.TryParse(f.Substring(f.Length - 2), out slot)) continue;
                byte[] d = ReadSave(f);
                if (d == null) continue;
                int len = Array.IndexOf(d, (byte)0, 12, 32);
                len = len < 0 ? 32 : len - 12;
                string title = Encoding.UTF8.GetString(d, 12, len);
                if (title == "기존 세이브 (2019)" || title == "Imported save (2019)") title = Lang.T("legacySave");
                var s = new SaveSlot { Slot = slot, File = f, Title = title, Modified = File.GetLastWriteTime(f) };
                int o = 44;
                if (d.Length > o + 8 && Encoding.ASCII.GetString(d, o, 4) == "THMB") o += BE(d, o + 4);
                if (o > 0 && d.Length > o + 20 && Encoding.ASCII.GetString(d, o, 4) == "INFO") s.PlaySeconds = BE(d, o + 16);
                list.Add(s);
            }
            return list.OrderByDescending(s => s.Modified).ToList();
        }

        static string Q(string s) { return "\"" + s + "\""; }

        public static string NewSession(Edition e, int? slot)
        {
            string dir = Path.Combine(Sessions(e), DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
            string snap = Path.Combine(dir, "saves-before");
            Directory.CreateDirectory(snap);
            foreach (string f in Directory.GetFiles(Saves(e)))
                File.Copy(f, Path.Combine(snap, Path.GetFileName(f)));
            File.WriteAllText(Path.Combine(dir, "session.txt"),
                string.Format("edition={0}\r\nstart={1:o}\r\nslot={2}\r\n", e.Id, DateTime.Now, slot.HasValue ? slot.Value.ToString() : "new"), Encoding.UTF8);
            PruneSessions(e);
            return dir;
        }

        static void PruneSessions(Edition e)
        {
            var dirs = Directory.GetDirectories(Sessions(e)).OrderByDescending(d => d).ToList();
            foreach (string d in dirs.Skip(20))
            {
                if (File.Exists(Path.Combine(d, "CRASHED"))) continue;
                try { Directory.Delete(d, true); } catch (IOException) { }
            }
        }

        public static ProcessStartInfo StartInfo(Edition e, string session, int? slot, bool settings)
        {
            var args = new List<string> {
                "--no-console",
                Q("--config=" + Config(e)),
                Q("--savepath=" + Saves(e)),
                Q("--screenshotpath=" + Path.Combine(Profile(e), "screenshots")),
            };
            if (session != null)
            {
                args.Add(Q("--logfile=" + Path.Combine(session, "scummvm.log")));
                args.Add("--debuglevel=1");
                args.Add("--debugflags=SCRIPTS");
            }
            if (!settings)
            {
                args.Add(Q("--path=" + e.DataDir));
                if (slot.HasValue) args.Add("--save-slot=" + slot.Value);
                args.Add(Target);
            }
            return new ProcessStartInfo(Engine, string.Join(" ", args)) {
                WorkingDirectory = Path.GetDirectoryName(Engine),
                UseShellExecute = false,
            };
        }

        public static void EndSession(string session, int code)
        {
            File.AppendAllText(Path.Combine(session, "session.txt"),
                string.Format("end={0:o}\r\nexit=0x{1:X8}\r\n", DateTime.Now, code), Encoding.UTF8);
            if (code != 0) File.WriteAllText(Path.Combine(session, "CRASHED"), "0x" + code.ToString("X8"));
        }
    }

    class LauncherForm : Form
    {
        ComboBox edition = new ComboBox(), language = new ComboBox();
        Button cont = new Button(), fresh = new Button(), load = new Button();
        ListBox saves = new ListBox();
        Label status = new Label(), cap = new Label();
        Button settingsBtn, scummBtn, saveBtn, logBtn;
        List<SaveSlot> slots = new List<SaveSlot>();
        bool filling;

        Edition Current { get { return (Edition)edition.SelectedItem; } }

        public LauncherForm()
        {
            Text = Lang.T("title");
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Font = new Font(Lang.En ? "Segoe UI" : "Malgun Gothic", 10f);
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(560, 480);
            MinimumSize = new Size(480, 420);
            StartPosition = FormStartPosition.CenterScreen;

            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(14), ColumnCount = 2, RowCount = 7 };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
            grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            edition.DropDownStyle = ComboBoxStyle.DropDownList;
            edition.Dock = DockStyle.Fill;
            foreach (var e in Game.Editions)
                if (File.Exists(Path.Combine(e.DataDir, "ATLANTIS.000"))) edition.Items.Add(e);
            language.DropDownStyle = ComboBoxStyle.DropDownList;
            language.Dock = DockStyle.Fill;
            language.Items.AddRange(new object[] { "한국어", "English" });
            var top = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoSize = true };
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            top.Controls.Add(edition, 0, 0);
            top.Controls.Add(language, 1, 0);
            grid.Controls.Add(top, 0, 0); grid.SetColumnSpan(top, 2);

            cont.Dock = DockStyle.Fill; cont.Font = new Font(Font, FontStyle.Bold);
            fresh.Dock = DockStyle.Fill;
            grid.Controls.Add(cont, 0, 1); grid.Controls.Add(fresh, 1, 1);

            cap.AutoSize = true; cap.Margin = new Padding(3, 10, 3, 3);
            grid.Controls.Add(cap, 0, 2); grid.SetColumnSpan(cap, 2);
            saves.Dock = DockStyle.Fill; saves.IntegralHeight = false;
            grid.Controls.Add(saves, 0, 3); grid.SetColumnSpan(saves, 2);

            load.Dock = DockStyle.Fill;
            grid.Controls.Add(load, 0, 4); grid.SetColumnSpan(load, 2);
            var tools = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Margin = Padding.Empty };
            settingsBtn = Tool("", () =>
            {
                Game.Setup(Current);
                using (var f = new SettingsForm(Game.Config(Current))) f.ShowDialog(this);
            });
            scummBtn = Tool("", () => Run(null, true));
            saveBtn = Tool("", () => Open(Game.Saves(Current)));
            logBtn = Tool("", () => Open(Game.Sessions(Current)));
            tools.Controls.AddRange(new Control[] { settingsBtn, scummBtn, saveBtn, logBtn });
            grid.Controls.Add(tools, 0, 5); grid.SetColumnSpan(tools, 2);

            status.AutoSize = true;
            grid.Controls.Add(status, 0, 6); grid.SetColumnSpan(status, 2);
            Controls.Add(grid);
            ResumeLayout(false);
            PerformLayout();
            ApplyLanguage();
            Theme.Apply(this);

            language.SelectedIndexChanged += (s, a) =>
            {
                if (filling) return;
                Lang.Save(language.SelectedIndex == 1 ? "en" : "ko");
                Font = new Font(Lang.En ? "Segoe UI" : "Malgun Gothic", 10f);
                ApplyLanguage();
                Theme.Apply(this);
                Reload();
            };
            edition.SelectedIndexChanged += (s, a) => Reload();
            cont.Click += (s, a) => { if (slots.Count > 0) Run(slots[0].Slot, false); };
            fresh.Click += (s, a) => Run(null, false);
            load.Click += (s, a) => LoadSelected();
            saves.DoubleClick += (s, a) => LoadSelected();
            saves.SelectedIndexChanged += (s, a) => load.Enabled = saves.SelectedIndex >= 0;
            filling = true;
            language.SelectedIndex = Lang.En ? 1 : 0;
            filling = false;
            edition.SelectedIndex = 0;
        }

        void ApplyLanguage()
        {
            Text = Lang.T("title");
            cont.Text = Lang.T("continue");
            fresh.Text = Lang.T("newGame");
            cap.Text = Lang.T("saves");
            load.Text = Lang.T("loadSave");
            settingsBtn.Text = Lang.T("settings");
            scummBtn.Text = Lang.T("scummSettings");
            saveBtn.Text = Lang.T("saveFolder");
            logBtn.Text = Lang.T("logs");
            status.Text = Lang.T("status");
            int keep = edition.SelectedIndex;
            for (int i = 0; i < edition.Items.Count; i++) edition.Items[i] = edition.Items[i];
            if (keep >= 0) edition.SelectedIndex = keep;
        }

        Button Tool(string text, Action act)
        {
            var b = new Button { Text = text, AutoSize = true, MinimumSize = new Size(0, 30) };
            b.Click += (s, a) => act();
            return b;
        }

        static void Open(string dir) { Process.Start("explorer.exe", "\"" + dir + "\""); }

        void Reload()
        {
            try
            {
                Game.Setup(Current);
                slots = Game.ListSaves(Current);
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, Text); slots = new List<SaveSlot>(); }
            saves.Items.Clear();
            foreach (var s in slots) saves.Items.Add(s);
            if (slots.Count > 0) saves.SelectedIndex = 0;
            cont.Enabled = slots.Count > 0;
            load.Enabled = saves.SelectedIndex >= 0;
            cont.Text = slots.Count > 0 ? Lang.T("continue") + "\n" + slots[0].Title : Lang.T("continueEmpty");
            AcceptButton = slots.Count > 0 ? cont : fresh;
            ActiveControl = AcceptButton as Control;
        }

        void LoadSelected()
        {
            var s = saves.SelectedItem as SaveSlot;
            if (s != null) Run(s.Slot, false);
        }

        void Run(int? slot, bool settings)
        {
            Edition e = Current;
            string session = null;
            Process p;
            try
            {
                Game.Setup(e);
                if (!settings) session = Game.NewSession(e, slot);
                LiveSession.Reset(Game.Config(e));
                p = Process.Start(Game.StartInfo(e, session, slot, settings));
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, Text); return; }

            Hide();
            LiveSession live = (!settings && Game.Engine.Contains(@"\engine-rm\")) ? new LiveSession(Game.Config(e)) : null;
            var t = new Thread(() =>
            {
                p.WaitForExit();
                int code = p.ExitCode;
                p.Dispose();
                BeginInvoke((Action)(() =>
                {
                    if (live != null) live.Dispose();
                    if (session != null) Game.EndSession(session, code);
                    Show();
                    Activate();
                    Reload();
                    if (session != null && code != 0)
                    {
                        var r = MessageBox.Show(this,
                            string.Format(Lang.T("crash"), code, session),
                            Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                        if (r == DialogResult.Yes) Open(session);
                    }
                }));
            });
            t.IsBackground = true;
            t.Start();
        }
    }

    static class Program
    {
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();

        [STAThread]
        static int Main(string[] args)
        {
            SetProcessDPIAware();
            Lang.Load();
            if (args.Length >= 2 && args[0] == "--lang") Lang.Save(args[1]);
            // Headless entry points for scripting: --setup | --play <ko|en> [slot]
            if (args.Length >= 1 && args[0] == "--settings")
            {
                try
                {
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    var edition = Game.Editions[0];
                    if (args.Length >= 2)
                        edition = Game.Editions.First(x => x.Id == args[1]);
                    Game.Setup(edition);
                    Application.Run(new SettingsForm(Game.Config(edition)));
                    return 0;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, Lang.T("shortTitle"));
                    return 1;
                }
            }
            if (args.Length > 0 && args[0] == "--setup")
            {
                foreach (var e in Game.Editions) Game.Setup(e);
                return 0;
            }
            if (args.Length >= 3 && args[0] == "--preset")
            {
                var s = Settings.Load(args[1]);
                var p = Music.Presets.FirstOrDefault(x => x.Id == args[2]);
                if (p != null) { s.MusicMode = "real"; s.Apply(p); }
                else s.MusicMode = args[2];
                s.Save(args[1]);
                return 0;
            }
            if (args.Length >= 1 && args[0] == "--compare")
            {
                Application.EnableVisualStyles();
                Application.Run(new CompareForm(args.Length > 1 ? args[1] : "realesrgan"));
                return 0;
            }
            if (args.Length >= 2 && args[0] == "--live")
            {
                Application.EnableVisualStyles();
                var gp = Process.GetProcessById(int.Parse(args[2]));
                using (var ls = new LiveSession(args[1]))
                {
                    var t = new System.Windows.Forms.Timer { Interval = 300 };
                    t.Tick += (o, e) => { if (gp.HasExited) Application.ExitThread(); };
                    t.Start();
                    Application.Run();
                }
                return 0;
            }
            if (args.Length >= 2 && args[0] == "--play")
            {
                var e = Game.Editions.First(x => x.Id == args[1]);
                Game.Setup(e);
                int? slot = args.Length > 2 ? (int?)int.Parse(args[2]) : null;
                string session = Game.NewSession(e, slot);
                using (var p = Process.Start(Game.StartInfo(e, session, slot, false)))
                {
                    p.WaitForExit();
                    Game.EndSession(session, p.ExitCode);
                    return p.ExitCode;
                }
            }

            bool created;
            using (var mutex = new Mutex(true, "IndianaRemasterLauncher", out created))
            {
                if (!created) return 0;
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                try { Game.Setup(Game.Editions[0]); }
                catch (Exception ex) { MessageBox.Show(ex.Message, Lang.T("shortTitle")); return 1; }
                Application.Run(new LauncherForm());
            }
            return 0;
        }
    }
}
