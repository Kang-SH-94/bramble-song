// 역할: 흔적 우두머리 보스전 화면 칸을 그린다. 왼쪽 위 우두머리 칸(기세 3칸·지금 방어), 왼쪽 아래 동료 합주 칸(게이지),
//       오른쪽 위 무대(우두머리와 동료·목동이 마주 보고, 합주하면 동료가 자기 스킬 모션을 보인다), 2단계 시작 전 안내 판.
// 붙이는 곳: 없음 (정적 그리기). 1단계는 CalmHud가, 2단계 공연 중에는 BandConcertHud.Overlay(HabitatController)가 부른다.
// 시안: /mnt/project-files/mockups/boss-companion-duet/ (mock2.py, 사용자 승인 12-17: 기본 디자인 그대로, 합주 칸 왼쪽 아래,
//       오른쪽 위 무대, 무대 위에서 서로 바라봄).
// 성능: OnGUI라 한 프레임에 여러 번 돈다. 글은 바뀔 때만 다시 만들고(캐시), 그림은 종이 바뀔 때만 찾는다(작업 규칙 1번).
using BrambleSong.Logic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BrambleSong
{
    public static class BossDuetHud
    {
        /// <summary>왼쪽 아래 동료 합주 칸 높이(배율 1). CalmHud.MessageColumn이 이만큼 알림 자리를 비운다.</summary>
        public const float DuetHeight = 106;
        /// <summary>왼쪽 위 우두머리 칸 높이. 원래 라비 정보 칸과 같게 둬 알림 자리 위 끝이 그대로다.</summary>
        public const float BossCardHeight = 136;
        /// <summary>2단계 공연 중 무대 칸 높이.</summary>
        private const float ConcertStageHeight = 150;
        private const float ConcertCardWidth = 196;

        // ---- 글·그림 캐시(종·언어가 바뀔 때만 다시) ----
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): ResetStatics가 Play마다 되돌린다
        private static string cachedBoss, cachedComp;
        [NoAutoStaticsCleanup] // 빠른 Play: ResetStatics가 되돌린다
        private static BrambleSong.Logic.Language cachedLang;
        [NoAutoStaticsCleanup] // 빠른 Play: ResetStatics가 되돌린다
        private static int cachedTries;
        [NoAutoStaticsCleanup] // 빠른 Play: ResetStatics가 되돌린다
        private static string bossName, bossSub, compName, skillName, readyText, soloReadyText, soloText, stage2Text;
        [NoAutoStaticsCleanup] // 빠른 Play: ResetStatics가 되돌린다
        private static Sprite bossIdle, bossHit, bossAttack, compIdle, compGather, compLift, compBurst, compIdle1, playerIdle, compIcon;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            cachedBoss = cachedComp = null;
            cachedTries = 0;
            cachedLang = default(BrambleSong.Logic.Language);
            bossName = bossSub = compName = skillName = readyText = soloReadyText = soloText = stage2Text = null;
            bossIdle = bossHit = bossAttack = compIdle = compGather = compLift = compBurst = compIdle1 = playerIdle = compIcon = null;
        }

        private static void Refresh(HabitatController c)
        {
            var spec = c.CalmSpec;
            var boss = c.Boss;
            string bossId = spec != null ? spec.Id : null;
            string compId = boss != null ? boss.CompanionSpeciesId : null;
            var lang = BrambleSong.Localization.Loc.Current;
            // 기회가 여러 번으로 정해진 우두머리만 남은 기회를 보여 준다(될 때까지·한 번뿐이면 셀 것이 없다).
            int tries = boss != null && boss.Tries > 1 ? boss.TriesLeft : 0;
            if (tries == cachedTries && bossId == cachedBoss && compId == cachedComp && lang == cachedLang && bossName != null) return;
            cachedBoss = bossId;
            cachedTries = tries;
            cachedComp = compId;
            cachedLang = lang;
            bossName = bossId != null ? HintText.MonsterName(bossId) : "";
            bossSub = (tries > 0 ? Hud.Format("boss.tries", "남은 기회 {0}번", tries) : Hud.Text("boss.title", "흔적 우두머리")) + (spec != null ? "  " + DexPanel.GradeStars(spec.Grade) : "");
            compName = compId != null ? HintText.MonsterName(compId) : "";
            skillName = compId != null ? Hud.Text(CompanionSkillRules.NameKey(compId), compId) : "";
            string cheer = PlayInput.KeyName("Cheer");
            readyText = Hud.Format("boss.duet.ready", "{0} 키로 합주!", cheer);
            soloReadyText = Hud.Format("boss.duet.solo_ready", "{0} 키로 동료 솔로!", cheer);
            soloText = compId != null ? Hud.Format("boss.stage.solo", "{0} 솔로!", compName) : "";
            stage2Text = Hud.Format("boss.stage2_ready", "{0} 키를 누르면 2단계 공연을 시작해요", PlayInput.KeyName("Interact"));
            // 그림: 우두머리(대기·움찔·공격), 동료(대기·모으기·날아오름·터짐), 목동. 그 동작 그림이 없으면 대기 그림으로.
            string bk = bossId != null ? "monster." + bossId : null;
            bossIdle = bk != null ? SpriteRegistry.Frame(bk, "idle", 0) : null;
            bossHit = bk != null && SpriteRegistry.HasFrame(bk, "gesture_head") ? SpriteRegistry.Frame(bk, "gesture_head", 0) : bossIdle;
            bossAttack = bk != null && SpriteRegistry.HasFrame(bk, "attack") ? SpriteRegistry.Frame(bk, "attack", 0) : bossIdle;
            string ck = compId != null ? "monster." + compId : null;
            compIdle = ck != null ? SpriteRegistry.Frame(ck, "idle", 0) : null;
            compIdle1 = ck != null ? SpriteRegistry.Frame(ck, "idle", 1) : null;
            compGather = ck != null && SpriteRegistry.HasFrame(ck, "gesture_head") ? SpriteRegistry.Frame(ck, "gesture_head", 0) : compIdle;
            compLift = ck != null && SpriteRegistry.HasFrame(ck, "attack") ? SpriteRegistry.Frame(ck, "attack", 0) : compGather;
            compBurst = ck != null && SpriteRegistry.HasFrame(ck, "attack") ? SpriteRegistry.Frame(ck, "attack", 1) : compLift;
            compIcon = compIdle;
            playerIdle = SpriteRegistry.Frame(ShepherdArt.Base, "idle", 0);
        }

        // ---------- 1단계(달래기 화면 안) ----------

        /// <summary>왼쪽 위 우두머리 칸: 이름·등급, 기세 3칸, 지금 단계, 지금 방어(깨면 줄을 긋는다).</summary>
        public static void DrawBossCard(HabitatController c, Rect r, float s)
        {
            var boss = c.Boss;
            if (boss == null) return;
            Refresh(c);
            Hud.Box(r, 0.9f);
            float pad = 10 * s, inner = r.width - 20 * s, x0 = r.x + pad;
            UiSkin.Label(new Rect(x0, r.y + 6 * s, inner, 18 * s), bossName, Hud.Style(12, TextAnchor.UpperCenter, true), UiSkin.Accent);
            Hud.Label(new Rect(x0, r.y + 22 * s, inner, 16 * s), bossSub, Hud.Style(11, TextAnchor.UpperCenter));
            UiSkin.Fill(new Rect(x0, r.y + 40 * s, inner, s), UiSkin.Line);
            var ls = Hud.Style(11, TextAnchor.MiddleLeft);
            string morale = Hud.Text("boss.morale", "기세");
            float mw = Hud.TextWidth(morale, ls) + 6 * s;
            Hud.Label(new Rect(x0, r.y + 44 * s, mw, 16 * s), morale, ls);
            UiSkin.SegmentBar(new Rect(x0 + mw, r.y + 47 * s, inner - mw, 10 * s), s, (float)(boss.MoraleLeft / TrailBossRules.Morale), TrailBossRules.Morale, UiSkin.Warn);
            string stage = boss.Stage == BossStage.Duel ? Hud.Text("boss.stage1", "1단계 · 몸짓 대답") : Hud.Text("boss.stage2", "2단계 · 동료와 공연");
            Hud.Label(new Rect(x0, r.y + 62 * s, inner, 16 * s), stage, Hud.Style(11, TextAnchor.UpperCenter));
            // 지금 방어 칸
            var sec = new Rect(x0, r.y + 80 * s, inner, r.height - 86 * s);
            UiSkin.Fill(sec, UiSkin.SectionFill);
            string defName, defDesc;
            DefenseText(boss, out defName, out defDesc);
            var ds = Hud.Style(11, TextAnchor.UpperLeft);
            Hud.Label(new Rect(sec.x + 4 * s, sec.y + 2 * s, sec.width - 8 * s, 16 * s), defName, Hud.Style(11, TextAnchor.UpperLeft, true));
            if (boss.DefenseBroken && boss.Stage == BossStage.Duel)
            {
                // 깬 방어는 이름에 줄을 긋는다(시안 그대로).
                float nw = Mathf.Min(sec.width - 8 * s, Hud.TextWidth(defName, Hud.Style(11, TextAnchor.UpperLeft, true)));
                UiSkin.Fill(new Rect(sec.x + 4 * s, sec.y + 10 * s, nw, s), UiSkin.Dim);
            }
            Hud.Label(new Rect(sec.x + 4 * s, sec.y + 18 * s, sec.width - 8 * s, sec.height - 20 * s), defDesc, ds);
        }

        private static void DefenseText(BossDuelState boss, out string name, out string desc)
        {
            if (boss.Stage != BossStage.Duel)
            {
                // 방어는 1단계에만 있다. 공연 중에 "부를 때 외워요"가 남아 있으면 할 일을 잘못 알려 준다.
                name = Hud.Text("boss.now", "지금");
                desc = Hud.Text("boss.concert.desc", "노트를 맞힐수록 기세가 꺾여요.");
                return;
            }
            if (boss.DefenseBroken)
            {
                name = boss.Defense == BossDefense.Thorns ? Hud.Text("boss.defense.thorns.name", "가시 갑옷") : Hud.Text("boss.defense.fog.name", "안개 장막");
                desc = Hud.Text("boss.defense.broken", "방어를 깼어요! 기세가 두 배로 꺾여요.");
                return;
            }
            switch (boss.Defense)
            {
                case BossDefense.Thorns:
                    name = Hud.Text("boss.defense.thorns.name", "가시 갑옷");
                    desc = Hud.Text("boss.defense.thorns.desc", "편안함이 절반만 차요.");
                    return;
                case BossDefense.Fog:
                    name = Hud.Text("boss.defense.fog.name", "안개 장막");
                    desc = boss.FogGaps > 0 ? Hud.Text("boss.defense.fog.thin", "안개가 옅어졌어요. 몇 개는 보여요.")
                        : Hud.Text("boss.defense.fog.desc", "칠 때 키가 가려져요. 부를 때 외워요.");
                    return;
                default:
                    name = Hud.Text("boss.now", "지금");
                    desc = "";
                    return;
            }
        }

        /// <summary>왼쪽 아래 동료 합주 칸: 동료 그림·이름·스킬 이름, 게이지, 지금 할 일.</summary>
        public static void DrawDuetCard(HabitatController c, Rect r, float s, double now)
        {
            var boss = c.Boss;
            if (boss == null) return;
            Refresh(c);
            Hud.Box(r, 0.9f);
            float pad = 10 * s, inner = r.width - 20 * s, x0 = r.x + pad;
            UiSkin.Label(new Rect(x0, r.y + 6 * s, inner, 16 * s), Hud.Text("boss.duet.title", "동료 합주"), Hud.Style(12, TextAnchor.UpperLeft, true), UiSkin.Accent);
            UiSkin.Fill(new Rect(x0, r.y + 24 * s, inner, s), UiSkin.Line);
            if (!boss.HasCompanion)
            {
                Hud.Label(new Rect(x0, r.y + 30 * s, inner, r.height - 36 * s), Hud.Text("boss.duet.none", "동료가 없어요. 동료를 데려오면 스킬로 도와줘요."), Hud.Style(11));
                return;
            }
            var icon = new Rect(x0, r.y + 30 * s, 40 * s, 40 * s);
            CalmHud.DrawSprite(icon, compIcon);
            float tx = icon.xMax + 6 * s, tw = r.xMax - pad - tx;
            Hud.Label(new Rect(tx, r.y + 30 * s, tw, 16 * s), compName, Hud.Style(11, TextAnchor.UpperLeft, true));
            Hud.Label(new Rect(tx, r.y + 46 * s, tw, 16 * s), skillName, Hud.Style(11));
            var bar = new Rect(x0, r.y + 74 * s, inner, 8 * s);
            UiSkin.Fill(bar, UiSkin.Outline);
            UiSkin.Fill(new Rect(bar.x + s, bar.y + s, (bar.width - 2 * s) * boss.GaugeFill, bar.height - 2 * s), UiSkin.DuetGauge);
            string status;
            Color col = UiSkin.Dim;
            if (boss.Stage == BossStage.Duel && boss.DefenseBroken) status = Hud.Text("boss.duet.used", "방어를 깼어요");
            else if (boss.SoloActive(now)) { status = soloText; col = UiSkin.Accent; }
            else if (boss.CanCast) { status = boss.Stage == BossStage.Duel ? readyText : soloReadyText; col = UiSkin.Accent; }
            else status = boss.Stage == BossStage.Duel ? Hud.Text("boss.duet.fill", "대답을 맞히면 차올라요") : Hud.Text("boss.duet.fill_concert", "노트를 맞히면 차올라요");
            UiSkin.Label(new Rect(x0, r.y + 84 * s, inner, 16 * s), status, Hud.Style(11), col);
        }

        // ---------- 무대(오른쪽 위) ----------

        /// <summary>
        /// 무대: 왼쪽에 우두머리(오른쪽을 봄), 오른쪽에 동료와 목동(왼쪽을 봄, 서로 마주 봄 — 사용자 12-17 지적).
        /// 스킬을 쓰면 TrailBossRules.SkillShowSeconds 동안 모으기 → 날아오름 → 빛 터짐 → 빛이 우두머리 쪽으로.
        /// </summary>
        public static void DrawStage(HabitatController c, Rect box, float s, double now)
        {
            var boss = c.Boss;
            if (boss == null || box.height < 80 * s) return;
            Refresh(c);
            UiSkin.Section(box, s, null, null);
            HudZones.Mark(box);
            var inner = new Rect(box.x + 6 * s, box.y + 6 * s, box.width - 12 * s, box.height - 12 * s);
            float floorH = 26 * s;
            float fy = inner.yMax - floorH;
            // 막: 뒤판 + 세로 주름(두 색 번갈아) + 위 띠
            UiSkin.Fill(inner, UiSkin.StageBack);
            float fold = 10 * s;
            for (float x = inner.x; x < inner.xMax - s; x += fold)
            {
                float w = Mathf.Min(fold / 2, inner.xMax - x);
                UiSkin.Fill(new Rect(x, inner.y, w, fy - inner.y), UiSkin.StageCurtain);
                if (x + w < inner.xMax) UiSkin.Fill(new Rect(x + w, inner.y, Mathf.Min(fold / 2, inner.xMax - x - w), fy - inner.y), UiSkin.StageCurtainHi);
            }
            UiSkin.Fill(new Rect(inner.x, inner.y, inner.width, 12 * s), UiSkin.StageCurtainHi);
            UiSkin.Fill(new Rect(inner.x, inner.y + 12 * s, inner.width, s), UiSkin.Outline);
            // 조명 두 줄기(은은하게 넓어짐)
            for (int k = 1; k <= 3; k += 2)
            {
                float cx = inner.x + inner.width * k / 4f;
                for (int i = 0; i < 6; i++)
                {
                    float y = inner.y + 13 * s + i * (fy - inner.y - 13 * s) / 6f;
                    float half = (8 + i * 4) * s;
                    UiSkin.Fill(new Rect(cx - half, y, half * 2, (fy - inner.y - 13 * s) / 6f), UiSkin.StageLight);
                }
            }
            // 바닥
            UiSkin.Fill(new Rect(inner.x, fy, inner.width, floorH), UiSkin.StageFloor);
            UiSkin.Fill(new Rect(inner.x, fy, inner.width, s), UiSkin.WoodLight);
            for (float x = inner.x + 24 * s; x < inner.xMax; x += 24 * s) UiSkin.Fill(new Rect(x, fy, s, floorH), UiSkin.WoodDark);

            // 스킬 연출 시간(1단계 스킬 / 2단계 솔로 시작)
            double age = now - boss.SkillAt;
            bool show = age >= 0 && age < TrailBossRules.SkillShowSeconds;
            float t = show ? (float)(age / TrailBossRules.SkillShowSeconds) : 1f;
            int step = !show ? -1 : t < 0.22f ? 0 : t < 0.42f ? 1 : t < 0.68f ? 2 : 3;
            int r8, g8, b8;
            CompanionSkillRules.ColorOf(CompanionSkillRules.FxOf(boss.CompanionSpeciesId), out r8, out g8, out b8);
            var fx = new Color32((byte)r8, (byte)g8, (byte)b8, 255);

            // 우두머리: 왼쪽, 오른쪽을 본다. 빛을 맞으면 움찔(3), 2단계 솔로 중엔 공격 자세로 버틴다.
            float feet = fy + 14 * s;
            var bossSp = step == 3 ? bossHit : step == 2 ? bossAttack : bossIdle;
            float unit = Mathf.Min(64 * s, (fy - inner.y - 16 * s));
            DrawShadow(inner.x + inner.width * 0.25f, feet - 3 * s, 26 * s, s);
            DrawSpriteFeet(new Vector2(inner.x + inner.width * 0.25f, feet), unit, bossSp, false);

            // 목동(맨 오른쪽)과 동료(그 왼쪽): 왼쪽(우두머리)을 본다.
            float px = inner.xMax - 22 * s;
            DrawSpriteFeet(new Vector2(px, feet), unit * 0.8f, playerIdle, true);
            if (!boss.HasCompanion) { StageTitle(box, s, Hud.Text("boss.stage.title", "무대")); return; }
            float cx2 = inner.xMax - inner.width * 0.36f;
            float lift = step == 1 ? 8 * s : step == 2 ? 12 * s : 0;
            var compSp = step == 0 ? compGather : step == 1 ? compLift : step == 2 ? compBurst : step == 3 ? compIdle1 : compIdle;
            float headY = feet - unit * 0.55f - lift;
            if (step == 0 || step == 1)
            {
                // 모으기: 동료 둘레에 그 스킬 빛깔 점 고리가 좁혀 든다.
                float k = step == 0 ? t / 0.22f : 1f;
                DotRing(new Vector2(cx2, headY), (30 - 14 * k) * s, fx, 10, s, 0.5f + 0.4f * k);
            }
            DrawShadow(cx2, feet - 3 * s, 20 * s, s);
            DrawSpriteFeet(new Vector2(cx2, feet - lift), unit * 0.8f, compSp, true);
            if (step == 2)
            {
                // 빛 터짐: 퍼지는 고리 + 가루
                float k = (t - 0.42f) / 0.26f;
                DotRing(new Vector2(cx2, headY), (14 + 34 * k) * s, fx, 14, s, 1f - 0.6f * k);
            }
            else if (step == 3)
            {
                // 빛이 우두머리 쪽으로 날아간다(점 줄).
                float k = (t - 0.68f) / 0.32f;
                var from = new Vector2(cx2 - 12 * s, headY);
                var to = new Vector2(inner.x + inner.width * 0.25f, feet - unit * 0.5f);
                for (int i = 0; i < 8; i++)
                {
                    float u = Mathf.Clamp01(k * 1.4f - i * 0.06f);
                    if (u <= 0 || u >= 1) continue;
                    var p = Vector2.Lerp(from, to, u);
                    float sz = (3 - i * 0.25f) * s;
                    var col = (Color)fx;
                    col.a = 1f - i * 0.1f;
                    UiSkin.Fill(new Rect(Mathf.Round(p.x - sz / 2), Mathf.Round(p.y - sz / 2), Mathf.Max(s, sz), Mathf.Max(s, sz)), col);
                }
            }
            string title = show ? skillName : boss.SoloActive(now) ? soloText : boss.Stage == BossStage.Concert ? Hud.Text("boss.stage.concert", "공연 중") : Hud.Text("boss.stage.title", "무대");
            StageTitle(box, s, title);
        }

        /// <summary>동료 스킬 이름(지금 언어). DrawBossCard가 그려질 때마다 새로 맞춘다.</summary>
        internal static string SkillName { get { return skillName; } }

        private static void StageTitle(Rect box, float s, string text)
        {
            var st = Hud.Style(12, TextAnchor.MiddleCenter, true);
            UiSkin.OutlinedLabel(new Rect(box.x + 8 * s, box.y + 8 * s, box.width - 16 * s, 16 * s), text, st, UiSkin.AccentOnDark, s);
        }

        private static void DrawShadow(float cx, float y, float halfW, float s)
        {
            UiSkin.Fill(new Rect(Mathf.Round(cx - halfW), Mathf.Round(y), Mathf.Round(halfW * 2), 3 * s), new Color(0, 0, 0, 0.3f));
        }

        private static void DotRing(Vector2 c, float radius, Color col, int dots, float s, float alpha)
        {
            col.a = Mathf.Clamp01(alpha);
            float d = 2 * s;
            for (int i = 0; i < dots; i++)
            {
                float a = i * Mathf.PI * 2 / dots;
                UiSkin.Fill(new Rect(Mathf.Round(c.x + Mathf.Cos(a) * radius - d / 2), Mathf.Round(c.y + Mathf.Sin(a) * radius * 0.7f - d / 2), d, d), col);
            }
        }

        /// <summary>발밑을 feet에 맞춰 그림을 그린다(높이 maxH 안, 정수배). flip이면 좌우를 뒤집어 왼쪽을 보게 한다.</summary>
        private static void DrawSpriteFeet(Vector2 feet, float maxH, Sprite sp, bool flip)
        {
            if (sp == null || sp.texture == null) return;
            var tr = sp.textureRect;
            float k = Units.FitScale(sp, maxH * 1.4f, maxH);
            float w = tr.width * k, h = tr.height * k;
            var dst = new Rect(Mathf.Round(feet.x - w / 2), Mathf.Round(feet.y - h), w, h);
            var tex = sp.texture;
            var uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
            // 좌우 뒤집기: 텍스처 좌표의 너비를 음수로 준다(그림을 새로 만들지 않는다).
            if (flip) uv = new Rect(uv.xMax, uv.y, -uv.width, uv.height);
            GUI.DrawTextureWithTexCoords(dst, tex, uv);
        }

        // ---------- 2단계 ----------

        /// <summary>1단계를 깬 뒤 2단계 시작을 기다리는 화면: 가운데 안내 판 + 왼쪽 우두머리 칸 + 오른쪽 위 무대.</summary>
        public static void DrawReady(HabitatController c, Rect area, float s, double now)
        {
            var boss = c.Boss;
            if (boss == null || boss.Stage != BossStage.ConcertReady) return;
            Refresh(c);
            float cw = CalmHud.SideWidth * s;
            var card = new Rect(area.x + 8 * s, area.y + 78 * s, cw, BossCardHeight * s);
            DrawBossCard(c, card, s);
            var stage = new Rect(area.xMax - cw - 8 * s, area.y + 78 * s, cw, ConcertStageHeight * s);
            if (!BossSceneRules.Enabled) DrawStage(c, stage, s, now); // 새 장면에서는 뒤 풍경에 모두 서 있다(BossSceneCast.DrawWaiting)
            var panel = new Rect(Mathf.Round(area.center.x - 170 * s), Mathf.Round(area.center.y - 60 * s), 340 * s, 120 * s);
            Hud.Box(panel, 0.95f);
            float pad = 12 * s, inner = panel.width - 24 * s;
            UiSkin.Label(new Rect(panel.x + pad, panel.y + 8 * s, inner, 18 * s), Hud.Text("boss.stage2", "2단계 · 동료와 공연"), Hud.Style(12, TextAnchor.UpperCenter, true), UiSkin.Accent);
            UiSkin.Fill(new Rect(panel.x + pad, panel.y + 28 * s, inner, s), UiSkin.Line);
            Hud.Label(new Rect(panel.x + pad, panel.y + 34 * s, inner, 16 * s), Hud.Text("boss.concert.desc", "노트를 맞힐수록 기세가 꺾여요."), Hud.Style(11, TextAnchor.UpperCenter));
            Hud.Label(new Rect(panel.x + pad, panel.y + 50 * s, inner, 16 * s), boss.ConcertPoints > 0
                ? Hud.Text("boss.wait.concert", "우두머리가 기다려 줘요. 꺾은 기세는 그대로예요.")
                : Hud.Text("boss.concert.solo_desc", "동료 솔로 동안은 두 배로 꺾여요."), Hud.Style(11, TextAnchor.UpperCenter));
            UiSkin.Label(new Rect(panel.x + pad, panel.y + 70 * s, inner, 16 * s), stage2Text, Hud.Style(11, TextAnchor.UpperCenter, true), UiSkin.Text);
            string start = Hud.Text("boss.start", "공연 시작");
            float kw1 = Hud.KeyCapWidth(PlayInput.KeyName("Interact"), start);
            float kw2 = Hud.KeyCapWidth("Esc", Hud.Text("boss.quit", "그만두기"));
            float kx = Mathf.Round(panel.center.x - (kw1 + kw2 + 12 * s) / 2);
            kx = Hud.KeyCap(kx, panel.y + 92 * s, PlayInput.KeyName("Interact"), start, ClickAction.Interact) + 12 * s;
            Hud.KeyCap(kx, panel.y + 92 * s, "Esc", Hud.Text("boss.quit", "그만두기"));
        }

        /// <summary>2단계 공연 중 위에 얹는 칸: 오른쪽 위 무대, 왼쪽 아래 우두머리 기세 + 동료 합주 칸.</summary>
        public static void DrawConcertOverlay(HabitatController c, Rect view, float s)
        {
            var boss = c.Boss;
            var run = c.BossConcertRun;
            if (boss == null || run == null) return;
            double now = run.SongTime;
            float cw = ConcertCardWidth * s;
            var stage = new Rect(view.xMax - cw - 10 * s, view.y + 38 * s, cw, ConcertStageHeight * s);
            if (BossSceneRules.Enabled) BossSceneCast.DrawConcert(c, view, now);
            else DrawStage(c, stage, s, now);
            // 누운 노트 길(새 공연 화면)은 아래가 넓어 왼쪽 아래 칸과 겹친다: 곡 이름 칸 바로 아래부터 위에서 내려 쌓는다.
            float cardTop = BandSceneRules.Enabled ? view.y + 44 * s : view.yMax - (DuetHeight + 10 + BossCardHeight + 6) * s;
            var card = new Rect(view.x + 10 * s, cardTop, cw, BossCardHeight * s);
            var duet = new Rect(view.x + 10 * s, card.yMax + 6 * s, cw, DuetHeight * s);
            DrawBossCard(c, card, s);
            DrawDuetCard(c, duet, s, now);
        }
    }
}
