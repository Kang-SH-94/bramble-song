"""코드가 글자 그대로 적어 부르는 번역표 키가 Strings.txt에 있는지 검사한다.

왜: 다른 창에서 쓰던 키를 지우면 오류 없이 코드 속 한국어 예비 글이 나와, 중국어 화면에서 네모로 깨진다
(목장 "다음 레벨까지" 버그). "request.giver." + 번호처럼 이어 붙여 만드는 키는 여기서 볼 수 없다.
쓰는 법: python3 tools/check_text_keys.py
"""
import pathlib
import re
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent / "Assets/_Project"
CALL = re.compile(r'\b(?:VillageText|Loc|HabitatText|HintText|NeighborText)\.(?:Get|Format)\(\s*"([a-z0-9_.]+)"\s*[,)]')


def main():
    table = (ROOT / "Localization/Resources/Strings.txt").read_text(encoding="utf-8").splitlines()
    keys = {line.split("\t")[0].strip() for line in table if line and not line.startswith("#")}
    missing = []
    for path in sorted((ROOT / "Scripts").rglob("*.cs")):
        for number, line in enumerate(path.read_text(encoding="utf-8-sig").splitlines(), 1):
            for key in CALL.findall(line):
                if key not in keys:
                    missing.append(f"{path.relative_to(ROOT)}:{number}: 번역표에 없는 키 {key}")
    print("\n".join(missing) if missing else "번역표 키 검사 통과")
    return 1 if missing else 0


if __name__ == "__main__":
    sys.exit(main())
