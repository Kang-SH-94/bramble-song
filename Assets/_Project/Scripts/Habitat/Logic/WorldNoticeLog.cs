// 역할: 물건 머리 위에 띄우는 특수 알림(막힌 길·사건·노래 자리 등) 목록. 엔진 없는 계산.
// 붙이는 곳: 없음(일반 클래스). HabitatController가 하나 들고(SayAt), HabitatScreen이 그 물건 위 말풍선으로 그린다.
// 왜: "무거운 바위예요…" 같은 중요한 알림이 오른쪽 아래 알림 줄에 떠서 잘 안 보였다(사용자 지적).
//     짧은 알림("갈대 +1")만 오른쪽 아래에 남기고, 무엇에 대한 알림인지 분명한 것은 그 물건 위에 띄운다.
//     매 프레임 그리므로 칸은 미리 만들어 두고 다시 쓴다(새 메모리 할당 없음, 작업 규칙 1번).
namespace BrambleSong.Logic
{
    /// <summary>말풍선 갈래. 위쪽 띠 색이 달라 한눈에 구분된다(보통·경고·보상·흔적).</summary>
    public enum NoticeTone
    {
        Plain = 0,
        Warn = 1,
        Reward = 2,
        Trail = 3,
    }

    public sealed class WorldNotice
    {
        public string Text;
        /// <summary>말풍선 꼬리가 가리킬 자리(물건 머리 위, 세계 좌표 타일).</summary>
        public float X, Y;
        /// <summary>띄운 시각(서식지 시계). 음수면 빈 칸.</summary>
        public float At = -1f;
        /// <summary>말풍선 갈래(경고 주황·보상 금빛·흔적 초록 띠).</summary>
        public NoticeTone Tone;
        /// <summary>또렷하게 보이는 시간(초). 되풀이된 경고는 짧게 띄운다(RepeatNoticeTracker).</summary>
        public float ShowFor = WorldNoticeLog.ShowSeconds;
        /// <summary>경고 말풍선인지(막힌 길·못 함·위험).</summary>
        public bool Warn { get { return Tone == NoticeTone.Warn; } }
    }

    public sealed class WorldNoticeLog
    {
        /// <summary>한 번에 띄우는 말풍선 수. 많으면 화면이 말풍선으로 덮인다.</summary>
        public const int Capacity = 3;
        /// <summary>말풍선이 또렷하게 보이는 시간(초). 두세 줄 글을 읽을 만큼.</summary>
        public const float ShowSeconds = 5.5f;
        /// <summary>끝에 흐려지는 시간(초).</summary>
        public const float FadeSeconds = 0.6f;
        /// <summary>이 거리(타일) 안의 옛 말풍선은 새 글로 바꿔 쓴다. 같은 물건 위에 말풍선이 쌓이지 않게.</summary>
        public const float SameSpotRange = 1.5f;

        private readonly WorldNotice[] items = new WorldNotice[Capacity];

        public WorldNoticeLog()
        {
            for (int i = 0; i < Capacity; i++) items[i] = new WorldNotice();
        }

        public int Count { get { return Capacity; } }
        public WorldNotice Get(int i) { return items[i]; }

        public void Add(string text, float x, float y, float now)
        {
            Add(text, x, y, now, false);
        }

        /// <summary>warn: 경고 말풍선(주황 띠). 같은 자리 옛 말풍선은 바꿔 쓴다.</summary>
        public void Add(string text, float x, float y, float now, bool warn)
        {
            Add(text, x, y, now, warn ? NoticeTone.Warn : NoticeTone.Plain);
        }

        /// <summary>tone: 말풍선 갈래(띠 색). 같은 자리 옛 말풍선은 바꿔 쓴다.</summary>
        public void Add(string text, float x, float y, float now, NoticeTone tone)
        {
            Add(text, x, y, now, tone, ShowSeconds);
        }

        /// <summary>showSeconds: 또렷하게 보이는 시간(되풀이된 경고는 짧게).</summary>
        public void Add(string text, float x, float y, float now, NoticeTone tone, float showSeconds)
        {
            if (string.IsNullOrEmpty(text)) return;
            WorldNotice slot = null;
            // 1) 같은 자리 말풍선은 바꿔 쓴다.
            for (int i = 0; i < Capacity && slot == null; i++)
            {
                var n = items[i];
                if (n.At < 0) continue;
                float dx = n.X - x, dy = n.Y - y;
                if (dx * dx + dy * dy <= SameSpotRange * SameSpotRange) slot = n;
            }
            // 2) 빈 칸이나 끝난 칸, 없으면 가장 오래된 칸.
            for (int i = 0; i < Capacity && slot == null; i++)
                if (Alpha(items[i].At, now, items[i].ShowFor) <= 0) slot = items[i];
            if (slot == null)
            {
                slot = items[0];
                for (int i = 1; i < Capacity; i++) if (items[i].At < slot.At) slot = items[i];
            }
            slot.Text = text;
            slot.X = x;
            slot.Y = y;
            slot.At = now;
            slot.Tone = tone;
            slot.ShowFor = showSeconds > 0 ? showSeconds : ShowSeconds;
        }

        public void Clear()
        {
            for (int i = 0; i < Capacity; i++) { items[i].At = -1f; items[i].Text = null; }
        }

        /// <summary>말풍선 불투명도. 빈 칸·미래 시각(음수 나이)·끝난 칸은 0.</summary>
        public static float Alpha(float at, float now)
        {
            return Alpha(at, now, ShowSeconds);
        }

        /// <summary>보이는 시간이 정해진 말풍선의 불투명도(WorldNotice.ShowFor).</summary>
        public static float Alpha(float at, float now, float showSeconds)
        {
            if (at < 0) return 0f;
            float age = now - at;
            if (age < 0 || age >= showSeconds + FadeSeconds) return 0f;
            if (age <= showSeconds) return 1f;
            return 1f - (age - showSeconds) / FadeSeconds;
        }
    }
}
