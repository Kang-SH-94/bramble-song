// 역할: 마을 화면 맨 위 정보 줄(날짜·멜 | 나무·갈대·돌·이끼·송곳니)을 아이콘 붙은 칸으로 나눠 그린다.
// 붙이는 곳: 없음 (VillageScreen이 하나 만들어 OnGUI에서 Draw를 부른다).
// 왜: 예전 줄은 숫자만 한 줄로 이어 써서 칸 구분이 없고 무엇의 숫자인지 읽기 어려웠다(사용자 소감). 칸 모양은 InfoChip 한곳에서 정한다.
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class VillageTopBar
    {
        /// <summary>재료 칸에 이름을 같이 쓸지. 끄면 아이콘 + 숫자만 (칸이 짧아진다).</summary>
        public static readonly bool ShowMaterialNames = true;

        private const int MaterialCount = (int)CraftMaterial.Fang + 1;

        // 글은 값이나 언어가 바뀔 때만 만든다 (매 프레임 문자열을 만들지 않게, 작업 규칙 1번)
        private int day = -1, coins = int.MinValue;
        private readonly int[] counts = new int[MaterialCount];
        private Language lang = (Language)(-1);
        private string dayText, coinText;
        // 악보로 만들 새 가락 칸(없으면 null). 사용자 선택: 배운 가락은 공방 단계를 두고 알림을 또렷하게.
        private int pendingSongs = -1;
        private string songText;
        private readonly string[] names = new string[MaterialCount];
        private readonly string[] values = new string[MaterialCount];
        // 그림은 한 번만 찾는다
        private Sprite dayIcon, coinIcon;
        private readonly Sprite[] materialIcons = new Sprite[MaterialCount];

        /// <summary>정보 줄을 그리고 판 자리를 돌려준다 (그 아래에 목동 레벨 칸이 붙는다).</summary>
        public Rect Draw(Rect view, float s, SaveData save)
        {
            Refresh(save);
            if (dayIcon == null)
            {
                dayIcon = SpriteRegistry.Get(VillageRules.HudDayIconKey);
                coinIcon = SpriteRegistry.Get(VillageGui.CoinIcon);
                for (int i = 0; i < MaterialCount; i++) materialIcons[i] = SpriteRegistry.Get(VillageRules.MaterialHudIconKey((CraftMaterial)i));
            }

            var st = Hud.Style(11, TextAnchor.MiddleLeft);
            const float pad = 5f, divider = 6f;
            // 판 너비 = 칸 너비 합. 화면 끝까지 늘리지 않는다(빈 띠가 길게 남지 않게).
            float inner = InfoChip.Width(null, dayText, st, s) + InfoChip.Width(null, coinText, st, s) + divider * s;
            for (int i = 0; i < MaterialCount; i++) inner += InfoChip.Width(ShowMaterialNames ? names[i] : null, values[i], st, s);
            inner += InfoChip.Gap * s * (MaterialCount + 1);
            if (songText != null) inner += InfoChip.Width(null, songText, st, s) + InfoChip.Gap * s + divider * s;
            var bar = new Rect(view.x + 6 * s, view.y + 6 * s, Mathf.Min(view.width - 12 * s, inner + 2 * pad * s), (InfoChip.Height + 2 * pad) * s);
            Hud.Box(bar, 0.75f);

            float x = bar.x + pad * s, y = bar.y + pad * s;
            x = InfoChip.Draw(x, y, s, dayIcon, null, dayText, UiSkin.Accent, st);
            x = InfoChip.Draw(x, y, s, coinIcon, null, coinText, UiSkin.Accent, st);
            // 날짜·돈과 재료 사이 나무색 세로 선 (두 묶음이 나뉘어 보이게)
            UiSkin.Fill(new Rect(x + s, y + 3 * s, s, (InfoChip.Height - 6) * s), UiSkin.WoodLight);
            x += divider * s;
            for (int i = 0; i < MaterialCount; i++)
                x = InfoChip.Draw(x, y, s, materialIcons[i], ShowMaterialNames ? names[i] : null, values[i], counts[i] > 0 ? UiSkin.Text : UiSkin.Dim, st);
            if (songText != null)
            {
                UiSkin.Fill(new Rect(x + s, y + 3 * s, s, (InfoChip.Height - 6) * s), UiSkin.WoodLight);
                x += divider * s;
                InfoChip.Draw(x, y, s, null, null, songText, UiSkin.Accent, st);
            }
            return bar;
        }

        private void Refresh(SaveData save)
        {
            var nowLang = BrambleSong.Localization.Loc.Current;
            int songs = SongRules.PendingCraftCount(save);
            bool changed = dayText == null || day != save.Day || coins != save.Coins || nowLang != lang || songs != pendingSongs;
            for (int i = 0; i < MaterialCount && !changed; i++) changed = counts[i] != save.MaterialCount((CraftMaterial)i);
            if (!changed) return;
            day = save.Day;
            coins = save.Coins;
            lang = nowLang;
            pendingSongs = songs;
            songText = songs > 0 ? VillageText.Format("village.hud.new_song", "♪ 새 가락 {0}", songs) : null;
            dayText = VillageText.Format("village.hud.day", "{0}일째", save.Day);
            coinText = VillageText.Format("village.hud.coins", "{0}멜", save.Coins);
            for (int i = 0; i < MaterialCount; i++)
            {
                counts[i] = save.MaterialCount((CraftMaterial)i);
                names[i] = VillageText.MaterialName((CraftMaterial)i);
                values[i] = counts[i].ToString();
            }
        }
    }
}
