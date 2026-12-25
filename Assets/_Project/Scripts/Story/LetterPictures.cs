// 역할: "부치지 못한 편지"의 그림을 읽어 두고 화면에 맞춰 그린다. 대화 화면과 마지막 장면이 같이 쓴다.
// 붙이는 곳: 없음 (LetterScreen·LetterFilmScreen이 하나씩 만들고, 닫을 때 Dispose로 지운다).
// 그림: Resources/LetterStory/<이름>.bytes(JPG). 그림 자산으로 두지 않는 까닭은 PortraitPngLoader와 같다(작업 규칙 4번).
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Story
{
    public sealed class LetterPictures
    {
        private readonly Texture2D[] textures = new Texture2D[(int)LetterPicture.Blossom + 1];

        /// <summary>그림. 처음 부를 때 한 번 푼다. 없거나 None이면 null.</summary>
        public Texture2D Get(LetterPicture p)
        {
            int i = (int)p;
            if (p == LetterPicture.None || textures[i] != null) return textures[i];
            var asset = Resources.Load<TextAsset>(LetterScript.PicturePath(p));
            if (asset == null) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGB24, false) { name = "Letter" + p, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.LoadImage(asset.bytes, true);
            Resources.UnloadAsset(asset);
            textures[i] = tex;
            return tex;
        }

        /// <summary>16:9 그림을 자르지 않고 화면에 맞춘다. 남는 자리는 검게 둔다(넓은 화면에서 머리가 잘리지 않게).</summary>
        public void Fill(LetterPicture p, float alpha)
        {
            var tex = Get(p);
            if (tex == null || alpha <= 0f) return;
            var full = new Rect(0, 0, Screen.width, Screen.height);
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, alpha);
            GUI.DrawTexture(full, Texture2D.whiteTexture);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(full, tex, ScaleMode.ScaleToFit);
            GUI.color = old;
        }

        public void Dispose()
        {
            for (int i = 0; i < textures.Length; i++)
            {
                if (textures[i] != null) Object.Destroy(textures[i]);
                textures[i] = null;
            }
        }
    }
}
