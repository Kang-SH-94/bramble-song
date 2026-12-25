"""역할: 테스터용 기능(시험용 키, 테스트 메뉴, 시험 함수)이 모두 "테스터 버전" 스위치(TesterMode)에 묶였는지 검사한다.
왜: 스위치 밖에 두면 출시판에 시험용 키가 남는다. 하나씩 늘 때마다 눈으로 찾지 않게 한다.
규칙(Assets/_Project/Scripts, Editor 폴더 제외):
  1. 개발 빌드(DEBUG, isDebugBuild)로 나누지 않는다. 출시판을 개발 빌드로 만들어 볼 때 따라 들어간다. #if UNITY_EDITOR || LABI_TESTER만 쓴다.
  2. F1~F12 키, ...ForTest 함수, TesterRules, 시험용 글(번역 키 dev.·village.dev., "[시험]")은 그 #if 안에만 둔다.
  3. F키를 읽는 파일은 TesterMode.On도 본다(에디터 메뉴로 껐을 때도 안 눌리게).
  4. 프로젝트 설정에는 LABI_TESTER를 넣지 않는다(모든 빌드에 켜진다)."""
import os
import re
import sys

BASE = os.path.join(os.path.dirname(__file__), "..")
ROOT = os.path.join(BASE, "Assets", "_Project", "Scripts")
SWITCH = "UNITY_EDITOR || LABI_TESTER"
F_KEY = re.compile(r"\bf(?:[1-9]|1[0-2])Key\b|\bKey(?:Code)?\.F(?:[1-9]|1[0-2])\b|<Keyboard>/f(?:[1-9]|1[0-2])\b", re.I)
TESTER_ONLY = [
    (F_KEY, "F키"),
    (re.compile(r"\b\w+ForTest\b"), "시험 함수(...ForTest)"),
    (re.compile(r"\bTesterRules\b"), "TesterRules"),
    (re.compile(r'"(?:village\.)?dev\.'), "시험용 번역 키"),
    (re.compile(r'"\[(?:시험|개발용)\]'), "시험용 글"),
]
DEBUG_SPLIT = re.compile(r'^\s*#\s*(?:el)?if\b.*\bDEBUG\b|Conditional\("DEBUG"\)|\bisDebugBuild\b')


def problems_in(lines):
    """줄마다 켜진 #if 묶음을 따라가며 스위치 밖의 테스터용 코드를 찾는다."""
    found, stack, has_f_key = [], [], False
    for number, raw in enumerate(lines, 1):
        line = raw.strip()
        if DEBUG_SPLIT.search(raw):
            found.append((number, "개발 빌드(DEBUG)로 나눴다. #if " + SWITCH + "를 쓴다"))
        if line.startswith("#"):
            directive = line[1:].split("//")[0].strip()
            if directive.startswith("if"):
                condition = directive[2:].strip()
                if "LABI_TESTER" in condition and condition != SWITCH:
                    found.append((number, "조건은 정확히 #if " + SWITCH))
                stack.append(condition == SWITCH)
            elif directive.startswith(("else", "elif")) and stack:
                stack[-1] = False
            elif directive.startswith("endif") and stack:
                stack.pop()
            continue
        code = re.sub(r"(^|\s)//.*$", "", raw)
        for pattern, what in TESTER_ONLY:
            if pattern.search(code):
                has_f_key = has_f_key or pattern is F_KEY
                if not any(stack):
                    found.append((number, what + "가 #if " + SWITCH + " 밖에 있다"))
    if has_f_key and not any("TesterMode.On" in x for x in lines):
        found.append((1, "F키를 읽는데 TesterMode.On을 보지 않는다"))
    return found


def self_check():
    """검사 자체가 잡아야 할 것을 잡는지 본다(고치다 헐거워지면 조용히 통과하지 않게)."""
    bad = [["#if UNITY_EDITOR || DEBUG", "#endif"], ["if (k.f5Key.wasPressedThisFrame) {}"], ["X.OpenAllForTest(save);"],
           ["#if " + SWITCH, "#else", 'Loc.Get("dev.a");', "#endif"], ["#if " + SWITCH, "k.f5Key;", "#endif"]]
    good = [["#if " + SWITCH + " // 까닭", "if (!TesterMode.On || k.f5Key.x) {}", "#if UNITY_EDITOR", 'Loc.Get("dev.a");', "#endif", "#endif"], ["// F5와 StepForTest 설명"]]
    assert all(problems_in(x) for x in bad) and not any(problems_in(x) for x in good), "check_tester_switch.py가 고장 났다"


self_check()
failures = []
for folder, _, names in os.walk(ROOT):
    if "Editor" in os.path.relpath(folder, ROOT).split(os.sep):
        continue
    for name in sorted(names):
        if name.endswith(".cs"):
            path = os.path.join(folder, name)
            with open(path, encoding="utf-8-sig") as f:
                for number, why in problems_in(f.read().splitlines()):
                    failures.append("%s:%d %s" % (os.path.relpath(path, BASE), number, why))
with open(os.path.join(BASE, "ProjectSettings", "ProjectSettings.asset"), encoding="utf-8") as f:
    if "LABI_TESTER" in f.read():
        failures.append("ProjectSettings.asset에 LABI_TESTER가 있다. 출시 빌드에도 테스터용 기능이 들어간다")

if failures:
    print("테스터 버전 스위치(TesterMode)에 안 묶인 곳:")
    print("\n".join("  " + x for x in failures))
    sys.exit(1)
print("테스터 버전 스위치 검사 통과")
