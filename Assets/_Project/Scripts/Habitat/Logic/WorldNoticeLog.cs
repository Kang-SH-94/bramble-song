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
        /// <summary>true면 자리가 아니라 목동에 대한 알림(보상·쉬기 결과 등). 목동 머리 위를 따라가며 시간으로만 사라진다.</summary>
        public bool FollowsPlayer;
        /// <summary>뜬 뒤 목동이 이 자리에 가장 가까웠던 거리(타일). 여기서 더 멀어지면 떠난 것으로 본다.</summary>
        public float Nearest = float.MaxValue;
        /// <summary>목동이 자리를 떠난 시각. 음수면 아직 곁에 있다.</summary>
        public float LeftAt = -1f;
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
        /// <summary>가장 가까웠을 때보다 이만큼(타일) 더 멀어지면 자리에 묶인 말풍선을 거둔다.
        /// 그 자리까지의 거리만 보면 멀리서 난 사건(별똥별) 알림이 뜨자마자 사라지므로 "더 멀어진 만큼"으로 잰다.</summary>
        public const float LeaveRange = 4f;
        /// <summary>떠난 뒤 흐려지는 시간(초).</summary>
        public const float LeaveFadeSeconds = 0.4f;
        /// <summary>곧바로 멀어져도 읽을 수 있게 지키는 가장 짧은 시간(초). 글이 길면 최대까지 늘어난다.</summary>
        public const float MinReadSeconds = 1.5f, MaxReadSeconds = 2.5f;
        private const float ReadBaseSeconds = 1f, ReadSecondsPerLetter = 0.035f;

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
            Add(text, x, y, now, tone, showSeconds, false);
        }

        /// <summary>followsPlayer: 자리와 상관없는 알림. 목동을 따라가고 멀어져도 사라지지 않는다(x, y는 띄운 자리).</summary>
        public void Add(string text, float x, float y, float now, NoticeTone tone, float showSeconds, bool followsPlayer)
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
                if (Alpha(items[i], now) <= 0) slot = items[i];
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
            slot.FollowsPlayer = followsPlayer;
            slot.Nearest = float.MaxValue;
            slot.LeftAt = -1f;
        }

        /// <summary>
        /// 매 프레임 목동 자리를 알려 준다. 자리에 묶인 말풍선은 목동이 멀어지면 거둔다.
        /// 왜: 덤불 흔적 알림이 걸어서 멀어져도 화면 끝에 끌려오며 끝까지 남았다(사용자 지적).
        /// </summary>
        public void Tick(float playerX, float playerY, float now)
        {
            for (int i = 0; i < Capacity; i++)
            {
                var n = items[i];
                if (n.At < 0 || n.FollowsPlayer || n.LeftAt >= 0) continue;
                float dx = n.X - playerX, dy = n.Y - playerY;
                float distance = (float)System.Math.Sqrt(dx * dx + dy * dy);
                if (distance < n.Nearest) n.Nearest = distance;
                else if (distance > n.Nearest + LeaveRange) n.LeftAt = now;
            }
        }

        /// <summary>
        /// 말풍선을 잠깐 미뤄 둔 프레임마다 부른다: 남은 시간이 줄지 않게 띄운 시각을 그만큼 뒤로 옮긴다.
        /// 왜: 합주처럼 키를 눌러야 하는 동안에는 다른 알림을 쉬게 하고, 끝난 뒤 이어서 보여 준다(알림이 한꺼번에 떠서 겹친다는 지적).
        /// </summary>
        public void Hold(float dt)
        {
            for (int i = 0; i < Capacity; i++)
            {
                if (items[i].At < 0) continue;
                items[i].At += dt;
                if (items[i].LeftAt >= 0) items[i].LeftAt += dt;
            }
        }

        /// <summary>이 글을 읽는 데 지켜 줄 가장 짧은 시간(초).</summary>
        public static float ReadSeconds(string text)
        {
            float t = ReadBaseSeconds + (text != null ? text.Length : 0) * ReadSecondsPerLetter;
            return t < MinReadSeconds ? MinReadSeconds : t > MaxReadSeconds ? MaxReadSeconds : t;
        }

        /// <summary>말풍선 불투명도: 시간으로 흐려지는 값과, 자리를 떠나 흐려지는 값 가운데 작은 쪽.</summary>
        public static float Alpha(WorldNotice n, float now)
        {
            float a = Alpha(n.At, now, n.ShowFor);
            if (a <= 0 || n.LeftAt < 0) return a;
            float from = System.Math.Max(n.LeftAt, n.At + ReadSeconds(n.Text));
            float left = 1f - (now - from) / LeaveFadeSeconds;
            return left <= 0 ? 0f : left < a ? left : a;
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
