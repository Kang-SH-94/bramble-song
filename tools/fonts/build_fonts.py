"""역할: 4개 언어 본문 글꼴을 받아 게임에 필요한 글자만 남긴 작은 글꼴 파일을 만든다.
글꼴(모두 SIL OFL 1.1, licenses/fonts/): 한국어·영어 Gowun Dodum, 일본어 M PLUS Rounded 1c Medium, 중국어 Noto Sans SC.
쓰는 법: pip install fonttools && python3 tools/fonts/build_fonts.py
결과: Assets/_Project/Localization/Resources/Fonts/BodyFont-<ko|ja|zh>.ttf (새 글자가 번역표에 들어오면 다시 돌린다).

왜 픽셀 글꼴에서 바꿨나: 창이 수채 종이·나무 그림으로 바뀌어(화면 전체 개편) 네모난 픽셀 글이 종이 위에서 따로 놀았다.
왜 글자를 줄이나: 원본은 언어마다 3~18MB라 설치 용량이 커진다 (작업 규칙 1번 용량).
자주 쓰는 글자(한글 KS X 1001 2350자, 일본 JIS 1수준 한자, 중국 GB2312 1급 한자) + 번역표의 모든 글자만 남긴다.
번역표에 글꼴에 없는 글자가 들어오면 tools/fonts/check_fonts.py(자동 검사)가 실패해서 다시 돌리라고 알린다.

왜 줄 높이를 고쳐 쓰나: 세 글꼴의 줄 높이가 서로 달라(글자 크기의 1.45~1.49배) 같은 칸에서 일본어 한자만 위아래가 잘렸다.
세 글꼴 모두 글자 크기 12에 한 줄 16(예전 픽셀 글꼴과 같음)이 되게 맞춘다. 글자 그림은 그 안에 다 들어간다(아래 검사)."""
import os
import urllib.request

from fontTools.subset import Options as SubsetOptions, Subsetter
from fontTools.ttLib import TTFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_DIR = os.path.join(ROOT, "Assets", "_Project", "Localization", "Resources", "Fonts")
TABLE = os.path.join(ROOT, "Assets", "_Project", "Localization", "Resources", "Strings.txt")
CACHE = os.path.join(ROOT, "Temp", "font-source")  # Temp는 .gitignore 안이다
FONT_URL = "https://raw.githubusercontent.com/google/fonts/main/ofl/"

# 언어 코드 -> (글꼴 파일, 번역표 열 번호, 키우기). 고운돋움은 글자가 작고 좁아 5% 키워도 예전 글 너비를 넘지 않는다.
LANGS = {
    "ko": ("gowundodum/GowunDodum-Regular.ttf", 1, 1.05),
    "ja": ("mplusrounded1c/MPLUSRounded1c-Medium.ttf", 3, 0.97),
    "zh": ("notosanssc/NotoSansSC%5Bwght%5D.ttf", 4, 1.0),
}
ENGLISH_COLUMN = 2  # 영어 글은 모든 글꼴에 들어간다 (빈 칸은 영어로 보이므로)
LINE_ASCENT, LINE_DESCENT = 1.043, 0.29  # 글자 크기에 대한 비율. 더하면 16/12

BASE_RANGES = [(0x20, 0x7E), (0xA0, 0xFF), (0x2000, 0x206F), (0x2190, 0x21FF), (0x2460, 0x24FF),
               (0x25A0, 0x25FF), (0x2600, 0x26FF), (0x3000, 0x303F), (0xFF00, 0xFFEF)]


def common_chars(lang):
    chars = set()
    for lo, hi in BASE_RANGES:
        chars.update(range(lo, hi + 1))
    if lang == "ko":
        chars.update(range(0x3130, 0x3190))  # 한글 낱자
        chars.update(c for c in range(0xAC00, 0xD7A4) if ks_x_1001(chr(c)))
    elif lang == "ja":
        chars.update(range(0x3040, 0x3100))  # 히라가나·가타카나
        chars.update(c for c in range(0x4E00, 0xA000) if jis_level1(chr(c)))
    elif lang == "zh":
        chars.update(c for c in range(0x4E00, 0xA000) if gb2312_level1(chr(c)))
    return chars


def ks_x_1001(ch):
    # 파이썬 euc_kr은 2350자 밖의 한글도 8바이트 조합으로 바꿔 주므로, 2바이트로 바뀌는 글자만 센다
    try:
        return len(ch.encode("euc_kr")) == 2
    except UnicodeEncodeError:
        return False


def jis_level1(ch):
    try:
        b = ch.encode("euc_jp")
    except UnicodeEncodeError:
        return False
    return len(b) == 2 and 0xB0 <= b[0] <= 0xCF


def gb2312_level1(ch):
    try:
        b = ch.encode("gb2312")
    except UnicodeEncodeError:
        return False
    return len(b) == 2 and 0xB0 <= b[0] <= 0xD7


def table_chars(column):
    chars = set()
    with open(TABLE, encoding="utf-8") as f:
        for line in f:
            if line.startswith("#"):
                continue
            cells = line.rstrip("\n").split("\t")
            for col in (column, ENGLISH_COLUMN):
                if col < len(cells):
                    chars.update(ord(c) for c in cells[col])
    # 노래 가사(SongLyrics.txt)도 같은 열 번호라 함께 담는다. 안 담으면 다시 만든 글꼴에서 가사 글자가 빠진다.
    with open(os.path.join(os.path.dirname(TABLE), "SongLyrics.txt"), encoding="utf-8") as f:
        for line in f:
            if line[0] not in "#@\n":
                cells = line.rstrip("\n").split("\t")
                chars.update(ord(c) for c in cells[column] + cells[ENGLISH_COLUMN])
    return chars


def source(lang):
    name = LANGS[lang][0]
    path = os.path.join(CACHE, name.split("/")[-1].replace("%5B", "[").replace("%5D", "]"))
    if not os.path.exists(path):
        os.makedirs(CACHE, exist_ok=True)
        urllib.request.urlretrieve(FONT_URL + name, path)
    return path


def build(lang):
    _, column, grow = LANGS[lang]
    font = TTFont(source(lang))
    if "fvar" in font:  # 굵기를 바꿀 수 있는 글꼴은 보통 굵기로 굳힌다 (Unity는 굵기 축을 모른다)
        from fontTools.varLib.instancer import instantiateVariableFont
        font = instantiateVariableFont(font, {"wght": 450})
    options = SubsetOptions()
    options.name_IDs = ["*"]      # 라이선스 문구를 지우지 않는다 (OFL 조건)
    options.notdef_outline = True
    options.layout_features = ["kern", "liga"]
    options.hinting = False       # 힌팅은 용량만 크고 부드러운 글꼴에는 쓰이지 않는다
    subsetter = Subsetter(options)
    subsetter.populate(unicodes=common_chars(lang) | table_chars(column))
    subsetter.subset(font)
    # 키우기: 한 글자 크기의 기준 칸(em)을 줄이면 같은 글자 크기에서 그만큼 크게 그려진다.
    upem = int(round(font["head"].unitsPerEm / grow))
    font["head"].unitsPerEm = upem
    up, down = int(round(LINE_ASCENT * upem)), int(round(LINE_DESCENT * upem))
    hhea, os2 = font["hhea"], font["OS/2"]
    hhea.ascent, hhea.descent, hhea.lineGap = up, -down, 0
    os2.sTypoAscender, os2.sTypoDescender, os2.sTypoLineGap = up, -down, 0
    os2.usWinAscent, os2.usWinDescent = up, down
    for record in font["name"].names:
        if record.nameID in (1, 4, 16):
            record.string = "Bramble Body " + lang
    os.makedirs(OUT_DIR, exist_ok=True)
    out = os.path.join(OUT_DIR, "BodyFont-%s.ttf" % lang)
    font.save(out)
    # 번역표 글자의 그림이 한 줄 높이 밖으로 나가지 않는지 본다 (밖이면 위아래가 잘려 보인다).
    font = TTFont(out)
    cmap, glyf = font.getBestCmap(), font["glyf"]
    cut = [chr(c) for c in table_chars(column) if c in cmap and glyf[cmap[c]].numberOfContours
           and (glyf[cmap[c]].yMax > up or glyf[cmap[c]].yMin < -down)]
    print(out, os.path.getsize(out) // 1024, "KB,", len(cmap), "글자, 한 줄 밖으로 나간 글자:", "".join(cut) or "없음")


if __name__ == "__main__":
    for code in LANGS:
        build(code)
