"""역할: 그리기 방식(URP 2D) 설정이 깨지지 않았는지 Unity 없이 검사한다 (작업 규칙 9번, 자동 검사).

검사하는 것
- ProjectSettings/GraphicsSettings.asset 이 저장소의 URP2D_Pipeline.asset 을 쓴다.
- 품질 단계(QualitySettings)가 다른 파이프라인으로 덮어쓰지 않는다(비어 있거나 같은 것).
- 파이프라인이 URP2D_Renderer.asset(2D 렌더러)을 기본 렌더러로 쓴다.
- 2D 렌더러의 정렬 축이 GameRoot 카메라와 같은 (0,1,0)이다. URP 2D는 카메라 값을 무시하고 이 값을 쓴다.
  틀리면 캐릭터가 나무 뒤를 지날 때 앞뒤가 뒤바뀐다.
- 기본 스프라이트 그림 방식이 Unlit(빛 없이 그대로)이다. Lit이면 2D 빛이 없는 화면이 어둡게 바뀔 수 있다.
- HDR·MSAA를 끈다(옮기기 전과 같은 색, 쓸데없는 비용 없음).
"""
import os
import re
import sys

ROOT = os.path.join(os.path.dirname(__file__), "..")
PIPE = "Assets/_Project/Rendering/URP2D_Pipeline.asset"
REND = "Assets/_Project/Rendering/URP2D_Renderer.asset"
URP_ASSET_SCRIPT = "bf2edee5c58d82540a51f03df9d42094"
RENDERER2D_SCRIPT = "11145981673336645838492a2d98e247"

errors = []


def read(rel):
    with open(os.path.join(ROOT, rel), encoding="utf-8") as f:
        return f.read()


def guid_of(rel):
    m = re.search(r"^guid: ([0-9a-f]{32})", read(rel + ".meta"), re.M)
    return m.group(1) if m else None


def field(text, name):
    m = re.search(r"^\s*" + re.escape(name) + r": (.*)$", text, re.M)
    return m.group(1).strip() if m else None


pipe_guid = guid_of(PIPE)
rend_guid = guid_of(REND)

gs = read("ProjectSettings/GraphicsSettings.asset")
want = "{fileID: 11400000, guid: %s, type: 2}" % pipe_guid
if field(gs, "m_CustomRenderPipeline") != want:
    errors.append("GraphicsSettings 의 m_CustomRenderPipeline 이 %s 가 아니다" % PIPE)

qs = read("ProjectSettings/QualitySettings.asset")
for v in re.findall(r"customRenderPipeline: (.*)", qs):
    if v.strip() not in ("{fileID: 0}", want):
        errors.append("QualitySettings 의 품질 단계가 다른 파이프라인을 쓴다: " + v.strip())

guard = read("Assets/_Project/Scripts/Core/Editor/RenderPipelineGuard.cs")
if pipe_guid not in guard:
    errors.append("RenderPipelineGuard.cs 의 PipelineGuid 가 %s 의 GUID와 다르다" % PIPE)

p = read(PIPE)
if URP_ASSET_SCRIPT not in (field(p, "m_Script") or ""):
    errors.append(PIPE + " 가 URP 파이프라인 에셋이 아니다")
if rend_guid not in p.split("m_RendererDataList:")[1].split("\n")[1]:
    errors.append(PIPE + " 의 첫 렌더러가 " + REND + " 가 아니다")
for name, val in (("m_DefaultRendererIndex", "0"), ("m_SupportsHDR", "0"), ("m_MSAA", "1"), ("m_RenderScale", "1")):
    if field(p, name) != val:
        errors.append("%s 의 %s 가 %s 가 아니다" % (PIPE, name, val))

r = read(REND)
if RENDERER2D_SCRIPT not in (field(r, "m_Script") or ""):
    errors.append(REND + " 가 2D 렌더러(Renderer2DData)가 아니다")
if field(r, "m_TransparencySortMode") != "3":
    errors.append(REND + " 의 정렬 방식이 CustomAxis(3)가 아니다")
if field(r, "m_TransparencySortAxis") != "{x: 0, y: 1, z: 0}":
    errors.append(REND + " 의 정렬 축이 (0,1,0)이 아니다 (GameRoot 카메라와 같아야 한다)")
if field(r, "m_DefaultMaterialType") != "1":
    errors.append(REND + " 의 기본 그림 방식이 Unlit(1)이 아니다")

cam = read("Assets/_Project/Scripts/Core/GameRoot.cs")
if "transparencySortAxis = new Vector3(0, 1, 0)" not in cam:
    errors.append("GameRoot 카메라 정렬 축이 바뀌었다. URP2D_Renderer.asset 의 축도 같이 바꾸고 이 검사를 고친다")

if errors:
    for e in errors:
        print("오류:", e)
    sys.exit(1)
print("URP 2D 설정 검사 통과")
