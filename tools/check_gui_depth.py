#!/usr/bin/env python3
# 역할: 모든 OnGUI 함수가 맨 앞에서(return보다 먼저) GUI.depth = GuiOrder.X; 로 그리기 순서를 정하는지 검사한다.
# 왜: Unity는 Layout(배치) 이벤트 때 GUI.depth로 OnGUI 순서를 정한다. Repaint 때만 정하면 순서가 섞여
#     세계 화면(LowResView)이 마을 HUD·튜토리얼 안내를 덮어 아무 안내도 안 보였다. 같은 버그가 다시 생기지 않게 막는다.
# 실행: python3 tools/check_gui_depth.py   (어기면 파일과 이유를 보여 주고 1로 끝난다)
import os, re, sys

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Project", "Scripts")
HEAD = re.compile(r"void\s+OnGUI\s*\(\s*\)\s*\{")


def body_head(src, start):
    """OnGUI 여는 괄호 뒤부터 첫 GUI.depth 또는 첫 return까지를 본다."""
    rest = src[start:]
    depth = re.search(r"GUI\.depth\s*=\s*([^;]+);", rest)
    ret = re.search(r"\breturn\b", rest)
    end = re.search(r"\n\s{8}\}", rest)  # 함수 끝 (네임스페이스+클래스 들여쓰기 8칸)
    return depth, ret, end


def main():
    problems = []
    for dirpath, _, files in os.walk(ROOT):
        for name in files:
            if not name.endswith(".cs"):
                continue
            path = os.path.join(dirpath, name)
            src = open(path, encoding="utf-8").read()
            for m in HEAD.finditer(src):
                depth, ret, end = body_head(src, m.end())
                rel = os.path.relpath(path, os.path.join(ROOT, "..", "..", ".."))
                limit = end.start() if end else len(src)
                if depth is None or depth.start() > limit:
                    problems.append("%s: OnGUI에 GUI.depth가 없다" % rel)
                elif ret is not None and ret.start() < depth.start():
                    problems.append("%s: GUI.depth를 return 뒤에서 정한다 (맨 앞으로 옮긴다)" % rel)
                elif not depth.group(1).strip().startswith("GuiOrder."):
                    problems.append("%s: GUI.depth에 숫자를 바로 쓴다 (GuiOrder 표의 값을 쓴다)" % rel)
    for p in problems:
        print("OnGUI 순서 문제:", p)
    sys.exit(1 if problems else 0)


if __name__ == "__main__":
    main()
