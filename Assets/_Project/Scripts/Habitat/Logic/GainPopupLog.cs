// 역할: 서식지에서 무언가를 얻은 자리 위로 떠오르는 짧은 글("갈대 +2")을 몇 개까지 기억하는 기록(엔진 없음).
// 붙이는 곳: 없음(일반 클래스). HabitatController가 하나 들고, HabitatScreen이 그 자리 위에 떠오르며 흐려지게 그린다.
// 왜: E로 덤불을 바로 줍게 바꾼 뒤 얻은 것이 오른쪽 아래 알림에만 떠서 눈이 멀리 가야 했다. 얻은 자리에서 바로 보이게 한다.
//     매 프레임 그리므로 칸은 미리 만들어 두고 다시 쓴다(새 메모리 할당 없음, 작업 규칙 1번).
namespace BrambleSong.Logic
{
    public sealed class GainPopup
    {
        public string Text;
        public float X, Y; // 세계 좌표(타일)
        public float At;
    }

    public sealed class GainPopupLog
    {
        public const int MaxPopups = 4;
        /// <summary>떠 있는 시간(초). 끝 0.5초 동안 흐려진다.</summary>
        public const float ShowSeconds = 1.6f;
        /// <summary>떠 있는 동안 위로 오르는 높이(타일).</summary>
        public const float RiseTiles = 0.8f;

        private readonly GainPopup[] slots = new GainPopup[MaxPopups];
        private int next;

        public GainPopupLog()
        {
            for (int i = 0; i < MaxPopups; i++) slots[i] = new GainPopup { At = -100 };
        }

        /// <summary>새 글을 띄운다. 칸이 차면 가장 오래된 칸을 다시 쓴다.</summary>
        public void Add(string text, float x, float y, float now)
        {
            var p = slots[next];
            p.Text = text;
            p.X = x;
            p.Y = y;
            p.At = now;
            next = (next + 1) % MaxPopups;
        }

        public int Count { get { return MaxPopups; } }
        public GainPopup Get(int i) { return slots[i]; }

        public void Clear()
        {
            for (int i = 0; i < MaxPopups; i++) slots[i].At = -100;
        }

        /// <summary>보이는 정도(0~1). 0이면 그리지 않는다.</summary>
        public static float Alpha(float at, float now)
        {
            float age = now - at;
            if (age < 0 || age >= ShowSeconds) return 0;
            float fade = ShowSeconds - 0.5f;
            return age <= fade ? 1f : 1f - (age - fade) / 0.5f;
        }

        /// <summary>떠오른 높이(타일). 처음에 빨리 오르고 끝에서 느려진다.</summary>
        public static float Rise(float at, float now)
        {
            float t = (now - at) / ShowSeconds;
            if (t < 0) t = 0;
            if (t > 1) t = 1;
            return RiseTiles * (1f - (1f - t) * (1f - t));
        }
    }
}
