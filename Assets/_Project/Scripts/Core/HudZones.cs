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
        private static ScreenZones zones = new ScreenZones();
        // 바로 앞에 그린 프레임의 판. Update는 OnGUI보다 먼저 돌아 이번 프레임 판이 아직 없으므로, 두 묶음을 번갈아 쓴다(새 메모리 없음).
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static ScreenZones previous = new ScreenZones();
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int frame = -1;
        // 이미 적은 겹침(자리 반올림 값). 같은 겹침을 매 프레임 적지 않게.
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly HashSet<long> reported = new HashSet<long>();
        // 이미 적은 칸넘침(글·자리). 같은 넘침을 매 프레임 적지 않게.
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly HashSet<long> spilled = new HashSet<long>();
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int suppress;
        // suppress를 센 프레임. 프레임이 바뀌면 0으로 되돌린다.
        // 왜: BeginAllowEdge와 EndAllowEdge 사이(굴림 칸 그리기 등)에서 예외가 나면 End가 안 불려 suppress가 남고,
        //     그 Play 내내 칸넘침·겹침 검사가 소리 없이 꺼진다. Begin·End는 한 OnGUI 안에서 짝을 이루므로 프레임마다 비워도 된다.
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int suppressFrame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            zones.Clear();
            previous.Clear();
            frame = -1;
            reported.Clear();
            spilled.Clear();
            suppress = 0;
            suppressFrame = -1;
        }

        /// <summary>이번 프레임 판 목록. 다른 프레임 것이 남아 있으면 비우고 돌려준다.</summary>
        public static ScreenZones Current
        {
            get
            {
                if (frame != Time.frameCount)
                {
                    var old = previous;
                    previous = zones;
                    zones = old;
                    zones.Clear();
                    frame = Time.frameCount;
                }
                return zones;
            }
        }

        /// <summary>마지막으로 다 그린 프레임의 판 목록. Update에서 "지금 화면에서 HUD에 가렸나"를 볼 때 쓴다(Current는 아직 비어 있다).</summary>
        public static ScreenZones LastDrawn { get { return frame == Time.frameCount ? previous : zones; } }

        /// <summary>판 자리(화면 픽셀)를 적는다. floating: 떠 있는 안내(HUD를 가리면 안 됨).</summary>
        public static void Mark(Rect r, bool floating = false)
        {
            var e = Event.current;
            if (e == null || e.type != EventType.Repaint) return;
            if (Suppressed) return; // 잘라 그리는 칸 안: 좌표가 칸 기준이라 판 목록에 섞지 않는다
            var z = Current;
            int before = z.Count;
            z.Add(r.x, r.y, r.width, r.height, GUI.depth, floating);
            if (z.Count == before) return;
            int other = z.OverlapWithEarlier(before);
            if (other >= 0) Report(z[other], z[before]);
        }

        /// <summary>
        /// 글·버튼·키 칸이 그려지는 자리(화면 픽셀)를 이번 프레임의 판과 견준다. 판을 걸쳐 밖으로 나가면 일지("칸넘침")와 콘솔에 한 번 적는다.
        /// 테스터 버전(TesterMode)에서만 돈다(출시 빌드에서는 아무것도 안 한다). Repaint 때만 본다.
        /// </summary>
        public static void CheckInside(Rect drawn, string what)
        {
#if UNITY_EDITOR || LABI_TESTER
            if (Suppressed || !TesterMode.On) return;
            var e = Event.current;
            if (e == null || e.type != EventType.Repaint) return;
            int i = Current.Spill(drawn.x, drawn.y, drawn.width, drawn.height, GUI.depth);
            if (i < 0) return;
            var o = Current[i];
            long key = ((long)(drawn.x / 4) * 73856093) ^ ((long)(drawn.y / 4) * 19349663) ^ (what == null ? 0 : what.GetHashCode());
            if (!spilled.Add(key)) return;
            string msg = string.Format("\"{0}\" ({1:0},{2:0} {3:0}×{4:0}) 가 판 ({5:0},{6:0} {7:0}×{8:0}) 밖으로 나감, 창 {9}×{10}",
                what, drawn.x, drawn.y, drawn.width, drawn.height, o.X, o.Y, o.W, o.H, Screen.width, Screen.height);
            PlayJournal.Write("칸넘침", msg);
            Debug.LogWarning("[UI] 칸 밖으로 나간 글·버튼: " + msg);
#endif
        }

        /// <summary>이 자리가 이번 프레임에 그린 판 안인가. 잘라 그리는 칸(굴림) 안은 늘 판 안으로 친다.</summary>
        public static bool OnPanel(Rect r)
        {
            return Suppressed || Current.Covered(r.x, r.y, r.width, r.height, GUI.depth);
        }

        /// <summary>글이 실제로 그려지는 자리(정렬·줄바꿈을 따라 잰 크기)를 판과 견주고, 줄바꿈 없는 글이 자기 칸보다 길면(잘림) 그것도 적는다.</summary>
        public static void CheckText(Rect r, string text, GUIStyle style)
        {
#if UNITY_EDITOR || LABI_TESTER
            if (Suppressed || !TesterMode.On || string.IsNullOrEmpty(text)) return;
            var e = Event.current;
            if (e == null || e.type != EventType.Repaint) return;
            float w, h;
            if (style.wordWrap)
            {
                // 줄바꿈 글이라도 한 줄에 들어가면 실제 글 너비로 잰다. 칸 너비를 그대로 쓰면 넓게 잡은 칸(가운데 정렬 연출 글)이
                // 글은 판 안인데도 "칸넘침"으로 적혔다(12-17 일지 "마음이 통했어요!" 704px 칸 > 680px 판).
                float one = Hud.TextWidth(text, style);
                if (one <= r.width && text.IndexOf('\n') < 0) { w = one; h = style.lineHeight + style.padding.vertical; }
                else { w = r.width; h = Hud.TextHeight(text, style, r.width); }
            }
            else
            {
                w = Hud.TextWidth(text, style);
                h = style.lineHeight + style.padding.vertical;
                if (w > r.width + 2 && text.IndexOf('\n') < 0)
                {
                    long key = text.GetHashCode() ^ ((long)(r.width / 4) << 32);
                    if (spilled.Add(key))
                    {
                        string msg = string.Format("\"{0}\" 글 {1:0} > 칸 {2:0}", text, w, r.width);
                        PlayJournal.Write("글잘림", msg);
                        Debug.LogWarning("[UI] 칸보다 긴 글자 (잘림): " + msg);
                    }
                }
            }
            if (h > r.height && !style.wordWrap) h = Mathf.Max(h, r.height);
            float x, y;
            switch (style.alignment)
            {
                case TextAnchor.UpperCenter: case TextAnchor.MiddleCenter: case TextAnchor.LowerCenter: x = r.center.x - w / 2; break;
                case TextAnchor.UpperRight: case TextAnchor.MiddleRight: case TextAnchor.LowerRight: x = r.xMax - w; break;
                default: x = r.x; break;
            }
            switch (style.alignment)
            {
                case TextAnchor.MiddleLeft: case TextAnchor.MiddleCenter: case TextAnchor.MiddleRight: y = r.center.y - h / 2; break;
                case TextAnchor.LowerLeft: case TextAnchor.LowerCenter: case TextAnchor.LowerRight: y = r.yMax - h; break;
                default: y = r.y; break;
            }
            // 글자 둘레 여백(패딩)만큼은 안 그려지니 줄여서 견준다(테에 딱 붙은 글을 넘침으로 보지 않게).
            CheckInside(new Rect(x + style.padding.left, y + style.padding.top, Mathf.Max(1, w - style.padding.horizontal), Mathf.Max(1, h - style.padding.vertical)), text);
#endif
        }

        /// <summary>
        /// 검사에서 뺄 구간. Begin/End 짝으로 부른다. 쓰는 곳: 판 테두리에 일부러 걸쳐 그리는 글(칸 제목),
        /// 잘라 그리는 칸(GUI.BeginGroup/BeginScrollView) 안 — 좌표가 칸 기준이라 판과 견줄 수 없고, 밖으로 나가도 잘려 안 보인다.
        /// </summary>
        /// <summary>어두운 막을 깔고 새 창을 띄울 때 부른다(MenuDraw.Backdrop). 이 뒤 판은 아래 창과 겹침을 따지지 않는다.</summary>
        public static void NewLayer()
        {
            var e = Event.current;
            if (e == null || e.type != EventType.Repaint) return;
            Current.NewLayer();
        }

        public static void BeginAllowEdge() { SyncSuppressFrame(); suppress++; }
        public static void EndAllowEdge() { SyncSuppressFrame(); if (suppress > 0) suppress--; }

        /// <summary>지금 검사를 쉬는 중인지(BeginAllowEdge 안). 지난 프레임에 남은 값은 버린다.</summary>
        private static bool Suppressed { get { SyncSuppressFrame(); return suppress > 0; } }

        private static void SyncSuppressFrame()
        {
            int f = Time.frameCount;
            if (suppressFrame == f) return;
            suppressFrame = f;
            suppress = 0;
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
