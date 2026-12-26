// 역할: "칸 N에 저장했어요" 알림이 언제까지, 어느 높이에 보이는지 정한다.
//   화면 위에서 내려와 저장 창 바로 위에 머물다가 다시 위로 올라간다. 번쩍임 없이 움직임으로만 알린다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). SaveSlotScreen이 그릴 때 부른다.
namespace BrambleSong.Logic
{
    public static class SaveNoticeRules
    {
        /// <summary>내려오는 시간·머무는 시간·올라가는 시간(초).</summary>
        public const float InSeconds = 0.18f, HoldSeconds = 2.6f, OutSeconds = 0.2f;
        public const float TotalSeconds = InSeconds + HoldSeconds + OutSeconds;
        /// <summary>알림 판 높이와 저장 창 사이 틈(논리 픽셀).</summary>
        public const int Height = 44, Gap = 16; // 나무 액자 모서리 장식이 창 밖으로 조금 나와서 넉넉히

        /// <summary>아직 보이는가. age = 저장한 뒤 지난 시간(음수면 아직 저장 안 함).</summary>
        public static bool Visible(double age)
        {
            return age >= 0 && age < TotalSeconds;
        }

        /// <summary>얼마나 내려왔는지(0 = 화면 밖 위, 1 = 제자리).</summary>
        public static float Shown(double age)
        {
            if (!Visible(age)) return 0f;
            float t = (float)age;
            float k = t < InSeconds ? t / InSeconds : t > InSeconds + HoldSeconds ? (TotalSeconds - t) / OutSeconds : 1f;
            if (k < 0f) k = 0f;
            return 1f - (1f - k) * (1f - k); // 제자리에 닿을 때 느려지게
        }

        /// <summary>알림 판 자리: 저장 창 바로 위 가운데. 창 위 자리가 좁으면 화면 맨 위에 붙인다.</summary>
        public static UiRect Rect(UiRect panel, int contentWidth, int screenW, double age)
        {
            int w = contentWidth;
            if (w > screenW - 16) w = screenW - 16;
            int rest = panel.Y - Gap - Height;
            if (rest < 4) rest = 4;
            int y = (int)System.Math.Round(-Height + (rest + Height) * Shown(age));
            return new UiRect((screenW - w) / 2, y, w, Height);
        }
    }
}
