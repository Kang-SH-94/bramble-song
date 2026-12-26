"""역할: 결과 창 제목·숫자·라비 이름에 쓰는 둥근 글꼴을 쓰는 글자만 남겨 만든다(타이틀 로고와 같은 글꼴).
결과: Assets/_Project/Localization/Resources/Fonts/RoundFont-ko|ja|zh.ttf (영어는 ko 글꼴). LocFonts.RoundFor가 읽는다.
글꼴(모두 SIL OFL 1.1, licenses/fonts/): 한국어·영어 Jua, 일본어 M PLUS Rounded 1c Bold, 중국어 ZCOOL KuaiLe.
  없으면 google/fonts 저장소에서 tools/title/.fonts/ 로 받는다(.gitignore).
왜 글자를 골라 남기나: 통째로 넣으면 글꼴 하나가 2~3MB다(작업 규칙 1번 용량). 둥근 글꼴은 큰 글(제목·숫자·이름)에만 쓴다.
남기는 글: 번역표에서 ROUND_KEYS에 맞는 줄 + 숫자와 기호. 라비 이름을 더하거나 고치면 다시 돌린다(check_fonts.py가 빠진 글자를 잡는다).
실행: python3 tools/fonts/build_round_fonts.py
"""
import os
import re
import urllib.request

from fontTools import subset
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
ROUND_KEYS = re.compile(r"^(visit\.result\.title|result\.title|result\.title_fierce|band\.result\.title|band\.result\.title_stopped|village\.report\.morning|journal\.title|quest\.[a-z]+\.title|monster\.[a-z0-9_]+\.name|band\.song\.[a-z]+|dev\.(bandtest|songtest)\.menu|dev\.bandtest\.(start|song|difficulty|keys|speed|helpers)|dev\.songtest\.instrument|band\.(change|recent)|band\.guide\.(step_song|step_play|step1|mods|get)|find\.(song|labi)\.title|find\.song\.pick|find\.labi\.(put|move|off)|find\.sing\.(play|mood)|find\.best|band\.judge\.[a-z]+|band\.hud\.(combo|harmony|ready)|calm\.combo_label|calm\.harmony|calm\.press_start|calm\.j\.(perfect|good|stray|miss)|calm\.g\.(wrong|interrupt|free|hold_done|hold_broken|get_ready|your_turn|motif|clean)|calm\.g\.(part|phrase)\.[a-z]+|calm\.taste\.[0-9]+)$")
EXTRA = "+0123456789! SABC,-?×%.·"


def round_text(code, keys=ROUND_KEYS, extra=EXTRA):
    chars = set(extra)
    with open(STRINGS, encoding="utf-8") as f:
        for line in f:
            if line.startswith("#"):
                continue
            cells = line.rstrip("\n").split("\t")
            if not cells or not keys.match(cells[0]):
                continue
            for col in COLUMNS[code]:
                if col < len(cells):
                    chars.update(cells[col])
            if len(cells) > 2:
                chars.update(cells[2])  # 빈 칸은 영어로 보인다
    return "".join(sorted(chars))


def font_path(code, fonts=FONTS):
    path = os.path.join(FONT_DIR, os.path.basename(fonts[code]))
    if not os.path.exists(path):
        os.makedirs(FONT_DIR, exist_ok=True)
        urllib.request.urlretrieve(FONT_URL + fonts[code], path)
    return path


def build(fonts, keys, extra, name):
    """fonts의 글꼴마다 번역표 keys 줄의 글자만 남겨 name-<언어>.ttf로 쓴다(build_title_fonts.py도 쓴다)."""
    lines = []
    for code in fonts:
        text = round_text(code, keys, extra)
        font = TTFont(font_path(code, fonts))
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
        f.write("\n".join(build(FONTS, ROUND_KEYS, EXTRA, "RoundFont")) + "\n")
