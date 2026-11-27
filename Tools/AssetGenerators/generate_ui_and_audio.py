"""
Procedural Vintage Military Paper UI & CC0 WW1 Audio Generator
Menghasilkan aset UI bergaya kertas militer klasik 1914 serta musik BGM & SFX perang
secara prosedural (100% CC0 / bebas hak cipta).
"""

import os
import wave
import math
import numpy as np
from PIL import Image, ImageDraw

ROOT_DIR = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_UI = os.path.join(ROOT_DIR, "Assets", "Art", "UI")
OUT_BGM = os.path.join(ROOT_DIR, "Assets", "Audio", "BGM")
OUT_SFX = os.path.join(ROOT_DIR, "Assets", "Audio", "SFX")

SAMPLE_RATE = 44100


def save_wav(path, samples):
    samples = np.clip(samples, -1.0, 1.0)
    pcm = (samples * 32767.0).astype(np.int16)
    with wave.open(path, "w") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SAMPLE_RATE)
        wf.writeframes(pcm.tobytes())


def generate_ui_assets():
    os.makedirs(OUT_UI, exist_ok=True)

    # 1. Vintage Parchment Panel (512x256, 9-slice ready)
    panel = Image.new("RGBA", (512, 256), (235, 224, 198, 255))
    rng = np.random.default_rng(1914)
    arr = np.array(panel, dtype=np.float32)
    noise = rng.normal(0.0, 4.0, (256, 512, 1))
    arr[:, :, :3] = np.clip(arr[:, :, :3] + noise, 0, 255)
    panel = Image.fromarray(arr.astype(np.uint8), "RGBA")
    d = ImageDraw.Draw(panel)
    d.rectangle([4, 4, 507, 251], outline=(78, 58, 42, 255), width=6)
    d.rectangle([12, 12, 499, 243], outline=(138, 112, 82, 200), width=2)
    panel.save(os.path.join(OUT_UI, "ui_parchment_panel.png"))

    # 2. World Newspaper Broadsheet Backdrop (768x512)
    news = Image.new("RGBA", (768, 512), (238, 230, 210, 255))
    nd = ImageDraw.Draw(news)
    nd.rectangle([8, 8, 759, 503], outline=(42, 36, 32, 255), width=4)
    nd.rectangle([18, 18, 749, 86], fill=(224, 214, 192, 255), outline=(42, 36, 32, 255), width=2)
    nd.line([(18, 96), (749, 96)], fill=(42, 36, 32, 255), width=3)
    nd.line([(260, 108), (260, 492)], fill=(140, 126, 106, 200), width=2)
    nd.line([(508, 108), (508, 492)], fill=(140, 126, 106, 200), width=2)
    news.save(os.path.join(OUT_UI, "ui_newspaper_bg.png"))

    # 3. Diplomacy Wax/Ink Stamps (128x128)
    for name, col in [("ui_stamp_peace", (44, 118, 72)), ("ui_stamp_war", (176, 34, 38)), ("ui_stamp_alliance", (42, 82, 146))]:
        st = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
        sd = ImageDraw.Draw(st)
        sd.ellipse([10, 10, 118, 118], outline=col + (240,), width=7)
        sd.ellipse([20, 20, 108, 108], outline=col + (220,), width=3)
        sd.rectangle([28, 50, 100, 78], fill=col + (235,))
        st.save(os.path.join(OUT_UI, f"{name}.png"))

    # 4. Crisp 64x64 UI Icons (Transparent RGBA)
    def make_icon(fname, draw_fn):
        im = Image.new("RGBA", (64, 64), (0, 0, 0, 0))
        draw_fn(ImageDraw.Draw(im))
        im.save(os.path.join(OUT_UI, fname))

    # Infantry helmet icon
    make_icon("ui_icon_infantry.png", lambda d: (
        d.chord([12, 16, 52, 52], 180, 360, fill=(76, 86, 68, 255), outline=(24, 24, 22, 255), width=3),
        d.rounded_rectangle([8, 34, 56, 42], radius=3, fill=(64, 72, 58, 255), outline=(24, 24, 22, 255), width=2)
    ))
    # Cavalry chevron/spur icon
    make_icon("ui_icon_cavalry.png", lambda d: (
        d.polygon([(14, 48), (32, 14), (50, 48), (32, 36)], fill=(138, 94, 48, 255), outline=(24, 24, 22, 255))
    ))
    # Artillery shell icon
    make_icon("ui_icon_artillery.png", lambda d: (
        d.polygon([(24, 12), (40, 12), (44, 26), (44, 52), (20, 52), (20, 26)], fill=(196, 152, 54, 255), outline=(24, 24, 22, 255)),
        d.rectangle([20, 44, 44, 52], fill=(120, 40, 32, 255))
    ))
    # Tank silhouette icon
    make_icon("ui_icon_tank.png", lambda d: (
        d.polygon([(10, 38), (22, 22), (46, 22), (56, 36), (48, 48), (16, 48)], fill=(96, 98, 86, 255), outline=(24, 24, 22, 255)),
        d.line([(42, 28), (58, 24)], fill=(24, 24, 22, 255), width=4)
    ))
    # Navy anchor/ship icon
    make_icon("ui_icon_navy.png", lambda d: (
        d.polygon([(8, 38), (56, 38), (48, 50), (16, 50)], fill=(52, 74, 102, 255), outline=(24, 24, 22, 255)),
        d.rectangle([26, 20, 38, 38], fill=(78, 96, 120, 255), outline=(24, 24, 22, 255), width=2)
    ))
    # Gold coin
    make_icon("ui_icon_gold.png", lambda d: (
        d.ellipse([12, 12, 52, 52], fill=(224, 180, 48, 255), outline=(120, 82, 16, 255), width=4),
        d.ellipse([20, 20, 44, 44], outline=(248, 220, 110, 255), width=2)
    ))
    # Manpower
    make_icon("ui_icon_manpower.png", lambda d: (
        d.ellipse([22, 10, 42, 30], fill=(82, 102, 126, 255), outline=(24, 24, 22, 255), width=3),
        d.chord([14, 30, 50, 56], 180, 360, fill=(82, 102, 126, 255), outline=(24, 24, 22, 255), width=3)
    ))
    # Supply crate
    make_icon("ui_icon_supply.png", lambda d: (
        d.rectangle([12, 14, 52, 50], fill=(164, 124, 72, 255), outline=(42, 30, 18, 255), width=3),
        d.line([(12, 14), (52, 50)], fill=(42, 30, 18, 255), width=3),
        d.line([(52, 14), (12, 50)], fill=(42, 30, 18, 255), width=3)
    ))
    # Public order balance
    make_icon("ui_icon_public_order.png", lambda d: (
        d.line([(32, 12), (32, 52)], fill=(42, 36, 30, 255), width=4),
        d.line([(12, 22), (52, 22)], fill=(42, 36, 30, 255), width=4),
        d.polygon([(12, 22), (6, 36), (18, 36)], fill=(198, 164, 68, 255)),
        d.polygon([(52, 22), (46, 36), (58, 36)], fill=(198, 164, 68, 255))
    ))


def generate_audio_assets():
    os.makedirs(OUT_BGM, exist_ok=True)
    os.makedirs(OUT_SFX, exist_ok=True)
    rng = np.random.default_rng(1914)

    # 1. BGM: Vintage WW1 Orchestral Military March Loop (16 seconds @ 120 BPM)
    dur_bgm = 16.0
    t = np.linspace(0, dur_bgm, int(SAMPLE_RATE * dur_bgm), endpoint=False)
    bgm = np.zeros_like(t)
    # Chord progression in D minor (Dm - Bb - Gm - A7)
    chords = [
        (146.83, 174.61, 220.00),  # Dm
        (116.54, 146.83, 174.61),  # Bb
        (98.00, 116.54, 146.83),   # Gm
        (110.00, 138.59, 164.81),  # A
    ]
    for bar in range(8):
        c = chords[bar % 4]
        b0 = bar * 2.0
        b1 = (bar + 1) * 2.0
        mask = (t >= b0) & (t < b1)
        lt = t[mask] - b0
        env = np.minimum(1.0, lt / 0.08) * np.exp(-lt * 0.45)
        pad = sum(np.sin(2 * math.pi * f * lt) * 0.12 + np.sin(4 * math.pi * f * lt) * 0.04 for f in c)
        bgm[mask] += pad * env
        # Snare drum cadence (every 0.5s beat)
        for beat in [0.0, 0.5, 1.0, 1.5, 1.75]:
            s0 = int((b0 + beat) * SAMPLE_RATE)
            slen = int(0.09 * SAMPLE_RATE)
            if s0 + slen < len(bgm):
                sn_t = np.linspace(0, 0.09, slen)
                snare = rng.normal(0, 0.14, slen) * np.exp(-sn_t * 36.0)
                bgm[s0:s0 + slen] += snare
    # Fade edges smoothly for loop
    fade = int(0.05 * SAMPLE_RATE)
    bgm[:fade] *= np.linspace(0, 1, fade)
    bgm[-fade:] *= np.linspace(1, 0, fade)
    save_wav(os.path.join(OUT_BGM, "bgm_ww1_march_loop.wav"), bgm * 0.65)

    # 2. SFX: Officer Trench Whistle (0.9s)
    tw = np.linspace(0, 0.9, int(SAMPLE_RATE * 0.9))
    trill = 1.0 + 0.04 * np.sin(2 * math.pi * 28.0 * tw)
    whistle = (np.sin(2 * math.pi * 2650 * trill * tw) * 0.5 +
               np.sin(2 * math.pi * 2820 * trill * tw) * 0.35)
    env_w = np.minimum(1.0, tw / 0.03) * np.exp(-np.maximum(0, tw - 0.55) * 8.0)
    save_wav(os.path.join(OUT_SFX, "sfx_whistle.wav"), whistle * env_w * 0.6)

    # 3. SFX: Maxim Machine Gun Burst (1.2s)
    mg = np.zeros(int(SAMPLE_RATE * 1.2))
    for i in range(9):
        p0 = int(i * 0.11 * SAMPLE_RATE)
        plen = int(0.06 * SAMPLE_RATE)
        pt = np.linspace(0, 0.06, plen)
        shot = (rng.normal(0, 0.6, plen) + np.sin(2 * math.pi * 160 * pt) * 0.5) * np.exp(-pt * 55.0)
        mg[p0:p0 + plen] += shot
    save_wav(os.path.join(OUT_SFX, "sfx_machinegun.wav"), mg * 0.7)

    # 4. SFX: Artillery Explosion (1.6s)
    ta = np.linspace(0, 1.6, int(SAMPLE_RATE * 1.6))
    boom = (np.sin(2 * math.pi * (95 * np.exp(-ta * 2.5) + 32) * ta) * 0.7 +
            rng.normal(0, 0.5, len(ta)) * np.exp(-ta * 3.2))
    boom *= np.exp(-ta * 2.2)
    save_wav(os.path.join(OUT_SFX, "sfx_artillery.wav"), boom * 0.75)

    # 5. SFX: Diplomatic Stamp Thud (0.25s)
    ts = np.linspace(0, 0.25, int(SAMPLE_RATE * 0.25))
    stamp = (np.sin(2 * math.pi * 110 * np.exp(-ts * 12) * ts) * 0.8 +
             rng.normal(0, 0.25, len(ts)) * np.exp(-ts * 30)) * np.exp(-ts * 16)
    save_wav(os.path.join(OUT_SFX, "sfx_stamp.wav"), stamp * 0.8)

    # 6. SFX: QTE Hit & Fail
    tq = np.linspace(0, 0.2, int(SAMPLE_RATE * 0.2))
    hit = (np.sin(2 * math.pi * 880 * tq) + np.sin(2 * math.pi * 1320 * tq) * 0.5) * np.exp(-tq * 18)
    fail = (np.sin(2 * math.pi * 180 * tq) + np.sin(2 * math.pi * 195 * tq)) * np.exp(-tq * 10)
    save_wav(os.path.join(OUT_SFX, "sfx_qte_hit.wav"), hit * 0.5)
    save_wav(os.path.join(OUT_SFX, "sfx_qte_fail.wav"), fail * 0.6)

    # 7. SFX: Newspaper Rustle (0.35s)
    tn = np.linspace(0, 0.35, int(SAMPLE_RATE * 0.35))
    news_sfx = rng.normal(0, 0.4, len(tn)) * np.sin(math.pi * tn / 0.35) ** 2
    save_wav(os.path.join(OUT_SFX, "sfx_newspaper.wav"), news_sfx * 0.6)


def main():
    generate_ui_assets()
    generate_audio_assets()
    print("DONE: Generated Vintage Military UI icons/panels and CC0 procedural WAV audio.")


if __name__ == "__main__":
    main()
