"""역할: 숲속 빈터 메인 화면의 그림(배경·목동과 라비 묶음·언어별 금빛 로고)을 만들고, 자르는 자리 표를 같이 쓴다.
붙이는 곳: 없음 (손으로 돌리는 도구). 결과는 Assets/_Project/Art/Title/Resources/TitleArt/ 아래
  glade_bg.bytes(JPG), glade_cast.bytes(PNG) + glade_cast_map.txt, glade_logo_<언어>.bytes + _map.txt. 게임은 UI/TitleGlade.cs가 읽는다.

왜 로고를 미리 그려 두나: 글자에 금빛 윗면·어두운 아랫면·테를 입힌 모양은 OnGUI 글자로 못 그린다. 쓰는 글자만 그림으로 남긴다.
글은 번역표(Strings.txt)의 title.logo.* / title.sub.* 에서 읽는다. 글을 바꾸면 이 도구를 다시 돌리고 결과를 같이 올린다.
글꼴(모두 SIL OFL 1.1, licenses/fonts/): 한국어 송명, 영어 Cinzel Decorative, 일본어 Shippori Mincho B1, 중국어 ZCOOL XiaoWei.
좌표: 높이 1080인 화면 기준. x는 화면 가운데에서, y는 위에서 잰다(자리 표의 cx, cy는 그림 가운데).

실행: python3 tools/title/build_glade_art.py <원본 그림 폴더>
  원본 폴더 = c.jpg(빈터 배경), girl·deer_sing·… .webp(바탕을 지운 인물), petal.webp. 입장권·고른 줄 띠는 코드로 그린다. 로고만 다시 만들 때는 폴더를 빼도 된다.
"""
import io
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from scipy import ndimage as nd

from build_title_art import FONT_DIR, FONT_URL, OUT, COLUMN, read_strings

FONTS = {"ko": "songmyung/SongMyung-Regular.ttf", "en": "cinzeldecorative/CinzelDecorative-Bold.ttf",
         "ja": "shipporiminchob1/ShipporiMinchoB1-ExtraBold.ttf", "zh": "zcoolxiaowei/ZCOOLXiaoWei-Regular.ttf"}
SUB_FONTS = dict(FONTS, en="songmyung/SongMyung-Regular.ttf")  # 부제는 긴 글이라 영어도 읽기 쉬운 명조로
Q = 1.35          # 그림 배율: 1080p보다 조금 크게 그려 1440p에서도 덜 흐리다
LOGO_SIZE = {"ko": 236, "en": 150, "ja": 178, "zh": 236}   # 글자 크기(1080 기준)
LOGO_BOLD = {"ko": 5, "en": 1, "ja": 0, "zh": 5}           # 획을 굵히는 정도(가는 글꼴만)
WORD_GAP = {"ko": 72, "en": 52, "ja": 48, "zh": 76}       # '라비'와 '하모니' 사이
LOGO_CY, SUB_CY = 178, {"ko": 326, "en": 292, "ja": 308, "zh": 338}   # 로고와 부제의 세로 가운데
SUB_SIZE = {"ko": 34, "en": 34, "ja": 32, "zh": 34}
GOLD = [(255, 240, 190), (250, 206, 116), (214, 146, 58), (246, 204, 120)]
IVORY = [(255, 252, 244), (244, 232, 214), (206, 186, 190), (248, 238, 226)]
# 게임에서 그리는 가장 큰 키(1080 기준). TitleGladeRules의 배치 표와 같은 키를 쓴다.
CAST = {"girl": 440, "deer_sing": 300, "sheep_happy": 218, "owl_happy": 190, "fox_sing": 262,
        "squirrel_happy": 190, "mouse_happy": 150, "rabbit_sing": 200}


def font(rel, size):
    import urllib.request
    path = os.path.join(FONT_DIR, os.path.basename(rel))
    if not os.path.exists(path):
        os.makedirs(FONT_DIR, exist_ok=True)
        urllib.request.urlretrieve(FONT_URL + rel, path)
    return ImageFont.truetype(path, round(size))


def metal(text, f, ramp, bold, pad=30):
    """글자에 금속 느낌을 입힌다: 위 왼쪽에서 빛을 받는 둥근 면, 위아래 색 흐름, 짙은 테와 금 테, 아래 그림자."""
    box = f.getbbox(text, stroke_width=bold)
    asc, desc = f.getmetrics()
    w, h = box[2] - box[0] + pad * 2, asc + desc + pad * 2     # 높이는 글자마다 같게(글자끼리 밑줄이 맞게)
    mask = Image.new("L", (w, h))
    ImageDraw.Draw(mask).text((pad - box[0], pad), text, font=f, fill=255, stroke_width=bold, stroke_fill=255)
    a = np.asarray(mask) / 255.0
    dist = nd.gaussian_filter(np.minimum(nd.distance_transform_edt(a > .5), f.size * .05), 2.2)
    gy, gx = np.gradient(dist)
    light = np.clip(gx * .6 + gy * .8, -.5 / .6, .5 / .6) * .6 * 2
    ys = np.nonzero(a.max(1) > .5)[0]
    y = np.clip((np.arange(h)[:, None] - ys[0]) / max(1, ys[-1] - ys[0]), 0, 1) * np.ones((1, w))
    c = np.array(ramp, float)
    k = y * (len(c) - 1)
    i = np.minimum(k.astype(int), len(c) - 2)
    t = (k - i)[..., None]
    base = c[i] * (1 - t) + c[i + 1] * t
    hi, lo = np.clip(light, 0, 1)[..., None], np.clip(light, -1, 0)[..., None]
    col = base + (np.array([255, 250, 225]) - base) * hi * .85
    col = col * (1 + lo * .62)
    face = Image.fromarray(np.dstack([col.clip(0, 255), a * 255]).astype("uint8"), "RGBA")
    out = nd.distance_transform_edt(a <= .5)

    def ring(r, rgb, alpha=255, blur=.8):
        m = Image.fromarray(((out <= r) * alpha).astype("uint8")).filter(ImageFilter.GaussianBlur(blur))
        im = Image.new("RGBA", (w, h), rgb + (0,))
        im.putalpha(m)
        return im
    im = Image.new("RGBA", (w, h))
    im.alpha_composite(ring(11, (6, 2, 8), 180, 8), (0, 8))
    im.alpha_composite(ring(8, (214, 164, 84)))
    im.alpha_composite(ring(6, (38, 10, 16)))
    im.alpha_composite(face)
    return im


def subtitle(lang, lead, name, tail):
    """부제 한 줄. 룰'라비'스트의 가운데만 크고 금빛이라 '라비'가 어디서 온 말인지 보인다."""
    size = SUB_SIZE[lang] * Q
    small, big = font(SUB_FONTS[lang], size), font(SUB_FONTS[lang], size * 1.22)
    pre, gold, post = (name.split("|") + ["", "", ""])[:3]
    if lang == "en":  # 영어는 조각이 한 낱말(Lullabeast)이라 그 낱말을 통째로 금빛으로
        gold, pre = pre, ""
    space = " " if lead.endswith(",") else ""
    cream, dim, shine = (248, 234, 208), (236, 220, 244), (255, 215, 126)
    runs = [(lead + space, small, cream), (pre, small, dim), (gold, big, shine), (post, small, dim), (tail, small, cream)]
    width = sum(f.getlength(t) for t, f, _ in runs)
    pad = 26
    im = Image.new("RGBA", (int(width) + pad * 2, int(size * 1.5) + pad * 2))
    base = pad + size * 1.15
    shade = Image.new("L", im.size)
    x = pad
    ds, d = ImageDraw.Draw(shade), ImageDraw.Draw(im)
    spots = []
    for t, f, c in runs:
        ds.text((x, base), t, font=f, fill=255, anchor="ls", stroke_width=3)
        spots.append((x, t, f, c))
        x += f.getlength(t)
    # 밝은 숲 위에서도 읽히게 글자 뒤에 부드러운 짙은 그늘을 깐다(칸을 깔지 않는다)
    soft = np.asarray(shade.filter(ImageFilter.GaussianBlur(9)), float) * 2.0 + np.asarray(shade.filter(ImageFilter.GaussianBlur(2)), float) * .9
    dark = Image.new("RGBA", im.size, (40, 16, 12, 0))
    dark.putalpha(Image.fromarray(soft.clip(0, 215).astype("uint8")))
    im.alpha_composite(dark)
    for x, t, f, c in spots:
        d.text((x, base), t, font=f, fill=c, anchor="ls")
    return im


class Atlas:
    """줄 단위로 채워 넣는 간단한 아틀라스(최대 2048, 작업 규칙 1번)."""
    def __init__(self):
        self.items, self.x, self.y, self.row = [], 2, 2, 0

    def add(self, im):
        if im.width + 4 > 2048:
            raise SystemExit("그림 한 장이 2048px보다 넓다")
        if self.x + im.width + 2 > 2048:
            self.x, self.y, self.row = 2, self.y + self.row + 2, 0
        rect = (self.x, self.y, im.width, im.height)
        self.items.append((im, rect))
        self.x += im.width + 2
        self.row = max(self.row, im.height)
        return rect

    def save(self, name):
        h = self.y + self.row + 2
        if h > 2048:
            raise SystemExit(name + ": 아틀라스가 2048px을 넘었다")
        w = max(r[0] + r[2] for _, r in self.items) + 2
        im = Image.new("RGBA", (w, h))
        for part, r in self.items:
            im.paste(part, r[:2])
        write(name, im, "PNG", optimize=True)


def write(name, im, fmt, **kw):
    buf = io.BytesIO()
    im.save(buf, fmt, **kw)
    with open(os.path.join(OUT, name), "wb") as f:
        f.write(buf.getvalue())
    print(name, im.size, len(buf.getvalue()) // 1024, "KB")


def lines(name, rows):
    with open(os.path.join(OUT, name), "w", encoding="utf-8", newline="\n") as f:
        f.write("# 자동 생성(tools/title/build_glade_art.py). 손으로 고치지 않는다.\n" + "\n".join(rows) + "\n")


def logo(lang, table):
    col = COLUMN[lang]
    get = lambda key: table[key][col] if col < len(table[key]) and table[key][col] else table[key][2]
    f = font(FONTS[lang], LOGO_SIZE[lang] * Q)
    bold = round(LOGO_BOLD[lang] * Q)
    parts = [(p, GOLD) for p in get("title.logo.front").split("|") if p]
    n = len(parts)
    parts += [(p, IVORY) for p in get("title.logo.back").split("|") if p]
    atlas, rows = Atlas(), ["scale\t%g" % Q]
    ims = [(metal(p, f, ramp, bold), f.getlength(p)) for p, ramp in parts]
    total = sum(w for _, w in ims) / Q + WORD_GAP[lang]
    x = -total / 2
    for i, (im, w) in enumerate(ims):
        if i == n:
            x += WORD_GAP[lang]
        rows.append("letter\t%d\t%d\t%d\t%d\t%.1f\t%.1f" % (atlas.add(im) + (x + w / Q / 2, LOGO_CY)))
        x += w / Q
    im = subtitle(lang, get("title.sub.lead"), get("title.sub.name"), get("title.sub.tail"))
    rows.append("sub\t%d\t%d\t%d\t%d\t%.1f\t%.1f" % (atlas.add(im) + (0, SUB_CY[lang])))
    atlas.save("glade_logo_%s.bytes" % lang)
    lines("glade_logo_%s_map.txt" % lang, rows)
    print("  로고 너비", round(total), "부제 너비", round(im.width / Q))


def ticket(bright=1.0):
    """메뉴의 입장권 단추(테스트 창으로 가는 두 줄). 양옆이 둥글게 파인 금빛 종이. 가로세로 비율 그대로만 그린다."""
    s, w, h = 3, round(322 * Q), round(84 * Q)
    y = np.linspace(0, 1, h * s)[:, None, None]
    c = (np.array([255, 238, 196]) * (1 - y) + np.array([232, 189, 108]) * y) * bright
    im = Image.fromarray(np.broadcast_to(c, (h * s, w * s, 3)).clip(0, 255).astype("uint8")).convert("RGBA")
    m = Image.new("L", im.size, 255)
    d, r, ink = ImageDraw.Draw(m), 13 * Q * s, ImageDraw.Draw(im)
    for x in (0, w * s):
        d.ellipse((x - r, h * s / 2 - r, x + r, h * s / 2 + r), fill=0)
    ink.rounded_rectangle((22 * Q * s, 7 * Q * s, (w - 22 * Q) * s, (h - 7 * Q) * s), 4 * Q * s, outline=(196, 140, 82), width=round(2 * Q * s))
    im.putalpha(m)
    return im.resize((w, h), Image.LANCZOS)


def band():
    """고른 줄 뒤의 붉은 띠: 양 끝이 흐려지고 위아래에 금 선."""
    w, h = 322, 66
    x = np.linspace(-1, 1, w)
    a = np.clip(1.25 - np.abs(x) * 1.25, 0, 1)
    im = np.zeros((h, w, 4))
    im[...] = (186, 40, 54, 0)
    im[..., 3] = a * 165
    for row in (0, 1, h - 2, h - 1):
        im[row, :, :3] = (241, 205, 134)
        im[row, :, 3] = a * 235
    return Image.fromarray(im.astype("uint8"), "RGBA")


def cast(src):
    bg = Image.open(os.path.join(src, "c.jpg")).convert("RGB")
    write("glade_bg.bytes", bg.resize((2048, round(bg.height * 2048 / bg.width)), Image.LANCZOS), "JPEG", quality=86, optimize=True)
    atlas, rows = Atlas(), []
    for name, tall in CAST.items():
        im = Image.open(os.path.join(src, name + ".webp")).convert("RGBA")
        im = im.crop(im.getchannel("A").point(lambda v: 255 if v > 24 else 0).getbbox())  # 발끝이 그림 맨 아래에 오게(땅에 붙어 보이게)
        k = min(1, tall * Q / im.height)
        rows.append("%s\t%d\t%d\t%d\t%d" % ((name,) + atlas.add(im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS))))
    petal = Image.open(os.path.join(src, "petal.webp")).convert("RGBA").resize((48, 47), Image.LANCZOS)
    rows.append("petal\t%d\t%d\t%d\t%d" % atlas.add(petal))
    yy, xx = np.mgrid[0:64, 0:64]
    r = np.hypot(xx - 31.5, yy - 31.5) / 32
    glow = np.dstack([np.full((64, 64), v) for v in (255, 232, 170)] + [np.clip(1 - r, 0, 1) ** 1.8 * 255]).astype("uint8")
    rows.append("mote\t%d\t%d\t%d\t%d" % atlas.add(Image.fromarray(glow, "RGBA")))
    shade = np.dstack([np.full((64, 64), v) for v in (30, 20, 10)] + [np.clip(1 - r, 0, 1) ** .9 * 170]).astype("uint8")
    rows.append("shade\t%d\t%d\t%d\t%d" % atlas.add(Image.fromarray(shade, "RGBA")))
    for name, im in (("ticket", ticket()), ("ticket_on", ticket(1.09)), ("band", band())):
        rows.append("%s\t%d\t%d\t%d\t%d" % ((name,) + atlas.add(im)))
    atlas.save("glade_cast.bytes")
    lines("glade_cast_map.txt", rows)


if __name__ == "__main__":
    if len(sys.argv) > 1:
        cast(sys.argv[1])
    strings = read_strings()
    for code in ("ko", "en", "ja", "zh"):
        logo(code, strings)
