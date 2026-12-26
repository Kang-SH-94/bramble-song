// 역할: "부치지 못한 편지" 퀘스트 규칙. 우체부 소소의 가방에서 떨어진 봉투의 주인을 사흘 동안 함께 찾고, 끝나면 노래와 무대가 열린다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). VillageLetterQuest(마을에서 말 걸기·살피기·소소의 자리), QuestLogRules(이야기 수첩), StoryDirector(마지막 장면)가 부른다.
// 왜(사용자 결정 12-23):
//   - 노래의 재미를 초반에 알 수 있게 레벨·건물 조건 없이 2일째부터 시작해 4일째 저녁에 끝난다. 이미 더 지난 저장도 바로 시작한다.
//   - 날짜는 이야기 도중에 저절로 바뀌지 않는다: 소소와 헤어진 뒤 오두막에서 쉬어야 다음 이야기가 이어진다.
//   - 끝나면 무대가 없는 사람에게는 이웃들이 무대를 지어 주고, 이미 지은 사람에게는 무대 값만큼 선물을 준다(먼저 지은 사람이 손해 보지 않게).
// 소소의 다른 사연("다음 목동에게" 편지, neighbor.soso.story)과는 상관없는 이야기다.
namespace BrambleSong.Logic
{
    /// <summary>지금 기다리는 것. 저장하는 숫자(SaveData.LetterStep)라 바꾸지 않고 끝에만 더한다.</summary>
    public enum LetterStep { Call = 0, Stop = 1, Timetable = 2, RestOne = 3, Window = 4, Chair = 5, RestTwo = 6, Evening = 7, Done = 8, Blossom = 9 }

    /// <summary>한 번에 이어지는 대화 묶음(LetterScript가 대사를 갖는다).</summary>
    public enum LetterScene { None = 0, Plaza = 1, Stop = 2, Timetable = 3, Sunny = 4, Window = 5, Chair = 6, Night = 7, Handover = 8, Blossom = 9 }

    /// <summary>이야기를 마치고 받은 것.</summary>
    public struct LetterReward
    {
        public bool StageBuilt;
        /// <summary>무대가 이미 있던 사람이 받은 선물(무대 1단계 값). 무대를 받았으면 null.</summary>
        public BuildCost Gift;
    }

    public static class UnsentLetterRules
    {
        /// <summary>기능 스위치(작업 규칙 9번). 끄면 새로 시작되지 않는다. 이미 열린 곡과 무대는 그대로다.</summary>
        public static readonly bool Enabled = true;

        /// <summary>이야기가 시작되는 날. 첫날은 튜토리얼이 있어 비워 둔다.</summary>
        public const int FirstDay = 2;
        /// <summary>마친 뒤 우체통에 벚꽃이 놓이기까지 지나는 날.</summary>
        public const int BlossomDays = 2;

        public static LetterStep StepOf(SaveData save) { return (LetterStep)save.LetterStep; }

        /// <summary>소소에게서 봉투 이야기를 들었는지(수첩에 적히는 때).</summary>
        public static bool Heard(SaveData save) { return save.LetterStep > (int)LetterStep.Call; }

        public static bool SongOpen(SaveData save) { return save != null && save.LetterStep >= (int)LetterStep.Done; }

        private static bool IsDusk(TimeSlot time) { return time == TimeSlot.Evening || time == TimeSlot.Night; }

        // ---------- 어떤 장면이 열리나 ----------

        /// <summary>지금 소소에게 말을 걸면 열리는 장면. 머리 위 느낌표도 이것으로 정한다. 없으면 None(평소 말을 한다).</summary>
        public static LetterScene TalkScene(SaveData save, TimeSlot time)
        {
            if (!Enabled || save == null) return LetterScene.None;
            switch (StepOf(save))
            {
                case LetterStep.Call: return save.Day >= FirstDay ? LetterScene.Plaza : LetterScene.None;
                case LetterStep.Stop: return LetterScene.Stop;
                case LetterStep.RestOne: return save.Day > save.LetterDay ? LetterScene.Sunny : LetterScene.None;
                case LetterStep.Window: return LetterScene.Window;
                case LetterStep.Evening: return IsDusk(time) ? LetterScene.Handover : LetterScene.None;
                default: return LetterScene.None;
            }
        }

        /// <summary>지금 살펴볼 물건이 여는 장면(정류장 시간표, 창가 의자). 없으면 None.</summary>
        public static LetterScene LookScene(SaveData save)
        {
            if (!Enabled || save == null) return LetterScene.None;
            var step = StepOf(save);
            return step == LetterStep.Timetable ? LetterScene.Timetable : step == LetterStep.Chair ? LetterScene.Chair : LetterScene.None;
        }

        /// <summary>마을에 있으면 저절로 이어지는 장면: 창가에 다녀온 날 밤(자고 난 순간), 마치고 며칠 뒤의 벚꽃.</summary>
        public static LetterScene AutoScene(SaveData save)
        {
            if (!Enabled || save == null) return LetterScene.None;
            if (StepOf(save) == LetterStep.RestTwo && save.Day > save.LetterDay) return LetterScene.Night;
            if (StepOf(save) == LetterStep.Done && save.Day >= save.LetterDay + BlossomDays) return LetterScene.Blossom;
            return LetterScene.None;
        }

        /// <summary>장면을 끝까지 보았거나 건너뛰었다: 다음을 기다린다. 차례가 아닌 장면이면 아무것도 바꾸지 않고 false.</summary>
        public static bool Finish(SaveData save, LetterScene scene, TimeSlot time, out LetterReward reward)
        {
            reward = default(LetterReward);
            if (scene == LetterScene.None || (scene != TalkScene(save, time) && scene != LookScene(save) && scene != AutoScene(save))) return false;
            // 장면 번호와 단계 번호가 한 칸씩 나란하다: 장면을 보면 그 번호의 단계로 간다(테스트 EveryScenePushesOneStep이 지킨다).
            save.LetterStep = (int)scene;
            if (scene == LetterScene.Timetable || scene == LetterScene.Chair || scene == LetterScene.Handover) save.LetterDay = save.Day;
            if (scene == LetterScene.Handover) reward = OpenSong(save);
            return true;
        }

        private static LetterReward OpenSong(SaveData save)
        {
            // 곡과 무대를 한 함수에서 함께 준다: 노래 장면을 보다 꺼도 곡만 열리거나 무대만 생기는 일이 없게.
            if (save.FoundSpecialCombos == null) save.FoundSpecialCombos = new System.Collections.Generic.List<int>();
            if (!save.FoundSpecialCombos.Contains(BandSongUnlocks.UnsentLetterQuestId)) save.FoundSpecialCombos.Add(BandSongUnlocks.UnsentLetterQuestId);
            if (save.LevelOf(BuildingId.Stage) <= 0)
            {
                save.SetLevel(BuildingId.Stage, 1);
                return new LetterReward { StageBuilt = true };
            }
            var gift = BuildingRules.CostToReach(BuildingId.Stage, 1);
            save.Coins += gift.Coins;
            foreach (var m in gift.Materials) save.AddMaterial(m.Kind, m.Amount);
            return new LetterReward { Gift = gift };
        }

        // ---------- 자리 ----------

        /// <summary>정류장에서 소소가 서는 자리(표지판 왼쪽), 살펴볼 시간표(표지판 앞). 소소가 정류장 앞에 서면 머리 위 느낌표가 지붕과 겹친다.</summary>
        public const float StopX = -11.95f, StopY = -9.3f, TimetableX = -10.7f, TimetableY = -9.4f;
        /// <summary>보리네 왼쪽 창 앞(창가 자리)과 살펴볼 의자. 정류장 바로 옆이라 "여기 앉으면 정류장이 보인다"가 맞고, 늘 있는 집이라 막힐 일이 없다.</summary>
        public const float WindowX = -6.9f, WindowY = -9.5f, ChairX = -6.5f, ChairY = -9.3f;
        /// <summary>마지막 저녁에 소소가 서는 자리: 우체통 왼쪽. 손에 든 편지가 우체통에 닿지 않을 만큼 띄운다.</summary>
        public const float PostX = -14.7f, PostY = -3.4f;

        /// <summary>이야기 때문에 소소가 제자리(광장)를 떠나 있으면 true와 그 자리.</summary>
        public static bool SosoAway(SaveData save, TimeSlot time, out float x, out float y)
        {
            x = y = 0;
            if (!Enabled || save == null) return false;
            switch (StepOf(save))
            {
                case LetterStep.Stop:
                case LetterStep.Timetable: x = StopX; y = StopY; return true;
                case LetterStep.Window: x = WindowX; y = WindowY; return true;
                case LetterStep.Evening: x = PostX; y = PostY; return IsDusk(time);
                default: return false;
            }
        }

        /// <summary>살펴볼 물건의 자리.</summary>
        public static void LookAt(LetterScene scene, out float x, out float y)
        {
            bool chair = scene == LetterScene.Chair;
            x = chair ? ChairX : TimetableX;
            y = chair ? ChairY : TimetableY;
        }

        /// <summary>
        /// 살펴볼 물건의 느낌표 꼬리가 닿는 자리(세계 x, y). 시간표는 정류장 그림 왼쪽 버스 표지판의 가운데 위 끝이다:
        /// 서서 살피는 자리 위에 띄웠더니 표지판 그림을 덮었다.
        /// </summary>
        public static void LookMarkAt(LetterScene scene, out float x, out float y)
        {
            LookAt(scene, out x, out y);
            if (scene == LetterScene.Chair)
            {
                // 보리네 지붕 위 끝, 가운데. 창 바로 위에 두면 지붕과 벚나무에 묻힌다.
                var house = VillageLayout.Houses[(int)NeighborId.Bori];
                x = house.CenterX - 0.3f;
                y = house.Y + 2.5f;
                return;
            }
            x = VillageLayout.StopFoot.CenterX - 1.47f;
            y = VillageLayout.StopFoot.Y + 2.3f;
        }

        // ---------- 이야기 수첩 ----------

        public const string QuestId = "letter";

        public static bool Status(SaveData save, out QuestStatus q)
        {
            q = new QuestStatus { Id = QuestId, TitleKey = "quest.letter.title", StepCount = 3 };
            if (!Heard(save) || (!Enabled && !SongOpen(save))) return false;
            switch (StepOf(save))
            {
                case LetterStep.Stop: q.Step = 1; q.TodoKey = "quest.letter.todo.stop"; return true;
                case LetterStep.Timetable: q.Step = 1; q.TodoKey = "quest.letter.todo.timetable"; return true;
                case LetterStep.RestOne: q.Step = 1; q.TodoKey = save.Day > save.LetterDay ? "quest.letter.todo.sunny" : "quest.letter.todo.rest"; return true;
                case LetterStep.Window: q.Step = 2; q.TodoKey = "quest.letter.todo.window"; return true;
                case LetterStep.Chair: q.Step = 2; q.TodoKey = "quest.letter.todo.chair"; return true;
                case LetterStep.RestTwo: q.Step = 2; q.TodoKey = "quest.letter.todo.sleep"; return true;
                case LetterStep.Evening: q.Step = 3; q.TodoKey = "quest.letter.todo.evening"; return true;
                default: q.Step = 3; q.Done = true; q.TodoKey = "quest.letter.done"; return true;
            }
        }

        // ---------- 시험 키 ----------

#if UNITY_EDITOR || LABI_TESTER
        /// <summary>이 이야기를 끝낸 것으로 친다(다음 이야기인 나래의 시험 키가 부른다). 벚꽃까지 본 것으로 적어 시험 중에 창이 끼어들지 않는다.</summary>
        public static void CompleteForTest(SaveData save)
        {
            if (SongOpen(save)) return;
            OpenSong(save);
            save.LetterStep = (int)LetterStep.Blossom;
            save.LetterDay = save.Day;
        }
#endif

#if UNITY_EDITOR || LABI_TESTER
        /// <summary>시험 키(마을 F8): 다음 장면이 열릴 날짜로 맞추거나(기다리는 날 건너뛰기), 이야기가 끝났으면 처음으로.</summary>
        public static LetterStep StepForTest(SaveData save)
        {
            if (save.Day < FirstDay) save.Day = FirstDay;
            var step = StepOf(save);
            if (step == LetterStep.Blossom)
            {
                save.LetterStep = 0;
                if (save.FoundSpecialCombos != null) save.FoundSpecialCombos.Remove(BandSongUnlocks.UnsentLetterQuestId);
            }
            else
            {
                LetterReward reward;
                var scene = LookScene(save);
                if (scene == LetterScene.None) scene = TalkScene(save, TimeSlot.Evening);
                if (scene == LetterScene.None) scene = AutoScene(save);
                if (scene == LetterScene.None) save.LetterDay = save.Day - BlossomDays; // 다음 날·며칠 뒤가 된 것으로 친다
                else Finish(save, scene, TimeSlot.Evening, out reward);
            }
            return StepOf(save);
        }
#endif
    }
}
