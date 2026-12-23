// 역할: 이야기 수첩(퀘스트 창)의 규칙. 진행 중·끝낸 이야기 나누기, 들려준 이웃·소문·지나온 이야기 고르기, 화면 구석에 띄울 이야기, "새 단서" 표시.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). JournalScreen(수첩 창)과 StoryLineHud(화면 구석 한 줄)가 부른다.
// 왜(사용자 결정 12-22): 며칠씩 이어지는 이야기가 늘면 지금 무엇을 해야 하는지 잊기 쉽다. 매일 바뀌는 의뢰 게시판은 따로 둔다.
//     진행은 QuestLogRules 한곳에서만 읽고, 여기는 수첩에 보여 줄 글만 고른다. 다음 단계는 알려 주지 않는다(직접 찾는 재미).
// 새 퀘스트: 자기 규칙에 Status를 만들어 QuestLogRules에 더한 뒤, 아래 infos 표에 한 줄과 quest.<번호>.past.N 글을 더한다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>퀘스트마다 바뀌지 않는 겉모습(아이콘·그림·들려준 이웃).</summary>
    public sealed class StoryInfo
    {
        public readonly string Id, GiverKey;
        public readonly UiPart Icon, Art;
        /// <summary>끝낸 표시를 그림 왼쪽에 찍는지. 주인공이 오른쪽에 있는 그림은 왼쪽에 찍어야 얼굴을 가리지 않는다.</summary>
        public readonly bool DoneOnLeft;
        public StoryInfo(string id, string giverKey, UiPart icon, UiPart art, bool doneOnLeft = false) { Id = id; GiverKey = giverKey; Icon = icon; Art = art; DoneOnLeft = doneOnLeft; }
    }

    public static class StoryJournalRules
    {
        /// <summary>기능 스위치(작업 규칙 9번): 끄면 수첩이 열리지 않고 화면 구석 한 줄도 없다. 퀘스트 자체는 그대로 돈다.</summary>
        public static readonly bool Enabled = true;

        /// <summary>구석에 아무것도 띄우지 않는다는 표시(SaveData.JournalPin).</summary>
        public const string NoPin = "-";

        private static readonly StoryInfo[] infos =
        {
            new StoryInfo("storm", "request.giver.3", UiPart.Feather, UiPart.ArtStorm),
            new StoryInfo("star", "request.giver.1", UiPart.Fragment, UiPart.ArtStar),
            new StoryInfo("narae", "request.giver.2", UiPart.Flute, UiPart.ArtNarae, true),
            new StoryInfo("letter", "request.giver.3", UiPart.Letter, UiPart.ArtLetter),
        };

        public static StoryInfo Info(string id)
        {
            foreach (var i in infos) if (i.Id == id) return i;
            return null;
        }

        /// <summary>진행 중(done = false)이거나 끝낸(true) 이야기만 담는다.</summary>
        public static void List(SaveData save, bool done, List<QuestStatus> result)
        {
            QuestLogRules.List(save, result);
            for (int i = result.Count - 1; i >= 0; i--) if (result[i].Done != done) result.RemoveAt(i);
        }

        /// <summary>
        /// 지금 단계에서 이웃이 들려준 말의 번역 키. 끝난 이야기는 null. 글의 자리표시는 이웃 말과 같다({1} 서식지, {3} 날).
        /// 할 일 글을 되풀이하지 않고 실마리가 되는 말을 고른다.
        /// </summary>
        public static string RumorKey(SaveData save, QuestStatus q)
        {
            if (q.Done) return null;
            if (q.Id == "storm")
            {
                if (q.Step == 1) return "neighbor.soso.storm.rumor";
                if (q.Step == 2) return "neighbor.soso.storm.bell";
                return q.Habitat.HasValue ? "neighbor.soso.storm.today" : "neighbor.soso.storm.wait";
            }
            if (q.Id == "star")
            {
                if (q.Step <= 2) return save.StarHintHeard ? "neighbor.miru.star.hint" : null; // 별 조각부터 주웠으면 아직 들은 말이 없다
                if (q.Step == 3) return "neighbor.miru.star.remind";
                return save.StarGroveVisits > 0 ? "neighbor.miru.star.after" : "neighbor.miru.star.legend"; // "다녀왔다고요?"는 다녀온 뒤에만
            }
            if (q.Id == "narae")
            {
                if (q.Step == 1) return "neighbor.daon.narae.remind";
                if (q.Step == 3) return q.Count > 0 ? "narae.say.more" : "narae.say.first";
                return q.Step == 4 ? "narae.say.evening" : null;
            }
            // 편지 이야기의 실마리는 들은 말이 아니라 맡아 둔 봉투의 겉모습이다.
            if (q.Id == "letter") return "letter.envelope.look";
            return null;
        }

        /// <summary>끝난 이야기의 마지막 장면을 수첩에서 다시 볼 수 있는지.</summary>
        public static bool CanReplay(SaveData save, QuestStatus q) { return q.Done && ((q.Id == "narae" && NaraeSongRules.SongOpen(save)) || (q.Id == "letter" && UnsentLetterRules.SongOpen(save))); }

        /// <summary>지나온 이야기 줄의 번역 키를 오래된 것부터 담는다. 실제로 한 일만 적는다.</summary>
        public static void Past(SaveData save, QuestStatus q, List<string> result)
        {
            result.Clear();
            for (int i = 0; i < q.Step; i++)
            {
                // 귀띔을 듣지 않고 별 조각부터 주운 사람에게 "기록을 들었어요"라고 하지 않는다.
                if (q.Id == "star" && i == 0 && !save.StarHintHeard) continue;
                result.Add("quest." + q.Id + ".past." + i);
            }
            if (q.Done) result.Add(q.TodoKey);
        }

        // ---------- 화면 구석 한 줄 ----------

        /// <summary>구석에 띄울 이야기. 고른 것이 없거나 끝났으면 진행 중인 첫 이야기, 내려 두었으면 false.</summary>
        public static bool Pinned(SaveData save, List<QuestStatus> buffer, out QuestStatus q)
        {
            q = default(QuestStatus);
            if (!Enabled || save == null || save.JournalPin == NoPin) return false;
            List(save, false, buffer);
            if (buffer.Count == 0) return false;
            q = buffer[0];
            foreach (var b in buffer) if (b.Id == save.JournalPin) q = b;
            return true;
        }

        /// <summary>수첩에서 "화면에 띄우기"를 눌렀다. 이미 떠 있는 이야기면 내린다.</summary>
        public static void TogglePin(SaveData save, string id, List<QuestStatus> buffer)
        {
            QuestStatus now;
            save.JournalPin = Pinned(save, buffer, out now) && now.Id == id ? NoPin : id;
        }

        // ---------- 새 단서 ----------

        /// <summary>이 단계를 아직 수첩에서 읽지 않았는지.</summary>
        public static bool IsNew(SaveData save, QuestStatus q)
        {
            if (save.JournalSeen == null) return true;
            foreach (var s in save.JournalSeen) if (SeenIs(s, q)) return false;
            return true;
        }

        /// <summary>읽었다고 적는다. 이야기마다 한 줄만 남긴다(저장이 늘지 않게).</summary>
        public static void MarkSeen(SaveData save, QuestStatus q)
        {
            if (!IsNew(save, q)) return;
            if (save.JournalSeen == null) save.JournalSeen = new List<string>();
            string head = q.Id + ":";
            save.JournalSeen.RemoveAll(s => s == null || s.StartsWith(head, System.StringComparison.Ordinal));
            save.JournalSeen.Add(head + SeenStep(q));
        }

        // 끝난 이야기는 마지막 단계와 번호가 같아서 한 칸 더 센다.
        private static int SeenStep(QuestStatus q) { return q.Done ? q.Step + 1 : q.Step; }

        private static bool SeenIs(string s, QuestStatus q)
        {
            // 화면 구석 칸이 자주 부르므로 글자를 합치지 않고 견준다(단계는 한 자리 수).
            return s != null && s.Length == q.Id.Length + 2 && s[q.Id.Length] == ':' && s[s.Length - 1] == '0' + SeenStep(q)
                && s.StartsWith(q.Id, System.StringComparison.Ordinal);
        }
    }
}
