// 역할: 우두머리전 장면에서 동료 라비(큰 수채 그림)와 합주 연출을 그린다. 동료는 왼쪽(우두머리)을 보고, 스킬을 쓰면 빛을 모았다가 우두머리에게 보낸다.
// 붙이는 곳: 없음 (정적 도구). TamingSceneHud.DrawBack(1단계)과 BossDuetHud.DrawConcertOverlay(2단계)가 부른다. 자리는 BossSceneRules.
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    public static class BossSceneCast
    {
        [NoAutoStaticsCleanup] // 빠른 Play: ResetStatics가 되돌린다
        private static string cachedId, singPath, happyPath, alertPath;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { cachedId = singPath = happyPath = alertPath = null; }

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
            if (Event.current.type != EventType.Repaint) return;
            float u = view.height / TamingSceneRules.DesignHeight, cx = view.center.x, foot = view.y + BossSceneRules.ConcertFootY * u;
            float bx = cx + BossSceneRules.ConcertBossX * u, h = BossSceneRules.ConcertBossHeight * u, t = c.Elapsed;
            RhythmPaint.Glow(bx, foot - 4 * u, 170 * u, Color.black, 0.5f, 0.2f);
            RhythmPaint.Glow(cx + BossSceneRules.ConcertShepherdX * u, foot - 4 * u, 80 * u, Color.black, 0.45f, 0.2f);
            RabiPortrait.SetFacing(1);
            RabiPortrait.Draw(new Rect(bx - h * 0.625f, foot - h, h * 1.25f, h), c.CalmSpec.Id, t, PortraitReaction.None, 0, false, 0, c.Boss.SoloActive(now) ? PortraitPoseKind.Alert : PortraitPoseKind.Sing);
            RabiPortrait.SetFacing(0);
            DrawCompanion(c.Boss, cx + BossSceneRules.ConcertCompanionX * u, foot, u, new Vector2(bx, foot - h * 0.5f), t, now, 0, true);
        }

        /// <summary>동료와 합주 빛. (x, foot)는 동료 발 자리, target은 우두머리 몸 가운데(화면 픽셀), u는 설계 픽셀 배율.</summary>
        public static void DrawCompanion(BossDuelState boss, float x, float foot, float u, Vector2 target, float t, double now, float hitAge, bool acrossRoad = false)
        {
            if (Event.current.type != EventType.Repaint || !boss.HasCompanion) return;
            string id = boss.CompanionSpeciesId;
            if (id != cachedId)
            {
                cachedId = id;
                singPath = "RabiPoses/" + id + "/sing";
                happyPath = "RabiPoses/" + id + "/happy";
                alertPath = "RabiPoses/" + id + "/alert";
            }
            double age = now - boss.SkillAt;
            bool show = age >= 0 && age < TrailBossRules.SkillShowSeconds;
            float k = show ? (float)(age / TrailBossRules.SkillShowSeconds) : 1f;
            int r, g, b;
            CompanionSkillRules.ColorOf(CompanionSkillRules.FxOf(id), out r, out g, out b);
            Color fx = new Color32((byte)r, (byte)g, (byte)b, 255);

            // 자세: 스킬 동안은 기쁨, 합주 게이지가 찼거나 막 맞혔으면 노래, 그 밖에는 우두머리를 노려본다
            string path = show ? happyPath : boss.SoloActive(now) || boss.CanCast || hitAge < 1.2f ? singPath : alertPath;
            var tex = PictureCache.Get(path) ?? PictureCache.Get(happyPath);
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
            if (tex != null)
            {
                float w = h * tex.width / tex.height;
                float hh = h * (1f + 0.012f * Mathf.Sin(t * 2.2f)); // 발은 붙인 채 숨 쉬듯 아주 조금
                GUI.DrawTextureWithTexCoords(new Rect(x - w / 2, foot - hh - lift, w, hh), tex, new Rect(1, 0, -1, 1)); // 원본은 오른쪽을 본다: 뒤집어 우두머리를 보게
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
    }
}
