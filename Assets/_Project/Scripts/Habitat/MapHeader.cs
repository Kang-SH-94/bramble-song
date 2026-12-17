// 역할: 서식지 지도 화면 맨 위 정보 줄(날짜·날씨·멜)을 아이콘 칸으로 그린다. 마을 위 줄과 같은 InfoChip 모양.
// 붙이는 곳: 없음 (MapScreen이 하나 만들어 OnGUI에서 Draw를 부른다).
// 왜: 예전 머리 칸은 화면 끝까지 늘린 54픽셀 판에 글 한 줄만 있어 결과 창이 뜰 때 크고 빈 띠로 보였다(사용자 지적).
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong
{
    public sealed class MapHeader
    {
        /// <summary>판 아래 끝(설계 픽셀, 화면 위에서). 그 아래 안내 줄·카드가 이 값보다 아래에 온다.</summary>
        public const float Bottom = 6f + InfoChip.Height + 2 * Pad;
        private const float Pad = 5f;

        // 글은 값이나 언어가 바뀔 때만 만든다 (매 프레임 문자열을 만들지 않게, 작업 규칙 1번)
        private int day = -1, coins = int.MinValue;
        private Weather weather;
        private Language lang = (Language)(-1);
        private string dayText, weatherText, coinText;
        private Sprite dayIcon, coinIcon;

        /// <summary>정보 줄을 그리고 판 오른쪽 끝(화면 x)을 돌려준다. 그 오른쪽에 목동 레벨 칸이 붙는다.</summary>
        public float Draw(Rect area, float s, int nowDay, Weather nowWeather, int nowCoins)
        {
            var nowLang = BrambleSong.Localization.Loc.Current;
            if (dayText == null || day != nowDay || coins != nowCoins || weather != nowWeather || lang != nowLang)
            {
                day = nowDay; coins = nowCoins; weather = nowWeather; lang = nowLang;
                dayText = Hud.Format("village.hud.day", "{0}일째", nowDay);
                weatherText = HintText.WeatherName(nowWeather);
                coinText = Hud.Format("village.hud.coins", "{0}멜", nowCoins);
            }
            if (dayIcon == null)
            {
                dayIcon = SpriteRegistry.Get(VillageRules.HudDayIconKey);
                coinIcon = SpriteRegistry.Get("icon.coin");
            }
            var st = Hud.Style(11, TextAnchor.MiddleLeft);
            float inner = InfoChip.Width(null, dayText, st, s) + InfoChip.Width(null, weatherText, st, s) + InfoChip.Width(null, coinText, st, s)
                + 2 * InfoChip.Gap * s;
            // 판은 내용만큼만 (화면 끝까지 늘리지 않는다)
            var bar = new Rect(area.x + 8 * s, area.y + 6 * s, inner + 2 * Pad * s, (InfoChip.Height + 2 * Pad) * s);
            Hud.Box(bar, 0.85f);
            float x = bar.x + Pad * s, y = bar.y + Pad * s;
            x = InfoChip.Draw(x, y, s, dayIcon, null, dayText, UiSkin.Accent, st);
            var wIcon = nowWeather == Weather.Rain ? UiIcon.Rain : nowWeather == Weather.Fog ? UiIcon.Cloud : UiIcon.Sun;
            x = InfoChip.Draw(x, y, s, wIcon, nowWeather == Weather.Sun ? (Color)UiSkin.Accent : (Color)UiSkin.Text, weatherText, UiSkin.Text, st);
            InfoChip.Draw(x, y, s, coinIcon, null, coinText, UiSkin.Accent, st);
            return bar.xMax;
        }
    }
}
