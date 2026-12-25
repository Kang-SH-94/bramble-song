// 역할: "부치지 못한 편지"의 대사 차례표. 장면(LetterScene)마다 줄의 순서, 누가 말하는지, 뒤에 깔 그림, 배경음악 크기를 적는다. 글은 번역표(letter.*)에 있다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). LetterScreen이 차례대로 보여 준다.
// 왜 표로 두나: 대사 순서만 바꿀 때 화면 코드를 건드리지 않게. 확정된 "해 보기" 페이지(사용자 12-23)와 같은 순서다.
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    /// <summary>그림(Resources/LetterStory). None이면 마을이 그대로 보인다.</summary>
    public enum LetterPicture { None = 0, Envelope = 1, Window = 2, Night = 3, Drawer = 4, Box = 5, Memory = 6, Worry = 7, Resolve = 8, Face = 9, Write = 10, Hill = 11, Season = 12, Bench = 13, Blossom = 14 }

    /// <summary>대사 한 줄.</summary>
    public struct LetterBeat
    {
        public string Key;
        public LetterPicture Picture;
        /// <summary>소소가 말하는 줄. 아니면 지문(이름표 없음).</summary>
        public bool Soso;
        /// <summary>목동이 고르는 행동(단추로 보인다). 말이 아니라 누를 일이다.</summary>
        public bool Action;
        /// <summary>소소 발치에 떨어진 봉투를 함께 보이는 줄.</summary>
        public bool Dropped;
        /// <summary>이 줄부터의 배경음악 크기(0~1).</summary>
        public float Music;
    }

    public static class LetterScript
    {
        public static string PicturePath(LetterPicture p) { return "LetterStory/" + p.ToString().ToLowerInvariant(); }

        [NoAutoStaticsCleanup] // 바뀌지 않는 표
        private static readonly LetterBeat[][] scenes = Build();

        public static LetterBeat[] Of(LetterScene scene) { return scenes[(int)scene]; }

        private static LetterBeat Say(string key, float music, LetterPicture p = LetterPicture.None) { return new LetterBeat { Key = "letter." + key, Soso = true, Music = music, Picture = p }; }
        private static LetterBeat Tell(string key, float music, LetterPicture p = LetterPicture.None) { return new LetterBeat { Key = "letter." + key, Music = music, Picture = p }; }

        private static LetterBeat Dropped(LetterBeat beat) { beat.Dropped = true; return beat; }

        private static LetterBeat[][] Build()
        {
            const LetterPicture env = LetterPicture.Envelope, win = LetterPicture.Window;
            var s = new LetterBeat[(int)LetterScene.Blossom + 1][];
            s[(int)LetterScene.None] = new LetterBeat[0];
            // 첫째 날: 편지 나누기를 돕다가 봉투가 떨어진다. 소소는 들켜서 둘러댄다.
            s[(int)LetterScene.Plaza] = new[]
            {
                Say("plaza.0", 1f), Say("plaza.1", 1f), Dropped(Tell("plaza.2", 1f)), Dropped(Say("plaza.3", 0.4f)),
                Tell("plaza.4", 0.4f, env), Say("plaza.5", 0.4f, env), Say("plaza.6", 0.4f, env),
                Tell("plaza.7", 0.4f), Say("plaza.8", 0.4f), Say("plaza.9", 0.7f),
            };
            s[(int)LetterScene.Stop] = new[] { Say("stop.0", 0.25f), Say("stop.1", 0.25f), Say("stop.2", 0.25f) };
            s[(int)LetterScene.Timetable] = new[]
            {
                Tell("time.0", 0.25f), Say("time.1", 0.25f), Say("time.2", 0.25f), Say("time.3", 0.25f), Tell("time.4", 0.25f), Say("time.5", 0.4f), Say("time.6", 0.6f),
            };
            // 둘째 날: 볕에 바랜 봉투 → 창가 자리.
            s[(int)LetterScene.Sunny] = new[] { Tell("sunny.0", 0.7f, env), Say("sunny.1", 0.7f), Tell("sunny.2", 0.7f) };
            s[(int)LetterScene.Window] = new[] { Say("window.0", 0.2f, win), Say("window.1", 0.2f, win), Say("window.2", 0.2f, win) };
            s[(int)LetterScene.Chair] = new[] { Tell("chair.0", 0.2f, win) };
            s[(int)LetterScene.Night] = new[] { Tell("night.0", 0f, LetterPicture.Night), Tell("night.1", 0f, LetterPicture.Drawer) };
            // 셋째 날 저녁: 목동이 눈치챈 까닭을 되짚고 나서 봉투를 건넨다. 뒤이어 고백과 노래(LetterFilmScreen)가 이어진다.
            s[(int)LetterScene.Handover] = new[]
            {
                Say("eve.0", 0.15f), Say("eve.1", 0.15f), Tell("eve.2", 0f), Tell("eve.3", 0f),
                new LetterBeat { Key = "letter.eve.give", Action = true },
                Tell("eve.4", 0f), Say("eve.5", 0f, LetterPicture.Box), Tell("eve.6", 0f, LetterPicture.Memory),
            };
            s[(int)LetterScene.Blossom] = new[] { Tell("blossom.0", 0.4f, LetterPicture.Blossom) };
            return s;
        }
    }
}
