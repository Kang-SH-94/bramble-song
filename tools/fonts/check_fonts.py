"""역할: 번역표(Strings.txt)와 노래 가사(SongLyrics.txt)의 모든 글자가 그 언어 글꼴에 들어 있는지 검사한다 (자동 검사에서 돈다, 작업 규칙 6번).
없으면 빠진 글자를 찍고 실패한다. 고치는 법: python3 tools/fonts/build_fonts.py 를 다시 돌려 글꼴을 새로 만든다."""
import os
import sys

from fontTools.ttLib import TTFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
RES = os.path.join(ROOT, "Assets", "_Project", "Localization", "Resources")
# 열 번호(번역표) -> 그 글을 그리는 글꼴. 영어(2)는 한국어 글꼴로 그린다 (LocFonts.cs와 같은 규칙).
COLUMN_FONT = {1: "ko", 2: "ko", 3: "ja", 4: "zh"}

cmaps = {}
for code in set(COLUMN_FONT.values()):
    path = os.path.join(RES, "Fonts", "BodyFont-%s.ttf" % code)
    cmaps[code] = set(TTFont(path).getBestCmap())

missing = {}
with open(os.path.join(RES, "Strings.txt"), encoding="utf-8") as f:
    for line in f:
        if line.startswith("#"):
            continue
        cells = line.rstrip("\n").split("\t")
        for col, code in COLUMN_FONT.items():
            if col >= len(cells):
                continue
            text = cells[col].replace("\\n", "")
            for ch in text:
                if ord(ch) not in cmaps[code]:
                    missing.setdefault(code, set()).add(ch)
            # 비어 있는 칸은 영어로 보이므로 영어 글자도 그 글꼴에 있어야 한다
            if not text.strip() and len(cells) > 2:
                for ch in cells[2]:
                    if ord(ch) not in cmaps[code]:
                        missing.setdefault(code, set()).add(ch)

# 노래 가사(SongLyrics.txt): 시각 다음 칸이 한국어·영어·일본어·중국어 차례라 번역표와 열 번호가 같다.
with open(os.path.join(RES, "SongLyrics.txt"), encoding="utf-8") as f:
    for line in f:
        if line[0] in "#@\n":
            continue
        cells = line.rstrip("\n").split("\t")
        for col, code in COLUMN_FONT.items():
            missing.setdefault(code, set()).update(ch for ch in cells[col] if ord(ch) not in cmaps[code])
missing = {code: chars for code, chars in missing.items() if chars}

for code, chars in missing.items():
    print("%s 글꼴에 없는 글자: %s" % (code, "".join(sorted(chars))))
if missing:
    print("python3 tools/fonts/build_fonts.py 를 다시 돌려 주세요")

# 둥근 글꼴(결과 창 제목·숫자·라비 이름·리듬 화면의 판정과 콤보): 번역표에서 그 키의 글자가 글자 표(RoundFontChars.txt)와 글꼴에 있는지.
# 원래 글꼴에 없는 글자(예: 중국어 鸮)는 표의 셋째 칸에 적혀 있고, 게임이 그 글 전체를 본문 글꼴로 그리므로 괜찮다.
# 표에 아예 없는 글자는 글꼴을 다시 만들지 않은 것이라 실패로 본다(자동 검사에는 원래 글꼴이 없어 표로 본다).
sys.path.insert(0, os.path.dirname(__file__))
import build_round_fonts as rnd  # noqa: E402
round_missing = {}
with open(rnd.CHARS, encoding="utf-8") as f:
    table = {cells[0]: cells[1:] for cells in (line.rstrip("\n").split("\t") for line in f)}
for code in rnd.FONTS:
    made = set(TTFont(os.path.join(RES, "Fonts", "RoundFont-%s.ttf" % code)).getBestCmap())
    listed, absent = table[code]
    gone = {ch for ch in rnd.round_text(code, short=rnd.SHORT) if ch != " " and ch not in listed and ch not in absent}
    gone |= {ch for ch in listed if ord(ch) not in made}  # 표에는 있는데 글꼴에 없으면 그 글자만 다른 글꼴로 나온다
    if gone:
        round_missing[code] = gone
for code, chars in round_missing.items():
    print("둥근 글꼴 %s에 없는 글자: %s (python3 tools/fonts/build_round_fonts.py 를 다시 돌려 주세요)" % (code, "".join(sorted(chars))))

# 메인 화면 메뉴 글꼴(명조): 메뉴 글자가 다 들어 있는지. 원래 글꼴에 모두 있는 글자라 빠지면 다시 만들지 않은 것이다.
import build_title_fonts as ttl  # noqa: E402
title_missing = {}
for code in ttl.FONTS:
    made = set(TTFont(os.path.join(RES, "Fonts", "TitleFont-%s.ttf" % code)).getBestCmap())
    gone = [ch for ch in rnd.round_text(code, ttl.KEYS, " ") if ord(ch) not in made]
    if gone:
        title_missing[code] = gone
        print("메인 화면 글꼴 %s에 없는 글자: %s (python3 tools/fonts/build_title_fonts.py 를 다시 돌려 주세요)" % (code, "".join(gone)))

# 등급 도장(RankStampRules.cs): 표에 적은 값이 지금 둥근 글꼴의 대문자·"-" 높이와 맞는지. 어긋나면 등급이 도장 가운데에서 벗어난다.
import re  # noqa: E402
from fontTools.pens.boundsPen import BoundsPen  # noqa: E402
with open(os.path.join(ROOT, "Assets", "_Project", "Scripts", "Core", "Logic", "RankStampRules.cs"), encoding="utf-8") as f:
    stamp = {m[0]: float(m[1]) for m in re.findall(r"((?:Letter|Dash)(?:Ko|Ja|Zh)) = (-?[0-9.]+)f", f.read())}
stamp_bad = False
for code in rnd.FONTS:
    font = TTFont(os.path.join(RES, "Fonts", "RoundFont-%s.ttf" % code))
    glyphs, cmap, em = font.getGlyphSet(), font.getBestCmap(), font["head"].unitsPerEm
    line_mid = (font["hhea"].ascent + font["hhea"].descent) / 2
    for kind, chars in (("Letter", "SABC"), ("Dash", "-")):
        want = stamp[kind + code.capitalize()]
        for ch in chars:
            pen = BoundsPen(glyphs)
            glyphs[cmap[ord(ch)]].draw(pen)
            real = ((pen.bounds[1] + pen.bounds[3]) / 2 - line_mid) / em
            if abs(real - want) > 0.0125:  # 글자 크기 40에서 반 칸
                stamp_bad = True
                print("등급 도장 %s '%s': 표 %.4f, 글꼴 %.4f (RankStampRules.cs를 고쳐 주세요)" % (code, ch, want, real))
sys.exit(1 if (missing or title_missing or round_missing or stamp_bad) else 0)
