"""역할: 높이가 정해진 글 칸(한 줄·두 줄)에 네 언어 글이 줄바꿈까지 해서 다 들어가는지 검사한다.
작업 규칙 10번 UI(글자가 잘리면 안 된다)와 2번(길이가 바뀌는 글은 높이를 재서 놓는다)을 자동으로 지킨다.

- 가장 좁은 화면 기준: 세계 그림 영역 960×540 논리 픽셀(1920×1080을 배율 2로).
- 글자 크기: Hud.Style(size)는 12px 글꼴의 정수배로 맞춘다. 배율 2에서 size 11~14는 12px, 24는 24px.
- 줄 높이: 글꼴(ascent+descent)으로 계산한다(12px 글꼴 = 16px 한 줄).
- 줄바꿈: 띄어쓰기에서 나누고, 칸보다 긴 낱말(일본어·중국어처럼 띄어쓰기가 없는 글 포함)은 글자 단위로 나눈다.
- 높이를 CalcHeight로 재서 놓는 칸(결과창 설명, 도감 줄, 서식지 알림)은 여기 넣지 않는다.
칸 크기는 화면 코드(Scripts/Calming, Scripts/Habitat, Scripts/Village)의 값에서 왔다. 칸을 바꾸면 아래 표도 고친다.
자동 검사(font-check)에서 돈다."""
import os
import re
import sys

from fontTools.ttLib import TTFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
RES = os.path.join(ROOT, "Assets", "_Project", "Localization", "Resources")
COLUMN_FONT = {1: "ko", 2: "ko", 3: "ja", 4: "zh"}
LANG_NAME = {1: "ko", 2: "en", 3: "ja", 4: "zh"}
SCALE = 2  # 가장 좁은 화면의 UI 배율

VIEW_W = 960

# (키 정규식, 칸 너비(논리 픽셀), 줄 수, Hud.Style 크기, 화면 위치 설명)
RULES = [
    (r"calm\.probe\.title", 600 - 20, 1, 12, "CalmHud.DrawProbe 제목"),
    (r"calm\.probe\.(not_owned|no_reaction|try)", 186 - 12, 1, 11, "CalmHud.DrawProbe 악기 칸"),
    (r"calm\.probe\.help", 600 - 20, 1, 11, "CalmHud.DrawProbe 아래 도움말"),
    # 달래기 창: 노트 길 양옆 세로 칸(SideWidth 196, 안쪽 176). 도움말 칸은 안쪽 높이 48 = 세 줄.
    (r"calm\.(calm|alert)", 176, 1, 11, "CalmHud 오른쪽 칸 가로 막대 이름"),
    (r"calm\.countin", 176, 3, 11, "CalmHud 오른쪽 아래 도움말 칸(준비 박 안내)"),
    (r"calm\.help", 176, 3, 11, "CalmHud 오른쪽 아래 도움말 칸"),
    (r"calm\.ready_help", 176, 3, 11, "CalmHud 오른쪽 아래 도움말 칸(시작 전)"),
    (r"calm\.press_start", 38 * 4, 2, 12, "CalmHud 빈 노트 길 가운데 시작 안내"),
    (r"calm\.harmony", 176, 1, 11, "CalmHud 오른쪽 칸 어울림 줄"),
    (r"calm\.combo", 176, 1, 18, "CalmHud 오른쪽 칸 콤보(큰 글자)"),
    (r"mood\.[a-z]+", 176, 1, 11, "CalmHud 왼쪽 칸 기분"),
    (r"mood\.[a-z]+\.how", 176, 2, 11, "CalmHud 왼쪽 칸 연주법"),
    (r"instrument\.[a-z]+\.name", 176, 1, 12, "CalmHud 왼쪽 칸 악기(굵게)"),
    (r"calm\.j\..*", 160, 1, 14, "CalmHud 판정 글"),
    (r"calm\.press_start", 38 * 4, 2, 12, "CalmHud 시작 전 노트 길 안 안내"),
    (r"calm\.note\..*", 38 - 2, 1, 11, "CalmHud 노트 길 아래 음 이름"),
    (r"habitat\.alert", 200, 1, 11, "HabitatScreen 경계 막대 이름"),
    (r"habitat\.tired", 120, 1, 11, "HabitatScreen 지친 괴물 머리 위"),
    (r"habitat\.(glade|spring|swamp|cave)\.name", 230 - 16, 1, 12, "HabitatScreen 왼쪽 위 서식지 이름"),
    (r"habitat\.(glade|spring|swamp|cave)\.desc", (VIEW_W - 40) // 2 - 20, 2, 11, "MapScreen 서식지 카드 설명"),
    (r"map\.title", VIEW_W - 32, 1, 14, "MapScreen 맨 위 줄"),
    (r"map\.day_over", 360, 1, 12, "MapScreen 하루 끝 창"),
    (r"map\.slot", VIEW_W - 32, 1, 11, "MapScreen 시간대 안내"),
    (r"map\.report$", 360, 1, 12, "MapScreen 하루 마침 제목"),
    (r"map\.report_income", 360 - 28, 2, 11, "MapScreen 하루 마침 수입"),
    (r"map\.visit\.title", 380, 1, 12, "MapScreen 다녀온 결과 제목"),
    (r"result\.(title|title_fierce)", 380, 1, 14, "CalmHud 결과창 제목(+반짝이)"),
    (r"monster\.[a-z]+\.ability", 570, 4, 11, "DexPanel 능력 글(큰 초상 176 오른쪽)"),
    (r"monster\.[a-z]+\.name", 150 - 4 - 16, 1, 11, "DexPanel 목록 줄(★ 표시 포함)"),
    (r"village\.toast\..*", VIEW_W - 20 - 24, 1, 12, "VillageScreen 위쪽 알림"),
    (r"neighbor\..*", 240, 3, 11, "VillageScreen 이웃 말풍선"),
    (r"village\.report\.none(_hatched)?", 260, 4, 11, "MorningReportWindow 재료 없는 날 글"),
    (r"village\.report\.gifts_why", 272, 2, 11, "MorningReportWindow 까닭 글"),
    (r"village\.report\.(?!none|gifts_why).*", VIEW_W - 20 - 24, 1, 12, "VillageScreen 아침 소식 알림"),
]

# 여러 글을 이어 붙이는 줄: 칸마다 그 언어에서 가장 긴 값을 넣어 본다.
# (조각 목록, 칸 너비, 줄 수, 크기, 위치[, 자리표시 값]). 조각은 키 정규식 또는 '=글자'(그대로 붙임).
COMPOSITES = [
    ([r"time\.[a-z]+", "= · ", r"weather\.[a-z]+", "= · ", r"habitat\.companions"], 230 - 16, 1, 11, "HabitatScreen 왼쪽 위 둘째 줄", "3"),
    # 마을 건물·공방 창의 이유 줄(재료가 어디서 나오는지). 가장 좁은 이유 줄 464, 자리표시는 가장 긴 재료·서식지 이름으로 잰다.
    # 의뢰 게시판 목표 글: 괴물·재료 이름 자리에 가장 긴 이름을 넣어 잰다(굵은 글자 몫으로 칸을 조금 좁힌다).
    ([r"milestone\.[a-z_]+"], 395 - 30, 1, 11, "수집 기록 이름(굵은 글자 몫)", "11"),
    ([r"request\.(deliver|show|feed|happy)"], 378 - 30, 1, 11, "의뢰 게시판 목표 글", "Windsparrow"),
    # 공방 악보 탭: 곡 효과 줄(카드 572 - 버튼 몫 없음, 한 줄).
    ([r"song\.[a-z]+\.effect"], 572, 1, 11, "공방 악보 카드 효과 줄", ""),
    ([r"village\.song\.sequence"], 572, 1, 11, "공방 악보 부는 순서", "Space Space Space"),
    ([r"village\.serenade\.done"], 576, 1, 11, "목장 저녁 연주 결과 줄", "Flute"),
    ([r"village\.peddler\.(egg|bundle)$"], 428 - 20, 1, 11, "장터 물건 이름(굵은 글자 몫)", "Windsparrow"),
    ([r"village\.reason\.material_where"], 464, 1, 11, "마을 창 이유 줄(재료 나오는 곳)", "Spring · Cave Mouth"),
    ([r"village\.reason\.material_fierce"], 464, 1, 11, "마을 창 이유 줄(송곳니)", "Fang"),
    ([r"map\.(normal|danger)", "= · ", r"map\.fierce"], (VIEW_W - 40) // 2 - 20, 1, 11, "MapScreen 카드 위험 줄", "Raging Boar, Shadewolf"),
    # 카드 제목 줄: 왼쪽 "1. 서식지 이름" + 오른쪽 "재료: 돌 · 갈대". 둘이 겹치지 않게 사이 띄움(=    )까지 넣어 잰다.
    (["=1. ", r"habitat\.[a-z]+\.name", "=    ", r"map\.materials"], (VIEW_W - 40) // 2 - 20, 1, 12, "MapScreen 카드 제목 줄", "Stone · Moss"),
]

# 자리표시({0})는 그 자리에 올 수 있는 가장 긴 값으로 본다: 이름 6글자 정도.
PLACEHOLDER = "가나다라마바"


def main():
    fonts = {}
    for code in set(COLUMN_FONT.values()):
        f = TTFont(os.path.join(RES, "Fonts", "BodyFont-%s.ttf" % code))
        hhea = f["hhea"]
        fonts[code] = (f.getBestCmap(), f["hmtx"], f["head"].unitsPerEm, hhea.ascent - hhea.descent + hhea.lineGap)

    def glyph_px(size):
        steps = max(1, int(round(size * SCALE / 12.0)))
        return steps * 12.0 / SCALE  # 논리 픽셀

    def width(text, code, px):
        cmap, hmtx, upem, _ = fonts[code]
        total = 0
        for ch in text:
            g = cmap.get(ord(ch))
            total += hmtx[g][0] if g else upem
        return total * px / upem

    def line_count(text, code, px, box_w):
        lines = 0
        for para in text.split("\n"):
            lines += 1
            cur = 0.0
            space = width(" ", code, px)
            for word in para.split(" "):
                w = width(word, code, px)
                need = w if cur == 0 else cur + space + w
                if need <= box_w:
                    cur = need
                    continue
                if cur > 0:
                    lines += 1
                    cur = 0.0
                if w <= box_w:
                    cur = w
                    continue
                # 칸보다 긴 낱말은 글자 단위로 나눈다
                for ch in word:
                    cw = width(ch, code, px)
                    if cur + cw > box_w:
                        lines += 1
                        cur = 0.0
                    cur += cw
        return lines

    rules = [(re.compile(p + r"$"), w, n, size, where) for p, w, n, size, where in RULES]
    problems = []
    table = {}

    def cell_text(cells, col):
        return cells[col] if col < len(cells) and cells[col] else (cells[2] if len(cells) > 2 else "")

    with open(os.path.join(RES, "Strings.txt"), encoding="utf-8") as f:
        for line in f:
            if line.startswith("#") or line.startswith("key\t"):
                continue
            cells = line.rstrip("\n").split("\t")
            if len(cells) < 2:
                continue
            key = cells[0]
            table[key] = cells
            rule = next((r for r in rules if r[0].match(key)), None)
            if rule is None:
                continue
            _, box_w, max_lines, size, where = rule
            px = glyph_px(size)
            for col in (1, 2, 3, 4):
                text = cells[col] if col < len(cells) and cells[col] else (cells[2] if len(cells) > 2 else "")
                sample = re.sub(r"\{\d+(:[^}]*)?\}", PLACEHOLDER, text.replace("\\n", "\n"))
                code = COLUMN_FONT[col]
                n = line_count(sample, code, px, box_w)
                if n > max_lines:
                    problems.append("%s (%s): %d줄 > %d줄, 너비 %d  [%s]  %s" % (key, LANG_NAME[col], n, max_lines, box_w, where, text))
    for comp in COMPOSITES:
        parts, box_w, max_lines, size, where = comp[:5]
        fill = comp[5] if len(comp) > 5 else PLACEHOLDER
        px = glyph_px(size)
        for col in (1, 2, 3, 4):
            code = COLUMN_FONT[col]
            joined = ""
            for part in parts:
                if part.startswith("="):
                    joined += part[1:]
                    continue
                rx = re.compile(part + r"$")
                cands = [re.sub(r"\{\d+(:[^}]*)?\}", fill, cell_text(row, col)) for k, row in table.items() if rx.match(k)]
                joined += max(cands, key=lambda t: width(t, code, px)) if cands else ""
            n = line_count(joined, code, px, box_w)
            if n > max_lines:
                problems.append("[%s] (%s): %d줄 > %d줄, 너비 %d  %s" % (where, LANG_NAME[col], n, max_lines, box_w, joined))
    for p in problems:
        print("칸에 안 들어가는 글:", p)
    if not problems:
        print("글 칸 검사 통과")
    sys.exit(1 if problems else 0)


if __name__ == "__main__":
    main()
