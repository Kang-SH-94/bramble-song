// 역할: 이번 프레임에 그린 판(창·칸·장) 자리를 모은다(ScreenZones). 걸쳐 겹치는 판은 플레이 일지(PlayJournal)에 "화면 겹침"으로 적고,
//       떠 있는 안내 창(튜토리얼 안내)이 HUD를 가리지 않는 빈자리를 찾게 해 준다.
// 붙이는 곳: 없음 (정적 도구). Hud.Box·MenuDraw.Panel·UiSkin.Section이 알아서 적고, 큰 장(달래기 장)은 그리는 쪽이 Mark로 적는다.
// 왜: 글자 가림 지적이 반복됐다. 화면마다 따로 정한 숫자 자리로는 다른 화면이 바뀔 때 겹침을 못 잡는다.
//     이제 실제로 그린 자리로 겹침을 잡고, 기록은 Claude가 일지에서 읽어 고친다(사용자가 사진을 찍지 않아도).
// 성능: Repaint 때만 적고, 정해 둔 배열을 다시 쓴다. 겹침 글은 처음 보는 겹침일 때만 만든다(작업 규칙 1번).
using System.Collections.Generic;
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    public static class HudZones
    {
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly ScreenZones zones = new ScreenZones();
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int frame = -1;
        // 이미 적은 겹침(자리 반올림 값). 같은 겹침을 매 프레임 적지 않게.
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly HashSet<long> reported = new HashSet<long>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            zones.Clear();
            frame = -1;
            reported.Clear();
        }

        /// <summary>이번 프레임 판 목록. 다른 프레임 것이 남아 있으면 비우고 돌려준다.</summary>
        public static ScreenZones Current
        {
            get
            {
                if (frame != Time.frameCount) { zones.Clear(); frame = Time.frameCount; }
                return zones;
            }
        }

        /// <summary>판 자리(화면 픽셀)를 적는다. floating: 떠 있는 안내(HUD를 가리면 안 됨).</summary>
        public static void Mark(Rect r, bool floating = false)
        {
            var e = Event.current;
            if (e == null || e.type != EventType.Repaint) return;
            var z = Current;
            int before = z.Count;
            z.Add(r.x, r.y, r.width, r.height, GUI.depth, floating);
            if (z.Count == before) return;
            int other = z.OverlapWithEarlier(before);
            if (other >= 0) Report(z[other], z[before]);
        }

        private static void Report(ZoneBox a, ZoneBox b)
        {
            // 자리를 4픽셀 단위로 묶은 열쇠: 창이 살짝 움직여도 같은 겹침으로 본다.
            long key = ((long)(a.X / 4) * 73856093) ^ ((long)(a.Y / 4) * 19349663) ^ ((long)(b.X / 4) * 83492791) ^ ((long)(b.Y / 4) * 2654435761L) ^ ((long)(a.W / 4) << 20) ^ ((long)(b.W / 4) << 40);
            if (!reported.Add(key)) return;
            PlayJournal.Write("화면겹침", string.Format("판 ({0:0},{1:0} {2:0}×{3:0}, 순서 {4}) ↔ ({5:0},{6:0} {7:0}×{8:0}, 순서 {9}{10}) 창 {11}×{12}",
                a.X, a.Y, a.W, a.H, a.Group, b.X, b.Y, b.W, b.H, b.Group, b.Floating ? ", 떠 있는 안내" : "", Screen.width, Screen.height));
        }
    }
}
