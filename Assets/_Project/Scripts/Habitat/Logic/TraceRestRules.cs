// 역할: 덤불 흔적(라비가 다른 시간대에 나온다는 단서)을 기억하고, 흔적 자리에서 그 시간대까지 쉬는 규칙(엔진 없는 계산).
// 붙이는 곳: 없음(정적 클래스). HabitatController가 흔적을 읽을 때·쉬기를 누를 때, EncounterRules가 라비를 고를 때,
//           RegionMapPanel이 지도에 흔적 표시를 그릴 때 부른다.
// 왜: 저녁에 "밤에 나와요" 흔적을 찾아도 구역을 나갔다 오면 밤이 지나 막혀 그 라비를 만날 수 없었다(사용자 지적).
//     그래서 1) 흔적 덤불 곁에서 그 시간대까지 쉬면 같은 구역에서 그 덤불에 그 라비가 숨고,
//     2) 흔적을 찾은 지역에서는 그 라비가 그 시간대에 더 잘 나온다(사용자 요청). 지도에도 표시한다.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public static class TraceRestRules
    {
        /// <summary>기능 스위치. 끄면 쉬기 안내·흔적 확률 올림·지도 표시가 모두 빠진다.</summary>
        public static readonly bool Enabled = true;

        /// <summary>
        /// 기능 스위치: 흔적 덤불 곁 E로 "그 시간대까지 쉬기". 꺼 둔다(사용자 테스트 12-20).
        /// 왜: 살피기·줍기와 같은 E 키라 흔적 덤불을 다시 살피려다 실수로 아침→저녁으로 건너뛰었다(친구 테스트 일지 23:59:20),
        ///     사용자도 "그 기능은 필요 없을 것 같다"고 했다. 흔적 기억·확률 올림·지도 표시(Enabled)는 그대로 둔다.
        /// </summary>
        public static readonly bool RestEnabled = false;

        /// <summary>흔적을 찾은 지역에서 그 라비를 고를 무게 배수. 못 길들인 라비 2배와 곱해진다.</summary>
        public const int TracedWeight = 3;

        /// <summary>
        /// 메아리 노래가 흔적 라비를 불러오는 확률(사용자 결정 30%). 실패하면 곡을 쓴 것으로 치지 않지만 그 구역 방문에서는
        /// 다시 굴리지 못한다(다음 구역이나 쉬고 나서 다시). 하루 네 구역이면 하루 한 번 이상 성공할 확률이 약 76%.
        /// </summary>
        public const double EchoChance = 0.3;

        /// <summary>
        /// 지금 다음 시간대(nextSlot)부터 밤까지 중 그 라비가 나오는 가장 이른 시간대. 없으면 -1.
        /// times가 비면 아무 때나 나온다(시간 탓이 아니니 쉬기를 띄우지 않는다: -1).
        /// </summary>
        public static int RestSlot(int nextSlot, TimeSlot[] times)
        {
            if (!Enabled || times == null || times.Length == 0) return -1;
            for (int s = Math.Max(0, nextSlot); s <= (int)TimeSlot.Night; s++)
                if (Array.IndexOf(times, (TimeSlot)s) >= 0) return s;
            return -1;
        }

        /// <summary>흔적을 읽으면 지역 기억에 적는다. 새로 적었으면 true(지도 표시가 늘어남).</summary>
        public static bool RecordTrace(SaveData save, HabitatId h, int zone, string speciesId)
        {
            if (!Enabled || string.IsNullOrEmpty(speciesId)) return false;
            var m = ZoneMemoryRules.Find(save, h, zone, true);
            if (m == null) return false;
            if (m.Traced == null) m.Traced = new List<string>();
            if (m.Traced.Contains(speciesId)) return false;
            m.Traced.Add(speciesId);
            return true;
        }

        /// <summary>그 지역에서 그 라비를 만나면(테이밍 시작) 흔적 표시는 할 일을 다 했으니 지운다.</summary>
        public static void ClearTrace(SaveData save, HabitatId h, int zone, string speciesId)
        {
            var m = ZoneMemoryRules.Find(save, h, zone, false);
            if (m != null && m.Traced != null) m.Traced.Remove(speciesId);
        }

        public static bool IsTraced(SaveData save, HabitatId h, int zone, string speciesId)
        {
            if (!Enabled) return false;
            var m = ZoneMemoryRules.Find(save, h, zone, false);
            return m != null && m.Traced != null && m.Traced.Contains(speciesId);
        }

        /// <summary>그 지역의 흔적 라비 목록(라비를 고를 때 무게를 올린다). 없으면 빈 목록.</summary>
        public static List<string> TracedIn(SaveData save, HabitatId h, int zone)
        {
            var list = new List<string>();
            if (!Enabled) return list;
            var m = ZoneMemoryRules.Find(save, h, zone, false);
            if (m != null && m.Traced != null) list.AddRange(m.Traced);
            return list;
        }

        /// <summary>
        /// 메아리 노래가 불러올 라비 한 마리: 흔적 목록 가운데 지금 나올 수 있고(readyNow) 아직 숨어 있지 않은 라비, Id 순 첫째.
        /// 같은 씨앗·같은 저장이면 늘 같은 라비라 버그를 다시 낼 수 있다. 없으면 null.
        /// </summary>
        public static string EchoPick(IList<string> traced, ICollection<string> hiddenNow, Func<string, bool> readyNow)
        {
            if (!Enabled || traced == null) return null;
            var list = new List<string>(traced);
            list.Sort(StringComparer.Ordinal);
            foreach (var id in list)
            {
                if (string.IsNullOrEmpty(id) || (hiddenNow != null && hiddenNow.Contains(id))) continue;
                if (readyNow == null || readyNow(id)) return id;
            }
            return null;
        }

        /// <summary>
        /// 쉬고 다시 들어온 구역: 그 흔적 덤불에 그 라비를 숨긴다. 지금 나올 수 있는(ready) 라비일 때만 한다.
        /// 그 자리에 있던 흔적은 지우고, 원래 숨을 라비가 있었으면 그 라비는 원래 라비 자리를 흔적 없는 덤불로 돌린다.
        /// </summary>
        public static bool ForceTarget(VisitPlan plan, GridPoint spot, string speciesId, bool eligibleNow)
        {
            if (!Enabled || plan == null || string.IsNullOrEmpty(speciesId) || !eligibleNow) return false;
            if (plan.TargetId != null && !(plan.TargetSpot.X == spot.X && plan.TargetSpot.Y == spot.Y))
                plan.Traces.Add(new FaintTrace { Spot = plan.TargetSpot, SpeciesId = null });
            plan.Traces.RemoveAll(t => t.Spot.X == spot.X && t.Spot.Y == spot.Y);
            plan.TargetId = speciesId;
            plan.TargetSpot = spot;
            return true;
        }
    }
}
