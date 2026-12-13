"""역할: Assets 아래 모든 파일·폴더에 .meta 짝이 있는지, 짝 없는 .meta가 없는지 검사한다 (작업 규칙 9번).
자동 검사(GitHub Actions)에서 돌고, 문제가 있으면 목록을 찍고 실패한다."""
import os
import sys

root = os.path.join(os.path.dirname(__file__), "..", "Assets")
problems = []
for dirpath, dirnames, filenames in os.walk(root):
    dirnames[:] = [d for d in dirnames if not d.startswith(".")]
    names = set(filenames) | set(dirnames)
    for name in names:
        if name.startswith(".") or name.endswith(".meta"):
            continue
        if name + ".meta" not in filenames:
            problems.append("meta 없음: " + os.path.relpath(os.path.join(dirpath, name), root))
    for name in filenames:
        if name.endswith(".meta") and name[:-5] not in names:
            problems.append("짝 없는 meta: " + os.path.relpath(os.path.join(dirpath, name), root))

for p in problems:
    print(p)
sys.exit(1 if problems else 0)
