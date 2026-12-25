// 역할: 목동 고르기 창의 자리 계산(제목, 액자 카드 두 장, 이름표, 카드 속 그림이 보여 줄 부분). 엔진 없는 코드라 자동 검사가 해상도마다 확인한다.
// 붙이는 곳: 없음 (ShepherdPickScreen이 읽는다). 숫자는 논리 픽셀(세로 540쯤).
namespace BrambleSong.Logic
{
    public struct ShepherdPickLayout
    {
        public const int Count = 2;
        /// <summary>액자 나무 테가 카드 밖으로 나가는 폭과, 카드 사이·위아래에 남길 틈.</summary>
        public const int FrameRoom = 18, CardGap = 56, MaxCardH = 384;
        public const int TitleW = 420, TitleH = 48, NoteH = 20, PlateW = 176, PlateH = 34;
        /// <summary>카드 너비 ÷ 높이.</summary>
        public const float CardAspect = 0.68f;
        /// <summary>카드 속에서 목동 키가 차지하는 비율과, 발이 놓이는 높이(위에서부터). 배경 그림의 풀 언덕 위에 서도록 맞췄다.</summary>
        public const float FigureHeight = 0.80f, FootLine = 0.885f;

        public UiRect Title, Note;
        public UiRect Left, Right;

        public UiRect Card(int index) { return index == 0 ? Left : Right; }

        /// <summary>이름표: 카드 아래 테에 걸친다.</summary>
        public UiRect Plate(int index)
        {
            var c = Card(index);
            return new UiRect(c.X + (c.W - PlateW) / 2, c.Bottom - PlateH / 2 - 4, PlateW, PlateH);
        }

        public static ShepherdPickLayout For(int w, int h)
        {
            var l = new ShepherdPickLayout();
            int bottom = MenuLayout.BottomBar(w, h).Y - 10;       // 키 안내 띠 위까지만 쓴다
            int head = TitleH + 4 + NoteH + 6 + FrameRoom;          // 제목 + 안내 한 줄 + 액자 윗 테
            int foot = PlateH / 2 + 4;                               // 카드 아래로 나가는 이름표
            int cardH = bottom - 8 - head - foot;
            if (cardH > MaxCardH) cardH = MaxCardH;
            int cardW = (int)(cardH * CardAspect);
            int y = (bottom - (head + cardH + foot)) / 2;          // 남는 높이는 위아래로 나눈다
            if (y < 8) y = 8;
            l.Title = new UiRect((w - TitleW) / 2, y, TitleW, TitleH);
            l.Note = new UiRect((w - TitleW) / 2, y + TitleH + 4, TitleW, NoteH);
            int cy = y + head, x0 = (w - cardW * 2 - CardGap) / 2;
            l.Left = new UiRect(x0, cy, cardW, cardH);
            l.Right = new UiRect(x0 + cardW + CardGap, cy, cardW, cardH);
            return l;
        }

        /// <summary>
        /// 배경 그림(texW×texH)에서 화면 비율(w÷h)에 맞게 보여 줄 가운데 부분(0~1). 그림을 늘리지 않고 넘치는 쪽을 자른다.
        /// centerX는 가로로 자를 때 가운데 둘 자리.
        /// </summary>
        public static void Cover(float texW, float texH, float w, float h, float centerX, out float u, out float v, out float uw, out float vh)
        {
            uw = 1f; vh = 1f;
            float want = w / h, have = texW / texH;
            if (want < have) uw = want / have; else vh = have / want;
            u = centerX - uw / 2f;
            if (u < 0f) u = 0f;
            if (u + uw > 1f) u = 1f - uw;
            v = (1f - vh) / 2f;
        }
    }
}
