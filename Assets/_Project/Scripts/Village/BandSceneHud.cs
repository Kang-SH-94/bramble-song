// 역할: 공연창 새 화면을 그린다. 화면 전체가 곡에 맞는 무대 그림이고, 가운데 누운 노트 길, 왼쪽에 주선율 라비 크게, 오른쪽에 나머지 악단,
//       맞힐 때 터지는 꽃과 빛, 잘 이어 치면 무대가 절정 그림으로 바뀌는 "하모니 타임"을 맡는다.
// 붙이는 곳: 없음 (보통 C# 클래스). BandConcertHud가 하나 들고 공연 중 OnGUI에서 Draw를, 공연이 끝나면 Close를 부른다.
//       BandSceneRules.Enabled를 끄면 BandConcertHud가 예전 "나무 라디오 장"(CalmCabinet)으로 그린다.
// 노트가 보이는 때와 판정은 바꾸지 않는다: 진행 0~1이 규칙 코드의 내려오는 시간(ApproachSeconds)과 똑같아 카운트 중에는 노트가 안 보인다.
// 보스전·폭풍 공연(stage = false)은 자기 창(Overlay)이 양옆을 쓰고 뒤에 서식지가 보여야 해서 무대 그림·라비·모서리 장식을 그리지 않는다.
// 성능: 길은 한 번 구운 그림(BandRoadArt), 조각은 정한 수만 돌려 쓴다(RhythmBits). 그리기는 Repaint 때만 한다.
using BrambleSong.Logic;
using BrambleSong.Settings;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class BandSceneHud
    {
        private const float JudgeSeconds = 0.6f, HitSeconds = 0.42f, MileSeconds = 1.5f, HarmonySeconds = 2f;
        private const int MileEvery = 50;
        private const float LeadHeight = 480, BandHeight = 215, FloorY = 905;

        // 날리는 조각 그림. 순서를 아래 번호가 가리킨다.
        private static readonly string[] BitPaths =
        {
            null, null, null, null, "RhythmFx/f_white", "RhythmFx/petal", "RhythmFx/star4", "RhythmFx/leaf",
        };
        private const int BitLeaf = 7, BitWhite = 4, BitPetal = 5, BitStar = 6;
        // 앞의 네 칸은 고른 이펙트의 색 넷(burstPictures)이 들어간다. 나머지는 꽃 이펙트에 섞이는 무대 조각이다.
        private const string CrowdPath = "RhythmFx/crowd";

        private readonly BandRoadArt road = new BandRoadArt();
        private readonly RhythmBits bits = new RhythmBits();
        private readonly HarmonyTime harmony = new HarmonyTime();
        private readonly SongLyricLine lyricLine = new SongLyricLine();
        private readonly StageLyricLine stageLyric = new StageLyricLine();
        private float keyY = RhythmRoad.KeyY; // 키 판 높이: 자막이 아래에 놓이면 조금 비켜 준다
        private readonly Texture2D[] bitPictures = new Texture2D[BitPaths.Length];
        private readonly Texture2D[] noteTextures = new Texture2D[4];
        private readonly double[] seenHit = new double[8], seenHold = new double[8];

        private BandPlaySession session; // 새 판인지 알아본다
        private RhythmSkin skin;
        private RhythmBurst burst; // 고른 이펙트
        private readonly RhythmBurstPictures burstPictures = new RhythmBurstPictures();
        private BandScene scene;
        private string scenePath, climaxPath;
        private double lastTime;
        private float fever; // 0~1, 하모니 타임 그림이 스며든 정도
        private double mileAt = double.MinValue;
        private int mileCombo;
        private string mileText;

        // 악단: 편성이 바뀔 때만 다시 만든다
        private int memberStamp = -1, memberCount, lead;
        private readonly string[] singPaths = new string[BandRules.MaxSeats], happyPaths = new string[BandRules.MaxSeats];
        private readonly Sprite[] lumiSing = new Sprite[BandRules.MaxSeats];
        private readonly BandPart[] parts = new BandPart[BandRules.MaxSeats];
        private string leadText;
        private readonly StagePose[] poses = new StagePose[BandRules.MaxSeats];
        private readonly float[] voices = new float[BandRules.MaxSeats]; // 소리에 맞춰 들썩이는 정도(부드럽게 따라간다)

        // 글: 값이 바뀔 때만 다시 만든다
        private int shownCombo = -1;
        private string comboDigits;
        private static readonly string[] CountDigits = { "", "1", "2", "3", "4" };

        // 이번 그리기의 자리
        private float u, cx, top;
        private int keys;

        /// <summary>창 아래 끝(화면 y)까지 노트 길과 겹치지 않는 왼쪽·오른쪽 끝(화면 x). 폭풍 공연·보스전 창이 쓴다.</summary>
        public static void SideLimits(BandConcert c, Rect view, float bottom, out float left, out float right)
        {
            float u = view.height / RhythmRoad.DesignHeight;
            float half = RhythmRoad.ClearHalf(c.KeyCount, (bottom - view.y) / u) * u;
            left = view.center.x - half;
            right = view.center.x + half;
        }

        /// <summary>공연이 끝났다: 큰 그림을 모두 내린다(마을로 돌아가면 쓰지 않는 메모리).</summary>
        public void Close()
        {
            if (session == null) return;
            session = null;
            road.Release();
            bits.Clear();
            burstPictures.Release();
            for (int i = 0; i < noteTextures.Length; i++)
            {
                if (noteTextures[i] != null) Object.Destroy(noteTextures[i]);
                noteTextures[i] = null;
            }
            for (int i = 0; i < bitPictures.Length; i++) bitPictures[i] = null;
            PictureCache.ReleaseAll();
            memberStamp = -1;
        }

        // ---------- 바깥에서 부르는 그리기 ----------

        public void Draw(BandConcert c, Rect view, float s, bool stage, bool blind, string title, string score)
        {
            u = view.height / RhythmRoad.DesignHeight;
            cx = Mathf.Round(view.center.x);
            top = view.y;
            keys = c.KeyCount;
            keyY = StageLyricLine.KeyY(c.Lyrics);
            double now = c.SongTime;
            if (c.Session != session) Begin(c, now);
            HandleClicks(c);
            if (Event.current.type == EventType.Repaint)
            {
                bool fx = GameSettings.ShowConcertFx;
                Prepare(c, stage);
                Step(c, now, blind, fx);
                float beat = Beat(c, now), pulse = Mathf.Exp(-(beat - Mathf.Floor(beat)) * 5);
                if (stage) DrawStage(c, view, now, beat, pulse, fx);
                else Hud.Fill(view, new Color(0, 0, 0, 0.35f)); // 뒤 서식지를 살짝 어둡게 해서 노트에 눈이 가게
                DrawRoad(c, now, beat, pulse, fx, blind);
                DrawNotes(c, now, fx);
                DrawCrown(pulse, fx, blind ? 0 : HarmonyGauge); // 노트 다음에: 노트가 왕관을 뚫지 않고 그 뒤에서 나온다
                if (!blind) DrawHits(c, now, fx);
                bits.Draw(new Vector2(view.x, view.y), u, bitPictures, keys, HalfView());
                if (stage) CoverOutside(view);
            }
            DrawKeys(c);
            DrawTexts(c, view, s, now, blind, title, score, stage);
        }

        /// <summary>16:9가 아닌 창의 검은 여백으로 삐져나온 조명·라비 날개·꽃을 덮는다(여백은 원래 검은색이다).</summary>
        private static void CoverOutside(Rect view)
        {
            Hud.Fill(new Rect(0, 0, view.x, Screen.height), Color.black);
            Hud.Fill(new Rect(view.xMax, 0, Screen.width - view.xMax, Screen.height), Color.black);
            Hud.Fill(new Rect(0, 0, Screen.width, view.y), Color.black);
            Hud.Fill(new Rect(0, view.yMax, Screen.width, Screen.height - view.yMax), Color.black);
        }

        // ---------- 준비 ----------

        private void Begin(BandConcert c, double now)
        {
            session = c.Session;
            harmony.Reset(session.Notes.Count);
            bits.Clear();
            fever = 0;
            lastTime = now;
            mileAt = double.MinValue;
            shownCombo = -1;
            for (int i = 0; i < poses.Length; i++) { poses[i] = new StagePose(); voices[i] = 0; }
            for (int i = 0; i < seenHit.Length; i++) { seenHit[i] = c.LaneHitTime[i]; seenHold[i] = session.HoldDoneAt(i); } // 지난 판의 맞힘으로 꽃이 터지지 않게
            scene = BandSceneRules.SceneOf(c.Song.Id);
            scenePath = BandSceneRules.FileOf(scene, false);
            climaxPath = BandSceneRules.FileOf(scene, true);
        }

        /// <summary>멈췄다 이어서 곡 시각이 뒤로 갔다. 비워진 판정 시각을 "새로 맞힘"으로 보고 꽃을 터뜨리지 않게 다시 맞춘다.</summary>
        private void Rewound(BandConcert c)
        {
            mileAt = double.MinValue;
            for (int i = 0; i < poses.Length; i++) poses[i] = new StagePose();
            for (int i = 0; i < seenHit.Length; i++) { seenHit[i] = c.LaneHitTime[i]; seenHold[i] = c.Session.HoldDoneAt(i); }
        }

        private void Prepare(BandConcert c, bool stage)
        {
            var root = GameRoot.Instance;
            skin = RhythmSkin.Of(root != null ? RhythmFrameRules.Worn(root.Save) : RhythmFrameRules.Default);
            road.Build(skin, keys, u, stage);
            for (int i = 0; i < noteTextures.Length; i++)
                if (noteTextures[i] == null) noteTextures[i] = RhythmPaint.MakeNote(RhythmSkin.LaneColors[i]);
            // PictureCache는 한 프레임에 한 장만 읽는다: 절정 그림까지 카운트 동안 미리 다 읽어 곡 중간에 멈칫하지 않게 한다.
            burst = root != null ? RhythmBurstRules.Worn(root.Save) : RhythmBurstRules.Default;
            var look = RhythmBurstLook.Of(burst);
            bits.SetLook(look);
            burstPictures.Build(burst);
            for (int i = 0; i < bitPictures.Length; i++) bitPictures[i] = i < RhythmBurstPictures.Count ? burstPictures[i] : PictureCache.Get(BitPaths[i]);
            PictureCache.Get(skin.CrownPath);
            if (!stage) return;
            // 고른 배경에 쓰는 그림만 읽는다(어두운 바탕이면 큰 그림을 메모리에 올리지 않는다).
            var backdrop = GameSettings.StageBackdrop;
            if (backdrop == StageBackdrop.Picture || backdrop == StageBackdrop.DimPicture) PictureCache.Get(scenePath);
            if (backdrop == StageBackdrop.Picture)
            {
                PictureCache.Get(climaxPath);
                PictureCache.Get(CrowdPath);
            }
            RefreshMembers(c);
        }

        private void RefreshMembers(BandConcert c)
        {
            int n = Mathf.Min(c.Members.Count, BandRules.MaxSeats), stamp = n;
            for (int i = 0; i < n; i++) stamp = stamp * 31 + c.Members[i].Id;
            if (stamp == memberStamp) return;
            memberStamp = stamp;
            memberCount = n;
            for (int i = 0; i < n; i++)
            {
                var m = c.Members[i];
                parts[i] = BandRules.VoiceOf(MonsterCatalog.Get(m.SpeciesId)).Part;
                singPaths[i] = "RabiPoses/" + m.SpeciesId + "/sing";
                happyPaths[i] = "RabiPoses/" + m.SpeciesId + "/happy";
                lumiSing[i] = m.IsVariant ? PortraitPngLoader.LoadLumi(singPaths[i], m.SpeciesId) : null; // 색 다른 라비는 자기 색으로
            }
            lead = BandSpotlight.FirstSeat(parts, n);
            leadText = lead >= 0 && lead < n ? VillageText.MonsterName(c.Members[lead].SpeciesId) + " · " + StagePanel.PartName(parts[lead]) : null;
        }

        private static float Beat(BandConcert c, double now)
        {
            return c.BeatSeconds > 0 ? (float)(now >= 0 ? c.BeatAt(now) : now / c.BeatSeconds + 1000) : 0; // 곡 앞 카운트 동안에도 박이 끊기지 않게 양수로
        }

        // ---------- 시간에 따라 바뀌는 것 ----------

        private void Step(BandConcert c, double now, bool blind, bool fx)
        {
            if (now < lastTime - 0.5) Rewound(c);
            float dt = Mathf.Clamp((float)(now - lastTime), 0f, 0.05f); // 곡 시계로 잰다: 멈추면 조각도 멈춘다
            lastTime = now;
            for (int i = 0; i < memberCount; i++)
            {
                // 음마다 자세가 바뀌거나 튀어 오르지 않게: 자세는 쉴 때만 바꾸고 들썩임은 천천히 따라간다(StagePose)
                poses[i].Update(now - c.SeatLastSound[i], fever > 0.5f, now);
                voices[i] += (Sounding(c, i, now) - voices[i]) * (1 - Mathf.Exp(-dt * 9));
            }
            var ses = c.Session;
            // 블라인드 도전은 맞혔는지 화면으로 알리지 않는다: 게이지도 차지 않는다.
            if (!blind && harmony.Update(ses.Perfect + ses.Good + ses.HoldDone, ses.Miss + ses.HoldBroken, now) && fx)
                for (int d = -1; d <= 1; d += 2)
                    bits.Spray(HalfView() + d * SideSpray(), 900, 34, RainA(), RainB(), Color.white, 1900, 0.3f, 48, 2.4f, 950, d * 0.2f, true); // 난간 밖에서 바깥쪽으로 솟아 노트를 가리지 않는다
            fever += ((harmony.On ? 1 : 0) - fever) * (1 - Mathf.Exp(-dt * 3.2f));
            if (fx && !blind)
            {
                for (int lane = 0; lane < keys; lane++)
                {
                    float x = HalfView() + RhythmRoad.LaneOffset(keys, lane);
                    // 긴 노트를 누르는 동안 꽃과 별이 솟는다(꽃 분수)
                    if (ses.IsHoldingLane(lane) && bits.Next01() < dt * BandHoldFx.SpraysPerSecond)
                        bits.Spray(x, RhythmRoad.JudgeY - 6, BandHoldFx.SprayBits, ColorOf(c, lane), SceneBit(ColorOf(c, lane)), Color.white, 820, 0.55f, 32, 0.8f, 1000);
                    double done = ses.HoldDoneAt(lane);
                    if (done == seenHold[lane] || done > now) continue; // 조금 일찍 떼도 노트가 끝나는 박에 터진다(끝 소리와 같은 때)
                    seenHold[lane] = done;
                    bits.Spray(x, RhythmRoad.JudgeY - 6, BandHoldFx.FinishBits, ColorOf(c, lane), burst == RhythmBurst.Flower ? BitStar : SceneBit(ColorOf(c, lane)), Color.white, 1150, 0.7f, 40, 1.1f, 1000);
                    bits.Spray(x, RhythmRoad.JudgeY, 8, RhythmBits.Dot, RhythmBits.Dot, Color.white, 1200, 1f, 16, 0.6f, 500);
                }
                for (int lane = 0; lane < keys; lane++)
                {
                    if (c.LaneHitTime[lane] == seenHit[lane]) continue;
                    seenHit[lane] = c.LaneHitTime[lane];
                    if (c.LaneHitJudge[lane] == BandJudge.HoldDone) continue; // 긴 노트의 끝은 위에서 터뜨린다
                    bool great = Great(c.LaneHitJudge[lane]);
                    int color = ColorOf(c, lane);
                    float x = HalfView() + RhythmRoad.LaneOffset(keys, lane);
                    bits.Spray(x, RhythmRoad.JudgeY - 6, great ? 6 : 5, color, SceneBit(color), Color.white, 760, 0.85f, 34, 0.85f, 900);
                    bits.Spray(x, RhythmRoad.JudgeY, 4, RhythmBits.Dot, RhythmBits.Dot, RhythmSkin.LaneColors[color], 900, 1.2f, 13, 0.5f, 500);
                }
                if (ses.Combo >= MileEvery && ses.Combo % MileEvery == 0 && ses.Combo != mileCombo)
                    for (int d = -1; d <= 1; d += 2)
                        bits.Spray(HalfView() + d * SideSpray(), 860, 18, RainA(), RainB(), Color.white, 1500, 0.28f, 44, 1.8f, 1100, d * 0.15f, true);
                if (fever > 0.3f && bits.Next01() < dt * 11) bits.Fall(RhythmRoad.SideFallX(keys, HalfView(), bits.Next01(), bits.Next01()), bits.Next01() < 0.5f ? RainA() : RainB());
            }
            if (ses.Combo >= MileEvery && ses.Combo % MileEvery == 0 && ses.Combo != mileCombo)
            {
                mileCombo = ses.Combo;
                mileAt = now;
                mileText = Hud.Format("band.hud.combo", "{0} 콤보", mileCombo);
            }
            else if (ses.Combo < mileCombo) mileCombo = 0;
            bits.Step(dt);
        }

        /// <summary>축하 조각이 솟는 자리: 난간 바로 밖.</summary>
        private float SideSpray() { return RhythmRoad.OuterHalf(keys) + RhythmRoad.BitFade; }

        /// <summary>화면 반 너비(설계 픽셀).</summary>
        private float HalfView() { return cx / u - ViewLeft; }
        private float ViewLeft { get { return GameRoot.Instance.View.ScreenRect.x / u; } }

        private int SceneBit(int color) { if (burst != RhythmBurst.Flower) return RhythmBurstLook.SecondFor(color); var b = BandSceneRules.BitsOf(scene); return b == SceneBits.Leaf ? BitLeaf : b == SceneBits.Petal ? BitPetal : BitStar; }
        private int RainA() { if (burst != RhythmBurst.Flower) return 0; return BandSceneRules.BitsOf(scene) == SceneBits.Leaf ? BitLeaf : BitWhite; }
        private int RainB() { if (burst != RhythmBurst.Flower) return 1; return BandSceneRules.BitsOf(scene) == SceneBits.Petal ? BitPetal : BitStar; }

        private static bool Great(BandJudge j) { return j == BandJudge.Perfect || j == BandJudge.HoldDone; }

        /// <summary>길 색 번호(0 하늘, 1 풀, 2 금, 3 분홍). 6·8키는 같은 손가락 같은 색, 4키는 몸짓 색(예전 화면과 같은 규칙).</summary>
        private int ColorOf(BandConcert c, int lane)
        {
            if (!BandLaneLayout.UsesFingerColors(keys)) return c.Columns[lane] & 3;
            switch (BandLaneLayout.FingerOf(keys, lane))
            {
                case BandFinger.Index: return 2;
                case BandFinger.Middle: return 0;
                case BandFinger.Ring: return 1;
                default: return 3;
            }
        }

        // ---------- 무대 ----------

        private static readonly Color[][] BeamColors =
        {
            new Color[] { new Color32(190, 170, 255, 255), new Color32(255, 190, 170, 255), new Color32(255, 226, 170, 255) },
            new Color[] { new Color32(150, 190, 255, 255), new Color32(255, 206, 150, 255), new Color32(200, 150, 255, 255) },
            new Color[] { new Color32(120, 220, 230, 255), new Color32(190, 150, 255, 255), new Color32(255, 210, 140, 255) },
            new Color[] { new Color32(255, 170, 190, 255), new Color32(255, 214, 150, 255), new Color32(214, 160, 255, 255) },
        };

        private void DrawStage(BandConcert c, Rect view, double now, float beat, float pulse, bool fx)
        {
            var backdrop = GameSettings.StageBackdrop;
            if (backdrop != StageBackdrop.Picture)
            {
                DrawPlainStage(c, view, now, beat, backdrop);
                return;
            }
            Hud.Fill(view, UiSkin.StageBack); // 그림을 읽는 첫 몇 프레임
            PictureCache.DrawCover(view, PictureCache.Get(scenePath), Color.white);
            if (fever > 0.01f) PictureCache.DrawCover(view, PictureCache.Get(climaxPath), new Color(1, 1, 1, fever));
            Hud.Fill(view, new Color(0.05f, 0.04f, 0.12f, 0.24f - 0.16f * fever)); // 노트와 라비가 그림에서 떠 보이게
            var beams = BeamColors[(int)scene];
            if (fx)
                for (int i = 0; i < 6; i++)
                {
                    // 조명은 네 박에 한 번 천천히 흔들린다. 번쩍이지 않게 밝기는 거의 그대로 둔다(작업 규칙 10번).
                    float side = (i & 1) == 0 ? -1 : 1, x = cx + side * (330 + (i >> 1) * 288) * u;
                    float sway = Mathf.Sin(beat * Mathf.PI / 4 + i * 1.3f) * (0.16f + 0.2f * fever);
                    RhythmPaint.Beam(x, top - 40 * u, 1080 * u, 420 * u, (side * 0.1f - sway) * Mathf.Rad2Deg, beams[i % 3], 0.26f + 0.14f * fever + 0.06f * pulse);
                }
            DrawMembers(c, view, now, beat, beams);
            DrawCrowd(view, beat, beams, fx);
        }

        private static readonly Color PlainBack = new Color32(17, 16, 26, 255);
        private static readonly Color PlainGlow = new Color32(70, 66, 110, 255);
        private const float DimPictureAlpha = 0.22f;

        /// <summary>옵션에서 무대 그림을 끈 배경: 노트에 집중되는 어두운 바탕. 고른 것에 따라 라비나 아주 어두운 그림만 더한다(관객·조명은 없다).</summary>
        private void DrawPlainStage(BandConcert c, Rect view, double now, float beat, StageBackdrop backdrop)
        {
            Hud.Fill(view, PlainBack);
            RhythmPaint.Glow(cx, top + 620 * u, 1250 * u, PlainGlow, 0.35f); // 새까만 판처럼 보이지 않게 길 둘레만 은은하게
            if (backdrop == StageBackdrop.DimPicture) PictureCache.DrawCover(view, PictureCache.Get(scenePath), new Color(1, 1, 1, DimPictureAlpha));
            if (backdrop == StageBackdrop.DarkWithLabi) DrawMembers(c, view, now, beat, BeamColors[(int)scene]);
        }

        /// <summary>지금 배경에 라비가 나오는지. 안 나오면 라비 이름표도 숨긴다.</summary>
        private static bool ShowsLabi { get { return GameSettings.StageBackdrop == StageBackdrop.Picture || GameSettings.StageBackdrop == StageBackdrop.DarkWithLabi; } }

        private void DrawMembers(BandConcert c, Rect view, double now, float beat, Color[] beams)
        {
            if (memberCount == 0) return;
            float floor = top + FloorY * u, clear = RhythmRoad.ClearHalf(keys, FloorY) * u, room = view.width / 2 - clear;
            // 왼쪽: 주선율 라비 크게. 6·8키는 길이 넓어 자리가 좁으니 자리에 맞춰 줄인다.
            float height = Mathf.Min(LeadHeight * u, room / 1.05f);
            float x = view.x + Mathf.Max(room * 0.5f, height * 0.57f); // 날개가 넓은 라비도 화면 왼쪽에서 잘리지 않게
            float hop = StageMotionRules.Hop(beat, c.BeatSeconds);
            RhythmPaint.Glow(x, floor, height * 0.68f, beams[1], 0.45f + 0.25f * fever, 0.28f);
            RhythmPaint.Glow(x, floor - height * 0.5f, height * 0.8f, beams[0], 0.14f + 0.16f * fever);
            DrawLabi(lead, now, x, floor, hop, (8 + 14 * fever) * u, height, false);
            // 오른쪽: 나머지 악단. 앞뒤로 엇갈려 세워 겹쳐도 가리지 않는다(뒷줄 먼저).
            int others = memberCount - 1;
            if (others <= 0) return;
            float small = Mathf.Min(BandHeight * u, room / (0.62f * others + 0.5f));
            for (int row = 0; row < 2; row++)
                for (int i = 0, slot = 0; i < memberCount; i++)
                {
                    if (i == lead) continue;
                    int at = slot++;
                    if ((at & 1) != row) continue;
                    float sound = voices[i];
                    float bx = cx + clear + room * (at + 0.5f) / others, by = floor + (row == 0 ? -40 : 12) * u;
                    float jump = StageMotionRules.Hop(beat + at * 0.5f * StageMotionRules.BeatsPerHop(c.BeatSeconds), c.BeatSeconds); // 하나 건너 하나씩 엇갈려 뛴다
                    RhythmPaint.Glow(bx, by, small * 0.8f, UiSkin.BandPartColors[(int)parts[i]], 0.3f + 0.25f * fever + 0.4f * sound, 0.28f);
                    DrawLabi(i, now, bx, by, jump, (6 + 16 * fever + 6 * sound) * u, small, true);
                }
        }

        /// <summary>방금 소리를 냈으면 1에서 0으로 줄어드는 값.</summary>
        private static float Sounding(BandConcert c, int seat, double now)
        {
            double age = now - c.SeatLastSound[seat];
            return age >= 0 && age < 0.3 ? 1f - (float)(age / 0.3) : 0f;
        }

        /// <summary>
        /// 수채 라비 한 마리. 그림은 오른쪽을 보므로 오른쪽 악단은 뒤집어 무대 가운데를 보게 한다. 발은 땅에, 그림자는 뛰는 만큼 작아진다.
        /// hop = 뛴 정도(0~1), rise = 가장 높이 뛸 때의 높이.
        /// </summary>
        private void DrawLabi(int seat, double now, float x, float floor, float hop, float rise, float height, bool flip)
        {
            float land = 1 - hop, up = hop * rise;
            land *= land * land; // 땅에 닿을 때만 살짝 눌린다
            RhythmPaint.Glow(x, floor, height * 0.36f - up, Color.black, 0.6f, 0.16f);
            float blend = poses[seat].Blend(now);
            bool singing = poses[seat].Singing;
            // 앞 자세를 그대로 둔 채 새 자세가 스며든 뒤 앞 자세가 사라진다. 둘 다 흐리게 겹치면 몸이 비쳐 보인다.
            if (blend < 1) Figure(seat, !singing, x, floor - up, height, land, flip, Mathf.Clamp01(2 - blend * 2));
            Figure(seat, singing, x, floor - up, height, land, flip, Mathf.Clamp01(blend * 2));
        }

        private void Figure(int seat, bool singing, float x, float foot, float height, float land, bool flip, float alpha)
        {
            Texture tex = lumiSing[seat] != null && lumiSing[seat].texture != null ? lumiSing[seat].texture : (Texture)(singing ? PictureCache.Get(singPaths[seat], happyPaths[seat]) : PictureCache.Get(happyPaths[seat], singPaths[seat]));
            if (tex == null || alpha <= 0) return;
            float h = height * (1 - land * 0.025f), w = height * tex.width / tex.height * (1 + land * 0.02f);
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, alpha);
            GUI.DrawTextureWithTexCoords(new Rect(x - w / 2, foot - h, w, h), tex, flip ? new Rect(1, 0, -1, 1) : new Rect(0, 0, 1, 1));
            GUI.color = old;
        }

        private void DrawCrowd(Rect view, float beat, Color[] beams, bool fx)
        {
            var tex = PictureCache.Get(CrowdPath);
            if (tex == null) return;
            float w = 900 * u, h = w * tex.height / tex.width, x = view.x - 60 * u;
            for (int i = 0; x < view.xMax; i++, x += w - 30 * u)
            {
                float sway = Mathf.Abs(Mathf.Sin((beat + i * 0.5f) * Mathf.PI)) * (5 + 12 * fever) * u;
                float y = view.yMax - h + 18 * u - sway, visible = Mathf.Min(w, view.xMax - x);
                float down = Mathf.Min(h, view.yMax - y); // 화면 아래로 넘치는 만큼 잘라 그린다
                GUI.DrawTextureWithTexCoords(new Rect(x, y, visible, down), tex, new Rect(0, 1 - down / h, visible / w, down / h));
            }
            if (!fx) return;
            for (int i = 0; i < 22; i++)
            {
                // 하모니 타임이면 관객이 반딧불을 흔든다. 길 위에는 두지 않는다(노트와 헷갈림).
                float px = i * 197.3f % (view.width / u), sway = Mathf.Sin(beat * Mathf.PI / 2 + i) * 17;
                if (Mathf.Abs(px - view.width / u / 2) < RhythmRoad.OuterHalf(keys) * 1.2f) continue;
                RhythmPaint.Glow(view.x + (px + sway) * u, view.yMax - (110 + i * 53 % 50) * u, (22 + 10 * fever) * u, beams[i % 3], 0.1f + 0.65f * fever);
            }
        }

        // ---------- 노트 길 ----------

        private void Piece(BandRoadArt.Piece p, bool left, float y0, float y1, Color c) { BandRoadArt.Draw(p, cx, top, u, left, y0, y1, c); }

        private static Color Fade(Color c, float a) { c.a = Mathf.Clamp01(a); return c; }

        private float LaneX(int lane, float scale) { return cx + RhythmRoad.LaneOffset(keys, lane) * scale * u; }

        private void DrawRoad(BandConcert c, double now, float beat, float pulse, bool fx, bool blind)
        {
            const float bottom = RhythmRoad.DesignHeight, start = RhythmRoad.TopY;
            for (int side = 0; side < 2; side++) Piece(road.Road, side == 0, start, bottom, Color.white);
            // 누름 빛은 판정선 바로 위만 짧게(길 전체를 칠하면 내려오는 노트를 가린다는 지적)
            int half = keys / 2;
            for (int lane = 0; lane < keys; lane++)
            {
                bool left = lane < half;
                int i = left ? half - 1 - lane : lane - half;
                Piece(road.PressGlows[i], left, 0, bottom, Fade(RhythmSkin.LaneColors[ColorOf(c, lane)], c.LaneDown[lane] ? 0.5f : 0.08f));
            }
            // 마디·박을 알리는 가로 줄은 긋지 않는다: 가로로 납작한 노트와 헷갈린다(플레이 소감). 가로로 놓이는 것은 노트와 누르는 자리의 판정선뿐이다.
            if (fx)
                for (int band = 0; band < 2; band++)
                {
                    // 난간 윤기: 네 박에 한 번씩 멀리서 앞으로 흘러온다
                    float p = (Mathf.Repeat(beat / 4 + band * 0.5f, 1f)) * 1.25f - 0.1f;
                    for (int i = -2; i <= 2; i++)
                    {
                        float y0 = RhythmRoad.YAt(p + i * 0.022f), y1 = RhythmRoad.YAt(p + (i + 1) * 0.022f);
                        for (int side = 0; side < 2; side++) Piece(road.Shine, side == 0, y0, y1, Fade(skin.Line, (1 - Mathf.Abs(i) / 3f) * (0.2f + 0.16f * fever)));
                    }
                }
            // 하모니 게이지: 난간 안쪽을 따라 아래에서 위로 차오르는 가는 빛 한 줄
            float gauge = HarmonyGauge;
            if (!blind && gauge > 0.01f)
            {
                float tip = Mathf.Lerp(bottom, start, gauge);
                for (int side = 0; side < 2; side++)
                {
                    Piece(road.Gauge, side == 0, tip, bottom, Fade(skin.Gem, 0.75f + 0.2f * pulse * fever));
                    float gx = RhythmRoad.HalfWidth(keys) * RhythmRoad.ScaleAtY(tip) * u;
                    RhythmPaint.Glow(cx + (side == 0 ? -gx : gx), top + tip * u, (30 + 16 * fever) * u, skin.Gem, 0.8f);
                }
            }
            DrawCrownLight(beat, pulse, fx, blind ? 0 : gauge);
            DrawPads(c);
        }

        private float HarmonyGauge { get { return harmony.On ? 1 : harmony.Gauge; } }

        /// <summary>위쪽 보석 장식이 놓이는 칸.</summary>
        private Rect CrownRect(Texture tex, float pulse, bool fx)
        {
            float k = 1 + (fx ? pulse * 0.012f : 0) + 0.02f * fever;
            return skin.CrownRect(tex, cx, top, u, k);
        }

        /// <summary>왕관 뒤로 퍼지는 큰 빛. 노트를 흐리지 않게 노트보다 먼저 그린다.</summary>
        private void DrawCrownLight(float beat, float pulse, bool fx, float gauge)
        {
            var tex = PictureCache.Get(skin.CrownPath);
            if (tex == null) return;
            var r = CrownRect(tex, pulse, fx);
            float gemY = r.y + r.height * skin.GemY;
            RhythmPaint.Glow(cx, gemY, (170 + 110 * fever) * u, skin.Gem, 0.2f + 0.2f * gauge + 0.12f * fever);
            if (fx && fever > 0.05f)
                for (int i = 0; i < 6; i++) RhythmPaint.Beam(cx, gemY, 300 * u, 60 * u, i * 60 + beat * 3.5f, skin.Gem, 0.4f * fever);
        }

        private void DrawCrown(float pulse, bool fx, float gauge)
        {
            var tex = PictureCache.Get(skin.CrownPath);
            if (tex == null) return;
            var r = CrownRect(tex, pulse, fx);
            float gemY = r.y + r.height * skin.GemY;
            RhythmPaint.Tex(r, tex, Color.white);
            RhythmPaint.Glow(cx, gemY, (44 + 50 * gauge) * u, skin.Gem, 0.14f + 0.26f * gauge); // 잘 칠수록 보석이 밝아진다
        }

        /// <summary>칸 lane의 누르는 자리. grow만큼 바깥으로 퍼진 네모(노트와 같은 모양).</summary>
        private Rect Pad(int lane, float grow)
        {
            float w = RhythmRoad.LaneWidth(keys) * RhythmRoad.NoteFill;
            return BandHoldFx.Grow(new Rect(LaneX(lane, 1) - w / 2 * u, top + (RhythmRoad.JudgeY - RhythmRoad.NoteHeight / 2) * u, w * u, RhythmRoad.NoteHeight * u), grow, u);
        }

        private float PadRadius(float grow) { return (RhythmRoad.NoteHeight * 0.42f + grow * 18) * u; }

        private void DrawPads(BandConcert c)
        {
            float half = RhythmRoad.HalfWidth(keys) * u, y = top + RhythmRoad.JudgeY * u;
            Hud.Fill(new Rect(cx - half, y - 2 * u, half * 2, 4 * u), Fade(UiSkin.Lighten(skin.Line, 0.35f), 0.9f));
            for (int lane = 0; lane < keys; lane++)
            {
                var r = Pad(lane, 0);
                var col = RhythmSkin.LaneColors[ColorOf(c, lane)];
                UiSkin.Round(r, PadRadius(0), Fade(Color.Lerp(skin.Floor, col, c.LaneDown[lane] ? 0.6f : 0.16f), 0.92f));
                UiSkin.RoundLine(r, PadRadius(0), Mathf.Max(1, 3 * u), col);
            }
        }

        private void DrawNotes(BandConcert c, double now, bool fx)
        {
            var ses = c.Session;
            var notes = ses.Notes;
            double approach = c.ApproachSeconds;
            int half = keys / 2, drawn = 0;
            // 노트 숨김 도전: 판정선 앞 정해진 비율 안으로 들어온 노트 머리는 그리지 않는다(예전 화면과 같은 시간)
            float hideFrom = BandModifiers.Has(c.Modifiers, BandModifier.Hidden) ? 1 - BandModifiers.HiddenFraction : float.MaxValue;
            // 뒤(멀리)에서 앞으로 그려야 가까운 노트가 위에 온다. 먼저 보이는 마지막 노트를 찾는다.
            int first = ses.FirstOpen, last = first - 1;
            for (int i = first; i < notes.Count; i++)
            {
                if (ses.TimeOf(notes[i]) - now > approach) break;
                last = i;
            }
            for (int i = last; i >= first && drawn < BandChartLimits.MaxDrawnNotes; i--)
            {
                var n = notes[i];
                bool holding = ses.IsHolding(i);
                if (n.HoldSteps <= 0 || (!holding && !ses.IsPending(i))) continue;
                float head = holding ? 1f : Mathf.Min(1f, RhythmRoad.Progress(ses.TimeOf(n), now, approach)), tail = Mathf.Max(0f, RhythmRoad.Progress(ses.EndTimeOf(n), now, approach));
                head = Mathf.Min(head, hideFrom);
                if (tail >= head) continue;
                bool left = n.Lane < half;
                int color = ColorOf(c, n.Lane);
                Piece(road.Ribbons[left ? half - 1 - n.Lane : n.Lane - half], left, RhythmRoad.YAt(tail), RhythmRoad.YAt(head), Fade(RhythmSkin.LaneColors[color], holding ? 0.9f : 0.55f));
                if (holding && hideFrom > 1 && fx) BandHoldFx.Ribbon(road.Ribbons[left ? half - 1 - n.Lane : n.Lane - half], left, cx, top, u, tail, head, RhythmSkin.LaneColors[color]);
                if (holding && hideFrom > 1) RhythmPaint.Glow(LaneX(n.Lane, 1), top + RhythmRoad.JudgeY * u, 110 * u, RhythmSkin.LaneColors[color], 0.7f);
                drawn++;
            }
            // 놓친 노트만 흐려지며 판정선 아래로 지나간다. 블라인드 도전은 놓쳤는지 알리지 않는다.
            if (!BandModifiers.Has(c.Modifiers, BandModifier.Blind))
                for (int i = last; i >= 0 && drawn < BandChartLimits.MaxDrawnNotes; i--)
                {
                    if (ses.TimeOf(notes[i]) < now - CalmSession.GoodWindow - LateNoteRules.PassSeconds - 0.1) break;
                    float p, alpha;
                    if (double.IsNaN(ses.MissedAt(i)) || !LateNoteRules.Passing(now - ses.MissedAt(i), approach, out p, out alpha)) continue;
                    DrawNote(c, notes[i].Lane, p, MissedTint, alpha * 0.8f);
                    drawn++;
                }
            for (int i = last; i >= first && drawn < BandChartLimits.MaxDrawnNotes; i--)
            {
                if (!ses.IsPending(i)) continue;
                float p = LateNoteRules.Pending(RhythmRoad.Progress(ses.TimeOf(notes[i]), now, approach));
                if (p < 0 || p >= hideFrom) continue;
                DrawNote(c, notes[i].Lane, p, Color.white, 1);
                drawn++;
            }
        }

        private static readonly Color MissedTint = new Color(0.55f, 0.55f, 0.62f);

        private void DrawNote(BandConcert c, int lane, float progress, Color tint, float alpha)
        {
            float k = RhythmRoad.Scale(progress), y = top + (RhythmRoad.VanishY + (RhythmRoad.JudgeY - RhythmRoad.VanishY) * k) * u;
            float w = RhythmRoad.LaneWidth(keys) * RhythmRoad.NoteFill * k * u, h = (RhythmRoad.NoteHeight - 3) * k * u + 3 * u, x = LaneX(lane, k);
            RhythmPaint.Bar(new Rect(x - w / 2, y - h / 2 + 3 * k * u, w, h), new Color(0.03f, 0.03f, 0.09f, 0.35f * alpha));
            RhythmPaint.Tex(new Rect(x - w / 2, y - h / 2, w, h), noteTextures[ColorOf(c, lane)], Fade(tint, alpha));
        }

        private void DrawHits(BandConcert c, double now, bool fx)
        {
            int half = keys / 2;
            for (int lane = 0; lane < keys; lane++)
            {
                var ses = c.Session;
                var col = RhythmSkin.LaneColors[ColorOf(c, lane)];
                int held = ses.HoldingNote(lane);
                if (held >= 0)
                {
                    double start = ses.TimeOf(ses.Notes[held]), end = ses.EndTimeOf(ses.Notes[held]);
                    BandHoldFx.Hold(Pad(lane, 0), PadRadius(0), u, Mathf.Clamp01((float)((now - start) / (end - start))), Mathf.Max(0, (float)(now - start)), col, skin.Gem, fx);
                }
                float done = (float)((now - ses.HoldDoneAt(lane)) / BandHoldFx.FinishSeconds);
                if (done >= 0 && done < 1) BandHoldFx.Finish(Pad(lane, 0), PadRadius(0), u, done, col, skin.Gem, fx);
            }
            for (int lane = 0; lane < keys; lane++)
            {
                float k = (float)((now - c.LaneHitTime[lane]) / HitSeconds);
                if (k < 0 || k > 1 || c.LaneHitJudge[lane] == BandJudge.HoldDone) continue;
                bool great = Great(c.LaneHitJudge[lane]), left = lane < half;
                var col = RhythmSkin.LaneColors[ColorOf(c, lane)];
                float e = 1 - (1 - k) * (1 - k) * (1 - k), f = 1 - k, x = LaneX(lane, 1), y = top + RhythmRoad.JudgeY * u;
                Piece(road.PressGlows[left ? half - 1 - lane : lane - half], left, 0, RhythmRoad.DesignHeight, Fade(col, 0.75f * f));
                RhythmPaint.Glow(x, y, 170 * (0.6f + 0.4f * e) * u, col, f * 0.9f);
                RhythmPaint.Bar(Pad(lane, 0.15f * e), Fade(Color.Lerp(col, Color.white, 0.75f * f), f)); // 누른 자리가 노트 모양 그대로 밝아진다
                if (!fx) continue;
                UiSkin.RoundLine(Pad(lane, 0.8f * e), PadRadius(0.8f * e), Mathf.Max(1, (7 * f + 1) * u), Fade(col, f));
                // "좋아요"도 맞힌 것이라 똑같이 터진다. 바깥 고리 색만 다르다(놓친 것처럼 보였던 소감)
                UiSkin.RoundLine(Pad(lane, 1.5f * e), PadRadius(1.5f * e), Mathf.Max(1, (4 * f + 1) * u), Fade(great ? skin.Gem : Color.white, f * (great ? 0.85f : 0.5f)));
            }
        }

        // ---------- 키 판 ----------

        private Rect KeyRect(int lane)
        {
            float w = Mathf.Min(88, RhythmRoad.LaneWidth(keys) * 0.62f), k = RhythmRoad.ScaleAtY(keyY);
            return new Rect(LaneX(lane, k) - w / 2 * u, top + (keyY - 29) * u, w * u, 58 * u);
        }

        private void HandleClicks(BandConcert c)
        {
            var e = Event.current;
            if (c.Paused || e.type != EventType.MouseDown || e.button != 0) return;
            for (int lane = 0; lane < keys; lane++)
            {
                var pad = Pad(lane, 0);
                var key = KeyRect(lane);
                var area = Rect.MinMaxRect(Mathf.Min(pad.x, key.x), pad.y, Mathf.Max(pad.xMax, key.xMax), key.yMax);
                if (!area.Contains(e.mousePosition)) continue;
                PlayInput.Click(ClickAction.Rhythm0 + c.Columns[lane]);
                e.Use();
                return;
            }
        }

        private void DrawKeys(BandConcert c)
        {
            if (Event.current.type != EventType.Repaint) return;
            var style = Hud.Style(16, TextAnchor.MiddleCenter, true);
            for (int lane = 0; lane < keys; lane++)
            {
                var r = KeyRect(lane);
                bool down = c.LaneDown[lane];
                var col = RhythmSkin.LaneColors[ColorOf(c, lane)];
                UiSkin.Round(new Rect(r.x - 2 * u, r.y + 5 * u, r.width + 4 * u, r.height + 2 * u), 10 * u, new Color(0.02f, 0.02f, 0.05f, 0.6f));
                if (down) r.y += 4 * u;
                UiSkin.Round(r, 9 * u, down ? col : skin.KeyFill);
                UiSkin.RoundLine(r, 9 * u, Mathf.Max(1, 3 * u), skin.Line);
                UiSkin.RoundLine(new Rect(r.x + 5 * u, r.y + 5 * u, r.width - 10 * u, r.height - 10 * u), 6 * u, Mathf.Max(1, u), skin.KeyEdge);
                UiSkin.Round(new Rect(r.x + r.width * 0.24f, r.yMax - 12 * u, r.width * 0.52f, 4 * u), 2 * u, col);
                UiSkin.Label(new Rect(r.x, r.y - 3 * u, r.width, r.height), CalmHud.RhythmKeyLabel(c.Columns[lane]), style, down ? UiSkin.RoleGoldInk : skin.KeyInk);
            }
        }

        // ---------- 글 ----------

        private const float PlateHeight = 30, ScoreWidth = 150;
        // 가장 긴 가사(296, tools/fonts/check_text_widths.py)와 양옆 여백. 줄마다 칸 너비가 들썩이지 않게 하나로 정한다.
        private const float LyricWidth = 324, LyricTwoLines = 40;

        private void DrawTexts(BandConcert c, Rect view, float s, double now, bool blind, string title, string score, bool stage)
        {
            var ses = c.Session;
            // 왼쪽 위 곡 이름 + 진행 막대, 오른쪽 위 점수. 종이 칸은 그대로 두고 띠 대신 양 끝에만 놓아 무대가 넓게 보인다.
            var bold = Hud.Style(12, TextAnchor.MiddleLeft, true);
            float titleW = Mathf.Min(Hud.TextWidth(title, bold) + 20 * s, view.width / 2 - 110 * s);
            var left = new Rect(view.x + 8 * s, view.y + 8 * s, titleW, PlateHeight * s);
            Plate(left, s);
            UiSkin.Label(new Rect(left.x + 10 * s, left.y + 2 * s, left.width - 18 * s, 18 * s), title, bold, UiSkin.Accent);
            var track = new Rect(left.x + 10 * s, left.yMax - 9 * s, left.width - 20 * s, 3 * s);
            UiSkin.Fill(track, UiSkin.BarEmpty);
            UiSkin.Fill(new Rect(track.x, track.y, track.width * (float)c.Progress, track.height), UiSkin.AccentFill);
            float rightEdge = view.xMax - 8 * s;
            if (!blind)
            {
                var right = new Rect(rightEdge - ScoreWidth * s, view.y + 8 * s, ScoreWidth * s, PlateHeight * s);
                Plate(right, s);
                UiSkin.Label(new Rect(right.x + 10 * s, right.y, 50 * s, right.height), Hud.Text("band.hud.score", "점수"), Hud.Style(12, TextAnchor.MiddleLeft), UiSkin.Dim);
                UiSkin.Label(new Rect(right.x + 50 * s, right.y, right.width - 60 * s, right.height), score, ResultFx.RoundStyle(18, TextAnchor.MiddleRight, true), UiSkin.Text);
            }
            if (c.Lyrics != null && GameSettings.LyricPlace != LyricPlace.Top) stageLyric.Draw(c.Lyrics, keys, view, cx, u, s, c.LyricTime);
            else if (c.Lyrics != null)
            {
                float half = view.center.x - left.xMax - 8 * s; // 곡 이름과 점수 사이. 가운데를 지킨다
                half = Mathf.Min(half, rightEdge - ScoreWidth * s - view.center.x - 8 * s);
                half = Mathf.Min(half, LyricWidth / 2 * s);
                // 곡 이름·점수와 같은 종이 칸을 깐다: 칸 없이 작은 글만 띄우니 화려한 무대 그림에 묻혀 자막이 없는 줄 알았다(테스트 소감).
                var box = new Rect(view.center.x - half, view.y + 8 * s, half * 2, (SongLyricLine.TwoLines(c.Lyrics) ? LyricTwoLines : PlateHeight) * s);
                if (SongLyricLine.Showing(c.Lyrics, c.LyricTime)) Plate(box, s);
                lyricLine.Draw(box, c.Lyrics, c.LyricTime);
            }
            if (stage && leadText != null && ShowsLabi)
            {
                var small = Hud.Style(12, TextAnchor.MiddleCenter);
                float w = Hud.TextWidth(leadText, small) + 20 * s;
                var plate = new Rect(view.x + 8 * s, view.yMax - 30 * s, w, 22 * s);
                Plate(plate, s);
                UiSkin.Label(plate, leadText, small, UiSkin.Text);
            }
            BandConcertHud.MenuHint(c, view.xMax - 12 * s, view.yMax - 26 * s);

            // 길 위의 큰 글: 콤보 → 판정 → 카운트
            float roadW = 260 * s;
            HudZones.BeginAllowEdge(); // 판이 아니라 무대 그림 위에 뜨는 글이라 칸넘침 검사에서 뺀다
            // 멈췄다 이을 때는 콤보가 남아 있다. 카운트 숫자와 겹치지 않게 셀 동안은 쉰다
            if (!blind && ses.Combo >= 3 && now >= c.StartTime)
            {
                if (ses.Combo != shownCombo) { shownCombo = ses.Combo; comboDigits = shownCombo.ToString(); }
                float pop = 1 - Mathf.Clamp01((float)(now - ses.LastJudgeTime) / 0.16f);
                var ink = Color.Lerp(new Color32(214, 228, 255, 255), RhythmSkin.Gold, fever);
                RhythmText.Big(new Rect(cx - roadW / 2, top + 440 * u, roadW, 130 * u), comboDigits, 54, Fade(ink, 0.5f + 0.14f * fever), 1 + 0.12f * pop, false, s);
                RhythmText.Big(new Rect(cx - roadW / 2, top + 560 * u, roadW, 40 * u), Hud.Text("calm.combo_label", "콤보"), 14, Fade(ink, 0.6f), 1, false, s);
            }
            float jk = (float)((now - ses.LastJudgeTime) / JudgeSeconds);
            if (!blind && ses.LastJudge != BandJudge.None && jk >= 0 && jk < 1)
            {
                float pop = jk < 0.2f ? Mathf.Lerp(1.3f, 1f, jk / 0.2f) : 1f, alpha = jk > 0.65f ? (1 - jk) / 0.35f : 1f;
                RhythmText.Big(new Rect(cx - roadW / 2, top + (668 - jk * 14) * u, roadW, 64 * u), BandConcertHud.JudgeText(ses.LastJudge), 27, Fade(BandConcertHud.JudgeColor(ses.LastJudge), alpha), pop, true, s);
            }
            int count = BandCountIn.Left(now, c.StartTime, c.CountBeatSeconds);
            if (count > 0) RhythmText.Big(new Rect(cx - roadW / 2, top + 500 * u, roadW, 140 * u), CountDigits[count], 60, RhythmSkin.Gold, 1, true, s);
            else if (now < c.StartTime) RhythmText.Big(new Rect(cx - roadW / 2, top + 540 * u, roadW, 60 * u), Hud.Text("band.hud.ready", "준비…"), 20, UiSkin.TextOnDark, 1, true, s);

            if (!blind) DrawCheers(view, now, s, stage);
            HudZones.EndAllowEdge();
        }

        private void DrawCheers(Rect view, double now, float s, bool stage)
        {
            // 하모니 타임 알림은 위 장식 위 빈자리에: 노트 길을 가리지 않는다
            float age = (float)(now - harmony.StartedAt);
            if (age >= 0 && age < HarmonySeconds)
            {
                float k = age / HarmonySeconds, alpha = k > 0.8f ? (1 - k) / 0.2f : 1f;
                RhythmPaintBand(new Rect(cx - 210 * s, top + 106 * u, 420 * s, 58 * u), Fade(skin.Floor, 0.7f * alpha));
                RhythmText.Big(new Rect(cx - 200 * s, top + 106 * u, 400 * s, 58 * u), Hud.Text("band.hud.harmony", "하모니 타임!"), 24, Fade(RhythmSkin.Gold, alpha), RhythmText.Pop(k / 0.12f), true, s);
            }
            // 콤보 고비는 오른쪽 악단 위에(보스전·폭풍 공연은 그 자리에 다른 창이 있어 쉰다)
            float mk = (float)((now - mileAt) / MileSeconds);
            if (stage && mk >= 0 && mk < 1)
            {
                float room = RhythmRoad.ClearHalf(keys, 460) * u, x = cx + room, w = view.xMax - x, alpha = mk > 0.75f ? (1 - mk) / 0.25f : 1f;
                if (Event.current.type == EventType.Repaint) RhythmPaint.Glow(x + w / 2, top + 420 * u, 260 * u, RhythmSkin.Gold, 0.4f * alpha);
                RhythmText.Big(new Rect(x, top + 370 * u, w, 100 * u), mileText, 32, Fade(RhythmSkin.Gold, alpha), RhythmText.Pop(mk / 0.15f), true, s);
            }
        }

        /// <summary>양 끝이 흐려지는 가로 띠.</summary>
        private static void RhythmPaintBand(Rect r, Color c)
        {
            if (Event.current.type != EventType.Repaint) return;
            const int steps = 12;
            for (int i = 0; i < steps; i++)
            {
                float d = Mathf.Abs((i + 0.5f) / steps * 2 - 1);
                Hud.Fill(new Rect(r.x + r.width * i / steps, r.y, r.width / steps, r.height), Fade(c, c.a * Mathf.Clamp01((1 - d) * 2)));
            }
        }

        private static void Plate(Rect r, float s)
        {
            HudZones.Mark(r);
            UiSkin.ThinFrame(r, s, UiSkin.PanelFill);
        }
    }
}
