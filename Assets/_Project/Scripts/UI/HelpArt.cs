// 역할: 창에 크게 그리는 매끈한 그림(목동 큰 그림, 도움말 배경·아이콘)을 Resources의 .bytes(PNG·JPG)에서 읽는다.
// 붙이는 곳: 없음 (정적 도구). ShepherdPickScreen·TutorialCardScreen이 창을 열 때 부르고, 닫을 때 받은 그림을 지운다.
// 왜 들고 있지 않나: 가끔 여는 창이라 열려 있을 때만 메모리를 쓴다. 왜 .bytes인지는 PortraitPngLoader 설명과 같다.
using UnityEngine;

namespace BrambleSong
{
    public static class HelpArt
    {
        /// <summary>그림 한 장. 없으면 null. 부른 쪽이 주인이다: 다 쓰면 Destroy 한다.</summary>
        public static Texture2D Load(string path)
        {
            var asset = Resources.Load<TextAsset>(path);
            if (asset == null) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true); // 밉맵: 작은 화면에서 줄여 그릴 때 선이 자글거리지 않게
            bool ok = tex.LoadImage(asset.bytes, true);
            Resources.UnloadAsset(asset);
            if (!ok) { Object.Destroy(tex); return null; }
            tex.name = path;
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.hideFlags = HideFlags.DontSave;
            return tex;
        }
    }
}
