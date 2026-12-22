// 역할: "별보다 크게" 퀘스트 규칙. 다온의 소문 → 밤 언덕에서 가락 되불러 주기 → 버섯고슴도치와 친구 → 관객 한 명씩 늘리기 → 저녁 무대 장면 → 곡 열림.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 화면은 아직 없다: 나래 그림이 정해지면 NeighborRules(다온의 말), HabitatController(언덕), VillageScreen(관객·무대)이 부르게 잇는다.
// 왜(사용자 결정 12-22):
//   - 첫 무대 날 라비들이 달아나 자기 목소리 탓이라 믿고 숨은 아이가, 가시 뒤에 숨는 라비와 친구가 되어 다시 무대에 선다.
//   - 친구 라비는 그날 달아난 라비가 아니다. 한참 뒤 언덕에서 노래를 처음 들은 라비다(대사를 쓸 때도 지킨다).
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
        /// <summary>기능 스위치(작업 규칙 9번): 그림과 화면이 들어올 때까지 꺼 둔다. 켤 때 화면 연결·이야기 수첩 글·곡 열기를 함께 넣는다.</summary>
        public static readonly bool Enabled = false;

        /// <summary>소문이 시작되는 목동 레벨. 늪(5)과 동굴(7) 사이라 새로 할 일이 비는 때.</summary>
        public const int MinLevel = 6;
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
            return ShepherdLevelRules.Level(save) >= MinLevel && save.LevelOf(BuildingId.Stage) > 0 ? NaraeStage.Rumor : NaraeStage.Locked;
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
            return true;
        }

        /// <summary>"별보다 크게"가 무대에서 열렸는지, 장면을 다시 볼 수 있는지.</summary>
        public static bool SongOpen(SaveData save) { return save != null && save.NaraeSongSeen; }
    }
}
