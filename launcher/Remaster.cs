using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Indiana
{
    class Opt
    {
        public string Id, Name;
        public Opt(string id, string name) { Id = id; Name = name; }
        public override string ToString() { return Lang.Label(Id, Name); }
    }

    class Ini
    {
        string path;
        List<string> lines;
        public Ini(string p) { path = p; lines = File.ReadAllLines(p, Encoding.UTF8).ToList(); }

        int Find(string sec, string key, out int head)
        {
            head = lines.FindIndex(l => l.Trim() == "[" + sec + "]");
            if (head < 0) return -1;
            for (int i = head + 1; i < lines.Count && !lines[i].StartsWith("["); i++)
                if (lines[i].StartsWith(key + "=")) return i;
            return -1;
        }

        public string Get(string sec, string key, string def)
        {
            int h, i = Find(sec, key, out h);
            return i < 0 ? def : lines[i].Substring(key.Length + 1);
        }

        public int Int(string sec, string key, int def)
        {
            int v;
            return int.TryParse(Get(sec, key, ""), out v) ? v : def;
        }

        public void Set(string sec, string key, object val)
        {
            int h, i = Find(sec, key, out h);
            string line = key + "=" + val;
            if (i >= 0) lines[i] = line;
            else if (h >= 0) lines.Insert(h + 1, line);
            else { lines.Add("[" + sec + "]"); lines.Add(line); }
        }

        public void Save() { File.WriteAllLines(path, lines, new UTF8Encoding(false)); }

        public IEnumerable<string> Section(string sec)
        {
            int h = lines.FindIndex(l => l.Trim() == "[" + sec + "]");
            if (h < 0) yield break;
            for (int i = h + 1; i < lines.Count && !lines[i].StartsWith("["); i++)
                if (lines[i].Contains("=")) yield return lines[i];
        }
    }

    class Part
    {
        public string Id, Name;
        public int[] Members;
        public int[] Choices;
        public Part(string id, string name, int[] members, int[] choices) { Id = id; Name = name; Members = members; Choices = choices; }
    }

    class Preset
    {
        public string Id, Name, Font;
        public int[] Prog, Vol;
        public int Drum, DrumVol, Reverb;
        public override string ToString() { return Lang.Label(Id, Name); }
    }

    static class Music
    {
        static int[] R(params int[] a)
        {
            var l = new List<int>();
            for (int i = 0; i < a.Length; i += 2) for (int j = a[i]; j <= a[i + 1]; j++) l.Add(j);
            return l.ToArray();
        }

        public static readonly Part[] Parts = {
            new Part("strings", "현악 앙상블", R(48, 51), new[] { 48, 49, 44, 50, 40, 42, 52, 4, 21 }),
            new Part("solo", "독주 현악", R(40, 42, 44, 44), new[] { 40, 41, 42, 48, 71, 73 }),
            new Part("pizz", "피치카토", R(45, 45), new[] { 45, 24, 26, 46, 12, 13, 0 }),
            new Part("harp", "하프·기타", R(24, 31, 46, 46, 104, 111), new[] { 46, 24, 25, 26, 107, 105, 8, 0 }),
            new Part("brass", "금관", R(56, 63), new[] { 60, 61, 56, 57, 58, 59, 62 }),
            new Part("wood", "목관", R(64, 79), new[] { 71, 73, 68, 69, 70, 75, 65, 66, 78 }),
            new Part("keys", "건반", R(0, 7, 16, 23), new[] { 0, 1, 4, 6, 16, 19, 21 }),
            new Part("mallet", "말렛·종", R(8, 15), new[] { 8, 9, 11, 12, 13, 14, 10 }),
            new Part("bass", "베이스", R(32, 39, 43, 43), new[] { 43, 32, 33, 34, 42, 58 }),
            new Part("pad", "패드·합창", R(52, 54, 80, 103), new[] { 49, 52, 53, 89, 88, 94, 48, 16 }),
            new Part("perc", "타악기", R(47, 47, 55, 55, 112, 119), new[] { 47, 116, 115, 112, 13, 55 }),
        };

        public static string English(int program)
        {
            string[] names = {
                "Acoustic Grand Piano","Bright Acoustic Piano","Electric Grand Piano","Honky-tonk Piano","Electric Piano 1","Electric Piano 2","Harpsichord","Clavinet",
                "Celesta","Glockenspiel","Music Box","Vibraphone","Marimba","Xylophone","Tubular Bells","Dulcimer",
                "Drawbar Organ","Percussive Organ","Rock Organ","Church Organ","Reed Organ","Accordion","Harmonica","Tango Accordion",
                "Acoustic Guitar (nylon)","Acoustic Guitar (steel)","Electric Guitar (jazz)","Electric Guitar (clean)","Electric Guitar (muted)","Overdriven Guitar","Distortion Guitar","Guitar Harmonics",
                "Acoustic Bass","Electric Bass (finger)","Electric Bass (pick)","Fretless Bass","Slap Bass 1","Slap Bass 2","Synth Bass 1","Synth Bass 2",
                "Violin","Viola","Cello","Contrabass","Tremolo Strings","Pizzicato Strings","Orchestral Harp","Timpani",
                "String Ensemble 1","String Ensemble 2","Synth Strings 1","Synth Strings 2","Choir Aahs","Voice Oohs","Synth Voice","Orchestra Hit",
                "Trumpet","Trombone","Tuba","Muted Trumpet","French Horn","Brass Section","Synth Brass 1","Synth Brass 2",
                "Soprano Sax","Alto Sax","Tenor Sax","Baritone Sax","Oboe","English Horn","Bassoon","Clarinet",
                "Piccolo","Flute","Recorder","Pan Flute","Blown Bottle","Shakuhachi","Whistle","Ocarina",
                "Lead 1 (square)","Lead 2 (sawtooth)","Lead 3 (calliope)","Lead 4 (chiff)","Lead 5 (charang)","Lead 6 (voice)","Lead 7 (fifths)","Lead 8 (bass + lead)",
                "Pad 1 (new age)","Pad 2 (warm)","Pad 3 (polysynth)","Pad 4 (choir)","Pad 5 (bowed)","Pad 6 (metallic)","Pad 7 (halo)","Pad 8 (sweep)",
                "FX 1 (rain)","FX 2 (soundtrack)","FX 3 (crystal)","FX 4 (atmosphere)","FX 5 (brightness)","FX 6 (goblins)","FX 7 (echoes)","FX 8 (sci-fi)",
                "Sitar","Banjo","Shamisen","Koto","Kalimba","Bag pipe","Fiddle","Shanai",
                "Tinkle Bell","Agogo","Steel Drums","Woodblock","Taiko Drum","Melodic Tom","Synth Drum","Reverse Cymbal",
                "Guitar Fret Noise","Breath Noise","Seashore","Bird Tweet","Telephone Ring","Helicopter","Applause","Gunshot"
            };
            return program >= 0 && program < names.Length ? names[program] : program.ToString();
        }

        public static readonly Dictionary<int, string> Names = new Dictionary<int, string> {
            {0,"그랜드 피아노"},{1,"브라이트 피아노"},{4,"일렉 피아노"},{6,"하프시코드"},{8,"첼레스타"},{9,"글로켄슈필"},{10,"오르골"},
            {11,"비브라폰"},{12,"마림바"},{13,"실로폰"},{14,"튜블러 벨"},{16,"해먼드 오르간"},{19,"파이프 오르간"},{21,"아코디언"},
            {24,"나일론 기타"},{25,"스틸 기타"},{26,"재즈 기타"},{32,"어쿠스틱 베이스"},{33,"핑거 베이스"},{34,"피크 베이스"},
            {40,"바이올린"},{41,"비올라"},{42,"첼로"},{43,"콘트라베이스"},{44,"트레몰로 현악"},{45,"피치카토"},{46,"하프"},{47,"팀파니"},
            {48,"현악 앙상블"},{49,"느린 현악"},{50,"신스 현악"},{52,"합창 아"},{53,"합창 우"},{55,"오케스트라 히트"},
            {56,"트럼펫"},{57,"트롬본"},{58,"튜바"},{59,"뮤트 트럼펫"},{60,"프렌치 호른"},{61,"브라스 섹션"},{62,"신스 브라스"},
            {65,"알토 색소폰"},{66,"테너 색소폰"},{68,"오보에"},{69,"잉글리시 호른"},{70,"바순"},{71,"클라리넷"},{73,"플루트"},
            {75,"팬플루트"},{78,"휘파람"},{88,"판타지아 패드"},{89,"웜 패드"},{94,"헤일로 패드"},{105,"밴조"},{107,"고토"},
            {112,"팅클 벨"},{115,"우드블록"},{116,"타이코"},
        };

        public static readonly Opt[] Fonts = {
            new Opt("GeneralUser-GS.sf2", "GeneralUser GS (따뜻한 음색)"),
            new Opt("MuseScore_General.sf3", "MuseScore General (선명한 음색)"),
        };

        public static readonly Opt[] Drums = {
            new Opt("0", "스탠더드"), new Opt("8", "룸"), new Opt("16", "파워"), new Opt("32", "재즈"), new Opt("40", "브러시"), new Opt("48", "오케스트라 (팀파니)"),
        };

        static Preset P(string id, string name, string font, int[] prog, int[] vol, int drum, int dv, int rev)
        {
            return new Preset { Id = id, Name = name, Font = font, Prog = prog, Vol = vol ?? Enumerable.Repeat(100, Parts.Length).ToArray(), Drum = drum, DrumVol = dv, Reverb = rev };
        }

        // strings, solo, pizz, harp, brass, wood, keys, mallet, bass, pad, perc
        public static readonly Preset[] Presets = {
            P("orchestra", "오케스트라", "MuseScore_General.sf3", new[] { 48, -1, -1, -1, -1, -1, -1, -1, 43, 49, -1 }, new[] { 110, 100, 100, 95, 105, 100, 95, 90, 105, 90, 100 }, 8, 100, 80),
            P("acoustic", "어쿠스틱 원곡", "GeneralUser-GS.sf2", new[] { -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1 }, null, 0, 100, 64),
            P("chamber", "실내악", "GeneralUser-GS.sf2", new[] { 49, 42, 45, 46, 60, 71, 0, 8, 42, 53, 47 }, new[] { 95, 105, 100, 105, 85, 105, 100, 90, 95, 85, 80 }, 40, 80, 70),
            P("jazz", "1930년대 재즈", "GeneralUser-GS.sf2", new[] { 4, 40, 26, 26, 59, 66, 0, 11, 32, 16, 47 }, new[] { 90, 95, 100, 100, 95, 100, 100, 95, 110, 75, 80 }, 32, 100, 50),
            P("cinematic", "시네마틱", "MuseScore_General.sf3", new[] { 44, 42, 45, 46, 61, 68, 0, 14, 43, 52, 116 }, new[] { 115, 100, 95, 90, 110, 95, 90, 85, 110, 100, 110 }, 16, 110, 100),
            P("folk", "민속 탐험", "GeneralUser-GS.sf2", new[] { 21, 40, 24, 24, 58, 75, 21, 12, 32, 49, 115 }, new[] { 85, 100, 105, 105, 85, 105, 85, 95, 100, 80, 90 }, 8, 95, 60),
        };
    }

    class Settings
    {
        public string Upscale, FontSub, FontUi, MusicMode, SoundFont, PresetId;
        public bool Compare, Chars;
        public int[] Prog = new int[Music.Parts.Length];
        public int[] Vol = new int[Music.Parts.Length];
        public int Drum, DrumVol, Reverb, Gain, Split;
        public bool LiveOpen;
        const string G = "atlantis";

        public static readonly Opt[] Upscales = {
            new Opt("off", "원본"),
            new Opt("text", "글자만 (배경 원본)"),
            new Opt("pixel", "픽셀 유지 (MMPX)"),
            new Opt("pixelplus", "픽셀 보정 (ScaleFX)"),
            new Opt("remaster", "리마스터"),
            new Opt("remaster_soft", "리마스터 소프트"),
            new Opt("crt", "CRT"),
            new Opt("anime4k", "Anime4K (AI, 실시간)"),
            new Opt("fsrcnn", "FSRCNN (AI, 실시간)"),
            new Opt("realesrgan_lite", "Real-ESRGAN 경량 (AI, 실시간)"),
            new Opt("realesrgan", "Real-ESRGAN (AI, 무거움)"),
            new Opt("ultrasharp", "4x-UltraSharp (AI, 무거움)"),
            new Opt("pixelperfect", "픽셀 아트 AI · PixelPerfect (무거움)"),
            new Opt("fatalpixels", "픽셀 아트 AI · Fatal Pixels (무거움)"),
            new Opt("dedither", "디더링 제거 AI (무거움)"),
            new Opt("magpie", "Magpie (외부 프로그램)"),
            new Opt("lossless", "Lossless Scaling (외부 프로그램)"),
        };
        public static readonly Opt[] SubFonts = {
            new Opt("galmuri11b", "갈무리 11 Bold"),
            new Opt("noto_sub", "Noto Serif KR (현대 명조)"),
            new Opt("hahmlet_sub", "함렛 (현대 명조)"),
            new Opt("galmuri9", "갈무리 9"),
            new Opt("original", "원본 한글 폰트"),
        };
        public static readonly Opt[] UiFonts = {
            new Opt("galmuri9", "갈무리 9"),
            new Opt("noto_ui", "Noto Serif KR (현대 명조)"),
            new Opt("hahmlet_ui", "함렛 (현대 명조)"),
            new Opt("galmuri11b", "갈무리 11 Bold (큼)"),
            new Opt("original", "원본 한글 폰트"),
        };
        public static readonly Opt[] Modes = {
            new Opt("real", "실제 악기 (사운드폰트)"),
            new Opt("mt32", "롤랜드 MT-32"),
            new Opt("adlib", "원본 애드립"),
        };

        public void Apply(Preset p)
        {
            PresetId = p.Id; SoundFont = p.Font;
            Prog = (int[])p.Prog.Clone(); Vol = (int[])p.Vol.Clone();
            Drum = p.Drum; DrumVol = p.DrumVol; Reverb = p.Reverb;
        }

        public static Settings Load(string cfg)
        {
            var ini = new Ini(cfg);
            var s = new Settings();
            s.Upscale = ini.Get(G, "rm_upscale", "text");
            s.Compare = ini.Int(G, "rm_compare", 0) != 0;
            s.Chars = ini.Int(G, "rm_chars", 1) != 0;
            s.Split = ini.Int(G, "rm_split", 50);
            s.LiveOpen = ini.Int(G, "rm_live_open", 1) != 0;
            s.FontSub = ini.Get(G, "rm_font_sub", "galmuri11b");
            s.FontUi = ini.Get(G, "rm_font_ui", "galmuri9");
            s.MusicMode = ini.Get(G, "rm_music_mode", "real");
            s.Apply(Music.Presets[0]);
            s.PresetId = ini.Get(G, "rm_preset", s.PresetId);
            s.SoundFont = ini.Get(G, "rm_soundfont", s.SoundFont);
            for (int i = 0; i < Music.Parts.Length; i++)
            {
                s.Prog[i] = ini.Int(G, "rm_part_" + Music.Parts[i].Id, s.Prog[i]);
                s.Vol[i] = ini.Int(G, "rm_vol_" + Music.Parts[i].Id, s.Vol[i]);
            }
            s.Drum = ini.Int(G, "rm_drum_kit", s.Drum);
            s.DrumVol = ini.Int(G, "rm_drum_vol", s.DrumVol);
            s.Reverb = ini.Int(G, "rm_reverb", s.Reverb);
            s.Gain = ini.Int(G, "rm_gain", 80);
            return s;
        }

        public void Save(string cfg)
        {
            var ini = new Ini(cfg);
            ini.Set("scummvm", "gui_language", Lang.GuiLanguage);
            ini.Set(G, "rm_lang", Lang.Code);
            ini.Set(G, "rm_root", Game.Home);
            ini.Set(G, "rm_live", Path.GetDirectoryName(cfg));
            ini.Set("scummvm", "gfx_mode", "opengl");
            Write(ini);
            ini.Save();
        }

        public void Write(Ini ini)
        {
            ini.Set(G, "rm_upscale", Upscale);
            ini.Set(G, "rm_compare", Compare ? 1 : 0);
            ini.Set(G, "rm_chars", Chars ? 1 : 0);
            ini.Set(G, "rm_split", Split);
            ini.Set(G, "rm_live_open", LiveOpen ? 1 : 0);
            ini.Set(G, "rm_font_sub", FontSub);
            ini.Set(G, "rm_font_ui", FontUi);
            ini.Set(G, "rm_music_mode", MusicMode);
            ini.Set(G, "rm_preset", PresetId);
            ini.Set(G, "rm_soundfont", SoundFont);
            ini.Set(G, "rm_gain", Gain);
            var map = Enumerable.Range(0, 128).ToArray();
            var vol = Enumerable.Repeat(100, 128).ToArray();
            for (int i = 0; i < Music.Parts.Length; i++)
            {
                var p = Music.Parts[i];
                ini.Set(G, "rm_part_" + p.Id, Prog[i]);
                ini.Set(G, "rm_vol_" + p.Id, Vol[i]);
                foreach (int m in p.Members)
                {
                    if (Prog[i] >= 0) map[m] = Prog[i];
                    vol[m] = Vol[i];
                }
            }
            ini.Set(G, "rm_music_map", string.Join(",", map));
            ini.Set(G, "rm_music_vol", string.Join(",", vol));
            ini.Set(G, "rm_drum_kit", Drum);
            ini.Set(G, "rm_drum_vol", DrumVol);
            ini.Set(G, "rm_reverb", Reverb);

            bool real = MusicMode == "real";
            ini.Set(G, "rm_music", real ? 1 : 0);
            ini.Set(G, "music_driver", real ? "fluidsynth" : MusicMode == "mt32" ? "mt32" : "adlib");
            ini.Set(G, "multi_midi", real || MusicMode == "mt32" ? "true" : "false");
            ini.Set(G, "native_mt32", "false");
            ini.Set(G, "enable_gs", "false");
            ini.Set(G, "soundfont", Path.Combine(Game.Home, "soundfonts", SoundFont));
            ini.Set(G, "midi_gain", real ? Gain : 100);
            ini.Set(G, "fluidsynth_reverb_activate", "true");
            ini.Set(G, "fluidsynth_reverb_roomsize", 70);
            ini.Set(G, "fluidsynth_reverb_damping", 30);
            ini.Set(G, "fluidsynth_reverb_width", 10);
            ini.Set(G, "fluidsynth_reverb_level", 80);
            ini.Set(G, "fluidsynth_chorus_activate", "false");
            ini.Set(G, "fluidsynth_misc_interpolation", "7th");
            if (ini.Get(G, "path", "") != Game.Editions[1].DataDir) ini.Set(G, "extrapath", Game.Editions[1].DataDir);
        }
    }

    class LiveSession : IDisposable
    {
        string cfg, dir, liveFile, stateFile;
        Settings s;
        SettingsForm form;
        Timer timer;
        NotifyIcon tray;
        int seq, openReq;
        string lastState = "";
        ExternalScaler ext;
        string dump;

        public LiveSession(string cfgPath)
        {
            cfg = cfgPath;
            dir = Path.GetDirectoryName(cfg);
            liveFile = Path.Combine(dir, "rm_live.ini");
            stateFile = Path.Combine(dir, "rm_state.ini");
            s = Settings.Load(cfg);
            ext = new ExternalScaler(cfg);
            timer = new Timer { Interval = 200 };
            timer.Tick += (o, e) => Poll();
            timer.Start();
            tray = new NotifyIcon { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath), Text = Lang.T("tray"), Visible = true };
            tray.MouseClick += (o, e) => Show(true);
            if (s.LiveOpen) Show(false);
        }

        public static void Reset(string cfgPath)
        {
            string d = Path.GetDirectoryName(cfgPath);
            foreach (var f in new[] { "rm_live.ini", "rm_state.ini" })
                try { File.Delete(Path.Combine(d, f)); } catch (IOException) { }
        }

        public void Show(bool focus)
        {
            if (form == null || form.IsDisposed)
            {
                form = new SettingsForm(cfg, s);
                form.Live = Send;
                form.Dump = path => { dump = path; Send(s); return true; };
                form.StartPosition = FormStartPosition.Manual;
                var wa = Screen.PrimaryScreen.WorkingArea;
                form.Location = new Point(wa.Right - form.Width - 8, wa.Top + 8);
                form.FormClosed += (o, e) => form = null;
            }
            form.Show();
            if (form.WindowState == FormWindowState.Minimized) form.WindowState = FormWindowState.Normal;
            if (focus) form.Activate();
        }

        void Send(Settings st)
        {
            var ini = new Ini(cfg);
            st.Write(ini);
            var sb = new StringBuilder("seq=" + (++seq) + "\n");
            foreach (var l in ini.Section("atlantis"))
            {
                string k = l.Substring(0, l.IndexOf('='));
                if (k == "rm_root" || k == "rm_live") continue;
                if (k.StartsWith("rm_") || k == "music_driver" || k == "multi_midi" || k == "soundfont" || k == "midi_gain")
                    sb.Append(l).Append('\n');
            }
            if (dump != null) { sb.Append("rm_dump=").Append(dump).Append('\n'); dump = null; }
            string tmp = liveFile + ".tmp";
            File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
            for (int i = 0; i < 10; i++)
            {
                try
                {
                    if (File.Exists(liveFile)) File.Replace(tmp, liveFile, null);
                    else File.Move(tmp, liveFile);
                    return;
                }
                catch (IOException) { System.Threading.Thread.Sleep(20); }
                catch (UnauthorizedAccessException) { System.Threading.Thread.Sleep(20); }
            }
        }

        void Poll()
        {
            if (ext.Pending) ext.Apply(s.Upscale);
            string t;
            try
            {
                if (!File.Exists(stateFile)) return;
                using (var fs = new FileStream(stateFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var r = new StreamReader(fs, Encoding.UTF8)) t = r.ReadToEnd();
            }
            catch (IOException) { return; }
            catch (UnauthorizedAccessException) { return; }
            if (t == lastState || t.Length == 0) return;
            lastState = t;
            var m = new Dictionary<string, string>();
            foreach (var l in t.Split('\n'))
            {
                int i = l.IndexOf('=');
                if (i > 0) m[l.Substring(0, i)] = l.Substring(i + 1).Trim();
            }
            if (!m.ContainsKey("rm_split")) return;
            int open = int.Parse(m["open"]);
            if (int.Parse(m["ack"]) == seq)
            {
                s.Upscale = m["rm_upscale"];
                s.Compare = m["rm_compare"] == "1";
                s.Split = int.Parse(m["rm_split"]);
                if (form != null) form.Sync(s.Upscale, s.Compare, s.Split);
                if (form != null && ExternalScaler.Is(s.Upscale) && !ext.Active) form.WindowState = FormWindowState.Minimized;
                ext.Apply(s.Upscale);
            }
            if (open != openReq)
            {
                openReq = open;
                Show(true);
            }
        }

        public void Dispose()
        {
            timer.Stop(); timer.Dispose();
            ext.Dispose();
            tray.Visible = false; tray.Dispose();
            if (form != null) { form.Live = null; form.Close(); }
        }
    }

    class SettingsForm : Form
    {
        Settings s;
        string cfg;
        ComboBox up, sub, ui, mode, preset, font, drum;
        CheckBox cmp, chars;
        ComboBox[] prog = new ComboBox[Music.Parts.Length];
        NumericUpDown[] vol = new NumericUpDown[Music.Parts.Length];
        NumericUpDown dvol, rev, gain;
        bool loading;
        ListBox samples;
        TrackBar split;
        CheckBox liveOpen, top;
        Timer debounce;
        public Action<Settings> Live;
        public Func<string, bool> Dump;
        CompareForm compare;

        [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
        static extern int mciSendString(string cmd, StringBuilder ret, int len, IntPtr cb);

        public SettingsForm(string cfgPath) : this(cfgPath, null) { }

        public SettingsForm(string cfgPath, Settings live)
        {
            cfg = cfgPath;
            s = live ?? Settings.Load(cfg);
            Text = Lang.T("settings");
            Font = new Font(Lang.En ? "Segoe UI" : "Malgun Gothic", 9.5f);
            AutoScaleMode = AutoScaleMode.None;
            using (var g = CreateGraphics()) dpi = g.DpiX / 96f;
            var wa = Screen.PrimaryScreen.WorkingArea;
            ClientSize = new Size(Math.Min(wa.Width - 40, S(640)), Math.Min(wa.Height - 80, S(680)));
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false; MaximizeBox = false;
            FormBorderStyle = FormBorderStyle.FixedDialog;

            var tabs = new TabControl { Dock = DockStyle.Fill };
            var t1 = new TabPage(Lang.T("tabDisplay"));
            var t2 = new TabPage(Lang.T("tabMusic"));
            var t3 = new TabPage(Lang.T("tabSamples"));
            tabs.TabPages.AddRange(new[] { t1, t2, t3 });

            var g1 = Grid(2);
            up = Row(g1, Lang.T("upscale"), Settings.Upscales, s.Upscale);
            up.MaxDropDownItems = 20;
            var view = new Button { Text = Lang.T("compareModels"), AutoSize = true };
            view.Click += (o, e) => OpenCompare();
            g1.Controls.Add(new Label()); g1.Controls.Add(view);
            cmp = new CheckBox { Text = Lang.T(live != null ? "compareLive" : "compareStart"), AutoSize = true, Checked = s.Compare };
            g1.Controls.Add(new Label()); g1.Controls.Add(cmp);
            chars = new CheckBox { Text = Lang.T("keepChars"), AutoSize = true, Checked = s.Chars };
            g1.Controls.Add(new Label()); g1.Controls.Add(chars);
            split = new TrackBar { Minimum = 5, Maximum = 95, Value = Math.Max(5, Math.Min(95, s.Split)), TickFrequency = 10, Dock = DockStyle.Fill };
            g1.Controls.Add(L(Lang.T("split"))); g1.Controls.Add(split);
            sub = Row(g1, Lang.T("fontSub"), Settings.SubFonts, s.FontSub);
            ui = Row(g1, Lang.T("fontUi"), Settings.UiFonts, s.FontUi);
            liveOpen = new CheckBox { Text = Lang.T("liveOpen"), AutoSize = true, Checked = s.LiveOpen };
            g1.Controls.Add(new Label()); g1.Controls.Add(liveOpen);
            top = new CheckBox { Text = Lang.T("alwaysOnTop"), AutoSize = true, Checked = live != null, Visible = live != null };
            top.CheckedChanged += (o, e) => TopMost = top.Checked;
            g1.Controls.Add(new Label()); g1.Controls.Add(top);
            var help = new Label {
                AutoSize = true, Margin = new Padding(3, 20, 3, 3),
                Text = Lang.T("help")
            };
            g1.Controls.Add(help); g1.SetColumnSpan(help, 2);
            Pin(g1);
            t1.Controls.Add(g1);

            var g2 = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(10), ColumnCount = 3, AutoScroll = true };
            g2.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(130)));
            g2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            g2.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(90)));
            mode = Row3(g2, Lang.T("musicEngine"), Settings.Modes, s.MusicMode, null);
            preset = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            foreach (var p in Music.Presets) preset.Items.Add(p);
            preset.Items.Add(Lang.T("custom"));
            g2.Controls.Add(L(Lang.T("preset"))); g2.Controls.Add(preset); g2.Controls.Add(new Label());
            font = Row3(g2, Lang.T("soundfont"), Music.Fonts, s.SoundFont, null);
            g2.Controls.Add(L(Lang.T("part"))); g2.Controls.Add(L(Lang.T("instrument"))); g2.Controls.Add(L(Lang.T("volume")));
            for (int i = 0; i < Music.Parts.Length; i++)
            {
                var p = Music.Parts[i];
                var opts = new List<Opt> { new Opt("-1", Lang.T("originalPart")) };
                foreach (int c in p.Choices) opts.Add(new Opt(c.ToString(), Lang.En ? Music.English(c) : Music.Names[c]));
                vol[i] = Num(0, 200, 100, 5);
                prog[i] = Row3(g2, Lang.Label(p.Id, p.Name), opts.ToArray(), "-1", vol[i]);
            }
            dvol = Num(0, 200, 100, 5);
            drum = Row3(g2, Lang.T("drums"), Music.Drums, "0", dvol);
            rev = Num(0, 127, 64, 8);
            g2.Controls.Add(L(Lang.T("reverb"))); g2.Controls.Add(rev); g2.Controls.Add(new Label());
            gain = Num(20, 300, 80, 10);
            g2.Controls.Add(L(Lang.T("gain"))); g2.Controls.Add(gain); g2.Controls.Add(new Label());
            var note = new Label { Text = Lang.T(live != null ? "musicLive" : "musicIdle"), AutoSize = true, Margin = new Padding(3, 8, 3, 3) };
            g2.Controls.Add(note); g2.SetColumnSpan(note, 3);
            Pin(g2);
            t2.Controls.Add(g2);
            Push();

            preset.SelectedIndexChanged += (o, e) =>
            {
                var p = preset.SelectedItem as Preset;
                if (loading || p == null) return;
                s.Apply(p); Push();
            };
            EventHandler custom = (o, e) => { if (!loading) { loading = true; preset.SelectedIndex = preset.Items.Count - 1; loading = false; } };
            foreach (var c in prog) c.SelectedIndexChanged += custom;
            foreach (var n in vol) n.ValueChanged += custom;
            font.SelectedIndexChanged += custom; drum.SelectedIndexChanged += custom;
            dvol.ValueChanged += custom; rev.ValueChanged += custom;
            mode.SelectedIndexChanged += (o, e) => Enable();
            Enable();

            var p3 = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
            samples = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false };
            string dir = Path.Combine(Game.Home, "samples");
            if (Directory.Exists(dir))
                foreach (var f in Directory.GetFiles(dir, "*.mp3").OrderBy(x => x))
                    samples.Items.Add(new Opt(f, Path.GetFileNameWithoutExtension(f)));
            var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true };
            var play = new Button { Text = Lang.T("play"), AutoSize = true };
            var stop = new Button { Text = Lang.T("stop"), AutoSize = true };
            var use = new Button { Text = Lang.T("useSample"), AutoSize = true };
            var open = new Button { Text = Lang.T("openFolder"), AutoSize = true };
            play.Click += (o, e) => Play();
            stop.Click += (o, e) => Stop();
            use.Click += (o, e) => { UseSample(); tabs.SelectedTab = t2; };
            open.Click += (o, e) => Process.Start("explorer.exe", "\"" + dir + "\"");
            samples.DoubleClick += (o, e) => Play();
            bar.Controls.AddRange(new Control[] { play, stop, use, open });
            p3.Controls.Add(samples); p3.Controls.Add(bar);
            t3.Controls.Add(p3);

            var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Padding = new Padding(8) };
            var cancel = new Button { Text = Lang.T("cancel"), DialogResult = DialogResult.Cancel, AutoSize = true };
            var ok = new Button { Text = Lang.T("save"), AutoSize = true };
            ok.Click += (o, e) => { Pull(); s.Save(cfg); DialogResult = DialogResult.OK; };
            if (live != null)
            {
                Text = Lang.T("settingsLive");
                MinimizeBox = true;
                TopMost = true;
                ShowInTaskbar = true;
                var close = new Button { Text = Lang.T("close"), AutoSize = true };
                close.Click += (o, e) => Close();
                bottom.Controls.Add(close);
                CancelButton = close;
                debounce = new Timer { Interval = 150 };
                debounce.Tick += (o, e) => Flush();
                EventHandler ch = (o, e) => { if (!loading) { debounce.Stop(); debounce.Start(); } };
                foreach (var c in new[] { up, sub, ui, mode, preset, font, drum }.Concat(prog)) c.SelectedIndexChanged += ch;
                foreach (var n in new[] { dvol, rev, gain }.Concat(vol)) n.ValueChanged += ch;
                cmp.CheckedChanged += ch; chars.CheckedChanged += ch; liveOpen.CheckedChanged += ch; split.ValueChanged += ch;
            }
            else
            {
                bottom.Controls.Add(cancel); bottom.Controls.Add(ok);
                AcceptButton = ok; CancelButton = cancel;
            }
            Controls.Add(tabs); Controls.Add(bottom);
            Theme.Apply(this);
            FormClosing += (o, e) => { if (debounce != null && debounce.Enabled) Flush(); };
            FormClosed += (o, e) => { Stop(); if (debounce != null) debounce.Dispose(); };
        }

        void OpenCompare()
        {
            if (compare != null && !compare.IsDisposed) { compare.Activate(); return; }
            compare = new CompareForm(Id(up));
            compare.Use = id => Pick(up, id);
            compare.Dump = Dump;
            compare.TopMost = TopMost;
            compare.Show(this);
        }

        void Flush()
        {
            debounce.Stop();
            Pull();
            if (Live != null) Live(s);
        }

        public void Sync(string upscale, bool compare, int sp)
        {
            loading = true;
            Pick(up, upscale);
            cmp.Checked = compare;
            split.Value = Math.Max(5, Math.Min(95, sp));
            loading = false;
        }

        void Play()
        {
            var o = samples.SelectedItem as Opt;
            if (o == null) return;
            Stop();
            if (mciSendString("open \"" + o.Id + "\" type mpegvideo alias rm", null, 0, IntPtr.Zero) != 0)
            {
                Process.Start(o.Id);
                return;
            }
            mciSendString("play rm", null, 0, IntPtr.Zero);
        }

        void Stop() { mciSendString("close rm", null, 0, IntPtr.Zero); }

        void UseSample()
        {
            var o = samples.SelectedItem as Opt;
            if (o == null) return;
            string n = o.Name;
            if (n.EndsWith(Lang.T("adlibSample")) || n.EndsWith("원본 애드립")) { Pick(mode, "adlib"); return; }
            if (n.EndsWith(Lang.T("mt32Sample")) || n.EndsWith("롤랜드 MT-32")) { Pick(mode, "mt32"); return; }
            var p = Music.Presets.FirstOrDefault(x => n.EndsWith(x.Name) || n.EndsWith(Lang.Label(x.Id, x.Name)));
            if (p == null) return;
            Pick(mode, "real");
            s.Apply(p); Push();
            if (debounce != null) debounce.Start();
        }

        void Enable()
        {
            bool on = Id(mode) == "real";
            foreach (Control c in new Control[] { preset, font, drum, dvol, rev, gain }.Concat(prog).Concat(vol)) c.Enabled = on;
        }

        void Push()
        {
            loading = true;
            var p = Music.Presets.FirstOrDefault(x => x.Id == s.PresetId);
            if (p != null) preset.SelectedItem = p; else preset.SelectedIndex = preset.Items.Count - 1;
            Pick(font, s.SoundFont);
            for (int i = 0; i < prog.Length; i++) { Pick(prog[i], s.Prog[i].ToString()); vol[i].Value = s.Vol[i]; }
            Pick(drum, s.Drum.ToString());
            dvol.Value = s.DrumVol; rev.Value = s.Reverb; gain.Value = s.Gain;
            loading = false;
        }

        void Pull()
        {
            s.Upscale = Id(up); s.Compare = cmp.Checked; s.Chars = chars.Checked; s.FontSub = Id(sub); s.FontUi = Id(ui);
            s.Split = split.Value; s.LiveOpen = liveOpen.Checked;
            s.MusicMode = Id(mode); s.SoundFont = Id(font);
            var p = preset.SelectedItem as Preset;
            s.PresetId = p != null ? p.Id : "custom";
            for (int i = 0; i < prog.Length; i++) { s.Prog[i] = int.Parse(Id(prog[i])); s.Vol[i] = (int)vol[i].Value; }
            s.Drum = int.Parse(Id(drum)); s.DrumVol = (int)dvol.Value; s.Reverb = (int)rev.Value; s.Gain = (int)gain.Value;
        }

        static string Id(ComboBox c) { return ((Opt)c.SelectedItem).Id; }

        static void Pick(ComboBox c, string id)
        {
            foreach (Opt o in c.Items) if (o.Id == id) { c.SelectedItem = o; return; }
            c.SelectedIndex = 0;
        }

        static Label L(string t) { return new Label { Text = t, AutoSize = true, Anchor = AnchorStyles.Left }; }

        static float dpi = 1;
        static int S(int v) { return (int)(v * dpi); }

        static NumericUpDown Num(int a, int b, int v, int st) { return new NumericUpDown { Minimum = a, Maximum = b, Value = v, Increment = st, Width = S(70) }; }

        static TableLayoutPanel Grid(int cols)
        {
            var g = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = cols, AutoScroll = true };
            g.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(130)));
            g.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            return g;
        }

        static ComboBox Combo(Opt[] o, string id)
        {
            var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            c.Items.AddRange(o);
            Pick(c, id);
            return c;
        }

        static ComboBox Row(TableLayoutPanel g, string t, Opt[] o, string id)
        {
            var c = Combo(o, id);
            g.Controls.Add(L(t)); g.Controls.Add(c);
            return c;
        }

        static ComboBox Row3(TableLayoutPanel g, string t, Opt[] o, string id, Control extra)
        {
            var c = Row(g, t, o, id);
            g.Controls.Add(extra ?? new Label { AutoSize = true });
            return c;
        }

        static void Pin(TableLayoutPanel g)
        {
            int n = g.ColumnCount, i = 0;
            foreach (Control c in g.Controls.Cast<Control>().ToList())
            {
                g.SetCellPosition(c, new TableLayoutPanelCellPosition(i % n, i / n));
                i += g.GetColumnSpan(c);
            }
            g.RowCount = (i + n - 1) / n;
            for (int r = 0; r < g.RowCount; r++) g.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }
    }
}
