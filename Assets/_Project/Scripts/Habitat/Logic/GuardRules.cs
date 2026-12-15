// 역할: 길목지기 규칙. 일부 구역 출구 길목을 사나운 라비가 지키고, 지나가는 길(졸 때 살금살금, 달래기, 차분한 동료, 샛길)을 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). HabitatController가 구역에 들어올 때 GuardFor로 길목지기를 놓고 매 프레임 Dozing을 본다.
// 왜: 사용자 요청 "사나운 라비가 길목을 막아 지나가기 힘든 곳도 있으면 좋겠다"(모든 길목은 아님).
//     싸워서 쫓는 대신 음악 게임답게 졸 때 몰래 지나가거나 달래서 비키게 한다(젤다 시리즈의 잠든 보초·잠자는 스노락스 참고).
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public sealed class GuardPlan
    {
        public ZoneExit Exit;
        /// <summary>길목지기가 서는 칸(출구 길 위, 가장자리에서 몇 칸 안쪽).</summary>
        public GridPoint At;
        public string SpeciesId;
    }

    public static class GuardRules
    {
        /// <summary>길목지기가 알아채는 거리(타일). 길 폭(2칸)을 다 덮어 곁으로 빠져나갈 수 없다.</summary>
        public const double WatchRadius = 3.2;
        /// <summary>한 번 졸고 깨는 주기(초)와 그중 조는 시간. 조는 동안 살금살금(Shift) 걸으면 지나간다.</summary>
        public const double Cycle = 9.0;
        public const double DozeSeconds = 3.6;
        /// <summary>출구 끝 칸에서 길을 따라 이만큼 안쪽에 선다.</summary>
        public const int InsetFromEdge = 6;

        /// <summary>
        /// 길목지기가 있는 출구: 늪·동굴 1구역의 다음 구역 길, 숲속 빈터·샘가 2구역의 샛길. 나머지 길목은 비어 있다.
        /// 서식지마다 정해져 있어 "저기는 지키는 라비가 있다"를 외울 수 있다.
        /// </summary>
        public static ZoneExit GuardedExit(HabitatSpec zone)
        {
            if (zone == null || zone.Map == null) return null;
            ZoneExitKind kind;
            if ((zone.Id == HabitatId.Swamp || zone.Id == HabitatId.Cave) && zone.Zone == 0) kind = ZoneExitKind.Next;
            else if ((zone.Id == HabitatId.Glade || zone.Id == HabitatId.Spring) && zone.Zone == 1) kind = ZoneExitKind.Side;
            else return null;
            foreach (var e in zone.Exits) if (e.Kind == kind) return e;
            return null;
        }

        /// <summary>오늘 이미 비켜 준 길목지기인지 적는 키(DayProgress.FledToday에 같이 적는다. 라비 달아남 키와 모양이 달라 섞이지 않는다).</summary>
        public static string PassedKey(HabitatId h, int zone)
        {
            return "guard:" + h + ":" + zone;
        }

        public static GuardPlan GuardFor(HabitatSpec zone, ICollection<string> passedToday)
        {
            var e = GuardedExit(zone);
            if (e == null) return null;
            if (passedToday != null && passedToday.Contains(PassedKey(zone.Id, zone.Zone))) return null;
            if (zone.FierceIds == null || zone.FierceIds.Length == 0) return null;
            int dx = e.Side == 2 ? 1 : e.Side == 3 ? -1 : 0, dy = e.Side == 0 ? 1 : e.Side == 1 ? -1 : 0;
            var at = new GridPoint(e.At.X + dx * InsetFromEdge, e.At.Y + dy * InsetFromEdge);
            // 길 칸 위에 서도록 한 칸씩 더 들어간다(출구 길은 곧게 나 있어 보통 바로 맞는다).
            for (int k = 0; k < 6 && !zone.Map.Walkable(at.X, at.Y); k++) at = new GridPoint(at.X + dx, at.Y + dy);
            return new GuardPlan { Exit = e, At = at, SpeciesId = zone.FierceIds[zone.Zone % zone.FierceIds.Length] };
        }

        /// <summary>지금 조는 중인지. offset은 깨운 뒤 다시 처음부터 세려고 더하는 값.</summary>
        public static bool Dozing(double seconds, double offset)
        {
            double t = (seconds - offset) % Cycle;
            if (t < 0) t += Cycle;
            return t >= Cycle - DozeSeconds;
        }

        /// <summary>
        /// 다가가는 목동을 막는지. 졸 때 살금살금이면 지나가고, 졸아도 뛰면 깨어 막는다. 차분한 동료(이끼거북)가 있으면
        /// 자장가로 재워 늘 지나간다.
        /// </summary>
        public static bool Blocks(double distance, bool dozing, bool sneaking, bool calmCompanion)
        {
            if (distance > WatchRadius) return false;
            if (calmCompanion) return false;
            return !(dozing && sneaking);
        }
    }
}
