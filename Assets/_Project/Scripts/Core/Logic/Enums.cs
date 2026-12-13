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
        Slow = 2,   // 박자 판정 시간이 넉넉해진다
        Swamp = 3,  // 늪에서 경계가 절반만 오른다
        Calm = 4,   // 모든 경계가 덜 오른다
    }

    /// <summary>목장 안의 구역. 목장 레벨이 오르면 열린다. 괴물마다 좋아하는 구역이 있다.</summary>
    public enum RanchArea { None = 0, Water = 1, Shade = 2, Flowers = 3, Rocks = 4, Light = 5, Hay = 6 }

    /// <summary>서식지에서 모으는 건물 재료.</summary>
    public enum CraftMaterial { Wood = 0, Reed = 1, Stone = 2, Moss = 3, Fang = 4 }

    /// <summary>마을 건물. 레벨 0은 아직 안 지은 것.</summary>
    public enum BuildingId { Ranch = 0, Workshop = 1, Nursery = 2, Pantry = 3, TrainingYard = 4, Lookout = 5 }
}
