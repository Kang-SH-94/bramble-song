"""역할: 4개 언어 픽셀 글꼴(Fusion Pixel Font 12px, OFL)을 받아 게임에 필요한 글자만 남긴 작은 글꼴 파일을 만든다.
쓰는 법: pip install fonttools brotli && python3 tools/fonts/build_fonts.py
결과: Assets/_Project/Localization/Resources/Fonts/BrambleFont-<ko|ja|zh>.otf (새 글자가 번역표에 들어오면 다시 돌린다).

왜 글자를 줄이나: 원본은 언어마다 약 5MB(글자 3만 6천 개)라 설치 용량이 커진다 (작업 규칙 1번 용량).
자주 쓰는 글자(한글 KS X 1001 2350자, 일본 JIS 1수준 한자, 중국 GB2312 1급 한자) + 번역표의 모든 글자만 남긴다.
번역표에 글꼴에 없는 글자가 들어오면 tools/fonts/check_fonts.py(자동 검사)가 실패해서 다시 돌리라고 알린다.

원본을 Unity 안이 아니라 여기서 만드는 이유: 원본은 웹용 조각 파일(woff2)로만 받을 수 있어 합치기가 필요하고,
Unity는 그 일을 못 한다. 그래서 만든 글꼴 파일은 git에 올린다 (원본 그림처럼 취급)."""
import glob
import hashlib
import io
import os
import sys
import tarfile
import urllib.request

from fontTools.merge import Merger, Options as MergeOptions
from fontTools.subset import Options as SubsetOptions, Subsetter
from fontTools.ttLib import TTFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_DIR = os.path.join(ROOT, "Assets", "_Project", "Localization", "Resources", "Fonts")
TABLE = os.path.join(ROOT, "Assets", "_Project", "Localization", "Resources", "Strings.txt")
CACHE = os.path.join(ROOT, "Temp", "font-source")  # Temp는 .gitignore 안이다

# Fusion Pixel Font 2026.08.11을 언어별 woff2 조각으로 나눠 올린 npm 꾸러미 (원본 GitHub 릴리스와 같은 글꼴)
PACKAGE_URL = "https://registry.npmjs.org/@vp-tw/cjk-web-fonts-fusion-pixel-font/-/cjk-web-fonts-fusion-pixel-font-0.0.1.tgz"
PACKAGE_SHA256 = "c2885fce7dc43614fdf3d7b0987acaec7109a6316520d0005fda9a3097e84741"  # 받은 파일이 바뀌었으면 멈춘다
SOURCE_DIR = "package/dist/12px/proportional"

# 언어 코드 -> (원본 조각 폴더, 번역표 열 번호)
LANGS = {"ko": ("ko", 1), "ja": ("ja", 3), "zh": ("zh_hans", 4)}
ENGLISH_COLUMN = 2  # 영어 글은 모든 글꼴에 들어간다 (빈 칸은 영어로 보이므로)

BASE_RANGES = [(0x20, 0x7E), (0xA0, 0xFF), (0x2000, 0x206F), (0x2190, 0x21FF), (0x2460, 0x24FF),
               (0x25A0, 0x25FF), (0x2600, 0x26FF), (0x3000, 0x303F), (0xFF00, 0xFFEF)]


def download():
    os.makedirs(CACHE, exist_ok=True)
    marker = os.path.join(CACHE, SOURCE_DIR)
    if os.path.isdir(marker):
        return marker
    data = urllib.request.urlopen(PACKAGE_URL).read()
    digest = hashlib.sha256(data).hexdigest()
    print("받은 꾸러미 sha256:", digest)
    if PACKAGE_SHA256 and digest != PACKAGE_SHA256:
        sys.exit("꾸러미 내용이 예상과 다름")
    with tarfile.open(fileobj=io.BytesIO(data)) as tar:
        tar.extractall(CACHE, filter="data")
    return marker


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
    return chars


def build(lang, source_root):
    folder, column = LANGS[lang]
    pieces = sorted(glob.glob(os.path.join(source_root, folder, "*.woff2")))
    tmp = []
    for i, path in enumerate(pieces):
        font = TTFont(path)
        font.flavor = None
        p = os.path.join(CACHE, "%s_%03d.otf" % (lang, i))
        font.save(p)
        tmp.append(p)
    merged = Merger(options=MergeOptions(drop_tables=["vhea", "vmtx"])).merge(tmp)
    wanted = common_chars(lang) | table_chars(column)
    options = SubsetOptions()
    options.name_IDs = ["*"]      # 글꼴 이름·라이선스 문구를 지우지 않는다 (OFL 조건)
    options.notdef_outline = True
    options.layout_features = ["kern", "liga"]
    subsetter = Subsetter(options)
    subsetter.populate(unicodes=wanted)
    subsetter.subset(merged)
    os.makedirs(OUT_DIR, exist_ok=True)
    out = os.path.join(OUT_DIR, "BrambleFont-%s.otf" % lang)
    merged.save(out)
    print(out, os.path.getsize(out), "bytes,", len(merged.getBestCmap()), "글자")


if __name__ == "__main__":
    src = download()
    for code in LANGS:
        build(code, src)
