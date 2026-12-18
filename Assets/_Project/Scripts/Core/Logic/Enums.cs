// 역할: 게임 전체에서 쓰는 종류 값(악기, 기분, 시간대, 날씨, 서식지, 능력).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드).
// 저장 파일과 Inspector에 들어가므로 숫자를 직접 적고, 새 값은 끝에만 추가한다 (작업 규칙 9번).
namespace BrambleSong.Logic
{
    public enum Instrument { Flute = 0, Drum = 1, Harp = 2 }

    public enum Mood { Anxious = 0, Curious = 1, Angry = 2 }

    public enum TimeSlot { Morning = 0, Day = 1, Evening = 2, Night = 3 }

    public enum Weather { Sun = 0, Rain = 1, Fog = 2 }

    public enum HabitatId { Glade = 0, Spring = 1, Swamp = 2, Cave = 3 }

    public enum CompanionAbility
    {
        None = 0,
        Clue = 1,   // 숨은 괴물의 덤불이 멀리서도 흔들려 보인다
        Slow = 2,   // 쓰지 않음: 판정 폭은 동료·건물로 바꾸지 않는다(사용자 12-19). 저장 번호라 지우지 않고 비워 둔다.
        Swamp = 3,  // 늪에서 경계가 절반만 오른다
        Calm = 4,   // 모든 경계가 덜 오른다
        // 아래는 31종으로 늘리며 더한 능력. 저장·씬 값이라 끝에만 더하고 숫자를 직접 적는다.
        Forage = 5,   // 재료를 주울 때 하나 더
        Moss = 6,     // 서식지를 나올 때 이끼 1
        Glow = 7,     // 저녁·밤에 경계가 덜 오른다
        Dig = 8,      // 서식지를 나올 때 돌 1
        Bloom = 9,    // 경계가 빨리 가라앉는다
        Wade = 10,    // 물에 막힌 자리를 건넌다 (서식지 놀이 쪽 규칙)
        Shield = 11,  // 사나운 괴물에게 받는 피해 절반
        RainCalm = 12, // 비 오는 날 경계가 덜 오른다
        Retry = 13,   // 방문마다 한 번, 달래기에 실패해도 괴물이 달아나지 않는다
        Scout = 14,   // 지도에서 지금 드문 괴물이 숨은 서식지가 보인다
        Warmth = 15,  // 달래기를 편안함이 조금 찬 채로 시작
        Push = 16,    // 바위에 막힌 자리를 민다 (서식지 놀이 쪽 규칙)
        Coins = 17,   // 달래기에 성공하면 멜 +1
        Harmony = 18, // 어울림 콤보가 더 빨리 찬다
        Tire = 19,    // 사나운 괴물이 더 빨리 지친다
        Ward = 20,    // 사나운 괴물이 덜 나온다
        Chorus = 21,  // 달래기 편안함이 더 많이 오른다
        Reach = 22,   // 서식지에서 분 가락이 더 멀리 닿는다(바람참새). 높은 둥지도 연다.
    }

    /// <summary>목장 안의 구역. 목장 레벨이 오르면 열린다. 괴물마다 좋아하는 구역이 있다.</summary>
    public enum RanchArea { None = 0, Water = 1, Shade = 2, Flowers = 3, Rocks = 4, Light = 5, Hay = 6 }

    /// <summary>
    /// 건물 재료. 앞 다섯은 서식지에서 모으고, 뒤 셋(솜털·비늘·노래 결정)은 목장 라비만 만든다(RanchProduceRules).
    /// 저장 번호라 끝에만 더한다.
    /// </summary>
    public enum CraftMaterial { Wood = 0, Reed = 1, Stone = 2, Moss = 3, Fang = 4, Down = 5, Scale = 6, SongCrystal = 7 }

    /// <summary>재료 개수와 묶음. 화면·배열이 "송곳니까지" 같은 끝 값을 따로 적지 않게 한곳에 둔다.</summary>
    public static class CraftMaterials
    {
        /// <summary>재료 종류 수(배열 크기).</summary>
        public const int Count = (int)CraftMaterial.SongCrystal + 1;

        /// <summary>목장 라비만 만드는 재료(서식지 덤불·자리에서는 안 나온다).</summary>
        public static bool IsRanchOnly(CraftMaterial m)
        {
            return m == CraftMaterial.Down || m == CraftMaterial.Scale || m == CraftMaterial.SongCrystal;
        }
    }

    /// <summary>마을 건물. 레벨 0은 아직 안 지은 것.</summary>
    public enum BuildingId { Ranch = 0, Workshop = 1, Nursery = 2, Pantry = 3, TrainingYard = 4, Lookout = 5, Stage = 6 }
}
