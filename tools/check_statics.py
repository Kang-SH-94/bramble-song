#!/usr/bin/env python3
# 역할: 정적 변수(static 필드·자동 속성·이벤트)가 빠른 Play(도메인 다시 읽기 끔)에서 지난 Play 값을 끌고 오지 않게 지켰는지 검사한다.
# 왜: 이 프로젝트는 Enter Play Mode Options(플레이 모드 들어가기 설정)에서 도메인 다시 읽기를 꺼서 정적 값이 Play 사이에 남는다.
#     2026-12-14 테스트에서 Unity 6.7 검사기(UAL0010/UAL0013) 경고가 약 400개 떴고, 남은 정적 값(열린 도감, 밤 색, 지워진 소리 오브젝트)이
#     다음 Play를 깨뜨릴 수 있었다. 검사기는 Unity 안에서만 돌므로 같은 규칙을 여기서 이름으로 검사한다.
# 규칙:
#   1) static 필드·자동 속성·이벤트 줄 바로 위에 [NoAutoStaticsCleanup] 또는 [AutoStaticsCleanup]가 있어야 한다 (const, 함수, 계산 속성은 제외).
#   2) Logic 폴더 밖 파일에서 표시 설명에 "ResetStatics"를 적었으면, 그 파일에 SubsystemRegistration으로 도는 ResetStatics가 있어야 한다.
# 실행: python3 tools/check_statics.py   (어기면 파일:줄과 이유를 보여 주고 1로 끝난다)
import os, re, sys

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Project", "Scripts")
STATIC = re.compile(r"^\s*(?:\[[^\]]*\]\s*)*(?:(?:public|private|internal|protected|new)\s+)*static\s+(?!class\b|void\b)(.*)$")
ATTR = re.compile(r"\[(No)?AutoStaticsCleanup\]")


def is_member(rest):
    """static 뒤 글이 필드·자동 속성·이벤트면 True. 함수·계산 속성·const·using static은 False."""
    head = rest.split("=")[0]
    if "(" in head:  # 함수 (static int Foo(...)) 또는 static 생성자
        return False
    if re.search(r"\{\s*get\s*;", rest):  # 자동 속성 { get; private set; }
        return True
    if "{" in rest:  # 계산 속성 { get { return ...; } }
        return False
    if rest.startswith("readonly "):
        # 읽기 전용은 모음(목록·표)만 본다. 색·숫자 같은 고정 값은 바뀌지 않는다.
        return bool(re.match(r"readonly\s+(System\.Collections\.Generic\.)?(List|Dictionary|HashSet|Queue|Stack)<", rest)) or rest.startswith("readonly PauseState")
    return rest.rstrip().endswith(";") or "=" in rest


def main():
    problems = []
    for dirpath, _, files in os.walk(ROOT):
        for name in files:
            if not name.endswith(".cs"):
                continue
            path = os.path.join(dirpath, name)
            rel = os.path.relpath(path, ROOT)
            if "Tests" in rel.split(os.sep):
                continue
            is_editor = "Editor" in rel.split(os.sep)  # 에디터 코드도 검사기가 표시를 요구한다. 되돌리기(규칙 2)는 Play용 코드만.
            lines = open(path, encoding="utf-8").read().split("\n")
            needs_reset = False
            for i, line in enumerate(lines):
                s = line.strip()
                if s.startswith("//") or "const " in s or s.startswith("using "):
                    continue
                m = STATIC.match(line)
                if not m or not is_member(m.group(1)):
                    continue
                prev = lines[i - 1] if i > 0 else ""
                j = i - 1
                while j >= 0 and lines[j].strip().startswith("//"):
                    j -= 1
                prev = lines[j] if j >= 0 else ""
                if not ATTR.search(prev) and not ATTR.search(line):
                    problems.append(f"{rel}:{i + 1}: 정적 값 위에 [NoAutoStaticsCleanup](+ResetStatics에서 되돌리기)를 붙이세요: {s}")
                elif "ResetStatics" in prev:
                    needs_reset = True
            if needs_reset and not is_editor and "Logic" not in rel.split(os.sep):
                src = "\n".join(lines)
                if not re.search(r"SubsystemRegistration\)\]\s*\n\s*private static void \w+\(\)", src):
                    problems.append(f"{rel}: [NoAutoStaticsCleanup]에 ResetStatics라고 적었는데 SubsystemRegistration으로 도는 ResetStatics가 없어요")
    if problems:
        print("정적 변수 검사 실패 (빠른 Play에서 지난 값이 남을 수 있음):")
        for p in problems:
            print("  " + p)
        sys.exit(1)
    print("정적 변수 검사 통과")


if __name__ == "__main__":
    main()
