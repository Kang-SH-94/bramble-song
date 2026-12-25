// 역할: "별보다 크게" 퀘스트 규칙. 다온의 소문 → 밤 언덕에서 가락 되불러 주기 → 버섯고슴도치와 친구 → 관객 한 명씩 늘리기 → 저녁 무대 장면 → 곡 열림.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). NeighborRules(다온의 소문·관객이 되겠다는 말), HabitatEvents(언덕에서 따라 부르기), VillageScreen(나래가 선 자리·마지막 장면), QuestLogRules(이야기 수첩)가 부른다.
// 왜(사용자 결정 12-22):
//   - 첫 무대 날 라비들이 달아나 자기 목소리 탓이라 믿고 숨은 아이가, 가시 뒤에 숨는 라비와 친구가 되어 다시 무대에 선다.
//   - 친구 라비는 그날 달아난 라비가 아니다. 한참 뒤 언덕에서 노래를 처음 들은 라비다(대사를 쓸 때도 지킨다).
//   - "부치지 못한 편지"가 끝나면 바로 이어진다(12-25). 예전 조건은 목동 레벨 6이라 초반에 노래 이야기가 끊겼다. 편지가 무대를 지어 주니 레벨 조건은 두지 않는다.
//   - 마지막 무대는 플레이어가 치지 않고 보기만 한다. 장면이 나오면 건너뛰어도 곡이 열린다.
// 폭풍매(깃털 모으기)·별빛 숲(드문 밤 사건)과 다르게, 듣고 되불러 주고 들어 줄 사람을 데려오는 일로 이어 간다.
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    /// <summary>퀘스트가 지금 어디까지 왔는지. 저장하지 않고 저장 칸에서 계산한다.</summary>
    public enum NaraeStage { Locked = 0, Rumor = 1, Hill = 2, Friend = 3, Audience = 4, Stage = 5, Done = 6 }

    public static class NaraeSongRules
    {
        /// <summary>기능 스위치(작업 규칙 9번). 끄면 소문이 시작되지 않고 나래도 나오지 않는다. 이미 본 장면으로 열린 곡은 그대로 열려 있다.</summary>
        public static readonly bool Enabled = true;

        /// <summary>편지 이야기를 스위치로 껐을 때만 쓰는 시작 레벨: 앞 이야기를 끝낼 수 없어 나래 이야기까지 막히지 않게 한다.</summary>
        public const int LevelWithoutLetter = 6;
        /// <summary>나래의 친구가 되는 라비. 종을 바꾸려면 여기만 고친다.</summary>
        public const string FriendLabi = "hedgehog";
        /// <summary>나래가 숨어 노래하는 언덕(숲속 빈터 1구역).</summary>
        public const HabitatId HillHabitat = HabitatId.Glade;
        public const int HillZone = 0;
        /// <summary>첫 관객. 나머지 이웃은 다음 날부터 부를 수 있다.</summary>
        public const NeighborId FirstListener = NeighborId.Daon;

        // 악기 1단계(4키)로도 부를 수 있는 토막만 쓴다: 부풀었다 내려앉고, 다시 부풀어 떨리며 끝난다.
        [NoAutoStaticsCleanup] // 바뀌지 않는 표
        private static readonly PhraseKind[] melody = { PhraseKind.Swell, PhraseKind.Fall, PhraseKind.Swell, PhraseKind.Trill };

        /// <summary>언덕에서 들리는 나래의 가락. 부르는 쪽이 바꿔도 표가 안 바뀌게 새로 준다.</summary>
        public static PhraseKind[] HillMelody() { return (PhraseKind[])melody.Clone(); }

        public static NaraeStage Stage(SaveData save) { return Enabled ? StageOf(save) : NaraeStage.Locked; }

        /// <summary>스위치와 상관없이 저장만 보고 정한 단계. 스위치를 켜기 전에도 테스트가 흐름을 지키게 나눠 둔다.</summary>
        public static NaraeStage StageOf(SaveData save)
        {
            if (save == null) return NaraeStage.Locked;
            if (save.NaraeSongSeen) return NaraeStage.Done;
            if (save.NaraeFriendDay > 0) return AudienceCount(save) >= NeighborRules.Count ? NaraeStage.Stage : NaraeStage.Audience;
            if (save.NaraeMet) return NaraeStage.Friend;
            if (save.NaraeRumorHeard) return NaraeStage.Hill;
            // 무대가 없으면 마지막 장면을 열 곳이 없어 소문도 시작하지 않는다.
            // 소문을 이미 들은 옛 저장(레벨 6에 시작)은 위에서 걸러져, 편지를 안 끝냈어도 하던 데서 이어진다.
            return CanStart(save, UnsentLetterRules.Enabled) && save.LevelOf(BuildingId.Stage) > 0 ? NaraeStage.Rumor : NaraeStage.Locked;
        }

        /// <summary>소문이 시작될 때가 됐는지: 편지 이야기를 끝낸 바로 그날부터. letterOn은 편지 이야기 스위치(테스트가 꺼진 때도 본다).</summary>
        public static bool CanStart(SaveData save, bool letterOn)
        {
            return letterOn ? UnsentLetterRules.SongOpen(save) : ShepherdLevelRules.Level(save) >= LevelWithoutLetter;
        }

        public static bool HearRumor(SaveData save)
        {
            if (StageOf(save) != NaraeStage.Rumor) return false;
            save.NaraeRumorHeard = true;
            return true;
        }

        /// <summary>지금 이 구역 언덕에서 나래의 노래가 들리는지. 밤에만 부른다(사람 눈을 피해서).</summary>
        public static bool SingsHere(SaveData save, HabitatId habitat, int zone, TimeSlot time)
        {
            var st = StageOf(save);
            return (st == NaraeStage.Hill || st == NaraeStage.Friend) && habitat == HillHabitat && zone == HillZone && time == TimeSlot.Night;
        }

        /// <summary>가락을 끝까지 되불러 주었다: 나래가 나온다.</summary>
        public static bool Meet(SaveData save)
        {
            if (StageOf(save) != NaraeStage.Hill) return false;
            save.NaraeMet = true;
            return true;
        }

        /// <summary>버섯고슴도치가 가시를 눕혔다: 나래의 친구가 된다. 플레이어 목장에는 들어가지 않는다.</summary>
        public static bool Befriend(SaveData save)
        {
            if (StageOf(save) != NaraeStage.Friend) return false;
            save.NaraeFriendDay = System.Math.Max(1, save.Day);
            return true;
        }

        public static int AudienceCount(SaveData save) { return save.NaraeAudience != null ? save.NaraeAudience.Count : 0; }

        /// <summary>오늘 이 이웃을 나래 앞에 데려올 수 있는지: 친구가 된 다음 날 첫 관객, 그다음 날부터 나머지.</summary>
        public static bool CanInvite(SaveData save, NeighborId id)
        {
            if (StageOf(save) != NaraeStage.Audience) return false;
            if (save.NaraeAudience != null && save.NaraeAudience.Contains((int)id)) return false;
            if (id == FirstListener) return save.Day > save.NaraeFriendDay;
            return save.NaraeFirstSongDay > 0 && save.Day > save.NaraeFirstSongDay;
        }

        public static bool Invite(SaveData save, NeighborId id)
        {
            if (!CanInvite(save, id)) return false;
            if (save.NaraeAudience == null) save.NaraeAudience = new List<int>();
            save.NaraeAudience.Add((int)id);
            if (id == FirstListener) save.NaraeFirstSongDay = save.Day;
            return true;
        }

        /// <summary>지금 무대에 가면 마지막 장면이 나오는지. 등불이 켜지는 저녁과 밤에 연다.</summary>
        public static bool SceneReady(SaveData save, TimeSlot time)
        {
            return StageOf(save) == NaraeStage.Stage && (time == TimeSlot.Evening || time == TimeSlot.Night);
        }

        /// <summary>장면이 시작될 때 부른다: 건너뛰거나 도중에 꺼도 곡은 열려 있고 장면은 다시 보기로 볼 수 있다. 처음이면 true(알림·저장).</summary>
        public static bool SceneShown(SaveData save)
        {
            if (StageOf(save) != NaraeStage.Stage) return false;
            save.NaraeSongSeen = true;
            // 곡을 여는 표(BandSongUnlocks)는 퀘스트 번호를 본다. 장면과 곡이 따로 저장되지 않게 한 함수에서 함께 적는다.
            if (save.FoundSpecialCombos == null) save.FoundSpecialCombos = new List<int>();
            if (!save.FoundSpecialCombos.Contains(BandSongUnlocks.LouderStarsQuestId)) save.FoundSpecialCombos.Add(BandSongUnlocks.LouderStarsQuestId);
            return true;
        }

        /// <summary>"별보다 크게"가 무대에서 열렸는지, 장면을 다시 볼 수 있는지.</summary>
        public static bool SongOpen(SaveData save) { return save != null && save.NaraeSongSeen; }

        // ---------- 마을 ----------

        /// <summary>마을에서 나래가 서는 자리(타일, 발밑)와 그 옆 버섯고슴도치. 무대 왼쪽 앞, 문과 길을 막지 않는 곳(NaraeSongTests가 본다).</summary>
        public const float StandX = -6.6f, StandY = -2.0f, FriendX = -7.4f, FriendY = -2.1f;
        /// <summary>나래의 몸(사람이라 지나갈 수 없다). 상인과 같은 사람 몸 크기.</summary>
        public static readonly DecorItem Body = new DecorItem { Kind = DecorKind.Peddler, X = StandX, Y = StandY };

        /// <summary>나래와 고슴도치가 마을에 와 있는지: 친구가 된 뒤로 쭉.</summary>
        public static bool InVillage(SaveData save) { return Stage(save) >= NaraeStage.Audience; }

        /// <summary>나래에게 말을 걸었을 때의 글 키. 장면을 볼 수 있으면(SceneReady·끝난 뒤) 부르지 않는다: 그때는 바로 장면을 연다.</summary>
        public static string NaraeLine(SaveData save)
        {
            if (Stage(save) == NaraeStage.Stage) return "narae.say.evening";
            if (AudienceCount(save) > 0) return "narae.say.more";
            return save.Day > save.NaraeFriendDay ? "narae.say.first" : "narae.say.tomorrow";
        }

        // ---------- 이웃의 말 ----------

        public const string RumorLine = "neighbor.daon.narae.rumor";
        private const string InviteEnd = ".narae.invite";

        /// <summary>이 이웃이 나래 일로 할 말의 키, 없으면 null. first면 다른 귀띔보다 먼저(새 소식), 아니면 되새김이라 뒤에.</summary>
        public static string NeighborLineKey(SaveData save, NeighborId id, out bool first)
        {
            var stage = Stage(save);
            bool rumor = stage == NaraeStage.Rumor && id == FirstListener;
            first = rumor || (stage == NaraeStage.Audience && CanInvite(save, id));
            if (first) return rumor ? RumorLine : "neighbor." + id.ToString().ToLowerInvariant() + InviteEnd;
            return stage == NaraeStage.Hill && id == FirstListener ? "neighbor.daon.narae.remind" : null;
        }

        /// <summary>이웃이 그 말을 했다: 소문을 들었거나 관객이 됐다고 적는다. 바뀐 것이 있으면 true(저장할 때).</summary>
        public static bool MarkNeighborLine(SaveData save, NeighborId id, string key)
        {
            if (!Enabled || key == null) return false;
            if (key == RumorLine) return HearRumor(save);
            return key.EndsWith(InviteEnd, System.StringComparison.Ordinal) && Invite(save, id);
        }

        // ---------- 이야기 수첩 ----------

        public const string QuestId = "narae";

        public static bool Status(SaveData save, out QuestStatus q)
        {
            q = new QuestStatus { Id = QuestId, TitleKey = "quest.narae.title", StepCount = 4 };
            switch (Stage(save))
            {
                case NaraeStage.Hill:
                    q.Step = 1; q.TodoKey = "quest.narae.todo.hill"; q.Habitat = HillHabitat;
                    return true;
                case NaraeStage.Friend:
                    q.Step = 2; q.TodoKey = "quest.narae.todo.friend"; q.Habitat = HillHabitat;
                    return true;
                case NaraeStage.Audience:
                    q.Step = 3; q.Count = AudienceCount(save); q.Need = NeighborRules.Count;
                    q.TodoKey = q.Count > 0 ? "quest.narae.todo.more" : "quest.narae.todo.first";
                    return true;
                case NaraeStage.Stage:
                    q.Step = 4; q.TodoKey = "quest.narae.todo.stage";
                    return true;
                case NaraeStage.Done:
                    q.Step = 4; q.Done = true; q.TodoKey = "quest.narae.done";
                    return true;
                default: return false;
            }
        }

        // ---------- 시험 키 ----------

#if UNITY_EDITOR || LABI_TESTER
        /// <summary>시험 키(마을 F10): 끝나지 않았으면 한 단계 앞으로, 끝났으면 처음(소문)으로. 편지 이야기와 무대 조건을 채워 준다.</summary>
        public static NaraeStage StepForTest(SaveData save)
        {
            UnsentLetterRules.CompleteForTest(save);
            if (save.LevelOf(BuildingId.Stage) <= 0) save.SetLevel(BuildingId.Stage, 1);
            switch (StageOf(save))
            {
                case NaraeStage.Rumor: HearRumor(save); break;
                case NaraeStage.Hill: Meet(save); break;
                case NaraeStage.Friend: Befriend(save); break;
                case NaraeStage.Audience:
                    save.NaraeAudience = new List<int>();
                    for (int i = 0; i < NeighborRules.Count; i++) save.NaraeAudience.Add(i);
                    save.NaraeFirstSongDay = System.Math.Max(1, save.Day);
                    break;
                case NaraeStage.Stage: break; // 장면은 나래에게 말을 걸어 본다
                default:
                    save.NaraeRumorHeard = save.NaraeMet = save.NaraeSongSeen = false;
                    save.NaraeFriendDay = save.NaraeFirstSongDay = 0;
                    save.NaraeAudience = new List<int>();
                    if (save.FoundSpecialCombos != null) save.FoundSpecialCombos.Remove(BandSongUnlocks.LouderStarsQuestId);
                    break;
            }
            return StageOf(save);
        }
#endif
    }
}
