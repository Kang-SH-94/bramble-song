"""역할: 결과 창 제목·숫자·라비 이름에 쓰는 둥근 글꼴을 쓰는 글자만 남겨 만든다(타이틀 로고와 같은 글꼴).
결과: Assets/_Project/Localization/Resources/Fonts/RoundFont-ko|ja|zh.ttf (영어는 ko 글꼴). LocFonts.RoundFor가 읽는다.
글꼴(모두 SIL OFL 1.1, licenses/fonts/): 한국어·영어 Jua, 일본어 M PLUS Rounded 1c Bold, 중국어 ZCOOL KuaiLe.
  없으면 google/fonts 저장소에서 tools/title/.fonts/ 로 받는다(.gitignore).
왜 글자를 골라 남기나: 통째로 넣으면 글꼴 하나가 2~3MB다(작업 규칙 1번 용량). 둥근 글꼴은 큰 글(제목·숫자·이름)에만 쓴다.
남기는 글: 번역표에서 20자까지의 짧은 글 모두(제목·이름·곡 버전처럼 여러 줄을 이어 붙이는 글도 빠지지 않게) + ROUND_KEYS에 맞는 긴 줄 + 영문·숫자·기호. 라비 이름을 더하거나 고치면 다시 돌린다(check_fonts.py가 빠진 글자를 잡는다).
실행: python3 tools/fonts/build_round_fonts.py
"""
import os
import re
import urllib.request

from fontTools import subset
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.ttLib import TTFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
STRINGS = os.path.join(ROOT, "Assets", "_Project", "Localization", "Resources", "Strings.txt")
OUT = os.path.join(ROOT, "Assets", "_Project", "Localization", "Resources", "Fonts")
# 글꼴에 실제로 들어간 글자 표. 게임(RoundFontTable)이 이 표로 둥근 글꼴을 쓸지 정하고, check_fonts.py가 글꼴·번역표와 맞는지 본다.
CHARS = os.path.join(OUT, "RoundFontChars.txt")
FONT_DIR = os.path.join(ROOT, "tools", "title", ".fonts")
FONT_URL = "https://raw.githubusercontent.com/google/fonts/main/ofl/"
FONTS = {"ko": "jua/Jua-Regular.ttf", "ja": "mplusrounded1c/MPLUSRounded1c-Bold.ttf", "zh": "zcoolkuaile/ZCOOLKuaiLe-Regular.ttf"}
# 번역표 열 → 글꼴 (영어 2열은 ko 글꼴)
COLUMNS = {"ko": (1, 2), "ja": (3,), "zh": (4,)}
# 둥근 글꼴로 그리는 글의 키 (VisitResultWindow·TameResultWindow·BandResultWindow·MorningReportWindow·GladeGui·RhythmText). check_fonts.py도 같은 표를 쓴다.
ROUND_KEYS = re.compile(r"^(visit\.result\.title|result\.title|result\.title_fierce|band\.result\.title|band\.result\.title_stopped|village\.report\.morning|journal\.title|quest\.[a-z]+\.title|monster\.[a-z0-9_]+\.name|band\.song\.[a-z]+|dev\.(bandtest|songtest)\.menu|dev\.bandtest\.(start|song|difficulty|keys|speed|helpers)|dev\.songtest\.instrument|band\.(change|recent)|band\.guide\.(step_song|step_play|step1|mods|get|keys|speed)|find\.(song|labi)\.title|find\.song\.pick|find\.labi\.(put|move|off)|find\.sing\.(play|mood)|find\.best|welcome\.pick\.(title|go)|band\.judge\.[a-z]+|band\.hud\.(combo|harmony|ready)|calm\.combo_label|calm\.harmony|calm\.press_start|calm\.j\.(perfect|good|stray|miss)|calm\.g\.(wrong|interrupt|free|hold_done|hold_broken|get_ready|your_turn|motif|clean)|calm\.g\.(part|phrase)\.[a-z]+|calm\.taste\.[0-9]+)$")
# 둥근 글꼴로 그릴 수 있는 짧은 글의 길이. 제목·이름·버튼은 모두 이 안이다. 키 목록만 믿으면 새 화면의 글이 빠진다("· 중국"만 얇던 버그).
SHORT = 20
EXTRA = "".join(chr(c) for c in range(32, 127)) + "×·…"


def round_text(code, keys=ROUND_KEYS, extra=EXTRA, short=0):
    """번역표에서 그 언어 글꼴에 남길 글자. short가 0보다 크면 그 길이까지의 글은 키와 상관없이 모두 넣는다."""
    chars = set(extra)
    with open(STRINGS, encoding="utf-8") as f:
        for line in f:
            if line.startswith("#"):
                continue
            cells = line.rstrip("\n").split("\t")
            if not cells:
                continue
            named = keys.match(cells[0]) is not None
            for col in COLUMNS[code] + (2,):  # 빈 칸은 영어로 보인다
                if col < len(cells) and (named or 0 < len(cells[col]) <= short):
                    chars.update(cells[col])
    return "".join(sorted(chars))


def font_path(code, fonts=FONTS):
    path = os.path.join(FONT_DIR, os.path.basename(fonts[code]))
    if not os.path.exists(path):
        os.makedirs(FONT_DIR, exist_ok=True)
        urllib.request.urlretrieve(FONT_URL + fonts[code], path)
    return path


def add_dots(font):
    """가운뎃점(·)과 말줄임(…)이 없는 글꼴(Jua)에 마침표 모양으로 만들어 넣는다. 없으면 "폭풍 추격 · 중국어"처럼 점 하나 때문에 이름 전체가 본문 글꼴이 된다."""
    cmap = font.getBestCmap()
    glyf, hmtx = font["glyf"], font["hmtx"]
    dot = cmap[ord(".")]
    width, lsb = hmtx[dot]
    box = glyf[dot]
    middle = (glyf[cmap[ord("x")]].yMax - box.yMax - box.yMin) // 2
    for ch, name, spots in (("·", "dotmiddle", [(0, middle)]), ("…", "dots3", [(0, 0), (width, 0), (2 * width, 0)])):
        if ord(ch) in cmap:
            continue
        pen = TTGlyphPen(font.getGlyphSet())
        for dx, dy in spots:
            pen.addComponent(dot, (1, 0, 0, 1, dx, dy))
        font.setGlyphOrder(font.getGlyphOrder() + [name])
        glyf[name] = pen.glyph()
        hmtx[name] = (width * len(spots), lsb)
        for table in font["cmap"].tables:
            if table.isUnicode():
                table.cmap[ord(ch)] = name


def build(fonts, keys, extra, name, short=0):
    """fonts의 글꼴마다 번역표 keys 줄의 글자만 남겨 name-<언어>.ttf로 쓴다(build_title_fonts.py도 쓴다)."""
    lines = []
    for code in fonts:
        text = round_text(code, keys, extra, short)
        font = TTFont(font_path(code, fonts))
        if short:
            add_dots(font)
        have = font.getBestCmap()
        lines.append("\t".join([code, "".join(c for c in text if c != " " and ord(c) in have), "".join(c for c in text if c != " " and ord(c) not in have)]))
        opts = subset.Options()
        opts.layout_features = ["kern", "liga"]
        opts.name_IDs = ["*"]
        opts.notdef_outline = True
        sub = subset.Subsetter(opts)
        sub.populate(text=text)
        sub.subset(font)
        out = os.path.join(OUT, "%s-%s.ttf" % (name, code))
        font.save(out)
        print("%s: 글자 %d개, %d KB" % (out, len(text), os.path.getsize(out) // 1024))
    return lines


if __name__ == "__main__":
    with open(CHARS, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(build(FONTS, ROUND_KEYS, EXTRA, "RoundFont", SHORT)) + "\n")
