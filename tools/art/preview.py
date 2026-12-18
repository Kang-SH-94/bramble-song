"""역할: 그림 원본(Assets/_Project/Art/Source/*.txt)을 Unity 없이 PNG로 그려 디자인 시안을 만든다.
- 서식지·마을 장면: 480x270 실제 크기 배치를 3배로 키우고 한국어 이름표를 단다.
- 괴물·목동: 대기·걷기 프레임 표와 걷기 움직이는 GIF.
쓰는 법: python3 tools/art/preview.py <출력 폴더>   (한글 글꼴: 나눔 글꼴이 있으면 쓴다)"""
import glob, os, random, sys
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "_Project", "Art", "Source")
SCALE = 3
BW, BH = 480, 270


def hexcol(h):
    h = h.lstrip("#")
    v = [int(h[i:i + 2], 16) for i in range(0, len(h), 2)]
    return tuple(v + [255] * (4 - len(v)))


def load():
    pal = {}
    for line in open(os.path.join(ROOT, "palette.txt"), encoding="utf-8"):
        line = line.split("# ")[0].strip() if not line.startswith("#") else ""
        if line:
            k, v = line.split()
            pal[k] = hexcol(v)
    sprites = {}
    for path in sorted(glob.glob(os.path.join(ROOT, "**", "*.txt"), recursive=True)):
        if path.endswith("palette.txt"):
            continue
        cmap, cur, lines = {}, None, open(path, encoding="utf-8").read().split("\n")
        i = 0
        while i < len(lines):
            raw = lines[i].strip(); i += 1
            if not raw or raw.startswith("#"):
                continue
            p = raw.split()
            if p[0] == "colors":
                for kv in p[1:]:
                    cmap[kv[0]] = pal[kv[2:]]
            elif p[0] == "sprite":
                cur = dict(name=p[1], frames=[], pivot=None, fps={}, variant=None)
                sprites[p[1]] = cur
            elif p[0] == "size":
                cur["w"], cur["h"] = int(p[1]), int(p[2])
            elif p[0] == "pivot":
                cur["pivot"] = (int(p[1]), int(p[2]))
            elif p[0] == "fps":
                cur["fps"] = {p[j]: float(p[j + 1]) for j in range(1, len(p) - 1, 2)}
            elif p[0] == "variant":
                cur["variant"] = {kv[0]: pal[kv[2:]] for kv in p[1:]}
            elif p[0] == "frame":
                rows = [lines[i + k].strip() for k in range(cur["h"])]; i += cur["h"]
                cur["frames"].append((p[1] if len(p) > 1 else "-", rows, dict(cmap)))
    out = {}
    for s in sprites.values():
        s["pivot"] = s["pivot"] or (s["w"] // 2, 0)
        for variant in (False, True):
            if variant and not s["variant"]:
                continue
            name = s["name"] + (".variant" if variant else "")
            count = {}
            for anim, rows, cm in s["frames"]:
                if variant:
                    cm = dict(cm); cm.update(s["variant"])
                im = Image.new("RGBA", (s["w"], s["h"]), (0, 0, 0, 0))
                for y, r in enumerate(rows):
                    for x, c in enumerate(r):
                        if c != ".":
                            im.putpixel((x, y), cm[c])
                n = count.get(anim, 0); count[anim] = n + 1
                key = name if anim == "-" else f"{name}.{anim}.{n}"
                out[key] = (im, s["pivot"])
    return out, sprites


def font(size):
    for f in ("/usr/share/fonts/truetype/nanum/NanumSquareRoundB.ttf", "/usr/share/fonts/truetype/nanum/NanumGothicBold.ttf"):
        if os.path.exists(f):
            return ImageFont.truetype(f, size)
    return ImageFont.load_default()


class Scene:
    """기준 해상도 바탕에 그림을 피벗 기준으로 놓고, y가 낮은(화면 아래) 것이 앞에 오게 그린다."""

    def __init__(self, art):
        self.art, self.items, self.labels = art, [], []
        self.base = Image.new("RGBA", (BW, BH), (0, 0, 0, 255))

    def tiles(self, key, alts, seed):
        r = random.Random(seed)
        # 바닥 무늬는 고르게 뿌리지 않고 덩어리로 모은다 (작업 규칙 10번)
        centers = [(r.randrange(BW // 16 + 1), r.randrange(BH // 16 + 1), r.choice(alts)) for _ in range(9)] if alts else []
        for ty in range(BH // 16 + 1):
            for tx in range(BW // 16 + 1):
                k = key
                for cx, cy, a in centers:
                    if (tx - cx) ** 2 + (ty - cy) ** 2 <= r.choice((1, 2, 4)):
                        k = a
                self.base.alpha_composite(self.art[k][0], (tx * 16, ty * 16))

    def decal(self, key, x, y):  # 땅에 붙은 납작한 것(물웅덩이): 항상 맨 뒤
        im, (px, py) = self.art[key]
        self.base.alpha_composite(im, (x - px, y - (im.height - py)))

    def put(self, key, x, y, label=None, shadow=None, flip=False):
        self.items.append((y, key, x, flip, shadow))
        if label:
            self.labels.append((x, y - self.art[key][0].height - 3, label))

    def render(self):
        im = self.base.copy()
        for y, key, x, flip, shadow in sorted(self.items, key=lambda t: t[0]):
            if shadow:
                s, (sx, sy) = self.art[shadow]
                im.alpha_composite(s, (x - sx, y - (s.height - sy)))
            spr, (px, py) = self.art[key]
            if flip:
                spr = spr.transpose(Image.FLIP_LEFT_RIGHT); px = spr.width - px
            im.alpha_composite(spr, (x - px, y - (spr.height - py)))
        big = im.resize((BW * SCALE, BH * SCALE), Image.NEAREST)
        d = ImageDraw.Draw(big); f = font(20)
        for x, y, t in self.labels:
            w = d.textlength(t, font=f)
            bx, by = x * SCALE - w / 2 - 6, y * SCALE - 30
            d.rounded_rectangle((bx, by, bx + w + 12, by + 28), 6, fill=(30, 26, 32, 200))
            d.text((bx + 6, by + 3), t, font=f, fill=(241, 234, 214))
        return big


NAMES = dict(mouse="솜털쥐", fox="가시여우", bird="바람참새", bear="꿀곰", toad="버섯두꺼비", bat="동굴박쥐",
             turtle="이끼거북", deer="반딧불사슴", wolf="그림자늑대", boar="성난 멧돼지", snake="가시뱀", player="목동")
HABITAT = {  # 이름, 사는 괴물(시안용 배치)
    "glade": ("숲속 빈터", ["mouse", "fox", "bird", "boar"]),
    "spring": ("샘가", ["bird", "bear", "deer"]),
    "swamp": ("늪", ["toad", "turtle", "snake"]),
    "cave": ("동굴 입구", ["bat", "wolf", "boar"]),
}
SHADOW = dict(mouse="shadow.s", bird="shadow.s", bat="shadow.s", toad="shadow.m", fox="shadow.m", snake="shadow.m",
              turtle="shadow.m", wolf="shadow.l", boar="shadow.l", bear="shadow.l", deer="shadow.l", player="shadow.m")


def habitat_scene(art, hid):
    name, mons = HABITAT[hid]
    s = Scene(art); r = random.Random(hash(hid) % 1000)
    alts = [k for k in art if k.startswith(f"habitat.{hid}.ground.alt")]
    s.tiles(f"habitat.{hid}.ground", alts, 7)
    pre = f"habitat.{hid}."
    if hid in ("spring", "swamp"):
        s.decal(pre + "pond", 250, 150)
    if hid == "swamp":
        s.decal(pre + "mud", 90, 200); s.decal(pre + "mud", 380, 230)
    # 맵 경계: 두세 겹으로 겹친 나무(동굴은 바위 더미) 줄. 반듯한 벽 대신 들쭉날쭉하게 막는다
    for row, base_y in enumerate((22, 38, 52)):
        x = -10 + row * 9
        while x < BW + 20:
            s.put(pre + "tree", x, base_y + r.randrange(-4, 8)); x += r.randrange(20, 30)
    for y in range(80, BH - 20, 26):
        s.put(pre + "tree", r.randrange(-6, 10), y + r.randrange(-6, 6))
        s.put(pre + "tree", BW - r.randrange(-6, 10), y + r.randrange(-6, 6))
    if hid == "cave":
        s.put(pre + "mouth", 240, 74, "동굴 안으로")
    # 숨는 덤불 4곳 (시험판 자리를 화면 비율에 맞춤)
    bushes = [(110, 112), (372, 100), (336, 212), (128, 222)]
    for i, (bx, by) in enumerate(bushes):
        s.put(pre + ("bush.rustle.0" if i == 0 else "bush"), bx, by, "숨은 덤불(흔들림)" if i == 0 else None)
    rocks = [(62, 172), (418, 168), (206, 96)]
    for (rx, ry) in rocks:
        s.put(pre + ("boulder" if hid == "cave" and rx < 100 else "rock"), rx, ry, shadow="shadow.m")
    # 장식은 나무·바위·덤불 둘레에 덩어리로 모으고, 길과 빈터는 비워 둔다
    deco = [k for k in ("grass", "flowers", "reed") if pre + k in art]
    anchors = bushes + rocks + [(40, 80), (440, 80), (60, 250), (420, 255)]
    for ax, ay in anchors:
        for k in range(r.randrange(2, 5)):
            dx, dy = r.choice((-1, 1)) * r.randrange(12, 26), r.randrange(-6, 10)
            if abs(ax + dx - 240) < 34 and ay + dy > 200:
                continue  # 출구 길은 비워 둔다(보호 구역)
            s.put(pre + r.choice(deco), ax + dx, ay + dy)
    if pre + "log" in art:
        s.put(pre + "log", 420, 120); s.put(pre + "log", 60, 120)
    s.put(pre + "exit", 240, 268, "나가는 길")
    spots = [(170, 150), (300, 120), (380, 245), (210, 240)]
    for i, m in enumerate(mons):
        x, y = spots[i % len(spots)]
        s.put(f"monster.{m}.idle.0", x, y, NAMES[m], SHADOW[m], flip=(i % 2 == 1))
    s.put("player.idle.0", 260, 236, "목동", "shadow.m")
    big = s.render()
    d = ImageDraw.Draw(big)
    d.rounded_rectangle((16, 16, 320, 64), 8, fill=(30, 26, 32, 220))
    d.text((30, 22), f"{name} · 실제 크기 ×3", font=font(26), fill=(240, 163, 60))
    return big


def village_scene(art):
    s = Scene(art); r = random.Random(3)
    s.tiles("village.ground", [], 1)
    for tx in range(BW // 16 + 1):
        s.base.alpha_composite(art["habitat.glade.ground"][0] if "habitat.glade.ground" in art else art["village.ground"][0], (tx * 16, 176))
    for ty in range(0, 11):
        s.base.alpha_composite(art["habitat.glade.ground"][0] if "habitat.glade.ground" in art else art["village.ground"][0], (224, ty * 16))
    x = -6
    while x < BW + 20:
        s.put("village.tree", x, 30 + r.randrange(0, 10)); x += r.randrange(26, 38)
    s.put("building.cabin", 240, 150, "오두막")
    s.put("building.ranch.lv1", 100, 160, "목장 1레벨")
    s.put("building.workshop.lv1", 380, 162, "악기 공방 1레벨")
    s.put("building.plot", 130, 258, "빈 터(부화장 지을 자리)")
    s.put("building.nursery.lv1", 380, 262, "부화장 1레벨")
    for fx in range(20, 80, 16):
        s.put("village.fence", fx, 250)
    for (bx, by) in [(190, 110), (300, 120), (40, 230), (450, 220)]:
        s.put("village.bush", bx, by)
    s.put("player.idle.0", 240, 200, "목동", "shadow.m")
    s.put("monster.mouse.idle.0", 80, 185, "솜털쥐", "shadow.s")
    s.put("monster.bear.walk.0", 160, 196, "꿀곰", "shadow.l", True)
    big = s.render()
    d = ImageDraw.Draw(big)
    d.rounded_rectangle((16, 16, 300, 64), 8, fill=(30, 26, 32, 220))
    d.text((30, 22), "마을 · 실제 크기 ×3", font=font(26), fill=(240, 163, 60))
    return big


def frame_sheet(art, sprites, title, rows, scale=5, bg=(74, 110, 70, 255)):
    """rows: [(이름표, 그림 이름)] → 대기 2장 | 걷기 4장 | 변종 대기."""
    f, fs = font(22), font(16)
    cell = []
    for label, name in rows:
        idle = [art[f"{name}.idle.{i}"][0] for i in range(2)]
        walk = [art[f"{name}.walk.{i}"][0] for i in range(4)]
        var = [art[f"{name}.variant.idle.0"][0]] if f"{name}.variant.idle.0" in art else []
        cell.append((label, idle, walk, var))
    mw = max(i.width for _, a, b, c in cell for i in a + b + c) * scale + 16
    mh = max(i.height for _, a, b, c in cell for i in a + b + c) * scale + 16
    W = 180 + mw * 7 + 40; H = 70 + len(cell) * (mh + 10)
    out = Image.new("RGBA", (W, H), (34, 30, 36, 255)); d = ImageDraw.Draw(out)
    d.text((20, 14), title, font=font(28), fill=(240, 163, 60))
    for j, t in enumerate(["대기 1", "대기 2", "걷기 1", "걷기 2", "걷기 3", "걷기 4", "변종"]):
        d.text((180 + j * mw + 10, 50), t, font=fs, fill=(200, 200, 190))
    y = 72
    for label, idle, walk, var in cell:
        d.text((20, y + mh / 2 - 12), label, font=f, fill=(241, 234, 214))
        for j, im in enumerate(idle + walk + var):
            x0 = 180 + j * mw
            d.rectangle((x0, y, x0 + mw - 6, y + mh), fill=bg)
            big = im.resize((im.width * scale, im.height * scale), Image.NEAREST)
            # 발밑을 칸 아래에 맞춰 놓는다(그림자 포함)
            sh = art["shadow.m"][0]; shb = sh.resize((sh.width * scale, sh.height * scale), Image.NEAREST)
            out.alpha_composite(shb, (int(x0 + (mw - 6 - shb.width) / 2), y + mh - 8 - shb.height // 2 - scale))
            out.alpha_composite(big, (int(x0 + (mw - 6 - big.width) / 2), y + mh - 8 - big.height))
        y += mh + 10
    return out


def walk_gif(art, names, path, scale=4):
    frames = []
    ims = [[art[f"{n}.walk.{i}"][0] for i in range(4)] for n in names]
    W = sum(a[0].width for a in ims) * scale + 20 * (len(names) + 1)
    H = max(a[0].height for a in ims) * scale + 40
    for i in range(8):
        out = Image.new("RGBA", (W, H), (74, 110, 70, 255)); x = 20
        for a in ims:
            im = a[i % 4]; big = im.resize((im.width * scale, im.height * scale), Image.NEAREST)
            out.alpha_composite(big, (x, H - 20 - big.height)); x += big.width + 20
        frames.append(out.convert("P", palette=Image.ADAPTIVE))
    frames[0].save(path, save_all=True, append_images=frames[1:], duration=125, loop=0, disposal=2)


def props_sheet(art, title, keys, scale=4):
    f = font(16)
    ims = [(k, art[k][0]) for k in keys]
    W = 1500; x, y, rowh = 20, 70, 0
    places = []
    for k, im in ims:
        w, h = im.width * scale, im.height * scale
        if x + w > W - 20:
            x, y, rowh = 20, y + rowh + 40, 0
        places.append((k, im, x, y)); x += max(w, 120) + 20; rowh = max(rowh, h)
    out = Image.new("RGBA", (W, y + rowh + 50), (34, 30, 36, 255)); d = ImageDraw.Draw(out)
    d.text((20, 14), title, font=font(28), fill=(240, 163, 60))
    for k, im, x, y0 in places:
        big = im.resize((im.width * scale, im.height * scale), Image.NEAREST)
        out.alpha_composite(big, (x, y0 + rowh_of(places, y0, scale) - big.height))
        d.text((x, y0 + rowh_of(places, y0, scale) + 6), k.replace("habitat.", "").replace("building.", ""), font=f, fill=(200, 200, 190))
    return out


def rowh_of(places, y0, scale):
    return max(im.height * scale for _, im, _, y in places if y == y0)


def ambient(time, weather, habitat):
    """AmbientLightRules.For와 같은 값(시안용)."""
    a = {"morning": [1.0, .95, .85, .95], "day": [1, 1, 1, 1], "evening": [1.0, .80, .72, .82], "night": [.58, .68, .95, .55]}[time]
    if weather == "rain":
        a[0] *= .88; a[1] *= .92; a[3] *= .85
    elif weather == "fog":
        a = [a[0] * .8 + .18, a[1] * .8 + .18, a[2] * .8 + .2, a[3] * .9]
    if habitat == "spring":
        a[2] = min(1, a[2] * 1.05)
    elif habitat == "swamp":
        a[0] *= .92; a[2] *= .9; a[3] *= .92
    elif habitat == "cave":
        a[0] *= .9; a[1] *= .88; a[3] *= .8
    a = [min(1, max(0, v)) for v in a[:3]] + [max(.38, a[3])]
    return [v * a[3] for v in a[:3]]


def tint(im, rgb):
    r, g, b = im.convert("RGB").split()
    return Image.merge("RGB", [ch.point(lambda v, k=k: int(v * k)) for ch, k in zip((r, g, b), rgb)])


def weather_layer(art, kind, seed=1):
    lay = Image.new("RGBA", (BW, BH), (0, 0, 0, 0)); r = random.Random(seed)
    if kind == "rain":
        for _ in range(70):
            lay.alpha_composite(art["fx.rain"][0], (r.randrange(BW), r.randrange(BH)))
        for _ in range(20):
            lay.alpha_composite(art["fx.splash"][0], (r.randrange(BW), r.randrange(60, BH)))
    elif kind == "fog":
        for _ in range(7):
            lay.alpha_composite(art["fx.fog"][0], (r.randrange(-40, BW), r.randrange(40, BH - 20)))
    return lay


def times_sheet(art):
    names = [("morning", "아침"), ("day", "낮"), ("evening", "저녁"), ("night", "밤")]
    out = Image.new("RGB", (BW * 2 * 2 + 30, BH * 2 * 2 + 30), (34, 30, 36)); d = ImageDraw.Draw(out)
    base = habitat_scene(art, "glade").resize((BW * 2, BH * 2), Image.NEAREST)
    for i, (k, label) in enumerate(names):
        im = tint(base, ambient(k, "sun", "glade"))
        x, y = 10 + (i % 2) * (BW * 2 + 10), 10 + (i // 2) * (BH * 2 + 10)
        out.paste(im, (x, y)); d.rounded_rectangle((x + 8, y + BH * 2 - 44, x + 160, y + BH * 2 - 8), 6, fill=(30, 26, 32))
        d.text((x + 18, y + BH * 2 - 40), "숲속 빈터 · " + label, font=font(20), fill=(240, 163, 60))
    return out


def weather_sheet(art):
    out = Image.new("RGB", (BW * 2 * 2 + 30, BH * 2 + 20), (34, 30, 36)); d = ImageDraw.Draw(out)
    for i, (hid, w, t, label) in enumerate([("swamp", "rain", "day", "늪 · 비 · 낮"), ("cave", "fog", "evening", "동굴 입구 · 안개 · 저녁")]):
        s = habitat_scene(art, hid).resize((BW, BH), Image.NEAREST).convert("RGBA")
        s.alpha_composite(weather_layer(art, w))
        im = tint(s.resize((BW * 2, BH * 2), Image.NEAREST), ambient(t, w, hid))
        x = 10 + i * (BW * 2 + 10); out.paste(im, (x, 10))
        d.rounded_rectangle((x + 8, BH * 2 - 34, x + 280, BH * 2 + 2), 6, fill=(30, 26, 32))
        d.text((x + 18, BH * 2 - 30), label, font=font(20), fill=(240, 163, 60))
    return out


def main(outdir):
    os.makedirs(outdir, exist_ok=True)
    art, sprites = load()
    for hid in HABITAT:
        habitat_scene(art, hid).convert("RGB").save(os.path.join(outdir, f"scene-{hid}.png"))
    village_scene(art).convert("RGB").save(os.path.join(outdir, "scene-village.png"))
    mons = ["mouse", "fox", "bird", "bear", "toad", "bat", "turtle", "deer", "wolf", "boar", "snake"]
    frame_sheet(art, sprites, "괴물과 목동: 대기·걷기 프레임 (5배)", [("목동", "player")] + [(NAMES[m], f"monster.{m}") for m in mons]) \
        .convert("RGB").save(os.path.join(outdir, "frames-monsters.png"))
    walk_gif(art, ["player"] + [f"monster.{m}" for m in mons[:6]], os.path.join(outdir, "walk-1.gif"))
    walk_gif(art, [f"monster.{m}" for m in mons[6:]], os.path.join(outdir, "walk-2.gif"))
    keys = [k for k in art if k.startswith("building.")]
    props_sheet(art, "마을 건물: 레벨 1~3, 빈 터, 오두막 (4배)", sorted(keys)).convert("RGB").save(os.path.join(outdir, "buildings.png"))
    keys = [k for k in art if k.startswith(("material.", "village.", "shadow."))]
    props_sheet(art, "재료·마을 소품·그림자 (4배)", keys).convert("RGB").save(os.path.join(outdir, "village-props.png"))
    for hid in HABITAT:
        keys = [k for k in art if k.startswith(f"habitat.{hid}.")]
        props_sheet(art, f"{HABITAT[hid][0]} 타일과 소품 (4배)", keys).convert("RGB").save(os.path.join(outdir, f"props-{hid}.png"))
    times_sheet(art).save(os.path.join(outdir, "light-times.png"))
    weather_sheet(art).save(os.path.join(outdir, "light-weather.png"))
    print("시안 저장:", outdir)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "art-preview")
