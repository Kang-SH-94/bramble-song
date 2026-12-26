// 역할: 우두머리전 장면에서 동료 라비(큰 수채 그림)·목동과 합주 연출을 그린다. 동료는 왼쪽(우두머리)을 보고, 스킬을 쓰면 빛을 모았다가 우두머리에게 보낸다.
// 붙이는 곳: 없음 (정적 도구). TamingSceneHud.DrawBack(1단계), CalmHud.DrawSceneBack(2단계 기다림), BossDuetHud.DrawConcertOverlay(2단계)가 부른다. 자리는 BossSceneRules.
using BrambleSong.Art;
using BrambleSong.Logic;
using BrambleSong.Village;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    public static class BossSceneCast
    {
        [NoAutoStaticsCleanup] // 빠른 Play: ResetStatics가 되돌린다
        private static BossDuelState opened; // 지금 장면을 연 우두머리전. 바뀌면 동료·목동을 새로 준비한다
        private const int Alert = 0, Sing = 1, Happy = 2;
        [NoAutoStaticsCleanup]
        private static readonly string[] Paths = new string[3];
        [NoAutoStaticsCleanup] // 바뀌지 않는 표
        private static readonly string[] LumiKeys = { "lumi.boss.alert", "lumi.boss.sing", "lumi.boss.happy" };
        [NoAutoStaticsCleanup]
        private static bool lumi;
        [NoAutoStaticsCleanup]
        private static int pose, lastPose;
        [NoAutoStaticsCleanup]
        private static float poseAt;
        [NoAutoStaticsCleanup]
        private static ShepherdStand shepherd;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            opened = null;
            shepherd = null;
            lumi = false;
            pose = lastPose = 0;
            poseAt = 0;
            for (int i = 0; i < Paths.Length; i++) Paths[i] = null;
        }

        private static void Open(HabitatController c)
        {
            if (ReferenceEquals(opened, c.Boss)) return;
            Close();
            opened = c.Boss;
            string id = opened.CompanionSpeciesId;
            Paths[Alert] = "RabiPoses/" + id + "/alert";
            Paths[Sing] = "RabiPoses/" + id + "/sing";
            Paths[Happy] = "RabiPoses/" + id + "/happy";
            lumi = false;
            for (int i = 0; i < c.Companions.Count; i++)
            {
                var m = c.Companions[i].Monster;
                if (c.Companions[i].Down || m == null || m.SpeciesId != id) continue;
                lumi = m.IsVariant;
                break;
            }
            pose = lastPose = Alert;
            poseAt = c.Elapsed - 10;
            shepherd = new ShepherdStand(c.CalmHeldLook());
        }

        /// <summary>우두머리전이 끝났다: 큰 그림과 목동 그물을 내린다. 연 적이 없으면 아무것도 안 한다.</summary>
        public static void Close()
        {
            if (opened == null) return;
            opened = null;
            if (shepherd != null) shepherd.Dispose();
            shepherd = null;
            PictureCache.ReleaseAll();
        }

        // ---------- 2단계를 기다리는 화면 ----------

        public static bool IsWaitingConcert(HabitatController c)
        {
            return BossSceneRules.Enabled && c.Phase == HabitatPhase.BossConcert && c.Boss != null && c.Boss.Stage == BossStage.ConcertReady && c.CalmSpec != null;
        }

        /// <summary>공연을 시작하기 전: 공연과 같은 자리에 서서 기다린다. 가운데 안내 판은 BossDuetHud.DrawReady가 위에 그린다.</summary>
        public static void DrawWaiting(HabitatController c, Rect view)
        {
            DrawConcertBack(c, view);
            DrawCast(c, view, NoSkill, false, 0f);
        }

        // 스킬을 쓴 시각(SkillAt)은 지난 단계의 시계 값일 수 있어, 기다리는 동안에는 늘 그보다 앞선 때로 본다
        private const double NoSkill = -1e6;

        /// <summary>2단계 공연의 뒤 풍경. 1단계에서 밝아진 숲이 그대로 이어진다.</summary>
        public static void DrawConcertBack(HabitatController c, Rect view)
        {
            if (Event.current.type != EventType.Repaint) return;
            var tex = PictureCache.Get(TamingSceneRules.FileOf(TamingSceneRules.SceneOf(c.CalmSpec.Id), true));
            Hud.Fill(view, UiSkin.StageBack);
            if (tex == null) return;
            float want = view.width / view.height, have = (float)tex.width / tex.height;
            float w = have > want ? want / have : 1, h = have > want ? 1 : have / want;
            GUI.DrawTextureWithTexCoords(view, tex, new Rect((1 - w) / 2, (1 - h) / 2, w, h));
        }

        /// <summary>2단계 공연: 노트 길 왼쪽에 우두머리, 오른쪽에 동료(와 목동)가 길을 사이에 두고 마주 본다.</summary>
        public static void DrawConcert(HabitatController c, Rect view, double now)
        {
            var run = c.BossConcertRun;
            bool playing = run != null && run.BeatSeconds > 0 && now >= 0; // 카운트 동안에는 악기를 들고 기다린다
            DrawCast(c, view, now, playing, playing ? (float)run.BeatAt(now) : 0f);
        }

        private static void DrawCast(HabitatController c, Rect view, double now, bool playing, float beat)
        {
            if (Event.current.type != EventType.Repaint) return;
            float u = view.height / TamingSceneRules.DesignHeight, cx = view.center.x, foot = view.y + BossSceneRules.ConcertFootY * u;
            var run = c.BossConcertRun;
            int keys = run != null && run.State == BandConcert.Phase.Playing ? run.KeyCount : BandChart.KeyCount(TrailBossRules.ConcertDifficulty(c.CalmSpec.Grade), BandChart.PickedKeys(GameRoot.Instance.Save.BandKeyPick)); // 기다릴 때도 공연이 시작되면 설 자리에 미리 선다
            float size, bossX, companionX, shepherdX;
            BossSceneRules.ConcertSpots(view.width / 2 / u, keys, out size, out bossX, out companionX, out shepherdX);
            float bx = cx + bossX * u, h = BossSceneRules.ConcertBossHeight * size * u, t = c.Elapsed;
            RhythmPaint.Glow(bx, foot - 4 * u, 170 * u, Color.black, 0.5f, 0.2f);
            RabiPortrait.SetFacing(1);
            RabiPortrait.Draw(new Rect(bx - h * 0.625f, foot - h, h * 1.25f, h), c.CalmSpec.Id, t, PortraitReaction.None, 0, false, 0, !playing || c.Boss.SoloActive(now) ? PortraitPoseKind.Alert : PortraitPoseKind.Sing);
            RabiPortrait.SetFacing(0);
            DrawShepherd(c, cx + shepherdX * u, foot - BossSceneRules.ShepherdFootUp * u, u * size, playing, beat);
            DrawCompanion(c, cx + companionX * u, foot, u * size, new Vector2(bx, foot - h * 0.5f), now, playing ? 0 : 99, true);
        }

        /// <summary>목동: 입은 옷 그대로 왼쪽(우두머리)을 보고 선다. playing이면 beat에 맞춰 연주하고, 아니면 악기를 든 채 쉰다.</summary>
        public static void DrawShepherd(HabitatController c, float x, float foot, float u, bool playing, float beat)
        {
            if (Event.current.type != EventType.Repaint) return;
            Open(c);
            RhythmPaint.Glow(x, foot - 4 * u, 76 * u, Color.black, 0.45f, 0.2f);
            shepherd.Draw(x, foot, BossSceneRules.ShepherdHeight * u, c.Elapsed, playing, beat);
        }

        /// <summary>동료와 합주 빛. (x, foot)는 동료 발 자리, target은 우두머리 몸 가운데(화면 픽셀), u는 설계 픽셀 배율.</summary>
        public static void DrawCompanion(HabitatController c, float x, float foot, float u, Vector2 target, double now, float hitAge, bool acrossRoad = false)
        {
            var boss = c.Boss;
            if (Event.current.type != EventType.Repaint || !boss.HasCompanion) return;
            Open(c);
            string id = boss.CompanionSpeciesId;
            float t = c.Elapsed;
            double age = now - boss.SkillAt;
            bool show = age >= 0 && age < TrailBossRules.SkillShowSeconds;
            float k = show ? (float)(age / TrailBossRules.SkillShowSeconds) : 1f;
            int r, g, b;
            CompanionSkillRules.ColorOf(CompanionSkillRules.FxOf(id), out r, out g, out b);
            Color fx = new Color32((byte)r, (byte)g, (byte)b, 255);

            // 자세: 스킬 동안은 기쁨, 합주 게이지가 찼거나 막 맞혔으면 노래, 그 밖에는 우두머리를 노려본다
            // 음마다 바뀌면 그림이 끊겨 보인다: 스킬 말고는 한 자세를 적어도 2초 지키고, 바뀔 때는 서로 스며든다(StagePose와 같은 값).
            int want = show ? Happy : boss.SoloActive(now) || boss.CanCast || hitAge < 1.2f ? Sing : Alert;
            if (want != pose && (want == Happy || t - poseAt >= StagePose.HoldSeconds)) { lastPose = pose; pose = want; poseAt = t; }
            for (int i = 0; i < Paths.Length; i++) Picture(i, id); // 한 프레임에 한 장씩 읽으므로 미리 모두 데워 둔다: 스킬 순간에 그림이 비지 않는다
            float blend = Mathf.Clamp01((t - poseAt) / (float)StagePose.BlendSeconds);
            Texture2D tex = Picture(pose, id), old = blend < 1f ? Picture(lastPose, id) : null;
            if (tex == null) { tex = Picture(lastPose, id); old = null; }
            float lift = show && k < 0.68f ? Mathf.Sin(Mathf.Clamp01(k / 0.68f) * Mathf.PI) * 46 * u : 0;
            float h = BossSceneRules.CompanionHeight * u;
            float mid = foot - h * 0.45f - lift;
            RhythmPaint.Glow(x, foot - 4 * u, 120 * u, Color.black, 0.45f, 0.2f);
            if (boss.CanCast) RhythmPaint.Glow(x, mid, 210 * u, fx, 0.35f + 0.15f * Mathf.Sin(t * 3f));
            if (show)
            {
                float gather = Mathf.Clamp01(k / 0.42f);
                if (k < 0.42f) RhythmPaint.Ring(x, mid, (230 - 130 * gather) * u, fx, 0.4f + 0.5f * gather);
                RhythmPaint.Glow(x, mid, (140 + 120 * gather) * u, fx, 0.75f * (1 - Mathf.Clamp01((k - 0.68f) / 0.32f)));
            }
            float hh = h * (1f + 0.012f * Mathf.Sin(t * 2.2f)); // 발은 붙인 채 숨 쉬듯 아주 조금
            // 둘 다 반쯤 비치면 뒤 숲이 보인다: 새 자세가 다 나온 뒤에 옛 자세가 사라진다
            if (old != null) DrawPose(old, x, foot - lift, h, hh, 2f - blend * 2f);
            if (tex != null) DrawPose(tex, x, foot - lift, h, hh, old != null ? blend * 2f : 1f);
            if (show && !string.IsNullOrEmpty(BossDuetHud.SkillName))
            {
                // 무엇을 썼는지 동료 머리 위에 스킬 이름을 띄운다
                float s = Hud.UiScale;
                UiSkin.OutlinedLabel(new Rect(x - 90 * s, foot - lift - h - 26 * s, 180 * s, 18 * s), BossDuetHud.SkillName, Hud.Style(12, TextAnchor.MiddleCenter, true), UiSkin.AccentOnDark, s);
            }
            if (!show || k < 0.42f) return;
            // 빛줄기: 동료에서 우두머리로 포물선으로 날아가 터진다
            float fly = Mathf.Clamp01((k - 0.42f) / 0.36f);
            for (int i = 0; i < 14; i++)
            {
                float q = fly * 1.5f - i * 0.036f;
                if (q <= 0 || q >= 1) continue;
                if (acrossRoad && q > 0.16f && q < 0.72f) continue; // 노트 길 위로는 지나가지 않는다: 내려오는 노트와 섞여 보인다
                float px = Mathf.Lerp(x - 60 * u, target.x, q), py = Mathf.Lerp(mid, target.y, q) - Mathf.Sin(q * Mathf.PI) * 90 * u;
                RhythmPaint.Glow(px, py, (46 - i * 2.4f) * u, i % 3 == 0 ? Color.white : fx, 0.95f - i * 0.05f);
            }
            float burst = (k - 0.72f) / 0.28f;
            if (burst <= 0) return;
            RhythmPaint.Glow(target.x, target.y, (160 + 160 * burst) * u, fx, 0.7f * (1 - burst));
            RhythmPaint.Ring(target.x, target.y, (90 + 240 * burst) * u, fx, 1 - burst);
        }

        private static Texture2D Picture(int i, string id) { return lumi ? PictureCache.GetLumi(LumiKeys[i], Paths[i], id) : PictureCache.Get(Paths[i]); }

        private static void DrawPose(Texture2D tex, float x, float foot, float h, float tall, float alpha)
        {
            float w = h * tex.width / tex.height;
            var keep = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
            GUI.DrawTextureWithTexCoords(new Rect(x - w / 2, foot - tall, w, tall), tex, new Rect(1, 0, -1, 1)); // 원본은 오른쪽을 본다: 뒤집어 우두머리를 보게
            GUI.color = keep;
        }
    }
}
