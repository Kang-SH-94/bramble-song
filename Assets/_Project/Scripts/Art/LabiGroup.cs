// 역할: 창 안에 라비 여럿을 큰 수채 그림으로 띄엄띄엄 세우고 발밑에 옅은 그림자를 둔다("우리 라비들" 모습). 색 다른 라비(루미)는 자기 색 그림으로.
// 붙이는 곳: 없음 (아침 창·공연 결과 창·나들이 결과 창이 하나씩 들고 Add/Draw/Release를 부른다). 자리는 LabiGroupRules.
// 왜 한곳에: 창마다 따로 그려 어떤 창은 작은 그림이 겹쳐 서 있었다(사용자 소감). 모습을 바꿀 때 여기만 고친다.
using System.Collections.Generic;
using BrambleSong.Art;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong
{
    public sealed class LabiGroup
    {
        // 그림 주소("RabiPoses/<종>/happy")는 창을 열 때 만든다(매 프레임 글을 만들지 않게).
        private readonly List<string> keys = new List<string>();
        private readonly Dictionary<string, Sprite> lumi = new Dictionary<string, Sprite>();

        /// <summary>목동도 라비들 옆에 세운다(공연 결과 창: 함께 공연했으므로).</summary>
        public bool WithShepherd;

        public int Count { get { return keys.Count; } }

        public void Add(string species, bool variant) { if (keys.Count < LabiGroupRules.Max) keys.Add(KeyOf(species, variant)); }

        /// <summary>쥔 그림을 모두 내린다(메모리). 창을 닫을 때 부른다.</summary>
        public void Release()
        {
            Clear();
            PictureCache.ReleaseAll();
            if (WithShepherd) OutfitTintSprites.DropPortrait();
        }

        /// <summary>세울 라비만 비운다. 창을 새로 열 때 부른다: 뒤에 깔린 화면(공연 무대)이 쓰는 그림까지 내리면 한순간 비어 보인다.</summary>
        public void Clear()
        {
            keys.Clear();
            foreach (var sp in lumi.Values)
            {
                if (sp == null) continue;
                Object.Destroy(sp.texture); // 색을 바꿔 새로 만든 그림이라 우리가 지운다
                Object.Destroy(sp);
            }
            lumi.Clear();
        }

        /// <summary>Picture에 넘길 그림 열쇠. 루미 그림은 한 번만 만들고, 못 만들면 보통 그림을 쓴다.</summary>
        public string KeyOf(string species, bool variant)
        {
            string path = "RabiPoses/" + species + "/happy";
            if (!variant) return path;
            string key = path + ".lumi";
            if (!lumi.ContainsKey(key))
            {
                var sp = PortraitPngLoader.LoadLumi(path, species);
                if (sp == null) return path;
                lumi[key] = sp;
            }
            return key;
        }

        public Texture2D Picture(string key)
        {
            Sprite sp;
            return lumi.TryGetValue(key, out sp) ? sp.texture : PictureCache.Get(key);
        }

        /// <summary>area 가운데에 모두 세운다. firstAt·gap = 첫 라비가 나오는 때와 다음 라비까지의 간격(초), t = 창이 열린 뒤 시간.</summary>
        public void Draw(Rect area, float s, float t, double firstAt, double gap)
        {
            float left = area.center.x - LabiGroupRules.BoxW / 2 * s, top = area.y + Mathf.Max(0f, (area.height - LabiGroupRules.BoxH * s) / 2);
            ResultFx.Glow(new Rect(left + 8 * s, top + 10 * s, (LabiGroupRules.BoxW - 16) * s, 190 * s), Sunlight, 1f);
            int first = WithShepherd ? 1 : 0; // 자리표 0번이 목동
            var spots = WithShepherd ? LabiGroupRules.SpotsWithShepherd(keys.Count) : LabiGroupRules.SpotsFor(keys.Count);
            for (int i = 0; i < keys.Count + first; i++)
            {
                double p = VisitResultRules.Progress(t, firstAt + i * gap, 0.35);
                if (p <= 0) continue;
                bool shepherd = i < first;
                Texture tex = shepherd ? ShepherdPicture() : Picture(keys[i - first]);
                if (tex == null) continue; // 큰 그림은 한 프레임에 한 장씩 읽는다: 곧 나온다
                float k = (float)VisitResultRules.Pop(p);
                float w = spots[i].Width * s * k, h = shepherd ? w / LabiGroupRules.ShepherdAspect : spots[i].Height * s * k;
                float x = left + spots[i].X * s, feet = top + spots[i].FeetY * s;
                UiSkin.FootShadow(new Vector2(x, feet - 2 * s), w * 0.66f);
                if (Event.current.type != EventType.Repaint) continue;
                h *= 1f + 0.012f * Mathf.Sin(t * 2.2f + i * 1.3f); // 발은 붙인 채 숨 쉬듯 아주 조금
                var box = new Rect(x - w / 2, feet - h, w, h);
                if (shepherd) GUI.DrawTextureWithTexCoords(box, tex, new Rect(0, 0, 1f / OutfitTintSprites.PortraitFrames, 1)); // 가로로 이어 붙인 동작 그림의 첫 칸
                else GUI.DrawTexture(box, tex);
            }
        }

        /// <summary>지금 입은 옷 그대로의 목동 큰 그림.</summary>
        internal static Texture ShepherdPicture()
        {
            var save = GameRoot.Instance.Save;
            return OutfitTintSprites.Portrait(ShepherdArt.Base == ShepherdLookRules.FemaleBase, WardrobeRules.Worn(save, (OutfitPart)0), WardrobeRules.Worn(save, (OutfitPart)1), WardrobeRules.Worn(save, (OutfitPart)2), OutfitTintSprites.WornSet);
        }

        private static readonly Color Sunlight = new Color32(255, 214, 140, 255);
    }
}
