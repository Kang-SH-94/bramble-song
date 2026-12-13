"""역할: Assets 아래에서 .meta가 없는 파일·폴더에 .meta를 만들고, 짝 없는 .meta를 지운다.
Unity를 열지 않고 코드를 추가할 때(클라우드 작업) 쓴다. GUID는 무작위로 만든다."""
import os
import uuid

TAIL = "  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
root = os.path.join(os.path.dirname(__file__), "..", "Assets")


def body(path, is_dir):
    g = uuid.uuid4().hex
    if is_dir:
        return f"fileFormatVersion: 2\nguid: {g}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n" + TAIL
    if path.endswith(".cs"):
        return (f"fileFormatVersion: 2\nguid: {g}\nMonoImporter:\n  externalObjects: {{}}\n  serializedVersion: 2\n"
                "  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n" + TAIL)
    if path.endswith(".asmdef"):
        return f"fileFormatVersion: 2\nguid: {g}\nAssemblyDefinitionImporter:\n  externalObjects: {{}}\n" + TAIL
    if path.endswith(".asmref"):
        return f"fileFormatVersion: 2\nguid: {g}\nAssemblyDefinitionReferenceImporter:\n  externalObjects: {{}}\n" + TAIL
    if path.endswith((".txt", ".md", ".json", ".csv", ".xml", ".yaml", ".bytes")):
        return f"fileFormatVersion: 2\nguid: {g}\nTextScriptImporter:\n  externalObjects: {{}}\n" + TAIL
    return f"fileFormatVersion: 2\nguid: {g}\nDefaultImporter:\n  externalObjects: {{}}\n" + TAIL


for dirpath, dirnames, filenames in os.walk(root):
    for d in dirnames:
        p = os.path.join(dirpath, d)
        if not d.startswith(".") and not os.path.exists(p + ".meta"):
            open(p + ".meta", "w").write(body(p, True))
    for f in filenames:
        p = os.path.join(dirpath, f)
        if f.endswith(".meta"):
            if not os.path.exists(p[:-5]):
                os.remove(p)
        elif not f.startswith(".") and not os.path.exists(p + ".meta"):
            open(p + ".meta", "w").write(body(p, False))
