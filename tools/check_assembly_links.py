"""역할: Assets/_Project/Scripts 아래 모든 .cs가 맞는 어셈블리(코드 묶음)에 들어가는지 검사한다 (작업 규칙 9번).
왜: 새 기능 폴더에 .asmref(어느 묶음인지 적는 파일)를 빠뜨리면 Unity는 그 코드를 Assembly-CSharp에 넣어 컴파일 오류로 열리지 않는다.
    폴더 이름만 보는 클라우드 컴파일·규칙 테스트는 이걸 못 잡아 모두 통과했다(Journal 폴더, 12-26 안전 모드 창 버그).
규칙: Logic 폴더 = BrambleSong.Logic, Editor 폴더 = BrambleSong.<기능>.Editor, 그 밖 = BrambleSong.Game."""
import json
import os
import sys

ROOT = os.path.join(os.path.dirname(__file__), "..", "Assets", "_Project", "Scripts")


def assembly_of(folder):
    """Unity처럼 가장 가까운 위 폴더의 .asmdef/.asmref를 따른다. 없으면 Assembly-CSharp."""
    folder = os.path.abspath(folder)
    top = os.path.abspath(ROOT)
    while folder.startswith(top):
        for name in sorted(os.listdir(folder)):
            if name.endswith((".asmdef", ".asmref")):
                with open(os.path.join(folder, name), encoding="utf-8-sig") as f:
                    data = json.load(f)
                return data.get("name") or data.get("reference")
        folder = os.path.dirname(folder)
    return "Assembly-CSharp"


problems = []
for dirpath, _, filenames in os.walk(ROOT):
    if not any(n.endswith(".cs") for n in filenames):
        continue
    parts = os.path.relpath(dirpath, ROOT).split(os.sep)
    expected = "BrambleSong." + parts[0] + ".Editor" if "Editor" in parts else "BrambleSong.Logic" if "Logic" in parts else "BrambleSong.Game"
    actual = assembly_of(dirpath)
    if actual != expected:
        problems.append("묶음이 틀림: Scripts/%s 는 %s 여야 하는데 %s (이 폴더에 .asmref를 넣는다)" % ("/".join(parts), expected, actual))

for p in problems:
    print(p)
if not problems:
    print("코드 묶음 검사 통과")
sys.exit(1 if problems else 0)
