// 역할: 흔적 단서와 이름의 한국어 기본 글자(번역표에 없을 때). 번역 키도 여기서 만든다.
// 붙이는 곳: 없음 (정적 도구).
using BrambleSong.Logic;

namespace BrambleSong
{
    public static class HintText
    {
        /// <summary>
        /// 한국어 조사 붙이기: J("솜털쥐", "이", "가") → "솜털쥐가". 이름이 한글로 끝나지 않으면(영어 등) 조사를 붙이지 않는다.
        /// 번역 글에서는 {0} 자리에 이 값이 들어가므로, 다른 언어 이름에는 아무것도 붙지 않는다.
        /// </summary>
        public static string J(string word, string withFinal, string withoutFinal)
        {
            if (string.IsNullOrEmpty(word)) return word;
            char c = word[word.Length - 1];
            if (c < 0xAC00 || c > 0xD7A3) return word;
            bool hasFinal = (c - 0xAC00) % 28 != 0;
            return word + (hasFinal ? withFinal : withoutFinal);
        }

        public static string HintKey(AbsenceReason reason)
        {
            switch (reason)
            {
                case AbsenceReason.WrongTime: return "hint.wrong_time";
                case AbsenceReason.WrongWeather: return "hint.wrong_weather";
                case AbsenceReason.NeedsCompanion: return "hint.needs_companion";
                case AbsenceReason.FledToday: return "hint.fled_today";
                case AbsenceReason.NeedsAllFriends: return "hint.needs_all_friends";
                case AbsenceReason.TooShallow: return "hint.too_shallow";
                default: return "hint.needs_area";
            }
        }

        /// <summary>
        /// 흔적 글·지도 표에 쓰는 이름. 아직 한 번도 못 만난 라비는 도감처럼 "???"로 가린다(흔적만으로 누구인지 다 알면 만나는 재미가 준다, 사용자 12-27).
        /// 문장 속에 "???"가 어색한 자리는 WelcomeText.Name("라비")을 쓴다.
        /// </summary>
        public static string MetName(SaveData save, string id)
        {
            return WelcomeRules.IsKnown(save, id) ? MonsterName(id) : "???";
        }

        /// <summary>흔적을 살폈을 때 보이는 단서 글.</summary>
        public static string Describe(MonsterSpec s, AbsenceReason reason)
        {
            switch (reason)
            {
                case AbsenceReason.WrongTime:
                case AbsenceReason.WrongWeather:
                    // 시간대와 날씨를 둘 다 따지는 라비는 조건을 한 번에 알린다. 하나만 알려 주면(예: "저녁에") 다른 조건(안개)을
                    // 모른 채 그 시간대를 기다리다 헛날을 보냈다(친구 테스트 12-20, 버섯고슴도치).
                    if (s.Times.Length > 0 && s.Weathers.Length > 0)
                        return Hud.Format("hint.time_weather", "{0}에 날씨가 {1}일 때 나올 것 같아요", Times(s.Times), Weathers(s.Weathers));
                    return reason == AbsenceReason.WrongTime
                        ? Hud.Format("hint.wrong_time", "{0}에 다시 와 볼까?", Times(s.Times))
                        : Hud.Format("hint.wrong_weather", "날씨가 {0}일 때 나올 것 같아요", Weathers(s.Weathers));
                case AbsenceReason.NeedsCompanion:
                    return Hud.Format("hint.needs_companion", "{0}처럼 든든한 동료가 있어야 나올 것 같아요", MonsterName(s.RequiredCompanionId));
                case AbsenceReason.FledToday:
                    return Hud.Text("hint.fled_today", "오늘은 놀라서 숨어 버렸어요");
                case AbsenceReason.NeedsAllFriends:
                    return Hud.Text("hint.needs_all_friends", "숲의 모든 라비와 친구가 되면 노래가 들려올 것 같아요");
                case AbsenceReason.TooShallow:
                    return Hud.Text("hint.too_shallow", "이 서식지 더 깊은 구역에서 지내는 것 같아요");
                default:
                    return Hud.Format("hint.needs_area", "목장에 {0} 쉼터가 있으면 따라올 것 같아요", AreaName(s.RequiredArea));
            }
        }

        public static string MonsterName(string id)
        {
            switch (id)
            {
                case "mouse": return Hud.Text("monster.mouse.name", "솜털쥐");
                case "fox": return Hud.Text("monster.fox.name", "가시여우");
                case "bird": return Hud.Text("monster.bird.name", "바람참새");
                case "bear": return Hud.Text("monster.bear.name", "꿀곰");
                case "toad": return Hud.Text("monster.toad.name", "버섯두꺼비");
                case "bat": return Hud.Text("monster.bat.name", "동굴박쥐");
                case "turtle": return Hud.Text("monster.turtle.name", "이끼거북");
                case "deer": return Hud.Text("monster.deer.name", "반딧불사슴");
                case "wolf": return Hud.Text("monster.wolf.name", "그림자늑대");
                case "boar": return Hud.Text("monster.boar.name", "성난 멧돼지");
                case "snake": return Hud.Text("monster.snake.name", "가시뱀");
                default:
                    // 31종으로 늘린 괴물은 번역표에서만 읽는다 (한국어 기본값은 번역표 ko 칸).
                    var spec = id != null ? MonsterCatalog.Get(id) : null;
                    return spec != null ? Hud.Text(spec.NameKey, id) : id;
            }
        }

        /// <summary>괴물 설명(결과창, 도감).</summary>
        public static string MonsterDescription(string id)
        {
            switch (id)
            {
                case "mouse": return Hud.Text("monster.mouse.desc", "숲속 빈터 풀밭에 사는 겁 많은 쥐예요. 아침 이슬을 마시러 나왔다가 작은 소리에도 덤불로 숨어 버려요. 털이 솜처럼 부드러워 목장 아이들이 제일 좋아해요.");
                case "fox": return Hud.Text("monster.fox.desc", "등에 부드러운 가시가 난 여우예요. 해 질 녘이면 냄새를 따라 빈터를 돌아다니고, 낯선 가락에 호기심이 많아 고개를 갸웃해요.");
                case "bird": return Hud.Text("monster.bird.desc", "맑은 날 아침에만 바람을 타고 내려오는 참새예요. 박자 감각이 좋아서 옆에 있으면 연주가 한결 여유로워져요.");
                case "bear": return Hud.Text("monster.bear.desc", "샘가 벌집 근처에서 낮잠을 자는 큰 곰이에요. 덩치와 달리 겁이 많아 북소리처럼 낮고 묵직한 소리에 마음을 놓아요.");
                case "toad": return Hud.Text("monster.toad.desc", "비 오는 날 늪에 버섯이 돋으면 함께 나타나는 두꺼비예요. 늪길을 잘 알아서 데리고 가면 늪에서 덜 들켜요.");
                case "bat": return Hud.Text("monster.bat.desc", "밤의 동굴 천장에 매달려 사는 박쥐예요. 아주 작은 소리도 들어서 숨은 라비가 어디 있는지 먼저 알아채요.");
                case "turtle": return Hud.Text("monster.turtle.desc", "안개 낀 아침 늪에서 천천히 떠오르는 오래된 거북이에요. 등에 이끼가 두껍게 자랐고, 곁에 있으면 모두의 마음이 느긋해져요. 살 연못이 있어야 따라와요.");
                case "deer": return Hud.Text("monster.deer.desc", "맑은 날 밤 샘가에만 나타나는 드문 사슴이에요. 뿔 끝에서 반딧불이 빛나고, 하프 소리를 들으면 가까이 다가와요.");
                case "wolf": return Hud.Text("monster.wolf.desc", "안개 낀 저녁과 밤에 동굴 깊은 곳을 지키는 늑대예요. 의심이 많아 든든한 꿀곰이 곁에 있어야 겨우 마음을 열어요.");
                case "boar": return Hud.Text("monster.boar.desc", "서식지를 들쑤시고 다니는 성난 멧돼지예요. 눈에 띄면 곧장 달려들지만, 실컷 싸우고 지치면 묵직한 북소리에 화가 풀려요.");
                case "snake": return Hud.Text("monster.snake.desc", "늪과 동굴 바위틈에 숨어 사는 가시뱀이에요. 빠르고 날카롭게 물지만, 지쳤을 때 피리 가락을 들려주면 조용히 똬리를 틀어요.");
                default:
                    var spec = id != null ? MonsterCatalog.Get(id) : null;
                    return spec != null ? Hud.Text(spec.DescriptionKey, "") : "";
            }
        }

        /// <summary>동료 능력 설명.</summary>
        public static string AbilityText(string id)
        {
            switch (id)
            {
                case "mouse": return Hud.Text("monster.mouse.ability", "능력 없음");
                case "fox": return Hud.Text("monster.fox.ability", "숨은 라비의 덤불이 멀리서도 흔들려 보여요");
                case "bird": return Hud.Text("monster.bird.ability", "서식지에서 분 가락이 더 멀리 닿아요");
                case "bear": return Hud.Text("monster.bear.ability", "든든해서 그림자늑대가 믿고 나와요");
                case "toad": return Hud.Text("monster.toad.ability", "늪에서 경계가 절반만 올라요");
                case "bat": return Hud.Text("monster.bat.ability", "숨은 라비의 덤불이 멀리서도 흔들려 보여요");
                case "turtle": return Hud.Text("monster.turtle.ability", "모든 경계가 천천히 올라요");
                case "deer": return Hud.Text("monster.deer.ability", "저녁과 밤에 경계가 덜 올라요");
                case "wolf": return Hud.Text("monster.wolf.ability", "능력 없음, 대신 힘이 세요");
                case "boar": return Hud.Text("monster.boar.ability", "사나운 라비: 힘과 체력이 높아요");
                case "snake": return Hud.Text("monster.snake.ability", "사나운 라비: 빠르고 힘이 세요");
                default:
                    var spec = id != null ? MonsterCatalog.Get(id) : null;
                    return spec != null ? Hud.Text(spec.AbilityKey, "") : "";
            }
        }

        public static string HabitatName(HabitatId h)
        {
            switch (h)
            {
                case HabitatId.Glade: return Hud.Text("habitat.glade.name", "숲속 빈터");
                case HabitatId.Spring: return Hud.Text("habitat.spring.name", "샘가");
                case HabitatId.Swamp: return Hud.Text("habitat.swamp.name", "늪");
                default: return Hud.Text("habitat.cave.name", "동굴 입구");
            }
        }

        public static string HabitatDesc(HabitatId h)
        {
            switch (h)
            {
                case HabitatId.Glade: return Hud.Text("habitat.glade.desc", "덤불과 들꽃이 있는 밝은 풀밭");
                case HabitatId.Spring: return Hud.Text("habitat.spring.desc", "맑은 샘과 바위가 있는 조용한 곳");
                case HabitatId.Swamp: return Hud.Text("habitat.swamp.desc", "갈대와 진흙, 비 오는 날 시끌벅적");
                default: return Hud.Text("habitat.cave.desc", "바위 사이 어두운 입구");
            }
        }

        public static string TimeName(TimeSlot t)
        {
            switch (t)
            {
                case TimeSlot.Morning: return Hud.Text("time.morning", "아침");
                case TimeSlot.Day: return Hud.Text("time.day", "낮");
                case TimeSlot.Evening: return Hud.Text("time.evening", "저녁");
                default: return Hud.Text("time.night", "밤");
            }
        }

        public static string WeatherName(Weather w)
        {
            switch (w)
            {
                case Weather.Sun: return Hud.Text("weather.sun", "맑음");
                case Weather.Rain: return Hud.Text("weather.rain", "비");
                default: return Hud.Text("weather.fog", "안개");
            }
        }

        public static string InstrumentName(Instrument i)
        {
            switch (i)
            {
                case Instrument.Flute: return Hud.Text("instrument.flute", "피리");
                case Instrument.Drum: return Hud.Text("instrument.drum", "북");
                default: return Hud.Text("instrument.harp", "하프");
            }
        }

        public static string MoodName(Mood m)
        {
            switch (m)
            {
                case Mood.Anxious: return Hud.Text("mood.anxious", "불안해해요");
                case Mood.Curious: return Hud.Text("mood.curious", "궁금해해요");
                default: return Hud.Text("mood.angry", "화가 났어요");
            }
        }

        public static string MoodHow(Mood m)
        {
            switch (m)
            {
                case Mood.Anxious: return Hud.Text("mood.anxious.how", "낮고 느린 자장가");
                case Mood.Curious: return Hud.Text("mood.curious.how", "높고 통통 튀는 가락");
                default: return Hud.Text("mood.angry.how", "세게 두드리는 가락");
            }
        }

        public static string MaterialName(CraftMaterial m)
        {
            switch (m)
            {
                case CraftMaterial.Wood: return Hud.Text("material.wood", "나무");
                case CraftMaterial.Reed: return Hud.Text("material.reed", "갈대");
                case CraftMaterial.Stone: return Hud.Text("material.stone", "돌");
                case CraftMaterial.Moss: return Hud.Text("material.moss", "이끼");
                case CraftMaterial.Down: return Hud.Text("material.down", "솜털");
                case CraftMaterial.Scale: return Hud.Text("material.scale", "비늘");
                case CraftMaterial.SongCrystal: return Hud.Text("material.songcrystal", "노래 결정");
                default: return Hud.Text("material.fang", "송곳니");
            }
        }

        public static string AreaName(RanchArea a)
        {
            switch (a)
            {
                case RanchArea.Water: return Hud.Text("area.water", "물");
                case RanchArea.Shade: return Hud.Text("area.shade", "그늘");
                case RanchArea.Flowers: return Hud.Text("area.flowers", "꽃밭");
                case RanchArea.Rocks: return Hud.Text("area.rocks", "바위");
                case RanchArea.Light: return Hud.Text("area.light", "등불");
                default: return Hud.Text("area.hay", "건초");
            }
        }

        /// <summary>"아침이나 낮", "비나 안개"처럼 여럿 가운데 하나로 잇는다. 한국어 조사(이나/나)는 앞말 받침에 맞춘다.</summary>
        public static string JoinOr(string[] parts)
        {
            return KoreanParticles.Resolve(string.Join(Hud.Text("common.or", "(이)나 "), parts));
        }

        public static string Times(TimeSlot[] ts)
        {
            var parts = new string[ts.Length];
            for (int i = 0; i < ts.Length; i++) parts[i] = TimeName(ts[i]);
            return JoinOr(parts);
        }

        public static string Weathers(Weather[] ws)
        {
            var parts = new string[ws.Length];
            for (int i = 0; i < ws.Length; i++) parts[i] = WeatherName(ws[i]);
            return JoinOr(parts);
        }
    }
}
