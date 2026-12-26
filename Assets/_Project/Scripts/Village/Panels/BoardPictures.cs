// 역할: 의뢰 게시판·수집 기록 화면이 같이 쓰는 그리기(이웃 큰 그림, 재료·라비·물건 그림 한 칸, 받는 것 칸).
// 붙이는 곳: 없음 (정적 도구). OnGUI 안에서만 부른다. 이웃 그림은 Art/Market의 큰 그림을 쓴다.
using BrambleSong.Logic;
using BrambleSong.UI;
using UnityEngine;

namespace BrambleSong.Village
{
    /// <summary>받는 것 한 칸. 그림은 셋 중 하나: 픽셀 그림 이름(Sprite), 큰 그림(Picture), UI 표시(Mark).</summary>
    internal struct RewardCell
    {
        public string Sprite, Picture, Text;
        public UiIcon Mark;
        public Color MarkColor;
    }

    internal static class BoardPictures
    {
        // NeighborId 순서
        private static readonly string[] People = { "Market/bori", "Market/miru", "Market/daon", "Market/soso" };

        /// <summary>이웃 큰 그림 파일. 모르는 번호(옛 저장)면 null.</summary>
        public static string Person(int id) { return id >= 0 && id < People.Length ? People[id] : null; }

        /// <summary>쪽지 사진 칸: 이웃의 얼굴과 가슴까지만 잘라 보인다. 쪽지가 기울어 있어 잘라 그리기(그룹) 대신 그림 자리를 계산한다.</summary>
        public static void DrawBust(Rect r, int id)
        {
            if (Event.current.type != EventType.Repaint) return;
            var tex = PictureCache.Get(Person(id));
            if (tex == null) return;
            // 토끼 귀 모자를 쓴 다온은 얼굴이 아래에 있어 조금 내려 잡는다
            float top = id == (int)NeighborId.Daon ? 0.13f : 0f, part = id == (int)NeighborId.Bori ? 0.58f : 0.6f;
            float k = r.height / (tex.height * part), w = tex.width * k;
            float cut = Mathf.Max(0f, (w - r.width) / 2) / w;
            var at = new Rect(r.center.x - Mathf.Min(w, r.width) / 2, r.y, Mathf.Min(w, r.width), r.height);
            GUI.DrawTextureWithTexCoords(at, tex, new Rect(cut, 1f - top - part, 1f - 2 * cut, part));
        }

        public static void DrawReward(UiRect r, RewardCell c)
        {
            var at = MenuDraw.ToScreen(new UiRect(r.X + (r.W - 36) / 2, r.Y, 36, 36));
            if (c.Picture != null) PictureCache.DrawFit(at, PictureCache.Get(c.Picture), Color.white);
            else if (c.Sprite != null) VillageGui.Icon(at, c.Sprite, 8);
            else UiSkin.Icon(at, c.Mark, c.MarkColor);
            GladeGui.Fit(new UiRect(r.X + 1, r.Y + 40, r.W - 2, 20), c.Text, UiSkin.Text);
        }

        public static RewardCell Coins(int amount)
        {
            return new RewardCell { Sprite = VillageGui.CoinIcon, Text = VillageText.Format("village.reward.coins", "{0}멜", amount) };
        }

        public static RewardCell Material(CraftMaterial m, int amount)
        {
            return new RewardCell { Sprite = VillageGui.MaterialIcon(m), Text = VillageText.MaterialName(m) + " " + amount };
        }
    }
}
