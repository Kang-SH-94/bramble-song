// 역할: 게임이 지원하는 언어 목록과 번역표 열 이름(언어 코드)을 잇는다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 옵션 저장 파일에 숫자로 들어가므로 새 언어는 끝에만 추가한다 (작업 규칙 9번).
namespace BrambleSong.Logic
{
    public enum Language
    {
        Korean = 0,
        English = 1,
        Japanese = 2,
        ChineseSimplified = 3,
    }

    public static class LanguageCodes
    {
        /// <summary>번역표 첫 줄(머리글)에 쓰는 열 이름 순서. Language 숫자와 같은 순서다.</summary>
        public static readonly string[] All = { "ko", "en", "ja", "zh" };

        /// <summary>번역이 비어 있을 때 대신 보여 줄 언어 (작업 규칙 6번: 번역이 없으면 영어로 채운다).</summary>
        public const Language Fallback = Language.English;

        public static string Code(Language language)
        {
            int i = (int)language;
            return i >= 0 && i < All.Length ? All[i] : All[(int)Fallback];
        }

        public static bool TryParse(string code, out Language language)
        {
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i] == code) { language = (Language)i; return true; }
            }
            language = Fallback;
            return false;
        }

        /// <summary>저장 파일에서 읽은 숫자가 지금 목록에 없는 값이면(옛 저장, 손상) 기본 언어로 바꾼다.</summary>
        public static Language Sanitize(int value)
        {
            return value >= 0 && value < All.Length ? (Language)value : Fallback;
        }
    }
}
