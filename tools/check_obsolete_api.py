#!/usr/bin/env python3
# 역할: Unity 6에서 폐기(Obsolete)됐거나 이 프로젝트에서 못 쓰는 API를 C# 파일에서 찾는다 (작업 규칙 11번 마지막 줄).
# 왜: 자동 검사의 compile-check는 Unity 6 참조를 받을 수 없어 UnityEngine 2021.3으로 컴파일한다.
#     그래서 2021에는 있고 Unity 6에서 폐기된 API는 거기서 잡히지 않는다. 그 빈틈을 이름 검사로 메운다.
# 실행: python3 tools/check_obsolete_api.py   (찾으면 파일:줄과 대신 쓸 것을 보여 주고 1로 끝난다)
import os, re, sys

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Project")

# (찾을 글 정규식, 대신 쓸 것). 새로 알게 된 폐기 API는 여기 한 줄씩 더한다.
RULES = [
    (r"\bFindObjectOfType\b", "FindAnyObjectByType 또는 FindFirstObjectByType"),
    (r"\.GetInstanceID\(", "GetEntityId 또는 RuntimeHelpers.GetHashCode (Unity 6.7에서 GetInstanceID는 오류)"),
    (r"\bFindObjectsOfType\b", "FindObjectsByType"),
    (r"\bFindSceneObjectsOfType\b", "FindObjectsByType"),
    (r"\.velocity\b", "Rigidbody2D.linearVelocity"),
    (r"\.angularDrag\b", "angularDamping"),
    (r"(?<!linear)\.drag\b", "linearDamping"),
    (r"\.isKinematic\b", "Rigidbody2D.bodyType = RigidbodyType2D.Kinematic"),
    (r"\.refreshRate\b", "refreshRateRatio"),
    (r"\bWWW\b", "UnityWebRequest"),
    (r"\bGUIText\b|\bGUITexture\b", "UI 글자/그림"),
    (r"\bApplication\.LoadLevel", "SceneManager.LoadScene"),
    (r"#\s*(el)?if\b[^\n]*\bDEVELOPMENT_BUILD\b", "UNITY_EDITOR || LABI_TESTER (Unity 6.7 경고 UAC0009)"),
    (r"\bSceneManager\.UnloadScene\(", "SceneManager.UnloadSceneAsync"),
    (r"\bplaymodeStateChanged\b", "EditorApplication.playModeStateChanged"),
    (r"\bPhysics2D\.autoSimulation\b", "Physics2D.simulationMode"),
    (r"\bPlayerSettings\.\w+\(\s*BuildTargetGroup\b", "NamedBuildTarget"),
    (r"\.spritesheet\b", "ISpriteEditorDataProvider (2D Sprite 패키지)"),
    (r"\bTexture2D\b[^;]*\.Resize\(|\btex\w*\.Resize\(", "Texture2D.Reinitialize"),
    (r"\bScreen\.lockCursor\b", "Cursor.lockState"),
    # 버튼이 아닌 글은 마우스를 올려도 바뀌면 안 된다 (GUI.Label은 hover 상태로 그려 색이 바뀐다, 사용자 지적 2026-12-15).
    (r"(?<![\w.])GUI\.Label\(", "Hud.Label 또는 MenuDraw.Text (보통 상태로만 그림)"),
    # 이 프로젝트는 Input System만 쓴다 (예전 입력 관리자를 끄면 UnityEngine.Input은 예외를 던진다).
    (r"(?<![\w.])Input\.(GetKey|GetAxis|GetButton|GetMouseButton|anyKey|mousePosition)", "BrambleSong.Controls.GameInput"),
]
COMPILED = [(re.compile(p), fix) for p, fix in RULES]

# MonoBehaviour 메시지 이름(Start, Update …)으로 매개변수 있는 함수를 만들면 Unity가
# "Script error: Start() can not take parameters"를 내고 그 스크립트를 쓰지 못한다(BandConcert 버그, 2026-12-15).
# MonoBehaviour를 상속하는 파일에서만 본다(일반 클래스의 Update(dt) 같은 이름은 괜찮다).
UNITY_MESSAGES = re.compile(
    r"\b(?:void|bool|IEnumerator)\s+(Start|Awake|Update|FixedUpdate|LateUpdate|OnEnable|OnDisable|OnDestroy|OnGUI|Reset|OnValidate)"
    r"\s*\(\s*[A-Za-z_]")
MONOBEHAVIOUR = re.compile(r":\s*MonoBehaviour\b")
CALC_HEIGHT = re.compile(r"\.CalcHeight\(")


def strip_comments_and_strings(text):
    # 주석과 글자 안의 낱말은 코드가 아니므로 지운다 (줄 수는 그대로 둬서 줄 번호가 맞게).
    out, i, n = [], 0, len(text)
    while i < n:
        c = text[i]
        if text.startswith("//", i):
            j = text.find("\n", i)
            i = n if j < 0 else j
        elif text.startswith("/*", i):
            j = text.find("*/", i + 2)
            j = n if j < 0 else j + 2
            out.append("\n" * text.count("\n", i, j)); i = j
        elif c == '"' or (c == "@" and i + 1 < n and text[i + 1] == '"'):
            verbatim = c == "@"
            i += 2 if verbatim else 1
            while i < n:
                if verbatim and text[i] == '"' and i + 1 < n and text[i + 1] == '"': i += 2; continue
                if not verbatim and text[i] == "\\": i += 2; continue
                if text[i] == '"': i += 1; break
                if text[i] == "\n": out.append("\n")
                i += 1
            out.append('""')
        elif c == "'" and i + 2 < n and (text[i + 2] == "'" or text[i + 1] == "\\"):
            j = text.find("'", i + 2 if text[i + 1] == "\\" else i + 1)
            i = (j + 1) if j > 0 else i + 1
            out.append("' '")
        else:
            out.append(c); i += 1
    return "".join(out)


def scan(root):
    problems = []
    for dirpath, _, files in os.walk(root):
        for name in files:
            if not name.endswith(".cs"):
                continue
            path = os.path.join(dirpath, name)
            with open(path, encoding="utf-8-sig") as f:
                code = strip_comments_and_strings(f.read())
            mono = MONOBEHAVIOUR.search(code) is not None
            # 달래기를 여는 화면은 그동안 배경음악을 꺼야 한다(작업 규칙 2번: BeginCalmFocus/EndCalmFocus).
            # 노래 테스트가 이걸 빼먹어 타이틀 배경음악과 라비 곡이 겹쳤다(사용자 테스트).
            if "SongRules.Sequence(" in code and "GameInput.Rhythm" in code:
                # 공방 악보 탭이 서식지 키(1 2 3 4) 대신 공연 키(D F J K)를 보여 줘, 적힌 대로 눌러도 곡이 안 되던 버그
                problems.append((os.path.relpath(path, os.path.join(root, "..", "..")), 1, "GameInput.Rhythm",
                                 "악보 곡 부는 순서는 HabitatEvents.PhraseKeyLabel(서식지 가락 키)로 적는다"))
            if "new CalmSession(" in code and "/Tests/" not in path.replace(os.sep, "/") and ("BeginCalmFocus(" not in code or "EndCalmFocus(" not in code):
                problems.append((os.path.relpath(path, os.path.join(root, "..", "..")), 1, "new CalmSession(",
                                 "달래기를 여는 화면은 AudioService.BeginCalmFocus / EndCalmFocus를 같이 부른다"))
            # 여러 줄 글의 높이는 그릴 때와 같은 줄 나눔(TextWrap)으로 재야 한다. 바로 CalcHeight를 부르면
            # Unity 줄바꿈으로 재서 실제 그린 줄 수와 달라진다(도움말·이야기 창 줄바꿈 소감, 2026-12-17).
            calc_ok = name in ("Hud.cs",)
            for lineno, line in enumerate(code.split("\n"), 1):
                if not calc_ok and CALC_HEIGHT.search(line):
                    problems.append((os.path.relpath(path, os.path.join(root, "..", "..")), lineno, line.strip(),
                                     "Hud.TextHeight(글, 글자 모양, 너비) (TextWrap 줄 나눔으로 잰다)"))
                m = UNITY_MESSAGES.search(line) if mono else None
                if m:
                    problems.append((os.path.relpath(path, os.path.join(root, "..", "..")), lineno, line.strip(),
                                     f"MonoBehaviour 메시지 이름 {m.group(1)}은 매개변수 없이만 쓴다. 다른 이름으로"))
                for rx, fix in COMPILED:
                    if rx.search(line):
                        problems.append((os.path.relpath(path, os.path.join(root, "..", "..")), lineno, line.strip(), fix))
    return problems


def check_pausable_sources(root):
    """
    AudioService에서 일시정지에 멈추는 소리 자리(MakeSources(..., false, false))는 모두
    SetCalmPlaysWhilePaused 안에서도 풀어 줘야 한다. 공연 갈래(bandStems)를 빠뜨려
    공연 테스트(늘 일시정지인 타이틀 위 메뉴)에서 곡이 안 들린 버그(12-16)를 다시 막는다.
    환경음(ambience)은 일시정지 때 멈추는 게 맞아서 뺀다.
    """
    path = os.path.join(root, "Scripts", "Audio", "AudioService.cs")
    if not os.path.exists(path):
        return []
    text = open(path, encoding="utf-8").read()
    fields = re.findall(r"(\w+)\s*=\s*MakeSources\([^,]+,[^,]+,\s*\w+,\s*false\)", text)
    m = re.search(r"void SetCalmPlaysWhilePaused\(bool on\)\s*\{(.*?)\n        \}", text, re.S)
    body = m.group(1) if m else ""
    missing = [f for f in fields if f != "ambience" and ("s." + f) not in body]
    return [(os.path.relpath(path, os.path.join(root, "..", "..")), 0, "소리 자리 " + f + "가 SetCalmPlaysWhilePaused에 없다",
             "SetCalmPlaysWhilePaused에 foreach (var src in s." + f + ") src.ignoreListenerPause = on; 추가") for f in missing]


def main():
    problems = scan(ROOT) + check_pausable_sources(ROOT)
    for path, lineno, line, fix in problems:
        print(f"{path}:{lineno}: {line}\n    → 대신: {fix}")
    if problems:
        print(f"\n폐기된 API {len(problems)}곳. 위의 '대신'으로 바꿔 주세요.")
        return 1
    print("폐기 API 없음")
    return 0


if __name__ == "__main__":
    sys.exit(main())
