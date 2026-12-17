// 역할: 테이밍 화면 큰 라비 그림 위에 뜨는 반응 표시(부름 방울·음표·하트·땀방울)가 언제, 얼마나 떠오르고 사라지는지 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). PortraitMarks(그리는 쪽)와 CalmHud가 부른다.
// 왜 표시로 알리나: 테이밍 중 눈은 노트 길에 있어서 그림 오른쪽 칸의 작은 움직임은 안 보였다(12-17 소감).
//   움직임을 키우면 잘라 만든 수채 부위(머리·귀·다리)가 몸에서 떨어져 보이니, 몸은 작고 자연스럽게 두고
//   진한 테를 두른 표시가 떠올랐다 천천히 사라지게 해 곁눈으로도 보이게 한다. 깜빡이거나 번쩍이지 않는다(작업 규칙 10번).
using System;

namespace BrambleSong.Logic
{
    /// <summary>표시 종류. 숫자를 직접 적는다(작업 규칙 9번).</summary>
    public enum PortraitMarkKind
    {
        None = 0,
        /// <summary>라비가 몸짓으로 부를 때: 머리 위 둥근 방울 안 음표(그 몸짓 노트 길 색).</summary>
        Call = 1,
        /// <summary>내가 맞혔을 때마다: 머리에서 음표 하나가 떠오른다.</summary>
        Note = 2,
        /// <summary>마디를 다 맞혔거나 좋아하는 가락을 찾았을 때: 하트 셋.</summary>
        Heart = 3,
        /// <summary>틀렸을 때: 머리 옆 땀방울이 흘러내린다.</summary>
        Sweat = 4,
    }

    public static class PortraitMarkRules
    {
        /// <summary>기능 스위치(작업 규칙 9번): 끄면 표시 없이 예전처럼 그림만 움직인다.</summary>
        public static readonly bool Enabled = true;

        /// <summary>표시가 보이는 시간(초).</summary>
        public const double CallLife = 0.6, NoteLife = 1.1, HeartLife = 1.3, SweatLife = 1.2;
        /// <summary>사라지기 시작하는 때(초). 그 전까지는 또렷하다.</summary>
        public const double CallFadeAt = 0.4, NoteFadeAt = 0.6, HeartFadeAt = 0.8, SweatFadeAt = 0.8;
        /// <summary>떠오르는 높이(설계 픽셀). 칸 위로 나가지 않게 그리는 쪽이 칸 안으로 당긴다.</summary>
        public const float NoteRise = 34f, HeartRise = 40f, SweatFall = 14f;
        /// <summary>하트 셋이 차례로 나오는 사이(초).</summary>
        public const double HeartStagger = 0.12;
        /// <summary>동시에 떠 있을 수 있는 음표 수. 빠른 곡에서도 최근 것만 그려 칸이 음표로 덮이지 않게.</summary>
        public const int NoteSlots = 4;
        /// <summary>맞힐 때 몸이 눌렸다 펴지는 정도(높이 비율)와 시간(초). 몸 전체를 한 장처럼 눌러서 부위 이음매가 안 벌어진다.</summary>
        public const float HitSquash = 0.035f;
        public const double HitSquashLength = 0.25;

        public static double Life(PortraitMarkKind k)
        {
            switch (k)
            {
                case PortraitMarkKind.Call: return CallLife;
                case PortraitMarkKind.Note: return NoteLife;
                case PortraitMarkKind.Heart: return HeartLife + HeartStagger * 2;
                case PortraitMarkKind.Sweat: return SweatLife;
                default: return 0;
            }
        }

        /// <summary>age초 된 표시가 지금 보이는지. 음수 나이(아직 안 일어남·지난 판의 시각)는 안 보인다(FxTiming과 같은 뜻).</summary>
        public static bool Alive(PortraitMarkKind k, double age)
        {
            return k != PortraitMarkKind.None && age >= 0 && age < Life(k);
        }

        /// <summary>불투명도 0~1: fadeAt까지 1, 그 뒤 life까지 0으로 줄어든다.</summary>
        public static float Alpha(double age, double life, double fadeAt)
        {
            if (age < 0 || age >= life) return 0f;
            if (age <= fadeAt) return 1f;
            return (float)((life - age) / (life - fadeAt));
        }

        /// <summary>떠오르는 정도 0~1: 처음엔 빠르고 끝에서 느려진다(가볍게 떠오르는 느낌).</summary>
        public static float Rise(double age, double life)
        {
            if (age <= 0) return 0f;
            if (age >= life) return 1f;
            double x = 1 - age / life;
            return (float)(1 - x * x * x);
        }

        /// <summary>부름 방울 크기 배율: 0.12초 동안 톡 커졌다(최대 1.15) 1로 앉는다.</summary>
        public static float CallScale(double age)
        {
            if (age < 0) return 0f;
            double u = Math.Min(1.0, age / 0.12);
            return (float)(u * (1 + 0.15 * Math.Sin(u * Math.PI)));
        }

        /// <summary>맞힌 뒤 age초의 몸 높이 변화(비율, 음수 = 눌림). 0.25초 동안 눌렸다 돌아온다.</summary>
        public static float Squash(double age)
        {
            if (age < 0 || age >= HitSquashLength) return 0f;
            return -HitSquash * (float)Math.Sin(age / HitSquashLength * Math.PI);
        }

        /// <summary>음표를 띄우는 판정(맞힘). 끝까지 이어 분 길게 누르기도 맞힘이다.</summary>
        public static bool IsHit(Judgement j)
        {
            return j == Judgement.Perfect || j == Judgement.Good || j == Judgement.HoldDone;
        }

        /// <summary>
        /// 맞힌 시각을 고리 배열(가장 오래된 칸을 덮어씀)에 넣는다. 새로 할당하지 않는다(매 프레임 코드, 작업 규칙 1번).
        /// next는 다음에 쓸 칸 번호.
        /// </summary>
        public static void Push(double[] ring, ref int next, double time)
        {
            if (ring == null || ring.Length == 0) return;
            if (next < 0 || next >= ring.Length) next = 0;
            ring[next] = time;
            next = (next + 1) % ring.Length;
        }

        /// <summary>고리 배열을 비운다(새 판). 아주 작은 수로 채워 나이가 늘 수명보다 크게.</summary>
        public static void Clear(double[] ring, ref int next)
        {
            if (ring == null) return;
            for (int i = 0; i < ring.Length; i++) ring[i] = double.MinValue / 4;
            next = 0;
        }

        /// <summary>음표 i번의 옆 흔들림(설계 픽셀): 같은 자리에 겹쳐 쌓이지 않게 칸마다 엇갈리고 살랑인다.</summary>
        public static float NoteSway(int slot, double age)
        {
            return (float)(Math.Sin(age * 5 + slot) * 6 + (slot & 1) * 10);
        }
    }
}
