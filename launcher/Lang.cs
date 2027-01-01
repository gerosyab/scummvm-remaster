using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Indiana
{
    static class Lang
    {
        public static string Code = "ko";
        public static bool En { get { return Code == "en"; } }

        static readonly Dictionary<string, string> Ko = new Dictionary<string, string>();
        static readonly Dictionary<string, string> EnMap = new Dictionary<string, string>();

        static Lang()
        {
            Add("title", "인디아나 존스: 아틀란티스의 운명", "Indiana Jones and the Fate of Atlantis");
            Add("shortTitle", "인디아나 존스", "Indiana Jones");
            Add("koEdition", "한글판", "Korean");
            Add("enEdition", "영어판", "English");
            Add("continue", "이어하기", "Continue");
            Add("continueEmpty", "이어하기 (세이브 없음)", "Continue (no saves)");
            Add("newGame", "새 게임", "New game");
            Add("saves", "세이브 (더블클릭으로 불러오기)", "Saves (double-click to load)");
            Add("loadSave", "선택한 세이브 불러오기", "Load selected save");
            Add("settings", "리마스터 설정", "Remaster settings");
            Add("scummSettings", "ScummVM 설정", "ScummVM settings");
            Add("saveFolder", "세이브 폴더", "Save folder");
            Add("logs", "실행 로그", "Logs");
            Add("status", "F5 메뉴 · F7 리마스터 설정 · F9 업스케일 · F10 비교 · F11 켜기/끄기", "F5 menu · F7 remaster settings · F9 upscale · F10 compare · F11 on/off");
            Add("language", "언어", "Language");
            Add("auto", "자동", "Auto");
            Add("playTime", "플레이", "played");
            Add("legacySave", "기존 세이브 (2019)", "Imported save (2019)");
            Add("missingEngine", "ScummVM 실행 파일이 없습니다: ", "ScummVM executable not found: ");
            Add("missingGame", " 게임 파일이 없습니다: ", " game files not found: ");
            Add("crash", "게임이 비정상 종료되었습니다 (0x{0:X8}).\n로그와 실행 전 세이브 사본을 남겨 두었습니다.\n\n{1}\n\n폴더를 열까요?", "The game exited unexpectedly (0x{0:X8}).\nA log and a copy of the saves from before launch were kept.\n\n{1}\n\nOpen that folder?");
            Add("tray", "인디아나 존스 리마스터 설정", "Indiana Jones remaster settings");
            Add("settingsLive", "리마스터 설정 (실시간)", "Remaster settings (live)");
            Add("tabDisplay", "화면 · 폰트", "Display · Fonts");
            Add("tabMusic", "음악", "Music");
            Add("tabSamples", "비교 음원", "Music samples");
            Add("upscale", "업스케일", "Upscale");
            Add("compareModels", "모델별 결과 비교 보기", "Compare upscale results");
            Add("compareLive", "좌우 비교 모드", "Side-by-side compare");
            Add("compareStart", "시작할 때 좌우 비교 모드 켜기", "Start in side-by-side compare");
            Add("keepChars", "캐릭터·얼굴은 원본 픽셀로 유지", "Keep characters and faces as original pixels");
            Add("split", "비교 경계", "Compare split");
            Add("fontSub", "자막 폰트", "Subtitle font");
            Add("fontUi", "동작·메뉴 폰트", "Verb and menu font");
            Add("liveOpen", "게임 시작할 때 이 설정 창 같이 열기", "Open this window when the game starts");
            Add("alwaysOnTop", "설정 창을 항상 위에 표시", "Keep this window on top");
            Add("help", "글자만: 배경은 원본 그대로 두고 글자만 고해상도로 그립니다.\n원본 한글 폰트를 고르면 원본 글자를 부드럽게 키웁니다.\n캐릭터 유지: 배경만 업스케일하고 사람·얼굴은 원본 픽셀로 다시 올립니다.\nAI: GPU로 계산합니다. 무거운 모델은 움직이는 부분이 잠깐 원본으로 보일 수 있습니다.\n외부 프로그램: 게임 창을 320x240으로 줄이고 전체 화면으로 확대합니다.\n\n게임 중 단축키\nF7  이 설정 창 열기\nF9  다음 업스케일 (Shift+F9 이전)\nF10  좌우 비교 (왼쪽 원본, 오른쪽 업스케일)\n[ ]  비교 경계 이동\nF11  업스케일 켜기/끄기",
                "Text only: keep the background pixels and draw only the text at high resolution.\nThe original Korean font is scaled smoothly when selected.\nKeep characters: upscale the background and put the original character pixels back on top.\nAI: runs on the GPU when available. Heavy models may briefly show original pixels on moving parts.\nExternal programs: shrink the game window to 320x240 and let that program scale it.\n\nIn-game keys\nF7  open this window\nF9  next upscale (Shift+F9 previous)\nF10  side-by-side compare (original left, upscale right)\n[ ]  move the compare split\nF11  toggle upscale");
            Add("musicEngine", "음악 엔진", "Music engine");
            Add("preset", "편곡 프리셋", "Arrangement preset");
            Add("custom", "사용자 설정", "Custom");
            Add("soundfont", "악기 음색", "SoundFont");
            Add("part", "파트", "Part");
            Add("instrument", "악기", "Instrument");
            Add("volume", "음량 %", "Volume %");
            Add("originalPart", "원곡 그대로", "Original");
            Add("drums", "드럼", "Drums");
            Add("reverb", "잔향 (0~127)", "Reverb (0-127)");
            Add("gain", "전체 출력 %", "Output %");
            Add("musicLive", "바꾸는 즉시 게임에 적용됩니다. 음악 엔진을 바꾸면 곡이 다시 시작될 수 있습니다.", "Changes apply immediately. Changing the music engine may restart the current track.");
            Add("musicIdle", "게임 중에도 이 창에서 바로 바꿀 수 있습니다.", "These settings can also be changed while the game is running.");
            Add("play", "재생", "Play");
            Add("stop", "정지", "Stop");
            Add("useSample", "이 편곡 적용", "Use this arrangement");
            Add("openFolder", "폴더 열기", "Open folder");
            Add("save", "저장", "Save");
            Add("cancel", "취소", "Cancel");
            Add("close", "닫기", "Close");
            Add("noSamples", "비교 음원은 저장소에 들어 있지 않습니다. samples 폴더에 mp3를 넣으면 여기서 들을 수 있습니다.", "Comparison recordings are not included. Put mp3 files in the samples folder to play them here.");
            Add("compareTitle", "업스케일 모델 비교", "Upscale comparison");
            Add("scene", "장면", "Scene");
            Add("left", "왼쪽", "Left");
            Add("right", "오른쪽", "Right");
            Add("zoom", "확대", "Zoom");
            Add("fit", "맞춤", "Fit");
            Add("showAll", "전체 보기", "Show all");
            Add("applyRight", "오른쪽 모델 적용", "Use right-hand model");
            Add("capture", "현재 게임 화면으로 뽑기", "Capture current game frame");
            Add("folder", "폴더", "Folder");
            Add("compareHelp", "드래그: 경계 이동   휠/더블클릭: 확대   오른쪽 드래그: 이동   좌우 화살표: 오른쪽 모델 변경   전체 보기에서 클릭: 선택, 우클릭: 왼쪽으로", "Drag: move split   Wheel/double-click: zoom   Right-drag: pan   Left/Right: change right model   In show-all, click to select, right-click for the left side");
            Add("liveScene", "게임에서 캡처한 장면", "Frame captured from the game");
            Add("missingScene", " (이 장면엔 없음)", " (not available for this scene)");
            Add("capturing", "게임 화면 가져오는 중...", "Capturing the game frame...");
            Add("rendering", "렌더링 중: ", "Rendering: ");
            Add("captured", "현재 게임 화면으로 AI 모델 결과를 뽑았습니다.", "Rendered the AI models from the current game frame.");
            Add("failed", "실패: ", "Failed: ");
            Add("externalTitle", "외부 업스케일러", "External scaler");
            Add("missingLossless", "Lossless Scaling을 찾을 수 없습니다.", "Lossless Scaling was not found.");
            Add("missingMagpie", "Magpie를 찾을 수 없습니다.", "Magpie was not found.");
            Add("adlibSample", "원본 애드립", "Original AdLib");
            Add("mt32Sample", "롤랜드 MT-32", "Roland MT-32");

            Opt("off", "원본", "Original");
            Opt("text", "글자만 (배경 원본)", "Text only (original background)");
            Opt("pixel", "픽셀 유지 (MMPX)", "Keep pixels (MMPX)");
            Opt("pixelplus", "픽셀 보정 (ScaleFX)", "Pixel polish (ScaleFX)");
            Opt("remaster", "리마스터", "Remaster");
            Opt("remaster_soft", "리마스터 소프트", "Remaster soft");
            Opt("crt", "CRT", "CRT");
            Opt("anime4k", "Anime4K (AI, 실시간)", "Anime4K (AI, realtime)");
            Opt("fsrcnn", "FSRCNN (AI, 실시간)", "FSRCNN (AI, realtime)");
            Opt("realesrgan_lite", "Real-ESRGAN 경량 (AI, 실시간)", "Real-ESRGAN lite (AI, realtime)");
            Opt("realesrgan", "Real-ESRGAN (AI, 무거움)", "Real-ESRGAN (AI, heavy)");
            Opt("ultrasharp", "4x-UltraSharp (AI, 무거움)", "4x-UltraSharp (AI, heavy)");
            Opt("pixelperfect", "픽셀 아트 AI · PixelPerfect (무거움)", "Pixel-art AI · PixelPerfect (heavy)");
            Opt("fatalpixels", "픽셀 아트 AI · Fatal Pixels (무거움)", "Pixel-art AI · Fatal Pixels (heavy)");
            Opt("dedither", "디더링 제거 AI (무거움)", "Dedither AI (heavy)");
            Opt("magpie", "Magpie (외부 프로그램)", "Magpie (external)");
            Opt("lossless", "Lossless Scaling (외부 프로그램)", "Lossless Scaling (external)");
            Opt("galmuri11b", "갈무리 11 Bold", "Galmuri 11 Bold");
            Opt("noto_sub", "Noto Serif KR (현대 명조)", "Noto Serif KR");
            Opt("hahmlet_sub", "함렛 (현대 명조)", "Hahmlet");
            Opt("galmuri9", "갈무리 9", "Galmuri 9");
            Opt("original", "원본 한글 폰트", "Original Korean font");
            Opt("noto_ui", "Noto Serif KR (현대 명조)", "Noto Serif KR");
            Opt("hahmlet_ui", "함렛 (현대 명조)", "Hahmlet");
            Opt("real", "실제 악기 (사운드폰트)", "SoundFont instruments");
            Opt("mt32", "롤랜드 MT-32", "Roland MT-32");
            Opt("adlib", "원본 애드립", "Original AdLib");
            Opt("GeneralUser-GS.sf2", "GeneralUser GS (따뜻한 음색)", "GeneralUser GS (warmer)");
            Opt("MuseScore_General.sf3", "MuseScore General (선명한 음색)", "MuseScore General (clearer)");
            Opt("0", "스탠더드", "Standard");
            Opt("8", "룸", "Room");
            Opt("16", "파워", "Power");
            Opt("32", "재즈", "Jazz");
            Opt("40", "브러시", "Brush");
            Opt("48", "오케스트라 (팀파니)", "Orchestra (timpani)");
            Opt("orchestra", "오케스트라", "Orchestra");
            Opt("acoustic", "어쿠스틱 원곡", "Acoustic original");
            Opt("chamber", "실내악", "Chamber");
            Opt("jazz", "1930년대 재즈", "1930s jazz");
            Opt("cinematic", "시네마틱", "Cinematic");
            Opt("folk", "민속 탐험", "Folk expedition");
            Opt("strings", "현악 앙상블", "String ensemble");
            Opt("solo", "독주 현악", "Solo strings");
            Opt("pizz", "피치카토", "Pizzicato");
            Opt("harp", "하프·기타", "Harp and guitar");
            Opt("brass", "금관", "Brass");
            Opt("wood", "목관", "Woodwinds");
            Opt("keys", "건반", "Keys");
            Opt("mallet", "말렛·종", "Mallets and bells");
            Opt("bass", "베이스", "Bass");
            Opt("pad", "패드·합창", "Pads and choir");
            Opt("perc", "타악기", "Percussion");
        }

        static void Add(string key, string ko, string en) { Ko[key] = ko; EnMap[key] = en; }
        static void Opt(string id, string ko, string en) { Add("opt:" + id, ko, en); }

        public static string T(string key)
        {
            string v;
            if (En && EnMap.TryGetValue(key, out v)) return v;
            if (Ko.TryGetValue(key, out v)) return v;
            return key;
        }

        public static string Label(string id, string fallback)
        {
            string v;
            var map = En ? EnMap : Ko;
            if (map.TryGetValue("opt:" + id, out v)) return v;
            return fallback;
        }

        public static string GuiLanguage { get { return En ? "en" : "ko_KR"; } }

        static string PrefPath { get { return Path.Combine(Game.Home, "profiles", "ui.ini"); } }

        public static void Load()
        {
            string saved = null;
            try
            {
                if (File.Exists(PrefPath))
                    foreach (string line in File.ReadAllLines(PrefPath, Encoding.UTF8))
                        if (line.StartsWith("language=")) saved = line.Substring(9).Trim();
            }
            catch (IOException) { }
            if (saved == "en" || saved == "ko") Code = saved;
            else Code = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ko" ? "ko" : "en";
        }

        public static void Save(string code)
        {
            Code = code == "en" ? "en" : "ko";
            Directory.CreateDirectory(Path.GetDirectoryName(PrefPath));
            File.WriteAllText(PrefPath, "language=" + Code + "\n", new UTF8Encoding(false));
        }
    }
}
