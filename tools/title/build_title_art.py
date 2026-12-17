"""역할: 타이틀 로고("라비 하모니")와 부제 글자 그림을 언어마다 한 장(아틀라스)으로 만들고, 놓을 자리 표를 같이 쓴다.
붙이는 곳: 없음 (손으로 돌리는 도구). 결과는 Assets/_Project/Art/Title/Resources/TitleArt/ 아래
  atlas_<언어>.bytes(PNG 바이트) + layout_<언어>.txt(자리 표). 게임은 UI/TitleLogo.cs가 읽어 연출한다.

왜 미리 그려 두나:
  로고는 둥근 손글씨 글꼴(Jua 등)에 테·그림자·물결 기울기를 넣고, 부제는 휘어진 오선 리본 위에 글자마다 기울여 얹는다.
  OnGUI 글자로는 이 모양을 못 그리고, 글꼴 파일을 통째로 넣으면 용량이 크다(수 MB). 쓰는 글자만 그림으로 남기면 언어마다 수백 KB.
  PNG를 그림 자산이 아니라 .bytes로 두는 이유는 PortraitPngLoader.cs 머리말과 같다(Unity가 .meta를 다시 써서 변경 목록에 뜬다).

글은 번역표(Strings.txt)의 title.logo.* / title.sub.* 에서 읽는다. 글을 바꾸면 이 도구를 다시 돌리고 결과를 같이 올린다.
글꼴(모두 SIL OFL 1.1, licenses/fonts/): 한국어·영어 Jua, 일본어 M PLUS Rounded 1c Bold, 중국어 ZCOOL KuaiLe.
  없으면 google/fonts 저장소에서 tools/title/.fonts/ 로 받는다(.gitignore).

실행: python3 tools/title/build_title_art.py
"""
import math
import os
import sys
import urllib.request

from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
STRINGS = os.path.join(ROOT, "Assets", "_Project", "Localization", "Resources", "Strings.txt")
OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "Title", "Resources", "TitleArt")
FONT_DIR = os.path.join(os.path.dirname(__file__), ".fonts")
FONT_URL = "https://raw.githubusercontent.com/google/fonts/main/ofl/"
FONTS = {"ko": "jua/Jua-Regular.ttf", "en": "jua/Jua-Regular.ttf",
         "ja": "mplusrounded1c/MPLUSRounded1c-Bold.ttf", "zh": "zcoolkuaile/ZCOOLKuaiLe-Regular.ttf"}
COLUMN = {"ko": 1, "en": 2, "ja": 3, "zh": 4}

W, H = 960, 540   # 설계 화면(타이틀 배경 그림 480×270의 2배). 게임은 배경 그림과 같은 비율로 키워 놓는다.
S = 2             # 그림 배율: 설계 1px = 그림 2px (1080p에서 딱 맞고, 1440p에서도 덜 흐리다)
SS = 2            # 글자를 S×SS배로 그린 뒤 줄여서(슈퍼샘플링) 작은 한자·가나 획이 테에 묻히지 않게 한다

GOLD = (255, 214, 120); GOLD_HI = (255, 244, 200); CREAM = (250, 238, 214); DIM = (196, 182, 214); OUTL = (52, 34, 62)
VOICE = [(244, 168, 170), (150, 214, 184), (150, 186, 236)]  # 합주하는 라비 소리 색: 장미·민트·하늘 (하모니 글자 아랫부분이 물든다)
VOICE_SRC = [(168, 330), (330, 366), (812, 418)]           # 배경 그림 속 사슴 라비 머리, 여우 라비 머리, 오른쪽 덤불(숨은 라비)
LOGO_CY = 122
LOGO_SIZE = {"ko": 84, "en": 64, "ja": 54, "zh": 84}
SUB_SIZE = {"ko": 21, "en": 18, "ja": 15, "zh": 18}
SUB_STROKE = {"ko": 2, "en": 2, "ja": 2, "zh": 2}  # 획이 많은 글자·작은 영문은 테를 얇게

# 오선 리본 곡선(설계 좌표): 목동의 피리 끝(왼쪽 아래)에서 시작해 로고 아래를 지나 오른쪽으로 사라진다.
# 왼쪽 끝은 메뉴 판(x 360~600, y 250~) 왼쪽 위 모서리를 지나지 않게 빨리 올라간다.
P0, P1, P2, P3 = (318, 296), (326, 172), (560, 250), (780, 196)


def font_path(lang):
    rel = FONTS[lang]
    path = os.path.join(FONT_DIR, os.path.basename(rel))
    if not os.path.exists(path):
        os.makedirs(FONT_DIR, exist_ok=True)
        print("글꼴 받는 중:", rel)
        urllib.request.urlretrieve(FONT_URL + rel, path)
    return path


def read_strings():
    table = {}
    with open(STRINGS, encoding="utf-8") as f:
        for line in f:
            if line.startswith("#"):
                continue
            cells = line.rstrip("\n").split("\t")
            if cells and cells[0].startswith("title."):
                table[cells[0]] = cells
    return table


def bez(p0, p1, p2, p3, t):
    u = 1 - t
    return (u ** 3 * p0[0] + 3 * u * u * t * p1[0] + 3 * u * t * t * p2[0] + t ** 3 * p3[0],
            u ** 3 * p0[1] + 3 * u * u * t * p1[1] + 3 * u * t * t * p2[1] + t ** 3 * p3[1])


SAMPLES = [bez(P0, P1, P2, P3, i / 600) for i in range(601)]
ARC = [0.0]
for _i in range(1, len(SAMPLES)):
    ARC.append(ARC[-1] + math.dist(SAMPLES[_i - 1], SAMPLES[_i]))


def at_len(s):
    """곡선 길이 s 지점의 위치와 기울기(도)."""
    s = max(0.0, min(ARC[-1] - 0.01, s))
    lo, hi = 0, len(ARC) - 1
    while hi - lo > 1:
        m = (lo + hi) // 2
        if ARC[m] <= s:
            lo = m
        else:
            hi = m
    (x0, y0), (x1, y1) = SAMPLES[lo], SAMPLES[lo + 1]
    f = (s - ARC[lo]) / max(1e-6, ARC[lo + 1] - ARC[lo])
    return x0 + (x1 - x0) * f, y0 + (y1 - y0) * f, math.degrees(math.atan2(y1 - y0, x1 - x0))


_fonts = {}
def font(path, size):
    if (path, size) not in _fonts:
        _fonts[(path, size)] = ImageFont.truetype(path, size)
    return _fonts[(path, size)]


def glyph(ch, path, size, fill, stroke, rot=0.0, tint=None):
    """글자 하나: 테·그림자·위쪽 달빛 밝기(+아래쪽 소리 색)를 넣고 돌린 그림(그림 배율 S)."""
    k = S * SS
    big = font(path, size * k)
    st = stroke * k
    box = big.getbbox(ch, stroke_width=st)
    pad = 10 * k
    im = Image.new("RGBA", (box[2] - box[0] + pad * 2, box[3] - box[1] + pad * 2))
    d = ImageDraw.Draw(im)
    ox, oy = pad - box[0], pad - box[1]
    d.text((ox + 2 * k, oy + 3 * k), ch, font=big, fill=(30, 18, 40, 140), stroke_width=st, stroke_fill=(30, 18, 40, 140))
    d.text((ox, oy), ch, font=big, fill=fill, stroke_width=st, stroke_fill=OUTL)
    mask = Image.new("L", im.size)
    ImageDraw.Draw(mask).text((ox, oy), ch, font=big, fill=255)
    grad = Image.linear_gradient("L").resize(im.size)
    empty = Image.new("L", im.size)
    hi = Image.new("RGBA", im.size, (255, 255, 255, 0))
    hi.putalpha(Image.composite(grad.point(lambda v: max(0, 90 - v)), empty, mask))
    im = Image.alpha_composite(im, hi)
    if tint:
        tl = Image.new("RGBA", im.size, tint + (0,))
        tl.putalpha(Image.composite(grad.point(lambda v: int(max(0, v - 90) * 0.75)), empty, mask))
        im = Image.alpha_composite(im, tl)
    im = im.resize((max(1, im.width // SS), max(1, im.height // SS)), Image.LANCZOS)
    return im.rotate(rot, resample=Image.BICUBIC, expand=True)


def ribbon_image():
    """오선 세 줄(가운데 줄만 굵게). 시작·끝은 흐려진다. 돌려주는 값: (그림, 설계 좌표 왼쪽 위)."""
    xs = [p[0] for p in SAMPLES]; ys = [p[1] for p in SAMPLES]
    x0, y0 = int(min(xs)) - 10, int(min(ys)) - 10
    x1, y1 = int(max(xs)) + 10, int(max(ys)) + 10
    im = Image.new("RGBA", ((x1 - x0) * S, (y1 - y0) * S))
    d = ImageDraw.Draw(im)
    for k in (-1, 0, 1):
        pts = []
        for i in range(0, 600, 2):
            x, y = SAMPLES[i]
            x2, y2 = SAMPLES[i + 1]
            ang = math.atan2(y2 - y, x2 - x) + math.pi / 2
            off = k * 6 * (0.4 + 0.6 * min(1, i / 120))
            pts.append(((x + math.cos(ang) * off - x0) * S, (y + math.sin(ang) * off - y0) * S, i))
        for (ax, ay, i), (bx, by, _) in zip(pts, pts[1:]):
            fade = min(1, i / 90) * min(1, (600 - i) / 140)
            d.line((ax, ay, bx, by), fill=(255, 232, 190, int(170 * fade)), width=(2 if k == 0 else 1) * S)
    return im, (x0, y0)


def note_image():
    # 음표 하나(설계 크기 28×34). 게임에서 날아가는 음표로 쓴다(합주 음표는 1.5배, 색은 GUI.color로 물들인다 → 흰색으로 그림)
    k = S
    im = Image.new("RGBA", (28 * k, 34 * k)); d = ImageDraw.Draw(im)
    white = (255, 255, 255, 255); out = OUTL + (255,)
    d.ellipse((4 * k, 15 * k, 15 * k, 23 * k), fill=white, outline=out, width=k)
    d.line((14 * k, 18 * k, 14 * k, 4 * k), fill=out, width=4 * k)
    d.line((14 * k, 18 * k, 14 * k, 4 * k), fill=white, width=2 * k)
    d.line((14 * k, 5 * k, 20 * k, 10 * k), fill=white, width=3 * k)
    return im


def dot_image():
    im = Image.new("RGBA", (6 * S, 6 * S)); ImageDraw.Draw(im).ellipse((0, 0, 6 * S - 1, 6 * S - 1), fill=(255, 255, 255, 255))
    return im


def ring_image():
    # 소리가 퍼지는 둥근 물결(반지름 50, 납작 0.7). 게임에서 크기·투명도를 바꿔 쓴다.
    r = 50
    im = Image.new("RGBA", ((2 * r + 4) * S, (int(2 * r * 0.7) + 4) * S)); d = ImageDraw.Draw(im)
    d.ellipse((2 * S, 2 * S, (2 + 2 * r) * S, (2 + 2 * r * 0.7) * S), outline=(255, 255, 255, 255), width=2 * S)
    return im


class Atlas:
    """줄 단위로 그림을 채워 넣는 간단한 아틀라스(최대 너비 2048, 작업 규칙 1번 텍스처 상한)."""
    def __init__(self, width=2048):
        self.width = width; self.items = []; self.x = 2; self.y = 2; self.row = 0

    def add(self, im):
        if self.x + im.width + 2 > self.width:
            self.x = 2; self.y += self.row + 2; self.row = 0
        rect = (self.x, self.y, im.width, im.height)
        self.items.append((im, rect)); self.x += im.width + 2; self.row = max(self.row, im.height)
        return rect

    def build(self):
        h = self.y + self.row + 2
        if h > 2048:
            raise SystemExit("아틀라스가 2048px을 넘었다: 글자 크기나 배율을 줄인다")
        out = Image.new("RGBA", (self.width, h))
        for im, (x, y, w, hh) in self.items:
            out.paste(im, (x, y))
        # 오른쪽 빈 곳을 잘라 용량을 줄인다
        used_w = max(x + w for _, (x, y, w, hh) in self.items) + 2
        return out.crop((0, 0, used_w, h))


def logo_items(lang, front_text, back_text):
    path = font_path(lang)
    f = font(path, LOGO_SIZE[lang])
    pieces = [(p, 1) for p in front_text.split("|") if p] + [(" ", 0)] + [(p, 0) for p in back_text.split("|") if p]
    widths = [f.getlength(p) * (0.45 if p == " " else 1) for p, _ in pieces]
    x = W / 2 - sum(widths) / 2
    out = []
    for k, ((p, front), w) in enumerate(zip(pieces, widths)):
        cx = x + w / 2; x += w
        if p == " ":
            continue
        # 글자마다 물결처럼 높이·기울기를 조금씩 다르게(자장가 가락처럼). 영어는 한 낱말을 조각낸 것이라 덩어리째만 살짝.
        wave = math.sin(k * 1.25 + 0.6) if lang != "en" else (-0.5 if front else 0.5)
        out.append((p, front, cx, LOGO_CY + wave * 6, wave * (2 if len(p) > 1 else 4)))
    return out


def subtitle_items(lang, lead, name, tail):
    """부제 글자들을 리본 위에 얹는다. kind: sub(크림), name(흐림), gold(라비: 흐림→금빛)."""
    path = font_path(lang)
    f = font(path, SUB_SIZE[lang])
    seq = [(ch, "sub") for ch in lead]
    if lead.endswith(","):
        seq.append((" ", "sp"))  # 띄어 쓰는 언어(한국어·영어)만 쉼표 뒤 한 칸
    pre, gold, post = (name.split("|") + ["", "", ""])[:3]
    seq += [(ch, "name") for ch in pre] + [(ch, "gold") for ch in gold] + [(ch, "name") for ch in post]
    seq += [(ch, "sp" if ch == " " else "sub") for ch in tail]
    if lang == "en":
        # 영어는 글자마다 돌리면 글자 사이가 들쭉날쭉해 깨져 보인다 → 낱말 단위로 얹는다
        merged = []
        for ch, kind in seq:
            if merged and ch != " " and merged[-1][0] != " " and merged[-1][1] == kind and ch not in ",":
                merged[-1] = (merged[-1][0] + ch, kind)
            else:
                merged.append((ch, kind))
        seq = merged
    widths = [f.getlength(ch) for ch, _ in seq]
    s = ARC[-1] * 0.5 - sum(widths) / 2
    out = []
    for (ch, kind), w in zip(seq, widths):
        x, y, ang = at_len(s + w / 2); s += w
        if kind == "sp":
            continue
        nx, ny = -math.sin(math.radians(ang)), math.cos(math.radians(ang))
        out.append((ch, kind, x - nx * 13, y - ny * 13, -ang))  # 리본 바로 위
    return out


def build(lang, table):
    col = COLUMN[lang]
    get = lambda key: table[key][col] if col < len(table[key]) and table[key][col] else table[key][2]
    path = font_path(lang)
    atlas = Atlas()
    lines = ["# 자동 생성(tools/title/build_title_art.py). 손으로 고치지 않는다. 좌표는 설계 화면 960×540, 그림 배율 %d" % S,
             "canvas\t%d\t%d\t%d" % (W, H, S)]
    rib, (rx, ry) = ribbon_image()
    r = atlas.add(rib)
    lines.append("ribbon\t%d\t%d\t%d\t%d\t%g\t%g" % (r + (rx, ry)))
    for name, im in (("note", note_image()), ("dot", dot_image()), ("ring", ring_image())):
        r = atlas.add(im)
        lines.append("img\t%s\t%d\t%d\t%d\t%d" % ((name,) + r))
    logos = logo_items(lang, get("title.logo.front"), get("title.logo.back"))
    fi = bi = 0
    for p, front, cx, cy, rot in logos:
        if front:
            r = atlas.add(glyph(p, path, LOGO_SIZE[lang], GOLD, 4, rot))
            lines.append("front\t%d\t%d\t%d\t%d\t%d\t%.1f\t%.1f" % ((fi,) + r + (cx, cy))); fi += 1
        else:
            r = atlas.add(glyph(p, path, LOGO_SIZE[lang], CREAM, 4, rot, tint=VOICE[bi % 3]))
            lines.append("back\t%d\t%d\t%d\t%d\t%d\t%.1f\t%.1f" % ((bi,) + r + (cx, cy))); bi += 1
    subs = subtitle_items(lang, get("title.sub.lead"), get("title.sub.name"), get("title.sub.tail"))
    gold_pts = []
    for i, (ch, kind, x, y, rot) in enumerate(subs):
        colr = CREAM if kind == "sub" else DIM
        r = atlas.add(glyph(ch, path, SUB_SIZE[lang], colr, SUB_STROKE[lang], rot))
        if kind == "gold":
            r2 = atlas.add(glyph(ch, path, SUB_SIZE[lang], GOLD, SUB_STROKE[lang], rot))
            lines.append("sub\t%d\tgold\t%d\t%d\t%d\t%d\t%.1f\t%.1f\t%d\t%d\t%d\t%d" % ((i,) + r + (x, y) + r2))
            gold_pts.append((x, y))
        else:
            lines.append("sub\t%d\t%s\t%d\t%d\t%d\t%d\t%.1f\t%.1f" % ((i, kind) + r + (x, y)))
    fronts = [it for it in logos if it[1]]
    # 금빛 '라비'에서 로고의 '라비'로 음표가 날아가는 길의 처음·끝. 금빛 조각이 없는 언어(영어)는 부제 끝 낱말 앞에서 뜬다.
    if gold_pts:
        sx = sum(p[0] for p in gold_pts) / len(gold_pts); sy = sum(p[1] for p in gold_pts) / len(gold_pts) - 10
    else:
        named = [s for s in subs if s[1] == "name"]
        sx, sy = (named[0][2], named[0][3] - 10) if named else (W / 2, 220)
    dx = (fronts[0][2] + fronts[-1][2]) / 2; dy = fronts[0][3] + 30
    lines.append("curl\t%.1f\t%.1f\t%.1f\t%.1f" % (sx, sy, dx, dy))
    for i, (src, c) in enumerate(zip(VOICE_SRC, VOICE)):
        lines.append("voice\t%d\t%d\t%d\t%d\t%d\t%d" % ((i,) + src + c))
    img = atlas.build()
    os.makedirs(OUT, exist_ok=True)
    img.save(os.path.join(OUT, "atlas_%s.bytes" % lang), format="PNG", optimize=True)
    with open(os.path.join(OUT, "layout_%s.txt" % lang), "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n")
    print(lang, img.size, os.path.getsize(os.path.join(OUT, "atlas_%s.bytes" % lang)) // 1024, "KB")


def main():
    table = read_strings()
    for key in ("title.logo.front", "title.logo.back", "title.sub.lead", "title.sub.name", "title.sub.tail"):
        if key not in table:
            raise SystemExit("번역표에 %s 가 없다" % key)
    for lang in ("ko", "en", "ja", "zh"):
        build(lang, table)


if __name__ == "__main__":
    sys.exit(main())
