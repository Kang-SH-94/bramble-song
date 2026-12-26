// 역할: 흔적 길 끝의 "흔적 우두머리" 보스전 규칙. 기세 3칸, 1단계(몸짓 대답 + 우두머리 방어 + 동료 합주 스킬),
//       2단계(동료와 공연)의 점수·게이지 계산을 엔진 없이 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). HabitatController가 BossDuelState를 들고 달래기·공연 결과를 넘긴다.
// 왜: 흔적 길 끝 보상이 "확정 색 다른 라비"라 이로치가 흔했다(사용자 12-17). 대신 보스 느낌의 우두머리와 동료 합주 보스전을 둔다.
//     참고: 포켓몬 레전드 아르세우스의 오야붕(크고 센 개체), 하이파이 러시 보스전(단계마다 리듬 방식이 바뀜),
//     몬스터헌터 월드 흔적 추적(흔적을 따라가 큰 상대를 만남). 시안: /mnt/project-files/mockups/boss-companion-duet/
namespace BrambleSong.Logic
{
    /// <summary>우두머리가 1단계에서 펼치는 방어. 동료 합주 스킬로 깬다.</summary>
    public enum BossDefense { None = 0, Fog = 1, Thorns = 2 }

    /// <summary>우두머리가 나오지 않는 까닭(모자란 조건). 화면이 하나를 골라 말풍선에 띄운다. 저장하지 않는다.</summary>
    public enum BossGate { Ready = 0, Tutorial = 1, Companion = 2, Concert = 3, Instrument = 4, Level = 5 }

    /// <summary>보스전 단계. 저장하지 않는다(한 번의 만남 동안만).</summary>
    public enum BossStage { Duel = 0, ConcertReady = 1, Concert = 2, Won = 3, Lost = 4 }

    public static class TrailBossRules
    {
        /// <summary>기능 스위치. 끄면 흔적 길 끝 라비는 보통 테이밍(색 다른 확률도 평소대로)으로 끝난다.</summary>
        public static readonly bool Enabled = true;

        /// <summary>우두머리 능력치 배율(필드 라비보다 세다).</summary>
        public const double StatMultiplier = 1.5;
        /// <summary>기세 칸 수. 1단계가 1칸, 2단계가 2칸을 꺾는다.</summary>
        public const int Morale = 3;
        public const int DuelMorale = 1;
        public const int ConcertMorale = 2;

        /// <summary>합주 게이지가 다 차는 데 필요한 맞힌 대답(1단계)·노트 점수(2단계) 수.</summary>
        public const int DuelGaugeMax = 6;
        public const int ConcertGaugeMax = 16;
        /// <summary>장막을 풀어 주는 속성 동료(ElementRules 고리)와 오면 1단계 합주 게이지가 이만큼만 차면 된다.</summary>
        public const int ElementDuelGaugeMax = 3;

        /// <summary>1단계 합주 게이지 크기. 속성이 맞는 동료면 절반(맞는 동료가 없어도 이길 수 있게 원래 값은 그대로).</summary>
        public static int DuelGaugeFor(bool elementMatch)
        {
            return elementMatch ? ElementDuelGaugeMax : DuelGaugeMax;
        }

        /// <summary>가시 갑옷: 편안함이 이만큼만 찬다.</summary>
        public const double ThornsGain = 0.5;
        /// <summary>방어를 깨면 그 단계는 편안함이 이만큼 빨리 찬다("기세가 두 배로 꺾여요").</summary>
        public const double BrokenGain = 2.0;

        /// <summary>2단계 동료 솔로 구간 길이(초). 이 동안 맞힌 노트는 기세를 두 배로 꺾는다.</summary>
        public const double SoloSeconds = 8;
        /// <summary>2단계 기세를 다 꺾는 데 필요한 점수 = 판정 칸 수 × 이 값. 완벽 2점·좋아요 1점이라 대략 "6할을 완벽"이면 이긴다.</summary>
        public const double ConcertNeedPerUnit = 1.2;

        /// <summary>동료 스킬 연출(무대) 길이(초): 모으기 → 날아오름 → 빛 터짐 → 날아감.</summary>
        public const double SkillShowSeconds = 1.9;

        /// <summary>2단계 공연 곡. 쫓고 쫓기는 느낌의 빠른 완성곡(숲 달리기 136 BPM).</summary>
        public const BandSongId ConcertSong = BandSongId.ForestRun;

        /// <summary>우두머리가 나오는 목동 레벨 = 그 서식지가 열리는 레벨 + 이만큼(사용자 12-17 "레벨이 충분한지").</summary>
        public const int LevelAboveHabitat = 2;

        /// <summary>
        /// 서식지마다 흔적 길 끝에서만 나오는 우두머리 종(사용자 12-18 승인): 그 서식지보다 한 등급 위.
        /// 빈터 꽃갈기오소리 ★3, 샘가 물안개왜가리 ★4, 늪 달수염메기 ★5, 동굴 수정비늘천산갑 ★6.
        /// </summary>
        public static string SpeciesFor(HabitatId habitat)
        {
            switch (habitat)
            {
                case HabitatId.Spring: return "mistheron";
                case HabitatId.Swamp: return "mooncatfish";
                case HabitatId.Cave: return "crystalpangolin";
                default: return "flowerbadger";
            }
        }

        /// <summary>
        /// 그 서식지 우두머리가 나오는 목동 레벨 = max(서식지 해금 레벨 + 2, 우두머리 등급의 추천 레벨).
        /// 해금표·추천 레벨 표(ShepherdLevelRules)에서 읽으므로 경험치 곡선이 바뀌어도 따라간다.
        /// 지금 표: 빈터 Lv3, 샘가 Lv5, 늪 Lv7, 동굴 Lv11(★6 추천 레벨). 추천 레벨보다 낮게 나오면 경계가 빨리 올라 못 깬다.
        /// </summary>
        public static int RequiredLevel(HabitatId habitat)
        {
            var spec = MonsterCatalog.Get(SpeciesFor(habitat));
            int byGrade = spec != null ? ShepherdLevelRules.RecommendedLevel(spec.Grade) : 1;
            int byHabitat = HabitatLevel(habitat) + LevelAboveHabitat;
            return byGrade > byHabitat ? byGrade : byHabitat;
        }

        private static int HabitatLevel(HabitatId habitat)
        {
            LevelUnlock u;
            switch (habitat)
            {
                case HabitatId.Spring: u = LevelUnlock.Spring; break;
                case HabitatId.Swamp: u = LevelUnlock.Swamp; break;
                case HabitatId.Cave: u = LevelUnlock.Cave; break;
                default: u = LevelUnlock.Glade; break;
            }
            return ShepherdLevelRules.LevelFor(u);
        }

        /// <summary>
        /// 흔적 길 끝에 우두머리가 나올 수 있는지. 보스전에 쓰는 것을 다 배우고(튜토리얼·동료 스킬·공연),
        /// 장비(좋아하는 악기)와 레벨이 되어야 한다(사용자 12-17). 모자라면 첫째로 모자란 것을 돌려준다.
        /// 순서: 튜토리얼 → 동료 → 공연 → 악기 → 레벨(먼저 배울 것부터 알려 준다).
        /// </summary>
        public static BossGate Gate(HabitatId habitat, bool tutorialDone, int companions, int concertsDone, bool ownsLikedInstrument, int shepherdLevel)
        {
            if (!tutorialDone) return BossGate.Tutorial;
            if (companions <= 0) return BossGate.Companion;
            if (concertsDone <= 0) return BossGate.Concert;
            if (!ownsLikedInstrument) return BossGate.Instrument;
            if (shepherdLevel < RequiredLevel(habitat)) return BossGate.Level;
            return BossGate.Ready;
        }

        /// <summary>서식지마다 우두머리 방어(같은 서식지면 늘 같아서 대비할 수 있다).</summary>
        public static BossDefense DefenseFor(HabitatId habitat)
        {
            switch (habitat)
            {
                case HabitatId.Spring:
                case HabitatId.Cave:
                    return BossDefense.Thorns;
                default:
                    return BossDefense.Fog;
            }
        }

        private static readonly HabitatId[] BossHabitats = { HabitatId.Glade, HabitatId.Spring, HabitatId.Swamp, HabitatId.Cave };

        /// <summary>몇 번을 져도 기다려 주는 우두머리의 기회 수(TriesFor).</summary>
        public const int Unlimited = 0;
        /// <summary>같은 방어의 두 번째 우두머리에게 주는 기회 수. 봐주는 정도를 바꾸려면 이 숫자만 고친다.</summary>
        public const int SecondTries = 3;

        /// <summary>
        /// 이번 우두머리에게 몇 번까지 도전할 수 있는지(사용자 12-26): 첫 번째는 친구가 될 때까지, 두 번째는 3번, 그다음부터는 1번.
        /// 종마다가 아니라 방어마다 센다: 처음 보는 방식에 적응하다 놓치면 아깝지만, 방법이 같으면 긴장이 있어야 한다.
        /// </summary>
        public static int TriesFor(SaveData save, BossDefense defense)
        {
            int bouts = Bouts(save, defense);
            return bouts == 0 ? Unlimited : bouts == 1 ? SecondTries : 1;
        }

        /// <summary>이 방어를 두른 우두머리와 끝까지 겨룬 횟수(친구가 됐거나 놓침).</summary>
        public static int Bouts(SaveData save, BossDefense defense)
        {
            int n = defense == BossDefense.Thorns ? save.BossThornsBouts : save.BossFogBouts;
            // 이 횟수를 적기 전의 저장: 이미 친구가 된 우두머리가 있으면 첫 번째는 지난 것으로 본다.
            return n == 0 && Befriended(save, defense) ? 1 : n;
        }

        /// <summary>겨루기가 끝났다(친구가 됐거나 마지막 기회까지 져서 달아남).</summary>
        public static void EndBout(SaveData save, BossDefense defense)
        {
            int n = Bouts(save, defense) + 1;
            if (defense == BossDefense.Thorns) save.BossThornsBouts = n;
            else save.BossFogBouts = n;
        }

        private static bool Befriended(SaveData save, BossDefense defense)
        {
            foreach (var h in BossHabitats)
            {
                if (DefenseFor(h) != defense) continue;
                string id = SpeciesFor(h);
                foreach (var d in save.Dex) if (d.Caught && d.SpeciesId == id) return true;
            }
            return false;
        }

        /// <summary>
        /// 첫 우두머리를 만났다고 적는다. 못 이기고 떠나도 다음에 이 서식지에 오면 흔적 길이 꼭 다시 난다(Waiting).
        /// </summary>
        public static void MarkMet(SaveData save, HabitatId habitat)
        {
            save.BossWaiting |= 1 << (int)habitat;
        }

        /// <summary>만났지만 아직 친구가 되지 못한 첫 우두머리가 이 서식지에서 기다리는지.</summary>
        public static bool Waiting(SaveData save, HabitatId habitat)
        {
            return Enabled && (save.BossWaiting & (1 << (int)habitat)) != 0 && TriesFor(save, DefenseFor(habitat)) == Unlimited;
        }

        /// <summary>2단계 난이도: ★6 주인은 어려움, 드문(★4)·★5는 보통, 그 아래는 쉬움(리듬게임 초심자도 깰 수 있게).</summary>
        public static BandDifficulty ConcertDifficulty(int grade)
        {
            if (grade >= 6) return BandDifficulty.Hard;
            return grade >= 4 ? BandDifficulty.Normal : BandDifficulty.Easy;
        }

        /// <summary>우두머리로 만난 라비의 능력치를 키운다(테이밍해서 데려가도 센 개체로 남는다).</summary>
        public static void ApplyStats(MonsterInstance m)
        {
            if (m == null) return;
            m.Hp = (int)System.Math.Round(m.Hp * StatMultiplier);
            m.Attack = (int)System.Math.Round(m.Attack * StatMultiplier);
            m.Speed = (int)System.Math.Round(m.Speed * StatMultiplier);
        }

        /// <summary>2단계에서 기세를 다 꺾는 데 필요한 점수. 노트가 아주 적어도 4점은 넘게.</summary>
        public static int ConcertNeed(int judgeUnits)
        {
            return System.Math.Max(4, (int)System.Math.Ceiling(judgeUnits * ConcertNeedPerUnit));
        }

        /// <summary>노트 하나의 기세 점수. 완벽 2, 좋아요 1, 솔로 중이면 두 배.</summary>
        public static int HitValue(bool perfect, bool solo)
        {
            return (perfect ? 2 : 1) * (solo ? 2 : 1);
        }
    }

    /// <summary>한 번의 우두머리 만남 상태. HabitatController가 만들고, 화면(BossDuetHud)이 읽는다.</summary>
    public sealed class BossDuelState
    {
        public readonly HabitatId Habitat;
        public readonly BossDefense Defense;
        /// <summary>함께 온 동료 종(합주 스킬을 쓰는 라비). 없으면 null(스킬 없이 버텨서 이길 수 있다).</summary>
        public readonly string CompanionSpeciesId;
        /// <summary>함께 온 동료 속성이 이 서식지 우두머리 장막을 푸는 속성인지(ElementRules 기능 스위치가 켜졌을 때만).</summary>
        public readonly bool ElementMatch;

        /// <summary>처음 받은 기회 수(TrailBossRules.TriesFor). Unlimited면 될 때까지.</summary>
        public readonly int Tries;
        /// <summary>남은 기회(이번 판 포함). Tries가 Unlimited면 뜻이 없다.</summary>
        public int TriesLeft { get; private set; }
        /// <summary>져도 끝나지 않는 우두머리인지. 참이면 그만두거나 져도 채운 편안함과 꺾은 기세가 남는다.</summary>
        public bool KeepsProgress { get { return Tries != 1; } }

        public BossStage Stage { get; private set; }
        /// <summary>합주 게이지(0 ~ GaugeMax).</summary>
        public int Gauge { get; private set; }
        public bool DefenseBroken { get; private set; }
        /// <summary>마지막 스킬(1단계) 또는 솔로(2단계)를 쓴 시각(판정 시계·곡 시계). 연출용. 쓴 적 없으면 아주 작은 값.</summary>
        public double SkillAt { get; private set; }
        public int SkillCount { get; private set; }

        /// <summary>2단계 점수와 필요 점수.</summary>
        public int ConcertPoints { get; private set; }
        public int ConcertNeed { get; private set; }
        public double SoloUntil { get; private set; }

        public BossDuelState(HabitatId habitat, string companionSpeciesId) : this(habitat, companionSpeciesId, 1) { }

        public BossDuelState(HabitatId habitat, string companionSpeciesId, int tries)
        {
            Tries = TriesLeft = tries;
            Habitat = habitat;
            Defense = TrailBossRules.DefenseFor(habitat);
            CompanionSpeciesId = companionSpeciesId;
            ElementMatch = ElementRules.Enabled && ElementRules.CompanionClearsHabitat(companionSpeciesId, habitat);
            Stage = BossStage.Duel;
            SkillAt = -100;
            SoloUntil = -100;
        }

        /// <summary>한 번 졌다: 기회를 하나 쓴다. 우두머리가 아직 기다려 주면 true, 마지막 기회였으면 false.</summary>
        public bool LoseTry()
        {
            if (Tries == TrailBossRules.Unlimited) return true;
            if (TriesLeft > 0) TriesLeft--;
            return TriesLeft > 0;
        }

        public int GaugeMax { get { return Stage == BossStage.Duel ? TrailBossRules.DuelGaugeFor(ElementMatch) : TrailBossRules.ConcertGaugeMax; } }
        public float GaugeFill { get { return GaugeMax > 0 ? System.Math.Min(1f, (float)Gauge / GaugeMax) : 0f; } }
        public bool HasCompanion { get { return !string.IsNullOrEmpty(CompanionSpeciesId); } }
        public bool CanCast { get { return HasCompanion && Gauge >= GaugeMax && (Stage == BossStage.Duel ? !DefenseBroken : Stage == BossStage.Concert); } }

        /// <summary>편안함 차는 배율(1단계). 가시 갑옷이면 절반, 깨면 두 배.</summary>
        public double DuelGainScale
        {
            get
            {
                if (DefenseBroken) return TrailBossRules.BrokenGain;
                return Defense == BossDefense.Thorns ? TrailBossRules.ThornsGain : 1.0;
            }
        }

        /// <summary>안개 장막이 아직 걷히지 않았는지. 언제 얼마나 가리는지는 FogVeilRules가 정한다.</summary>
        public bool FogActive { get { return Stage == BossStage.Duel && Defense == BossDefense.Fog && !DefenseBroken; } }

        /// <summary>안개가 옅어져 칠 때도 보이는 방울 수. 틀린 마디마다 하나씩 는다(FogVeilRules).</summary>
        public int FogGaps { get; private set; }

        /// <summary>1단계: 대답 마디 하나가 끝났다. 장막이 있는 동안 틀렸으면 안개가 옅어진다. 옅어졌으면 true.</summary>
        public bool OnPhraseEnd(bool clean)
        {
            if (clean || !FogActive || FogGaps >= FogVeilRules.MaxGaps) return false;
            FogGaps++;
            return true;
        }

        /// <summary>남은 기세(0~3, 소수). 2단계는 점수만큼 2칸이 줄어든다.</summary>
        public double MoraleLeft
        {
            get
            {
                switch (Stage)
                {
                    case BossStage.Duel: return TrailBossRules.Morale;
                    case BossStage.Won: return 0;
                    case BossStage.Lost:
                        return TrailBossRules.ConcertMorale;
                    default:
                        double done = ConcertNeed > 0 ? System.Math.Min(1.0, (double)ConcertPoints / ConcertNeed) : 0;
                        return TrailBossRules.ConcertMorale * (1 - done);
                }
            }
        }

        /// <summary>1단계: 대답을 맞혔다(완벽·좋아요). 합주 게이지가 오른다.</summary>
        public void OnAnswer(bool hit)
        {
            if (Stage != BossStage.Duel || !hit || DefenseBroken) return;
            if (Gauge < GaugeMax) Gauge++;
        }

        /// <summary>합주 스킬(1단계: 방어를 깸) 또는 동료 솔로(2단계)를 쓴다. 쓸 수 없으면 false.</summary>
        public bool Cast(double now)
        {
            if (!CanCast) return false;
            Gauge = 0;
            SkillAt = now;
            SkillCount++;
            if (Stage == BossStage.Duel) DefenseBroken = true;
            else SoloUntil = now + TrailBossRules.SoloSeconds;
            return true;
        }

        public bool SoloActive(double now) { return Stage == BossStage.Concert && now >= SkillAt && now < SoloUntil; }

        /// <summary>1단계 끝(편안함이 다 참): 기세 1칸이 꺾이고 2단계 시작을 기다린다.</summary>
        public void ClearDuel()
        {
            if (Stage != BossStage.Duel) return;
            Stage = BossStage.ConcertReady;
            Gauge = 0;
        }

        /// <summary>2단계 공연을 (다시) 시작한다. 노래는 처음부터지만, 기회가 남아 다시 하는 것이면 앞 공연에서 꺾은 기세가 남아 있다.</summary>
        public void BeginConcert(int judgeUnits, double startAt)
        {
            Stage = BossStage.Concert;
            ConcertNeed = TrailBossRules.ConcertNeed(judgeUnits);
            if (!KeepsProgress) ConcertPoints = 0;
            Gauge = 0;
            SoloUntil = -100;
            SkillAt = startAt - 100;
        }

        /// <summary>공연이 멈췄다(일시정지·Esc): 2단계 시작 전으로 돌아간다.</summary>
        public void PauseConcert()
        {
            if (Stage != BossStage.Concert) return;
            Stage = BossStage.ConcertReady;
            if (!KeepsProgress) ConcertPoints = 0;
        }

        /// <summary>2단계: 노트를 맞혔다. 기세 점수와 합주 게이지가 오른다.</summary>
        public void OnConcertHit(bool perfect, double now)
        {
            if (Stage != BossStage.Concert) return;
            bool solo = SoloActive(now);
            ConcertPoints += TrailBossRules.HitValue(perfect, solo);
            if (!solo && Gauge < GaugeMax) Gauge++;
        }

        /// <summary>2단계: 칠 노트가 없는데 눌렀다(count번, 음수면 되돌림). 좋아요 하나만큼 기세 점수를 잃는다.</summary>
        public void OnConcertEmptyPress(int count)
        {
            if (Stage != BossStage.Concert) return;
            ConcertPoints = System.Math.Max(0, ConcertPoints - count * TrailBossRules.HitValue(false, false));
        }

        /// <summary>공연이 끝났다. 기세를 다 꺾었으면 이긴다. 못 꺾었으면 지는데, 기회가 남았으면 2단계 앞으로 돌아가 다시 겨룬다.</summary>
        public BossStage FinishConcert(bool failed)
        {
            if (Stage != BossStage.Concert) return Stage;
            Stage = !failed && ConcertPoints >= ConcertNeed ? BossStage.Won : LoseTry() ? BossStage.ConcertReady : BossStage.Lost;
            return Stage;
        }
    }
}
