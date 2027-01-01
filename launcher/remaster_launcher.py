#!/usr/bin/env python3
"""Cross-platform launcher for scummvm-remaster."""
from __future__ import annotations

import os
import sys
import subprocess
import configparser
from pathlib import Path

try:
    import tkinter as tk
    from tkinter import ttk, messagebox
except ImportError as exc:
    sys.stderr.write("tkinter is required for the launcher: %s\n" % exc)
    sys.exit(1)

ROOT = Path(__file__).resolve().parent.parent
PROFILES = ROOT / "profiles"

KO = {
    "title": "인디아나 존스: 아틀란티스의 운명",
    "continue": "이어하기",
    "continue_empty": "이어하기 (세이브 없음)",
    "new": "새 게임",
    "settings": "리마스터 설정",
    "scumm": "ScummVM 설정",
    "saves": "세이브 (더블클릭으로 불러오기)",
    "load": "선택한 세이브 불러오기",
    "ko": "한글판",
    "en": "영어판",
    "missing_engine": "ScummVM 실행 파일이 없습니다.",
    "missing_game": "게임 파일이 없습니다.",
    "upscale": "업스케일",
    "font_sub": "자막 폰트",
    "font_ui": "동작·메뉴 폰트",
    "music": "음악 엔진",
    "compare": "시작할 때 좌우 비교 모드 켜기",
    "chars": "캐릭터·얼굴은 원본 픽셀로 유지",
    "save": "저장",
    "close": "닫기",
}
EN = {
    "title": "Indiana Jones and the Fate of Atlantis",
    "continue": "Continue",
    "continue_empty": "Continue (no saves)",
    "new": "New game",
    "settings": "Remaster settings",
    "scumm": "ScummVM settings",
    "saves": "Saves (double-click to load)",
    "load": "Load selected save",
    "ko": "Korean",
    "en": "English",
    "missing_engine": "ScummVM executable not found.",
    "missing_game": "Game files not found.",
    "upscale": "Upscale",
    "font_sub": "Subtitle font",
    "font_ui": "Verb and menu font",
    "music": "Music engine",
    "compare": "Start in side-by-side compare",
    "chars": "Keep characters and faces as original pixels",
    "save": "Save",
    "close": "Close",
}

UPSCALES = [
    ("off", "원본", "Original"),
    ("text", "글자만 (배경 원본)", "Text only (original background)"),
    ("pixel", "픽셀 유지 (MMPX)", "Keep pixels (MMPX)"),
    ("pixelplus", "픽셀 보정 (ScaleFX)", "Pixel polish (ScaleFX)"),
    ("remaster", "리마스터", "Remaster"),
    ("remaster_soft", "리마스터 소프트", "Remaster soft"),
    ("crt", "CRT", "CRT"),
    ("anime4k", "Anime4K", "Anime4K"),
    ("fsrcnn", "FSRCNN", "FSRCNN"),
    ("realesrgan_lite", "Real-ESRGAN 경량", "Real-ESRGAN lite"),
    ("realesrgan", "Real-ESRGAN", "Real-ESRGAN"),
    ("pixelperfect", "픽셀 아트 AI", "Pixel-art AI"),
    ("dedither", "디더링 제거 AI", "Dedither AI"),
]
FONTS_SUB = [
    ("galmuri11b", "갈무리 11 Bold", "Galmuri 11 Bold"),
    ("noto_sub", "Noto Serif KR", "Noto Serif KR"),
    ("hahmlet_sub", "함렛", "Hahmlet"),
    ("galmuri9", "갈무리 9", "Galmuri 9"),
    ("original", "원본 한글 폰트", "Original Korean font"),
]
FONTS_UI = [
    ("galmuri9", "갈무리 9", "Galmuri 9"),
    ("noto_ui", "Noto Serif KR", "Noto Serif KR"),
    ("hahmlet_ui", "함렛", "Hahmlet"),
    ("galmuri11b", "갈무리 11 Bold", "Galmuri 11 Bold"),
    ("original", "원본 한글 폰트", "Original Korean font"),
]
MUSIC = [
    ("real", "실제 악기 (사운드폰트)", "SoundFont instruments"),
    ("mt32", "롤랜드 MT-32", "Roland MT-32"),
    ("adlib", "원본 애드립", "Original AdLib"),
]

BG = "#fbf1ce"
FG = "#2a2623"
BTN = "#821d06"
BTN_FG = "#fbf1ce"
FIELD = "#fffdf0"


def lang_code() -> str:
    pref = PROFILES / "ui.ini"
    if pref.exists():
        for line in pref.read_text(encoding="utf-8").splitlines():
            if line.startswith("language="):
                return "en" if line.split("=", 1)[1].strip() == "en" else "ko"
    loc = (os.environ.get("LANG") or os.environ.get("LC_ALL") or "").lower()
    return "ko" if loc.startswith("ko") else "en"


def save_lang(code: str) -> None:
    PROFILES.mkdir(parents=True, exist_ok=True)
    (PROFILES / "ui.ini").write_text("language=%s\n" % code, encoding="utf-8")


def engine_path() -> Path | None:
    for p in (
        ROOT / "engine-rm" / "scummvm.app" / "Contents" / "MacOS" / "scummvm",
        ROOT / "engine-rm" / "scummvm",
        ROOT / "engine-rm" / "scummvm.exe",
    ):
        if p.exists():
            return p
    return None


def game_dir(edition: str) -> Path:
    named = ROOT / "games" / ("atlantis-ko" if edition == "ko" else "atlantis-en")
    fallback = ROOT / (
        "Indiana4K_Win"
        if edition == "ko"
        else Path("Indiana_Jones_and_the_Fate_of_Atlantis_1992") / "indy4"
    )
    for p in (named, fallback):
        if (p / "ATLANTIS.000").exists():
            return p
    return named


def ini_path(edition: str) -> Path:
    return PROFILES / edition / "scummvm.ini"


def read_ini(path: Path) -> configparser.ConfigParser:
    cfg = configparser.ConfigParser()
    cfg.optionxform = str
    cfg.read(path, encoding="utf-8")
    return cfg


def write_ini(path: Path, cfg: configparser.ConfigParser) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    with path.open("w", encoding="utf-8") as f:
        cfg.write(f)


def write_setting(path: Path, section: str, key: str, value: str) -> None:
    cfg = read_ini(path)
    if not cfg.has_section(section):
        cfg.add_section(section)
    cfg.set(section, key, value)
    write_ini(path, cfg)


def ensure_profile(edition: str, lang: str) -> Path:
    data = game_dir(edition)
    if not (data / "ATLANTIS.000").exists():
        raise FileNotFoundError(str(data))
    profile = PROFILES / edition
    saves = profile / "saves"
    shots = profile / "screenshots"
    saves.mkdir(parents=True, exist_ok=True)
    shots.mkdir(parents=True, exist_ok=True)
    cfg = ini_path(edition)
    gui = "ko_KR" if lang == "ko" else "en"
    soundfont = ROOT / "soundfonts" / "MuseScore_General.sf3"
    if not cfg.exists():
        cfg.write_text(
            "\n".join(
                [
                    "[scummvm]",
                    "gui_language=" + gui,
                    "gui_theme=scummremastered",
                    "fullscreen=false",
                    "aspect_ratio=true",
                    "savepath=" + str(saves),
                    "screenshotpath=" + str(shots),
                    "",
                    "[atlantis]",
                    "engineid=scumm",
                    "gameid=atlantis",
                    "path=" + str(data),
                    "language=" + edition,
                    "platform=pc",
                    "extra=CD",
                    "subtitles=true",
                    "rm_root=" + str(ROOT),
                    "rm_live=" + str(profile),
                    "rm_lang=" + lang,
                    "rm_upscale=text",
                    "rm_compare=0",
                    "rm_chars=1",
                    "rm_font_sub=galmuri11b",
                    "rm_font_ui=galmuri9",
                    "rm_music_mode=real",
                    "rm_music=1",
                    "music_driver=fluidsynth",
                    "soundfont=" + str(soundfont),
                    "",
                ]
            ),
            encoding="utf-8",
        )
    else:
        write_setting(cfg, "scummvm", "gui_language", gui)
        write_setting(cfg, "scummvm", "savepath", str(saves))
        write_setting(cfg, "atlantis", "path", str(data))
        write_setting(cfg, "atlantis", "rm_root", str(ROOT))
        write_setting(cfg, "atlantis", "rm_live", str(profile))
        write_setting(cfg, "atlantis", "rm_lang", lang)
    return cfg


def write_live(profile: Path, cfg: configparser.ConfigParser, seq: int) -> None:
    lines = ["seq=%d" % seq]
    if cfg.has_section("atlantis"):
        for key, value in cfg.items("atlantis"):
            if key in ("rm_root", "rm_live"):
                continue
            if key.startswith("rm_") or key in ("music_driver", "multi_midi", "soundfont", "midi_gain"):
                lines.append("%s=%s" % (key, value))
    tmp = profile / "rm_live.ini.tmp"
    tmp.write_text("\n".join(lines) + "\n", encoding="utf-8")
    tmp.replace(profile / "rm_live.ini")


class App(tk.Tk):
    def __init__(self) -> None:
        super().__init__()
        self.lang = lang_code()
        self.edition = tk.StringVar(value="ko" if (game_dir("ko") / "ATLANTIS.000").exists() else "en")
        self.configure(bg=BG)
        self.geometry("560x460")
        self.game = None
        self.live_seq = 0
        self.open_seen = 0
        self.settings_win = None
        self._build()
        self.after(200, self.poll_game)

    def t(self, key: str) -> str:
        return (EN if self.lang == "en" else KO)[key]

    def label(self, pairs, ident):
        for item in pairs:
            if item[0] == ident:
                return item[2] if self.lang == "en" else item[1]
        return ident

    def _build(self) -> None:
        for child in self.winfo_children():
            child.destroy()
        self.title(self.t("title"))
        top = tk.Frame(self, bg=BG)
        top.pack(fill="x", padx=14, pady=12)
        editions = []
        if (game_dir("ko") / "ATLANTIS.000").exists():
            editions.append("ko")
        if (game_dir("en") / "ATLANTIS.000").exists():
            editions.append("en")
        if not editions:
            editions = ["ko", "en"]
        self._editions = editions
        self.combo = ttk.Combobox(top, values=[self.t(e) for e in editions], state="readonly")
        self.combo.pack(side="left", fill="x", expand=True)
        current = self.edition.get() if self.edition.get() in editions else editions[0]
        self.edition.set(current)
        self.combo.current(editions.index(current))
        self.combo.bind("<<ComboboxSelected>>", self._edition_changed)
        lang = ttk.Combobox(top, values=["한국어", "English"], state="readonly", width=10)
        lang.current(0 if self.lang == "ko" else 1)
        lang.pack(side="right", padx=(8, 0))
        lang.bind("<<ComboboxSelected>>", lambda _e: self._set_lang("ko" if lang.current() == 0 else "en"))

        btns = tk.Frame(self, bg=BG)
        btns.pack(fill="x", padx=14)
        self._button(btns, self.t("continue"), lambda: self.play(True)).pack(side="left", expand=True, fill="x", padx=(0, 6))
        self._button(btns, self.t("new"), lambda: self.play(False)).pack(side="left", expand=True, fill="x")

        tk.Label(self, text=self.t("saves"), bg=BG, fg=FG, anchor="w").pack(fill="x", padx=14, pady=(12, 4))
        self.saves = tk.Listbox(self, bg=FIELD, fg=FG, highlightthickness=1)
        self.saves.pack(fill="both", expand=True, padx=14)
        self.saves.bind("<Double-Button-1>", lambda _e: self.play(True))
        self.refresh_saves()

        tools = tk.Frame(self, bg=BG)
        tools.pack(fill="x", padx=14, pady=12)
        self._button(tools, self.t("load"), lambda: self.play(True)).pack(side="left", padx=(0, 6))
        self._button(tools, self.t("settings"), lambda: self.open_settings(False)).pack(side="left", padx=(0, 6))
        self._button(tools, self.t("scumm"), lambda: self.launch(settings=True)).pack(side="left")

    def _button(self, parent, text, cmd):
        return tk.Button(
            parent,
            text=text,
            command=cmd,
            bg=BTN,
            fg=BTN_FG,
            activebackground="#b42709",
            activeforeground=BTN_FG,
            relief="flat",
            padx=10,
            pady=6,
        )

    def _edition_changed(self, _event=None) -> None:
        self.edition.set(self._editions[self.combo.current()])
        self.refresh_saves()

    def _set_lang(self, code: str) -> None:
        self.lang = code
        save_lang(code)
        self._build()

    def refresh_saves(self) -> None:
        self.saves.delete(0, "end")
        folder = PROFILES / self.edition.get() / "saves"
        if folder.exists():
            for p in sorted(folder.glob("atlantis.s??")):
                self.saves.insert("end", p.name)

    def play(self, load: bool) -> None:
        slot = None
        if load and self.saves.curselection():
            name = self.saves.get(self.saves.curselection()[0])
            slot = int(name[-2:])
        elif load:
            folder = PROFILES / self.edition.get() / "saves"
            files = sorted(folder.glob("atlantis.s??"), key=lambda p: p.stat().st_mtime, reverse=True) if folder.exists() else []
            if files:
                slot = int(files[0].name[-2:])
        self.launch(slot=slot)

    def launch(self, slot=None, settings=False) -> None:
        engine = engine_path()
        if engine is None:
            messagebox.showerror(self.t("title"), self.t("missing_engine"))
            return
        try:
            cfg = ensure_profile(self.edition.get(), self.lang)
        except FileNotFoundError as exc:
            messagebox.showerror(self.t("title"), self.t("missing_game") + "\n" + str(exc))
            return
        saves = PROFILES / self.edition.get() / "saves"
        args = [str(engine), "--config=" + str(cfg), "--savepath=" + str(saves)]
        if not settings:
            args += ["--path=" + str(game_dir(self.edition.get()))]
            if slot is not None:
                args.append("--save-slot=%d" % slot)
            args.append("atlantis")
        env = os.environ.copy()
        lib = str(ROOT / "engine-rm" / "lib")
        models = str(ROOT / "models")
        if sys.platform == "darwin":
            env["DYLD_LIBRARY_PATH"] = lib + os.pathsep + models + os.pathsep + env.get("DYLD_LIBRARY_PATH", "")
        elif sys.platform != "win32":
            env["LD_LIBRARY_PATH"] = lib + os.pathsep + models + os.pathsep + env.get("LD_LIBRARY_PATH", "")
        self.game = subprocess.Popen(args, cwd=str(engine.parent), env=env)
        self.live_seq = 0
        self.open_seen = 0
        if not settings:
            self.open_settings(True)

    def poll_game(self) -> None:
        if self.game is not None and self.game.poll() is not None:
            self.game = None
            self.refresh_saves()
        elif self.game is not None:
            state = PROFILES / self.edition.get() / "rm_state.ini"
            if state.exists():
                data = {}
                for line in state.read_text(encoding="utf-8", errors="replace").splitlines():
                    if "=" in line:
                        k, v = line.split("=", 1)
                        data[k] = v.strip()
                try:
                    opened = int(data.get("open", "0"))
                except ValueError:
                    opened = 0
                if opened and opened != self.open_seen:
                    self.open_seen = opened
                    self.open_settings(True)
        self.after(200, self.poll_game)

    def open_settings(self, live: bool) -> None:
        try:
            cfg_path = ensure_profile(self.edition.get(), self.lang)
        except FileNotFoundError as exc:
            messagebox.showerror(self.t("title"), self.t("missing_game") + "\n" + str(exc))
            return
        if self.settings_win is not None and self.settings_win.winfo_exists():
            self.settings_win.lift()
            return
        cfg = read_ini(cfg_path)
        win = tk.Toplevel(self)
        self.settings_win = win
        win.title(self.t("settings"))
        win.configure(bg=BG)
        win.geometry("540x420")
        fields = {}
        rows = [
            ("upscale", self.t("upscale"), UPSCALES, cfg.get("atlantis", "rm_upscale", fallback="text")),
            ("font_sub", self.t("font_sub"), FONTS_SUB, cfg.get("atlantis", "rm_font_sub", fallback="galmuri11b")),
            ("font_ui", self.t("font_ui"), FONTS_UI, cfg.get("atlantis", "rm_font_ui", fallback="galmuri9")),
            ("music", self.t("music"), MUSIC, cfg.get("atlantis", "rm_music_mode", fallback="real")),
        ]
        for key, caption, choices, current in rows:
            row = tk.Frame(win, bg=BG)
            row.pack(fill="x", padx=14, pady=6)
            tk.Label(row, text=caption, bg=BG, fg=FG, width=18, anchor="w").pack(side="left")
            box = ttk.Combobox(row, values=[self.label(choices, c[0]) for c in choices], state="readonly")
            ids = [c[0] for c in choices]
            box.current(ids.index(current) if current in ids else 0)
            box.pack(side="left", fill="x", expand=True)
            fields[key] = (box, ids)

        compare = tk.BooleanVar(value=cfg.get("atlantis", "rm_compare", fallback="0") == "1")
        chars = tk.BooleanVar(value=cfg.get("atlantis", "rm_chars", fallback="1") != "0")
        tk.Checkbutton(win, text=self.t("compare"), variable=compare, bg=BG, fg=FG, activebackground=BG, selectcolor=FIELD).pack(anchor="w", padx=14)
        tk.Checkbutton(win, text=self.t("chars"), variable=chars, bg=BG, fg=FG, activebackground=BG, selectcolor=FIELD).pack(anchor="w", padx=14)

        def save() -> None:
            up = fields["upscale"][1][fields["upscale"][0].current()]
            sub = fields["font_sub"][1][fields["font_sub"][0].current()]
            ui = fields["font_ui"][1][fields["font_ui"][0].current()]
            music = fields["music"][1][fields["music"][0].current()]
            write_setting(cfg_path, "atlantis", "rm_upscale", up)
            write_setting(cfg_path, "atlantis", "rm_font_sub", sub)
            write_setting(cfg_path, "atlantis", "rm_font_ui", ui)
            write_setting(cfg_path, "atlantis", "rm_music_mode", music)
            write_setting(cfg_path, "atlantis", "rm_compare", "1" if compare.get() else "0")
            write_setting(cfg_path, "atlantis", "rm_chars", "1" if chars.get() else "0")
            write_setting(cfg_path, "atlantis", "rm_music", "1" if music == "real" else "0")
            write_setting(cfg_path, "atlantis", "music_driver", "fluidsynth" if music == "real" else music)
            write_setting(cfg_path, "atlantis", "rm_lang", self.lang)
            write_setting(cfg_path, "scummvm", "gui_language", "ko_KR" if self.lang == "ko" else "en")
            if live and self.game is not None and self.game.poll() is None:
                self.live_seq += 1
                write_live(cfg_path.parent, read_ini(cfg_path), self.live_seq)
            if not live:
                win.destroy()
                self.settings_win = None

        def close() -> None:
            win.destroy()
            self.settings_win = None

        win.protocol("WM_DELETE_WINDOW", close)
        bar = tk.Frame(win, bg=BG)
        bar.pack(pady=12)
        self._button(bar, self.t("save"), save).pack(side="left", padx=6)
        self._button(bar, self.t("close"), close).pack(side="left", padx=6)


if __name__ == "__main__":
    App().mainloop()
