// 역할: 저녁·밤에만 만날 수 있는 마을 약속(소소의 편지, 나래의 무대)이 남았는지, 지금 마을에 가면 만날 수 있는지 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). HabitatController(해가 진 서식지에서 알림), CabinPanel(자기 전 확인), VillageScreen(마을에 돌아왔을 때 알림), QuestText(할 일 아래 한 줄)가 부른다.
// 왜: 서식지에서 놀다가 약속을 잊고 자 버리면 다음 날 저녁까지 또 기다려야 했다(사용자 지적). 사람은 언제나 잊을 수 있으니 잃기 전에 알린다.
//     날짜는 오두막에서 잘 때만 넘어가므로, 서식지 알림을 놓쳐도 자기 전 확인이 마지막에 붙잡는다. 자는 것을 막지는 않는다.
// 새 저녁 약속을 만들면 DuskPromise 끝과 WaitingNow·Pending·KeyOf에 한 줄씩 더하고, 번역표에 promise.<이름>.wait/later를 넣는다.
// 밤 "서식지"에 가야 하는 일(나래의 언덕)은 마을 약속이 아니라 NaraeNightRules가 맡는다.
namespace BrambleSong.Logic
{
    public enum DuskPromise { None = 0, SosoLetter = 1, NaraeStage = 2 }

    public static class DuskPromiseRules
    {
        /// <summary>기능 스위치(작업 규칙 9번). 끄면 알림과 자기 전 확인만 사라지고 이야기는 그대로다.</summary>
        public static readonly bool Enabled = true;

        /// <summary>서식지에 들어온 뒤 알릴 때까지의 시간(초). 들어올 때 뜨는 목동 머리 위 말풍선은 같은 자리를 바꿔 쓰므로, 앞 말을 다 읽은 뒤에 띄운다.</summary>
        public const float HabitatDelay = WorldNoticeLog.ShowSeconds + 1f;

        /// <summary>아직 지키지 않은 저녁 약속. 때는 보지 않는다.</summary>
        public static DuskPromise Pending(SaveData save)
        {
            return At(save, TimeSlot.Evening);
        }

        /// <summary>마을이 이 시간대일 때 만나러 갈 수 있는 약속. 실제로 장면이 열리는 판단을 그대로 써서 알림과 어긋나지 않는다.</summary>
        public static DuskPromise At(SaveData save, TimeSlot villageTime)
        {
            if (!Enabled || save == null) return DuskPromise.None;
            if (UnsentLetterRules.TalkScene(save, villageTime) == LetterScene.Handover) return DuskPromise.SosoLetter;
            return NaraeSongRules.SceneReady(save, villageTime) ? DuskPromise.NaraeStage : DuskPromise.None;
        }

        /// <summary>지금 마을에 있거나 마을로 돌아가면 만날 수 있는 약속. nextSlot은 DayProgress.NextSlot(4면 밤까지 다 다녀왔고 마을은 아직 밤).</summary>
        public static DuskPromise WaitingNow(SaveData save, int nextSlot)
        {
            return At(save, AmbientLightRules.VillageSlot(nextSlot));
        }

        /// <summary>저녁이 되기까지 더 다녀올 나들이 수. 이미 저녁이나 밤이면 0.</summary>
        public static int TripsBeforeDusk(int nextSlot)
        {
            return System.Math.Max(0, (int)TimeSlot.Evening - nextSlot);
        }

        /// <summary>"오두막에서 쉬어요" 안내를 쉴 때인지: 약속한 이웃이 지금 기다리는데 자러 가라고 하면 안내가 약속을 잊게 만든다.</summary>
        public static bool HoldsRestHint(SaveData save, int nextSlot)
        {
            return WaitingNow(save, nextSlot) != DuskPromise.None;
        }

        /// <summary>자기 전에 한 번 더 물어야 하는지: 오늘 나들이를 다 마쳤어도 약속이 남았으면 묻는다.</summary>
        public static bool AsksBeforeSleep(SaveData save, bool dayOver)
        {
            return !dayOver || Pending(save) != DuskPromise.None;
        }

        /// <summary>"○○가 기다려요" 글 키.</summary>
        public static string WaitKey(DuskPromise p) { return KeyOf(p, "promise.soso.wait", "promise.narae.wait"); }
        /// <summary>"오늘 저녁에 ○○" 글 키(아직 저녁이 아닐 때).</summary>
        public static string LaterKey(DuskPromise p) { return KeyOf(p, "promise.soso.later", "promise.narae.later"); }

        /// <summary>이 약속이 이야기 수첩의 어느 퀘스트인지(QuestStatus.Id). 약속이 없으면 null.</summary>
        public static string QuestIdOf(DuskPromise p) { return KeyOf(p, UnsentLetterRules.QuestId, NaraeSongRules.QuestId); }

        private static string KeyOf(DuskPromise p, string soso, string narae)
        {
            return p == DuskPromise.SosoLetter ? soso : p == DuskPromise.NaraeStage ? narae : null;
        }
    }
}
