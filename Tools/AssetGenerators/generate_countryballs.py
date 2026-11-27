"""
Procedural 1914 Historical Countryball & General Portrait Generator (CC0)
Menghasilkan sprite Countryball (256x256 RGBA) dengan pola bendera historis Juli 1914:
  - German Empire (Hitam-Putih-Merah)
  - Austria-Hungary (Civil Ensign ganda dengan 2 perisai mahkota)
  - Russian Empire (Putih-Biru-Merah + varian kanton Imperial)
  - Ottoman Empire (Merah bulan sabit & bintang putih)
  - Republic of China (Five Races Five Colors: Merah-Kuning-Biru-Putih-Hitam)
  - Kingdom of Italy (Hijau-Putih-Merah + Perisai House of Savoy)
  - United States (48 Bintang 1914)
  - Empire of Japan (Rising Sun / Hinomaru)
  - British Empire & Red/Blue Ensign koloni (Raj, Canada, Australia, NZ, South Africa)
  - Serta seluruh negara lain + Formable Nations & Separatist Rebels.
Juga menghasilkan aksesoris topi/kumis dan potret Countryball jenderal historis.
"""

import json
import math
import os
from PIL import Image, ImageDraw, ImageFont

ROOT_DIR = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
COUNTRIES_JSON = os.path.join(ROOT_DIR, "Assets", "StreamingAssets", "Data", "countries.json")
GENERALS_JSON = os.path.join(ROOT_DIR, "Assets", "StreamingAssets", "Data", "generals.json")
FORMABLES_JSON = os.path.join(ROOT_DIR, "Assets", "StreamingAssets", "Data", "formables.json")

OUT_BALLS = os.path.join(ROOT_DIR, "Assets", "Art", "Countryballs")
OUT_PORTRAITS = os.path.join(ROOT_DIR, "Assets", "Art", "Portraits")

SIZE = 256
CENTER = SIZE // 2
RADIUS = 104


def draw_star(draw, cx, cy, r_outer, r_inner, points, fill, angle_offset=-math.pi / 2):
    coords = []
    for i in range(points * 2):
        r = r_outer if i % 2 == 0 else r_inner
        a = angle_offset + (i * math.pi / points)
        coords.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    draw.polygon(coords, fill=fill)


def draw_union_jack_rect(img, x0, y0, w, h):
    draw = ImageDraw.Draw(img)
    navy = (1, 33, 105, 255)
    white = (255, 255, 255, 255)
    red = (200, 16, 46, 255)
    draw.rectangle([x0, y0, x0 + w, y0 + h], fill=navy)
    diag_w = max(4, int(min(w, h) * 0.18))
    diag_r = max(2, int(min(w, h) * 0.08))
    draw.line([(x0, y0), (x0 + w, y0 + h)], fill=white, width=diag_w)
    draw.line([(x0 + w, y0), (x0, y0 + h)], fill=white, width=diag_w)
    draw.line([(x0, y0), (x0 + w, y0 + h)], fill=red, width=diag_r)
    draw.line([(x0 + w, y0), (x0, y0 + h)], fill=red, width=diag_r)
    cw, ch = max(6, int(w * 0.28)), max(6, int(h * 0.28))
    rw, rh = max(4, int(w * 0.16)), max(4, int(h * 0.16))
    draw.rectangle([x0 + w // 2 - cw // 2, y0, x0 + w // 2 + cw // 2, y0 + h], fill=white)
    draw.rectangle([x0, y0 + h // 2 - ch // 2, x0 + w, y0 + h // 2 + ch // 2], fill=white)
    draw.rectangle([x0 + w // 2 - rw // 2, y0, x0 + w // 2 + rw // 2, y0 + h], fill=red)
    draw.rectangle([x0, y0 + h // 2 - rh // 2, x0 + w, y0 + h // 2 + rh // 2], fill=red)


def draw_crescent_star(draw, cx, cy, r, fill):
    draw.ellipse([cx - r, cy - r, cx + r, cy + r], fill=fill)
    # Cut inner circle offset to the right
    off = int(r * 0.32)
    ir = int(r * 0.78)
    bg_cut = (227, 10, 23, 255)
    draw.ellipse([cx + off - ir, cy - ir, cx + off + ir, cy + ir], fill=bg_cut)
    draw_star(draw, cx + int(r * 1.15), cy, int(r * 0.42), int(r * 0.17), 5, fill)


def create_flag_canvas(flag_key):
    img = Image.new("RGBA", (SIZE, SIZE), (240, 235, 220, 255))
    d = ImageDraw.Draw(img)

    # Helpers
    def hstripes(colors):
        n = len(colors)
        for idx, col in enumerate(colors):
            y0 = int(SIZE * idx / n)
            y1 = int(SIZE * (idx + 1) / n)
            d.rectangle([0, y0, SIZE, y1], fill=col + (255,))

    def vstripes(colors):
        n = len(colors)
        for idx, col in enumerate(colors):
            x0 = int(SIZE * idx / n)
            x1 = int(SIZE * (idx + 1) / n)
            d.rectangle([x0, 0, x1, SIZE], fill=col + (255,))

    if flag_key == "flag_1914_ger":
        hstripes([(20, 20, 20), (245, 245, 245), (206, 17, 38)])
    elif flag_key == "flag_1914_auh":
        # Austria-Hungary Civil Ensign 1914
        hstripes([(206, 17, 38), (245, 245, 245), (206, 17, 38)])
        # Bottom right green half
        d.rectangle([SIZE // 2, int(SIZE * 2 / 3), SIZE, SIZE], fill=(0, 122, 61, 255))
        # Two dual shields
        d.rectangle([62, 100, 104, 152], fill=(206, 17, 38, 255), outline=(212, 175, 55, 255), width=3)
        d.rectangle([65, 118, 101, 134], fill=(245, 245, 245, 255))
        d.rectangle([152, 100, 194, 152], fill=(0, 122, 61, 255), outline=(212, 175, 55, 255), width=3)
        d.rectangle([155, 103, 191, 128], fill=(206, 17, 38, 255))
    elif flag_key == "flag_1914_ott":
        d.rectangle([0, 0, SIZE, SIZE], fill=(227, 10, 23, 255))
        draw_crescent_star(d, 112, 128, 42, (255, 255, 255, 255))
    elif flag_key == "flag_1914_rus":
        hstripes([(245, 245, 245), (0, 57, 166), (213, 43, 30)])
        # Imperial yellow canton accent (1914 war-time civil/imperial variant)
        d.rectangle([28, 28, 92, 86], fill=(242, 198, 65, 255))
        d.ellipse([48, 44, 72, 70], fill=(20, 20, 20, 255))
    elif flag_key == "flag_1914_fra":
        vstripes([(0, 85, 164), (245, 245, 245), (239, 65, 53)])
    elif flag_key == "flag_1914_eng":
        draw_union_jack_rect(img, 0, 0, SIZE, SIZE)
    elif flag_key in ("flag_1914_raj", "flag_1914_can", "flag_1914_saf"):
        # Red Ensign with Union Jack canton & colony badge
        d.rectangle([0, 0, SIZE, SIZE], fill=(200, 16, 46, 255))
        draw_union_jack_rect(img, 18, 28, 112, 92)
        if flag_key == "flag_1914_raj":
            draw_star(d, 182, 138, 24, 10, 5, (245, 210, 90, 255))
        elif flag_key == "flag_1914_can":
            d.rectangle([162, 114, 204, 162], fill=(245, 245, 245, 255), outline=(212, 175, 55, 255), width=2)
            d.rectangle([166, 118, 200, 138], fill=(200, 16, 46, 255))
        else:
            d.ellipse([162, 116, 206, 160], fill=(245, 245, 245, 255), outline=(212, 175, 55, 255), width=2)
            d.rectangle([172, 124, 196, 152], fill=(0, 115, 70, 255))
    elif flag_key in ("flag_1914_ast", "flag_1914_nzl"):
        # Blue Ensign with Union Jack canton & Southern Cross
        d.rectangle([0, 0, SIZE, SIZE], fill=(1, 33, 105, 255))
        draw_union_jack_rect(img, 18, 28, 112, 92)
        star_col = (255, 255, 255, 255) if flag_key == "flag_1914_ast" else (210, 30, 45, 255)
        for sx, sy in [(184, 86), (164, 124), (206, 122), (186, 168)]:
            draw_star(d, sx, sy, 11, 5, 5, star_col)
        if flag_key == "flag_1914_ast":
            draw_star(d, 80, 166, 16, 7, 7, (255, 255, 255, 255))
    elif flag_key == "flag_1914_ita":
        vstripes([(0, 146, 70), (245, 245, 245), (206, 43, 55)])
        # House of Savoy shield
        d.rectangle([106, 98, 150, 154], fill=(206, 43, 55, 255), outline=(0, 90, 160, 255), width=4)
        d.rectangle([124, 104, 132, 148], fill=(245, 245, 245, 255))
        d.rectangle([112, 122, 144, 130], fill=(245, 245, 245, 255))
    elif flag_key == "flag_1914_chi":
        # Five Races Under One Union (1912-1928)
        hstripes([(218, 37, 29), (245, 208, 40), (0, 71, 160), (245, 245, 245), (24, 24, 24)])
    elif flag_key == "flag_1914_jap":
        # Imperial Rising Sun (16 rays)
        d.rectangle([0, 0, SIZE, SIZE], fill=(248, 245, 240, 255))
        cx, cy = 114, 128
        for i in range(16):
            a0 = i * (2 * math.pi / 16)
            a1 = a0 + (math.pi / 16)
            pts = [(cx, cy), (cx + 250 * math.cos(a0), cy + 250 * math.sin(a0)),
                   (cx + 250 * math.cos(a1), cy + 250 * math.sin(a1))]
            d.polygon(pts, fill=(188, 0, 45, 255))
        d.ellipse([cx - 42, cy - 42, cx + 42, cy + 42], fill=(188, 0, 45, 255))
    elif flag_key == "flag_1914_usa":
        # 13 stripes + 48-star canton
        for i in range(13):
            y0 = int(SIZE * i / 13)
            y1 = int(SIZE * (i + 1) / 13)
            col = (178, 34, 52, 255) if i % 2 == 0 else (245, 245, 245, 255)
            d.rectangle([0, y0, SIZE, y1], fill=col)
        d.rectangle([0, 0, 126, 138], fill=(60, 59, 110, 255))
        for r in range(6):
            for c in range(8):
                sx = 22 + c * 13
                sy = 34 + r * 17
                d.ellipse([sx - 2, sy - 2, sx + 2, sy + 2], fill=(255, 255, 255, 255))
    elif flag_key == "flag_1914_bel":
        vstripes([(20, 20, 20), (250, 224, 66), (237, 41, 57)])
    elif flag_key == "flag_1914_ser":
        hstripes([(198, 54, 60), (12, 64, 118), (245, 245, 245)])
        d.rectangle([72, 94, 108, 152], fill=(198, 54, 60, 255), outline=(220, 180, 60, 255), width=2)
    elif flag_key == "flag_1914_mnt":
        hstripes([(200, 16, 46), (0, 65, 130), (245, 245, 245)])
        d.ellipse([108, 104, 148, 148], fill=(215, 175, 55, 255))
    elif flag_key == "flag_1914_spa":
        hstripes([(170, 21, 27), (241, 191, 0), (241, 191, 0), (170, 21, 27)])
        d.rectangle([68, 104, 102, 150], fill=(170, 21, 27, 255), outline=(215, 175, 55, 255), width=2)
    elif flag_key == "flag_1914_por":
        d.rectangle([0, 0, 104, SIZE], fill=(0, 102, 0, 255))
        d.rectangle([104, 0, SIZE, SIZE], fill=(255, 0, 0, 255))
        d.ellipse([78, 102, 130, 154], fill=(255, 204, 0, 255))
        d.rectangle([90, 114, 118, 142], fill=(245, 245, 245, 255), outline=(200, 16, 46, 255), width=3)
    elif flag_key == "flag_1914_hol":
        hstripes([(174, 28, 40), (245, 245, 245), (33, 70, 139)])
    elif flag_key == "flag_1914_swi":
        d.rectangle([0, 0, SIZE, SIZE], fill=(218, 41, 28, 255))
        d.rectangle([110, 74, 146, 182], fill=(255, 255, 255, 255))
        d.rectangle([74, 110, 182, 146], fill=(255, 255, 255, 255))
    elif flag_key == "flag_1914_den":
        d.rectangle([0, 0, SIZE, SIZE], fill=(200, 16, 46, 255))
        d.rectangle([82, 0, 110, SIZE], fill=(255, 255, 255, 255))
        d.rectangle([0, 114, SIZE, 142], fill=(255, 255, 255, 255))
    elif flag_key == "flag_1914_nor":
        d.rectangle([0, 0, SIZE, SIZE], fill=(186, 12, 47, 255))
        d.rectangle([76, 0, 116, SIZE], fill=(255, 255, 255, 255))
        d.rectangle([0, 108, SIZE, 148], fill=(255, 255, 255, 255))
        d.rectangle([86, 0, 106, SIZE], fill=(0, 32, 91, 255))
        d.rectangle([0, 118, SIZE, 138], fill=(0, 32, 91, 255))
    elif flag_key == "flag_1914_swe":
        d.rectangle([0, 0, SIZE, SIZE], fill=(0, 106, 167, 255))
        d.rectangle([82, 0, 114, SIZE], fill=(254, 204, 2, 255))
        d.rectangle([0, 112, SIZE, 144], fill=(254, 204, 2, 255))
    elif flag_key == "flag_1914_rom":
        vstripes([(0, 43, 127), (252, 209, 22), (206, 17, 38)])
    elif flag_key == "flag_1914_bul":
        hstripes([(245, 245, 245), (0, 150, 110), (214, 38, 18)])
    elif flag_key == "flag_1914_gre":
        d.rectangle([0, 0, SIZE, SIZE], fill=(13, 94, 175, 255))
        d.rectangle([110, 0, 146, SIZE], fill=(255, 255, 255, 255))
        d.rectangle([0, 110, SIZE, 146], fill=(255, 255, 255, 255))
    elif flag_key == "flag_1914_alb":
        d.rectangle([0, 0, SIZE, SIZE], fill=(218, 41, 28, 255))
        d.polygon([(128, 86), (92, 132), (112, 166), (144, 166), (164, 132)], fill=(20, 20, 20, 255))
    elif flag_key == "flag_1914_lux":
        hstripes([(239, 51, 64), (245, 245, 245), (0, 163, 224)])
    elif flag_key == "flag_1914_per":
        hstripes([(35, 159, 64), (245, 245, 245), (218, 0, 0)])
        d.ellipse([110, 108, 146, 144], fill=(212, 175, 55, 255))
    elif flag_key == "flag_1914_afg":
        d.rectangle([0, 0, SIZE, SIZE], fill=(24, 24, 24, 255))
        d.ellipse([96, 96, 160, 160], fill=(245, 245, 245, 255))
    elif flag_key == "flag_1914_sia":
        # Siam White Elephant on Red (1914)
        d.rectangle([0, 0, SIZE, SIZE], fill=(210, 25, 35, 255))
        d.ellipse([86, 106, 166, 156], fill=(248, 248, 245, 255))
        d.rectangle([94, 142, 110, 168], fill=(248, 248, 245, 255))
        d.rectangle([142, 142, 158, 168], fill=(248, 248, 245, 255))
    elif flag_key == "flag_1914_mon":
        vstripes([(196, 39, 47), (0, 102, 179), (196, 39, 47)])
        d.ellipse([54, 106, 86, 150], fill=(245, 205, 50, 255))
    elif flag_key == "flag_1914_sau":
        d.rectangle([0, 0, SIZE, SIZE], fill=(0, 108, 53, 255))
        d.rectangle([74, 114, 182, 128], fill=(255, 255, 255, 255))
        d.line([(82, 148), (174, 148)], fill=(255, 255, 255, 255), width=5)
    elif flag_key == "flag_1914_eth":
        hstripes([(7, 137, 48), (252, 221, 9), (218, 18, 26)])
        d.ellipse([110, 108, 146, 144], fill=(212, 165, 45, 255))
    elif flag_key == "flag_1914_lib":
        for i in range(11):
            col = (191, 10, 48, 255) if i % 2 == 0 else (245, 245, 245, 255)
            d.rectangle([0, int(SIZE * i / 11), SIZE, int(SIZE * (i + 1) / 11)], fill=col)
        d.rectangle([0, 0, 118, 126], fill=(0, 40, 104, 255))
        draw_star(d, 70, 74, 22, 9, 5, (255, 255, 255, 255))
    elif flag_key == "flag_1914_mex":
        vstripes([(0, 104, 71), (245, 245, 245), (206, 17, 38)])
        d.ellipse([110, 112, 146, 148], fill=(138, 92, 46, 255))
    elif flag_key == "flag_1914_bra":
        d.rectangle([0, 0, SIZE, SIZE], fill=(0, 156, 59, 255))
        d.polygon([(128, 42), (222, 128), (128, 214), (34, 128)], fill=(255, 223, 0, 255))
        d.ellipse([86, 86, 170, 170], fill=(0, 39, 118, 255))
        d.line([(86, 122), (170, 134)], fill=(255, 255, 255, 255), width=6)
    elif flag_key == "flag_1914_arg":
        hstripes([(116, 172, 223), (245, 245, 245), (116, 172, 223)])
        d.ellipse([108, 108, 148, 148], fill=(246, 180, 14, 255))
    elif flag_key == "flag_1914_chl":
        d.rectangle([0, 0, SIZE, SIZE // 2], fill=(245, 245, 245, 255))
        d.rectangle([0, SIZE // 2, SIZE, SIZE], fill=(213, 43, 30, 255))
        d.rectangle([0, 0, SIZE // 2, SIZE // 2], fill=(0, 57, 166, 255))
        draw_star(d, 76, 76, 22, 9, 5, (255, 255, 255, 255))
    elif flag_key == "flag_1914_col":
        hstripes([(252, 209, 22), (252, 209, 22), (0, 56, 147), (206, 17, 38)])
    elif flag_key == "flag_1914_ven":
        hstripes([(252, 209, 22), (0, 56, 147), (206, 17, 38)])
        for i in range(7):
            a = math.pi + (i + 1) * math.pi / 8
            sx = 128 + int(36 * math.cos(a))
            sy = 142 + int(22 * math.sin(a))
            draw_star(d, sx, sy, 6, 3, 5, (255, 255, 255, 255))
    elif flag_key == "flag_1914_pru":
        vstripes([(217, 16, 35), (245, 245, 245), (217, 16, 35)])
    elif flag_key == "flag_1914_bol":
        hstripes([(213, 43, 30), (249, 227, 0), (0, 121, 52)])
    elif flag_key == "flag_1914_cub":
        for i in range(5):
            col = (0, 42, 143, 255) if i % 2 == 0 else (245, 245, 245, 255)
            d.rectangle([0, int(SIZE * i / 5), SIZE, int(SIZE * (i + 1) / 5)], fill=col)
        d.polygon([(0, 0), (132, 128), (0, SIZE)], fill=(207, 20, 43, 255))
        draw_star(d, 58, 128, 18, 7, 5, (255, 255, 255, 255))
    elif flag_key == "flag_1914_ecu":
        hstripes([(255, 221, 0), (255, 221, 0), (3, 78, 162), (237, 28, 36)])
        d.ellipse([110, 108, 146, 148], fill=(165, 130, 60, 255))
    elif flag_key == "flag_1914_par":
        hstripes([(213, 43, 30), (245, 245, 245), (0, 56, 168)])
        d.ellipse([112, 112, 144, 144], fill=(220, 190, 60, 255))
    elif flag_key == "flag_1914_uru":
        for i in range(9):
            col = (245, 245, 245, 255) if i % 2 == 0 else (0, 56, 168, 255)
            d.rectangle([0, int(SIZE * i / 9), SIZE, int(SIZE * (i + 1) / 9)], fill=col)
        d.rectangle([0, 0, 118, 120], fill=(245, 245, 245, 255))
        d.ellipse([54, 54, 96, 96], fill=(252, 209, 22, 255))
    elif flag_key == "flag_1914_reb":
        d.polygon([(0, 0), (SIZE, 0), (0, SIZE)], fill=(200, 20, 30, 255))
        d.polygon([(SIZE, 0), (SIZE, SIZE), (0, SIZE)], fill=(28, 24, 24, 255))
    elif flag_key == "flag_form_greater_ger":
        hstripes([(20, 20, 20), (245, 245, 245), (180, 15, 32)])
        d.polygon([(128, 74), (144, 114), (184, 114), (152, 138), (164, 178), (128, 152), (92, 178), (104, 138), (72, 114), (112, 114)], fill=(20, 20, 20, 255), outline=(212, 175, 55, 255))
    elif flag_key == "flag_form_caliphate":
        d.rectangle([0, 0, SIZE, SIZE], fill=(16, 98, 48, 255))
        draw_crescent_star(d, 112, 128, 46, (255, 230, 120, 255))
    elif flag_key == "flag_form_eurasia":
        hstripes([(20, 20, 20), (225, 185, 55), (245, 245, 245)])
    elif flag_key == "flag_form_rome":
        d.rectangle([0, 0, SIZE, SIZE], fill=(138, 18, 32, 255))
        d.ellipse([76, 76, 180, 180], outline=(235, 195, 70, 255), width=6)
    elif flag_key == "flag_form_impfed":
        draw_union_jack_rect(img, 0, 0, SIZE, SIZE)
        d.ellipse([96, 96, 160, 160], outline=(235, 195, 70, 255), width=5)
    elif flag_key == "flag_form_fra_emp":
        vstripes([(16, 56, 128), (245, 245, 245), (206, 25, 38)])
        d.ellipse([106, 106, 150, 150], fill=(235, 195, 70, 255))
    else:
        hstripes([(140, 140, 140), (220, 220, 220)])
    return img


def render_countryball_from_flag(flag_canvas, angry=False):
    # Circular mask with slight organic squish (Countryball shape)
    ball = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    mask = Image.new("L", (SIZE, SIZE), 0)
    md = ImageDraw.Draw(mask)
    bbox = [CENTER - RADIUS, CENTER - RADIUS + 6, CENTER + RADIUS, CENTER + RADIUS + 2]
    md.ellipse(bbox, fill=255)

    # Apply subtle shading overlay inside mask
    shade = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    sd = ImageDraw.Draw(shade)
    # Soft bottom shadow crescent
    sd.ellipse([CENTER - RADIUS - 14, CENTER - RADIUS - 12, CENTER + RADIUS + 14, CENTER + RADIUS + 10],
               fill=(0, 0, 0, 0))
    # Highlight top-left
    sd.ellipse([CENTER - 72, CENTER - 78, CENTER + 18, CENTER - 18], fill=(255, 255, 255, 42))

    # Composite flag inside circle
    clipped = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    clipped.paste(flag_canvas, (0, 0), mask)
    ball = Image.alpha_composite(clipped, shade)

    # Hand-inked Countryball outline
    bd = ImageDraw.Draw(ball)
    bd.ellipse(bbox, outline=(28, 24, 22, 255), width=6)

    # Expressive Countryball eyes (angled or calm)
    left_eye = [CENTER - 52, CENTER - 26, CENTER - 16, CENTER + 14]
    right_eye = [CENTER + 16, CENTER - 26, CENTER + 52, CENTER + 14]
    bd.ellipse(left_eye, fill=(255, 255, 255, 255), outline=(28, 24, 22, 255), width=4)
    bd.ellipse(right_eye, fill=(255, 255, 255, 255), outline=(28, 24, 22, 255), width=4)
    if angry:
        bd.line([(CENTER - 56, CENTER - 28), (CENTER - 14, CENTER - 12)], fill=(28, 24, 22, 255), width=5)
        bd.line([(CENTER + 56, CENTER - 28), (CENTER + 14, CENTER - 12)], fill=(28, 24, 22, 255), width=5)

    return ball


def draw_hat(img, hat_type):
    d = ImageDraw.Draw(img)
    outline = (24, 20, 18, 255)
    if hat_type == "pickelhaube":
        # Prussian spiked helmet
        d.chord([CENTER - 76, 18, CENTER + 76, 118], 180, 360, fill=(44, 48, 54, 255), outline=outline, width=4)
        d.rectangle([CENTER - 84, 62, CENTER + 84, 74], fill=(215, 175, 55, 255), outline=outline, width=3)
        # Spike
        d.polygon([(CENTER - 10, 24), (CENTER, 2), (CENTER + 10, 24)], fill=(230, 190, 65, 255), outline=outline)
    elif hat_type == "kepi":
        d.polygon([(CENTER - 56, 36), (CENTER + 56, 36), (CENTER + 64, 68), (CENTER - 64, 68)],
                  fill=(185, 34, 42, 255), outline=outline)
        d.rectangle([CENTER - 64, 58, CENTER + 64, 70], fill=(28, 48, 86, 255), outline=outline, width=2)
        d.chord([CENTER - 68, 62, CENTER + 68, 82], 0, 180, fill=(22, 22, 24, 255), outline=outline, width=2)
    elif hat_type == "peaked_cap":
        d.polygon([(CENTER - 66, 30), (CENTER + 66, 30), (CENTER + 56, 66), (CENTER - 56, 66)],
                  fill=(82, 86, 70, 255), outline=outline)
        d.rectangle([CENTER - 58, 56, CENTER + 58, 68], fill=(38, 40, 34, 255), outline=outline, width=2)
        d.chord([CENTER - 62, 62, CENTER + 62, 82], 0, 180, fill=(20, 20, 20, 255), outline=outline, width=2)
    elif hat_type == "kalpak":
        d.rounded_rectangle([CENTER - 58, 22, CENTER + 58, 70], radius=12, fill=(58, 46, 38, 255), outline=outline, width=4)
    elif hat_type == "fez":
        d.polygon([(CENTER - 42, 22), (CENTER + 42, 22), (CENTER + 52, 68), (CENTER - 52, 68)],
                  fill=(180, 24, 34, 255), outline=outline)
        d.line([(CENTER + 28, 22), (CENTER + 44, 58)], fill=(20, 20, 20, 255), width=4)
    elif hat_type == "turban_keffiyeh":
        d.rounded_rectangle([CENTER - 70, 26, CENTER + 70, 74], radius=24, fill=(244, 238, 222, 255), outline=outline, width=4)
        d.line([(CENTER - 56, 46), (CENTER + 56, 46)], fill=(190, 150, 50, 255), width=6)
    elif hat_type == "pith_helmet":
        d.chord([CENTER - 72, 28, CENTER + 72, 108], 180, 360, fill=(198, 178, 134, 255), outline=outline, width=4)
        d.rounded_rectangle([CENTER - 86, 62, CENTER + 86, 76], radius=6, fill=(184, 164, 120, 255), outline=outline, width=3)


def draw_mustache(img, style):
    d = ImageDraw.Draw(img)
    hair = (64, 52, 44, 255)
    outline = (24, 20, 18, 255)
    if style == "imperial":
        # Kaiser upturned handlebar
        d.polygon([(CENTER, 152), (CENTER - 36, 158), (CENTER - 52, 132), (CENTER - 30, 146),
                   (CENTER + 30, 146), (CENTER + 52, 132), (CENTER + 36, 158)], fill=hair, outline=outline)
    elif style == "walrus":
        d.chord([CENTER - 44, 142, CENTER + 44, 184], 180, 360, fill=(165, 160, 154, 255), outline=outline, width=3)
    elif style == "handlebar":
        d.polygon([(CENTER, 150), (CENTER - 46, 164), (CENTER - 54, 148), (CENTER - 26, 144),
                   (CENTER + 26, 144), (CENTER + 54, 148), (CENTER + 46, 164)], fill=hair, outline=outline)
    elif style == "trimmed":
        d.rectangle([CENTER - 26, 148, CENTER + 26, 160], fill=hair, outline=outline, width=2)


def main():
    os.makedirs(OUT_BALLS, exist_ok=True)
    os.makedirs(OUT_PORTRAITS, exist_ok=True)

    with open(COUNTRIES_JSON, "r", encoding="utf-8") as f:
        countries = json.load(f)["countries"]
    with open(FORMABLES_JSON, "r", encoding="utf-8") as f:
        formables = json.load(f)["formables"]
    with open(GENERALS_JSON, "r", encoding="utf-8") as f:
        generals = json.load(f)["generals"]

    flag_keys = {c["flag_key"] for c in countries}
    for fm in formables:
        flag_keys.add(fm["new_flag_key"])

    for fk in sorted(flag_keys):
        canvas = create_flag_canvas(fk)
        ball = render_countryball_from_flag(canvas, angry=False)
        ball.save(os.path.join(OUT_BALLS, f"{fk}.png"))

    # Generate standalone accessory overlays for procedurally promoted generals
    for hat in ["pickelhaube", "kepi", "peaked_cap", "kalpak", "fez", "turban_keffiyeh", "pith_helmet"]:
        layer = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
        draw_hat(layer, hat)
        layer.save(os.path.join(OUT_BALLS, f"acc_hat_{hat}.png"))

    for st in ["imperial", "walrus", "handlebar", "trimmed"]:
        layer = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
        draw_mustache(layer, st)
        layer.save(os.path.join(OUT_BALLS, f"acc_mustache_{st}.png"))

    # Generate historical general portraits
    country_flag_map = {c["id"]: c["flag_key"] for c in countries}
    for g in generals:
        fk = country_flag_map.get(g["country_id"], "flag_1914_ger")
        canvas = create_flag_canvas(fk)
        portrait = render_countryball_from_flag(canvas, angry=(g["specialty"] == "Offensive"))
        draw_hat(portrait, g["hat_accessory"])
        draw_mustache(portrait, g["mustache_style"])
        portrait.save(os.path.join(OUT_PORTRAITS, f"{g['portrait_id']}.png"))

    print(f"DONE: Generated {len(flag_keys)} Countryballs, 11 accessories, and {len(generals)} historical portraits.")


if __name__ == "__main__":
    main()
