// 역할: 이야기 장면을 띄우는 곳 한 군데. 새로 시작할 때의 도입(전체 화면 그림 장면)과, 전설의 라비와 친구가 된 뒤 마을에 오면 엔딩.
// 붙이는 곳: 없음 (정적 함수). TitleScreen이 ShowIntro를, VillageScreen이 매 프레임 TryShowEnding을 부른다.
// 왜 마을에서 엔딩: 덤불노래새는 서식지에서 친해지는데, 그 자리 결과창·달래기 창과 겹치지 않게 하고
//     "노래가 마을 위로 퍼진다"는 장면에 맞게 마을로 돌아왔을 때 보인다.
using BrambleSong.Logic;
using BrambleSong.UI;

namespace BrambleSong.Story
{
    public static class StoryDirector
    {
        public static void ShowIntro()
        {
            if (UiRoot.Instance == null) return;
            // 전체 화면 그림 장면(StoryFilmScreen). 스위치를 끄거나 그림을 못 읽으면 예전 글 창으로 보인다.
            if (StoryFilmRules.Enabled)
            {
                var film = new StoryFilmScreen();
                if (film.Ready)
                {
                    UiRoot.Instance.Push(film);
                    return;
                }
            }
            UiRoot.Instance.Push(new StoryScreen(StoryRules.IntroPages, "story.begin"));
        }

        /// <summary>
        /// 엔딩을 볼 때면 띄우고 true. 다른 창(메뉴·튜토리얼 카드)이 떠 있으면 기다린다.
        /// 띄우는 순간 "봤음"을 저장한다: Esc로 건너뛰어도 다시 뜨지 않게. (EndingDue가 매 프레임 도감을 훑지만
        /// 도감은 수십 줄이고 할당이 없어서 괜찮다. 본 뒤에는 첫 비교에서 끝난다.)
        /// </summary>
        public static bool TryShowEnding(GameRoot root)
        {
            if (root == null || UiRoot.Instance == null || UiRoot.Instance.Top != null) return false;
            var save = root.Save;
            if (!StoryRules.EndingDue(save)) return false;
            save.StoryEndingSeen = true;
            root.StoreSave();
            UiRoot.Instance.Push(new StoryScreen(StoryRules.EndingPages(save), "story.continue"));
            return true;
        }

        /// <summary>
        /// "별보다 크게" 마지막 장면을 띄운다. 처음 보는 것이면 시작하는 순간 곡을 열고 저장한다(건너뛰거나 도중에 꺼도 열려 있게).
        /// 볼 수 있는 때(무대 저녁이거나 이미 본 뒤)가 아니면 아무것도 안 한다. 처음 열렸으면 opened가 true(알림을 띄울 때).
        /// </summary>
        public static bool ShowNaraeFilm(GameRoot root, TimeSlot time, out bool opened)
        {
            opened = false;
            if (root == null || UiRoot.Instance == null) return false;
            if (NaraeSongRules.SceneReady(root.Save, time)) opened = NaraeSongRules.SceneShown(root.Save);
            if (opened) root.StoreSave();
            if (opened) PlayJournal.Write("나래", "마지막 장면, 곡 열림");
            return PushNaraeFilm(root.Save, opened);
        }

        /// <summary>이미 본 장면을 다시 띄운다(이야기 수첩, 마을의 나래). 아직 안 봤으면 아무것도 안 한다.</summary>
        public static bool ReplayNaraeFilm(SaveData save) { return PushNaraeFilm(save, false); }

        private static bool PushNaraeFilm(SaveData save, bool firstTime)
        {
            if (UiRoot.Instance == null || !NaraeSongRules.SongOpen(save)) return false;
            UiRoot.Instance.Push(new NaraeFilmScreen(firstTime));
            return true;
        }

        /// <summary>끝난 이야기의 마지막 장면을 수첩에서 다시 본다.</summary>
        public static bool Replay(SaveData save, string questId)
        {
            if (questId != "letter") return ReplayNaraeFilm(save);
            if (UiRoot.Instance == null || !UnsentLetterRules.SongOpen(save)) return false;
            UiRoot.Instance.Push(new LetterFilmScreen(false));
            return true;
        }

        /// <summary>개발용(마을 F6): 저장을 바꾸지 않고 엔딩 장면만 띄운다.</summary>
        public static void ShowEndingPreview(SaveData save)
        {
            if (UiRoot.Instance == null || UiRoot.Instance.Top != null) return;
            UiRoot.Instance.Push(new StoryScreen(StoryRules.EndingPages(save), "story.continue"));
        }
    }
}
