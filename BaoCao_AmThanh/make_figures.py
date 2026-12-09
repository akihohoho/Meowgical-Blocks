# Vẽ hình minh họa cho báo cáo âm thanh Meowgical Blocks từ dữ liệu thật của project.
# Chạy: python BaoCao_AmThanh/make_figures.py  (từ thư mục gốc project)
import glob, os
import numpy as np
import soundfile as sf
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.patches import FancyBboxPatch

plt.rcParams.update({"font.family": "Times New Roman", "font.size": 12, "axes.spines.top": False,
                     "axes.spines.right": False, "savefig.dpi": 150, "savefig.bbox": "tight"})
A = "Assets/_Projects/Audio/"
OUT = "BaoCao_AmThanh/images/"
BLUE, ORANGE, GREEN, GRAY, RED = "#2F5D8A", "#D9822B", "#3C8D5A", "#8A8A8A", "#B84A4A"


def load(path):
    x, sr = sf.read(A + path, always_2d=True)
    return x, sr


# ---------- Hình 2.1: kiến trúc ----------
def box(ax, x, y, w, h, text, color, fs=11):
    ax.add_patch(FancyBboxPatch((x, y), w, h, boxstyle="round,pad=0.02,rounding_size=0.08",
                                fc=color, ec="#333333", lw=1))
    ax.text(x + w / 2, y + h / 2, text, ha="center", va="center", fontsize=fs, wrap=True)


def arrow(ax, x1, y1, x2, y2, label=None, ls="-", at=None):
    ax.annotate("", xy=(x2, y2), xytext=(x1, y1),
                arrowprops=dict(arrowstyle="->", lw=1.2, color="#333333", linestyle=ls))
    if label:
        lx, ly = at if at else ((x1 + x2) / 2, (y1 + y2) / 2 + 0.12)
        ax.text(lx, ly, label, ha="center", fontsize=9, color="#444444",
                bbox=dict(fc="white", ec="none", pad=1))


def fig_architecture():
    fig, ax = plt.subplots(figsize=(10, 6.2))
    ax.set_xlim(0, 10); ax.set_ylim(0, 6.4); ax.axis("off")
    src = "#E8EEF5"; core = "#FCE9D6"; out = "#E3F1E7"; st = "#F1F1F1"
    ax.text(1.3, 6.15, "Nguồn sự kiện (gameplay, UI)", ha="center", fontsize=11, weight="bold")
    ax.text(5.0, 6.15, "Bộ điều phối âm thanh", ha="center", fontsize=11, weight="bold")
    ax.text(8.6, 6.15, "Đầu ra", ha="center", fontsize=11, weight="bold")
    box(ax, 0.1, 4.9, 2.4, 0.9, "BlockInstance\nDragController", src, 10)
    box(ax, 0.1, 3.7, 2.4, 0.9, "BlockEaterEffects\n(cửa ăn khối)", src, 10)
    box(ax, 0.1, 2.5, 2.4, 0.9, "Mechanic / Booster /\nUI gọi Sfx.Play()", src, 10)
    box(ax, 0.1, 1.3, 2.4, 0.9, "GameManager\n(time, start, end)", src, 10)
    box(ax, 0.1, 0.1, 2.4, 0.9, "PauseController\nSettingsPopup", src, 10)
    box(ax, 3.6, 3.6, 2.8, 1.6, "AudioManager\npool 8 AudioSource\npan, cao độ, giới hạn nhịp", core, 10)
    box(ax, 3.6, 1.2, 2.8, 1.5, "MusicFMOD\nEventInstance nhạc,\ntham số Tension, snapshot", core, 10)
    box(ax, 3.6, 0.05, 2.8, 0.8, "GameSettings (PlayerPrefs)", st, 10)
    box(ax, 7.4, 4.0, 2.5, 1.0, "Unity Audio\nAudioListener", out, 10)
    box(ax, 7.4, 2.2, 2.5, 1.4, "FMOD Studio\nMaster.bank\nbus:/ , Music, Reverb", out, 10)
    for y in (5.35, 4.15, 2.95):
        arrow(ax, 2.5, y, 3.6, 4.4)
    arrow(ax, 2.5, 1.75, 3.6, 4.0)
    arrow(ax, 2.5, 1.75, 3.6, 1.95)
    arrow(ax, 2.5, 0.55, 3.6, 1.6)
    arrow(ax, 6.4, 4.4, 7.4, 4.5, "Play()", at=(6.9, 4.62))
    arrow(ax, 6.4, 4.0, 7.4, 3.2, "Meow", at=(7.0, 3.75))
    arrow(ax, 6.4, 1.95, 7.4, 2.7, "start, stop,\nsetParameter", at=(6.95, 1.75))
    arrow(ax, 5.0, 0.85, 5.0, 1.2, ls="--")
    arrow(ax, 5.6, 0.85, 5.6, 3.6, ls="--")
    fig.savefig(OUT + "h2_1_kien_truc.png"); plt.close(fig)


# ---------- Hình 3.1: thống kê theo nhóm ----------
def fig_inventory():
    groups = {}
    for f in glob.glob(A + "**/*.*", recursive=True):
        if not f.lower().endswith((".wav", ".ogg", ".mp3")): continue
        p = f.replace(os.sep, "/").split("/Audio/")[1].split("/")
        g = p[0] + ("/" + p[1] if p[0] == "SFX" else "")
        groups.setdefault(g, [0, 0.0])
        groups[g][0] += 1; groups[g][1] += os.path.getsize(f) / 1048576
    names = sorted(groups, key=lambda k: -groups[k][1])
    fig, (a1, a2) = plt.subplots(1, 2, figsize=(11, 4.2))
    a1.barh(names, [groups[n][1] for n in names], color=BLUE); a1.invert_yaxis()
    a1.set_xscale("log"); a1.set_xlabel("Dung lượng tệp nguồn (MB, thang log)")
    for i, n in enumerate(names): a1.text(groups[n][1] * 1.08, i, f"{groups[n][1]:.2f}", va="center", fontsize=9)
    a2.barh(names, [groups[n][0] for n in names], color=ORANGE); a2.invert_yaxis()
    a2.set_xlabel("Số tệp"); a2.set_yticklabels([])
    for i, n in enumerate(names): a2.text(groups[n][0] + 0.3, i, str(groups[n][0]), va="center", fontsize=9)
    fig.savefig(OUT + "h3_1_thong_ke_nhom.png"); plt.close(fig)


# ---------- Hình 3.2: peak và RMS các âm đang dùng ----------
USED = [("UI/ui_click_01.ogg", "click"), ("UI/ui_click_02.ogg", "tap"), ("Block/block_pick_01.ogg", "pick"),
        ("Block/block_move_01.wav", "move"), ("Block/block_eat_01.ogg", "eat"), ("Timer/timer_tick_01.ogg", "tick"),
        ("Result/result_win_01.wav", "win"), ("Result/result_lose_01_meowpoof.wav", "lose"),
        ("Mechanic/mechanic_icebreak_01.ogg", "IceBreak"), ("Mechanic/mechanic_unlock_01.ogg", "Unlock"),
        ("Booster/booster_hourglass_01.ogg", "Hourglass"), ("Booster/booster_magnet_01.ogg", "Magnet"),
        ("Booster/booster_wand_01.ogg", "Wand"), ("Economy/coin_get_01.ogg", "CoinArrive"),
        ("Economy/shop_buy_01.wav", "Buy"), ("UI/ui_popup_01.ogg", "Popup")]


def fig_levels():
    lab, pk, rm = [], [], []
    for p, n in USED:
        x, _ = load("SFX/" + p); m = x.mean(axis=1)
        lab.append(n); pk.append(20 * np.log10(np.abs(x).max())); rm.append(20 * np.log10(np.sqrt((m ** 2).mean())))
    y = np.arange(len(lab))
    fig, ax = plt.subplots(figsize=(9, 5.6))
    ax.barh(y + 0.2, pk, 0.4, color=BLUE, label="Đỉnh (Peak)")
    ax.barh(y - 0.2, rm, 0.4, color=ORANGE, label="RMS")
    ax.set_yticks(y); ax.set_yticklabels(lab); ax.invert_yaxis()
    ax.set_xlabel("Mức âm (dBFS)"); ax.axvline(-1, color=RED, ls="--", lw=1)
    ax.text(-1.3, -0.9, "−1 dBFS", color=RED, fontsize=9, ha="right")
    ax.legend(loc="lower left"); ax.set_xlim(-32, 1)
    fig.savefig(OUT + "h3_2_muc_am_sfx.png"); plt.close(fig)


# ---------- Hình 4.2: cao độ theo chuỗi bước ----------
def fig_move_pitch():
    scale = [0, 1, 2, 3, 4]
    steps = np.arange(1, 9)
    semis = [scale[min(i, len(scale) - 1)] for i in range(len(steps))]
    ratio = [2 ** (s / 12) for s in semis]
    fig, ax = plt.subplots(figsize=(8, 3.6))
    ax.step(steps, ratio, where="mid", color=BLUE, lw=2)
    ax.fill_between(steps, [r * 0.98 for r in ratio], [r * 1.02 for r in ratio], step="mid", color=BLUE, alpha=0.15,
                    label="Dao động ngẫu nhiên ±2%")
    for s, r, st in zip(steps, ratio, semis):
        ax.text(s, r + 0.035, f"+{st} nc\n×{r:.3f}", ha="center", fontsize=8)
    ax.set_xlabel("Số ô đã đi trong một lần kéo"); ax.set_ylabel("Hệ số pitch của AudioSource")
    ax.set_ylim(0.9, 1.4); ax.legend(loc="upper left")
    fig.savefig(OUT + "h4_2_cao_do_chuoi_buoc.png"); plt.close(fig)


# ---------- Hình 4.3: pan theo vị trí ----------
def fig_pan():
    x = np.linspace(0, 1, 200)
    pan = np.clip(x * 2 - 1, -1, 1) * 0.8
    gl = np.where(pan <= 0, 1, 1 - pan); gr = np.where(pan >= 0, 1, 1 + pan)
    fig, (a1, a2) = plt.subplots(1, 2, figsize=(10, 3.6))
    a1.plot(x, pan, color=BLUE, lw=2); a1.axhline(0, color=GRAY, lw=0.8)
    a1.set_xlabel("Tọa độ viewport x của nguồn âm"); a1.set_ylabel("panStereo")
    a1.set_ylim(-1.05, 1.05); a1.set_title("pan = clamp(2x − 1, −1, 1) × 0,8", fontsize=11)
    a2.plot(x, gl, color=BLUE, lw=2, label="Kênh trái"); a2.plot(x, gr, color=ORANGE, lw=2, label="Kênh phải")
    a2.set_xlabel("Tọa độ viewport x của nguồn âm"); a2.set_ylabel("Hệ số khuếch đại (xấp xỉ)")
    a2.set_ylim(0, 1.1); a2.legend(); a2.set_title("Mức hai kênh sau khi pan", fontsize=11)
    fig.savefig(OUT + "h4_3_pan.png"); plt.close(fig)


# ---------- Hình 5.1: dạng sóng nhạc nền ----------
def fig_waveforms():
    fig, axes = plt.subplots(2, 1, figsize=(10, 4.8), sharex=False)
    for ax, (p, name) in zip(axes, [("Music/Menu/music_menu_01_school.wav", "event:/Music/Menu (School)"),
                                    ("Music/Gameplay/music_game_01_startroom.wav", "event:/Music/Game (Start Room)")]):
        x, sr = load(p); m = x.mean(axis=1)
        hop = sr // 50
        n = len(m) // hop
        env = np.abs(m[: n * hop]).reshape(n, hop).max(axis=1)
        t = np.arange(n) * hop / sr
        ax.fill_between(t, -env, env, color=BLUE, lw=0)
        ax.axvspan(0, len(m) / sr, color=GREEN, alpha=0.08)
        ax.set_xlim(0, len(m) / sr); ax.set_ylim(-1, 1)
        ax.set_title(f"{name}: {len(m) / sr:.2f} s, {sr} Hz, stereo; vùng lặp 0 → {len(m) / sr:.2f} s", fontsize=11)
        ax.set_ylabel("Biên độ")
    axes[1].set_xlabel("Thời gian (s)")
    fig.tight_layout(); fig.savefig(OUT + "h5_1_dang_song_nhac.png"); plt.close(fig)


# ---------- Hình 5.2: Tension ----------
def fig_tension():
    t = np.linspace(60, 0, 300)
    tension = 1 - np.clip(t / 30, 0, 1)
    semis = tension * 2
    fig, ax = plt.subplots(figsize=(9, 3.6))
    ax.plot(t, tension, color=BLUE, lw=2, label="Tension (0..1)")
    ax2 = ax.twinx(); ax2.plot(t, semis, color=ORANGE, lw=2, ls="--", label="Pitch nhạc (nửa cung)")
    ax2.set_ylim(-0.1, 2.2); ax2.set_ylabel("Pitch (nửa cung)")
    ax.set_ylim(-0.05, 1.1); ax.set_xlim(60, 0)
    ax.set_xlabel("Thời gian còn lại của màn (s)"); ax.set_ylabel("Giá trị tham số Tension")
    ax.axvline(30, color=GRAY, ls=":"); ax.text(30.5, 0.9, "lowTime = 30 s", fontsize=9, ha="left")
    h1, l1 = ax.get_legend_handles_labels(); h2, l2 = ax2.get_legend_handles_labels()
    ax.legend(h1 + h2, l1 + l2, loc="upper left")
    fig.savefig(OUT + "h5_2_tension.png"); plt.close(fig)


# ---------- Hình 4.1 / 5.3 / 6.1: biểu đồ tuần tự ----------
def sequence(fname, actors, msgs, h=4.6, w=10):
    fig, ax = plt.subplots(figsize=(w, h))
    n = len(actors); xs = np.linspace(0.8, w - 0.8, n)
    top = h - 0.5; bottom = 0.2
    ax.set_xlim(0, w); ax.set_ylim(0, h); ax.axis("off")
    for x, a in zip(xs, actors):
        ax.add_patch(FancyBboxPatch((x - 0.85, top - 0.15), 1.7, 0.5, boxstyle="round,pad=0.02", fc="#E8EEF5", ec="#333"))
        ax.text(x, top + 0.1, a, ha="center", va="center", fontsize=9.5)
        ax.plot([x, x], [bottom, top - 0.15], color=GRAY, ls="--", lw=0.8)
    y = top - 0.55; dy = (top - 0.8 - bottom) / max(1, len(msgs))
    for i, j, text, *rest in msgs:
        ls = rest[0] if rest else "-"
        if i == j:
            x0 = xs[i]; y1 = y - dy * 0.45
            ax.plot([x0, x0 + 0.3, x0 + 0.3], [y, y, y1], color="#333", lw=1)
            ax.annotate("", xy=(x0, y1), xytext=(x0 + 0.3, y1), arrowprops=dict(arrowstyle="->", lw=1))
            last = i == n - 1
            ax.text(x0 - 0.1 if last else x0 + 0.4, y - dy * 0.22, text, fontsize=8.5, va="center",
                    ha="right" if last else "left")
        else:
            ax.annotate("", xy=(xs[j], y), xytext=(xs[i], y), arrowprops=dict(arrowstyle="->", lw=1.1, ls=ls))
            ax.text((xs[i] + xs[j]) / 2, y + 0.07, text, ha="center", fontsize=8.5)
        y -= dy
    fig.savefig(OUT + fname); plt.close(fig)


def fig_sequences():
    sequence("h4_1_tuan_tu_sfx.png", ["DoorMechanic", "Sfx (static)", "AudioManager", "AudioSource[k]"], [
        (0, 1, "Sfx.Play(IceBreak, pos)"),
        (1, 2, "OnPlay(type, pos)"),
        (2, 2, "tìm SfxClip theo type, nhân hệ số nhóm, PanOf(pos)"),
        (2, 2, "lấy pool[next], next = (next+1) % 8"),
        (2, 3, "Stop(); volume = SfxVolume; panStereo, pitch"),
        (2, 3, "PlayOneShot(clip, volume × hệ số)"),
    ], h=4.2)
    sequence("h5_3_tuan_tu_thang.png", ["GameManager", "AudioManager", "MusicFMOD", "FMOD Studio"], [
        (0, 1, "OnGameEnd(true)"),
        (0, 2, "OnGameEnd(true)"),
        (2, 3, "CreateInstance(snapshot:/Duck).start()"),
        (3, 3, "bus Music giảm 10 dB"),
        (1, 1, "Invoke(PlayWin, 0,35 s)"),
        (1, 1, "sau 0,35 s: Play(win, 1)"),
        (2, 3, "OnLevelStart: stop Duck (ALLOWFADEOUT)", "--"),
    ], h=4.6)
    sequence("h6_1_tuan_tu_am_luong.png", ["SettingsPopup", "GameSettings", "MusicFMOD", "AudioManager"], [
        (0, 1, "MusicVolume = v (kéo thanh trượt)"),
        (1, 1, "PlayerPrefs.SetFloat (chưa Save)"),
        (1, 2, "OnChanged"),
        (2, 2, "music.setVolume(MusicGain)"),
        (2, 2, "AudioListener.volume, bus:/ = Master"),
        (3, 1, "lần phát kế: đọc SfxVolume", "--"),
        (0, 1, "gạt công tắc: SetInt + PlayerPrefs.Save()"),
        (0, 0, "đóng popup (Close): PlayerPrefs.Save()"),
    ], h=4.6)


# ---------- Hình 5.4: cân bằng tiếng mèo ----------
def loud(path):
    x, sr = load(path); d = x.reshape(-1)
    ch = x.shape[1]; frame = max(1, sr // 50) * ch
    n = len(d) // frame
    rms = np.sqrt((d[: n * frame].reshape(n, frame) ** 2).mean(axis=1))
    peak = rms.max(); sel = rms[rms > peak * 0.2]
    return 20 * np.log10(np.sqrt((sel ** 2).mean()) + 1e-9)


MEOWS = [("cat_meow_02.mp3", 0.0), ("cat_meow_03.mp3", 8.0), ("cat_meow_04.wav", -7.5)]


def fig_meow():
    names = [m[0] for m in MEOWS]
    before = [loud("SFX/Cat/" + m[0]) for m in MEOWS]
    after = [b + m[1] for b, m in zip(before, MEOWS)]
    x = np.arange(len(names))
    fig, ax = plt.subplots(figsize=(8, 3.8))
    ax.bar(x - 0.2, before, 0.4, color=GRAY, label="Tệp gốc")
    ax.bar(x + 0.2, after, 0.4, color=BLUE, label="Sau Volume trong FMOD")
    for i in range(len(x)):
        ax.text(x[i] - 0.2, before[i] - 1.2, f"{before[i]:.1f}", ha="center", fontsize=9, color="white")
        ax.text(x[i] + 0.2, after[i] - 1.2, f"{after[i]:.1f}", ha="center", fontsize=9, color="white")
    ax.set_xticks(x); ax.set_xticklabels([f"{n}\n({m[1]:+.1f} dB)" for n, m in zip(names, MEOWS)])
    ax.set_ylabel("Độ to phần có tiếng (dBFS)"); ax.legend(loc="lower right")
    ax.set_ylim(min(before) - 3, 0)
    fig.savefig(OUT + "h5_4_can_bang_meo.png"); plt.close(fig)
    return before, after


def placeholder(fname, text):
    fig, ax = plt.subplots(figsize=(9, 4.2))
    ax.set_xlim(0, 1); ax.set_ylim(0, 1); ax.axis("off")
    ax.add_patch(FancyBboxPatch((0.01, 0.02), 0.98, 0.96, boxstyle="round,pad=0.01", fc="#F4F4F4", ec="#999", ls="--"))
    ax.text(0.5, 0.5, text, ha="center", va="center", fontsize=13, color="#666")
    fig.savefig(OUT + fname); plt.close(fig)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    fig_architecture(); fig_inventory(); fig_levels(); fig_move_pitch(); fig_pan()
    fig_waveforms(); fig_tension(); fig_sequences()
    b, a = fig_meow(); print("meow loud before", [round(v, 1) for v in b], "after", [round(v, 1) for v in a])
    placeholder("ph_fmod_event_game.png", "CHÈN ẢNH CHỤP MÀN HÌNH\nFMOD Studio: event Music/Game,\nđường tự động hóa Pitch theo tham số Tension")
    placeholder("ph_fmod_mixer.png", "CHÈN ẢNH CHỤP MÀN HÌNH\nFMOD Studio: cửa sổ Mixer,\nbus Music, Reverb và hai snapshot Pause, Duck")
    placeholder("ph_unity_audiomanager.png", "CHÈN ẢNH CHỤP MÀN HÌNH\nUnity Inspector: component AudioManager\nvới bảng Event Clips đã gán")
    placeholder("ph_settings_popup.png", "CHÈN ẢNH CHỤP MÀN HÌNH\nPopup Settings trong game:\ncông tắc Sound/Music và ba thanh trượt âm lượng")
    print("done")
