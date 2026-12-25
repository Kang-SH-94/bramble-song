// 역할: 한 곡의 노래 언어 버전(폭풍 추격: 한국어·일본어·중국어·영어)을 언제 열고 무엇을 트는지 정하는 표와 규칙.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 무대 창(StagePanel)·공연(BandConcert)·목장 합주(RanchJam)가 부른다. EditMode 테스트 BandSongVersionTests.
// 왜: 노래마다 한 언어가 원칙이지만 폭풍 추격은 네 언어가 모두 좋아 다 넣기로 했다(사용자 결정).
//     곡이 처음 열리면 게임 언어와 같은 버전 하나만 나오고, 나중에 특별 이벤트에 성공하면 나머지가 한꺼번에 열린다(OpenAll).
// 방식: 버전마다 BandSongId를 따로 준다. 노트·기록·순위표·소리 키가 모두 이 번호로 나뉘므로 섞일 일이 없다.
//     저장의 고른 곡(SaveData.BandSong)과 곡 목록(BandSongBook.Order)에는 바탕 곡 번호만 쓰고, 틀 때 Ensure가 버전으로 바꾼다.
using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    /// <summary>언어 버전 하나.</summary>
    public struct BandSongVersion
    {
        public BandSongId Base, Id;
        public Language Language;
        public BandSongVersion(BandSongId song, BandSongId id, Language language) { Base = song; Id = id; Language = language; }
    }

    /// <summary>곡 하나의 버전 상태. 저장 칸(SaveData.BandSongVersions).</summary>
    [Serializable]
    public sealed class BandSongVersionState
    {
        /// <summary>바탕 곡(BandSongId 숫자).</summary>
        public int Song;
        /// <summary>고른 버전(BandSongId 숫자).</summary>
        public int Picked;
        /// <summary>열린 버전들(BandSongId 숫자), 열린 순서대로.</summary>
        public List<int> Opened = new List<int>();
        /// <summary>특별 이벤트로 모든 버전을 열었는지(OpenAll). 켜지면 Opened를 보지 않는다.</summary>
        public bool AllOpen;
    }

    public static class BandSongVersions
    {
        /// <summary>버전 표. 같은 바탕 곡 안에서는 이 순서대로 고르는 칸에 놓인다.</summary>
        [NoAutoStaticsCleanup] // 바뀌지 않는 표
        public static readonly BandSongVersion[] Table =
        {
            new BandSongVersion(BandSongId.StormChase, BandSongId.StormChaseKorean, Language.Korean),
            new BandSongVersion(BandSongId.StormChase, BandSongId.StormChaseJapanese, Language.Japanese),
            new BandSongVersion(BandSongId.StormChase, BandSongId.StormChaseChinese, Language.ChineseSimplified),
            new BandSongVersion(BandSongId.StormChase, BandSongId.StormChaseEnglish, Language.English),
        };

        [NoAutoStaticsCleanup] // 한 번 만들면 바뀌지 않는 목록
        private static List<BandSongVersion> ready;

        /// <summary>녹음과 악보가 들어온 버전만. 아직 파일이 없는 언어는 여기 없어서 화면에도 나오지 않는다.</summary>
        public static IList<BandSongVersion> Ready
        {
            get
            {
                if (ready == null)
                {
                    ready = new List<BandSongVersion>();
                    foreach (var v in Table) if (BandScoreBook.Get(v.Id) != null) ready.Add(v);
                }
                return ready;
            }
        }

        /// <summary>버전이면 그 바탕 곡, 아니면 그대로.</summary>
        public static BandSongId BaseOf(BandSongId song)
        {
            for (int i = 0; i < Table.Length; i++) if (Table[i].Id == song) return Table[i].Base;
            return song;
        }

        /// <summary>버전의 언어. 버전이 아니면 null.</summary>
        public static Language? LanguageOf(BandSongId song)
        {
            for (int i = 0; i < Table.Length; i++) if (Table[i].Id == song) return Table[i].Language;
            return null;
        }

        public static BandSongVersionState Find(SaveData save, BandSongId song)
        {
            if (save.BandSongVersions == null) return null;
            for (int i = 0; i < save.BandSongVersions.Count; i++)
                if (save.BandSongVersions[i] != null && save.BandSongVersions[i].Song == (int)song) return save.BandSongVersions[i];
            return null;
        }

        /// <summary>이 버전이 열렸는지(바탕 곡이 열렸는지는 BandSongBook.IsUnlocked가 따로 본다).</summary>
        public static bool IsOpen(SaveData save, BandSongId version)
        {
            var st = Find(save, BaseOf(version));
            return st != null && IsOpen(st, (int)version);
        }

        private static bool IsOpen(BandSongVersionState st, int version)
        {
            return st.AllOpen || (st.Opened != null && st.Opened.Contains(version));
        }

        /// <summary>실제로 틀 곡. 버전이 있는 곡이면 고른 버전을, 처음이면 게임 언어 버전을 열어서 돌려준다. 버전이 없는 곡은 그대로.</summary>
        public static BandSongId Ensure(SaveData save, BandSongId song, Language language)
        {
            return Ensure(save, song, language, BandSongBook.IsUnlocked(save, BaseOf(song)), Ready);
        }

        /// <summary>
        /// baseOpen이 false면(목장 합주가 잠긴 곡 조각을 들려줄 때) 저장에 아무것도 적지 않는다.
        /// 한 번 정한 첫 버전은 게임 언어를 바꿔도 그대로다. 저장에 적힌 버전의 파일이 없으면 열린 다른 버전을, 그것도 없으면 새로 고른다.
        /// </summary>
        public static BandSongId Ensure(SaveData save, BandSongId song, Language language, bool baseOpen, IList<BandSongVersion> have)
        {
            var root = BaseOf(song);
            if (!HasAny(root, have)) return root;
            var st = Find(save, root);
            if (st != null && st.Opened != null)
            {
                if (song != root && Has(song, have) && IsOpen(st, (int)song)) return song; // 버전을 콕 집어 부름
                if (Has((BandSongId)st.Picked, have) && IsOpen(st, st.Picked)) return (BandSongId)st.Picked;
                for (int i = 0; i < st.Opened.Count; i++)
                    if (Has((BandSongId)st.Opened[i], have)) return (BandSongId)st.Opened[i];
            }
            var first = First(root, language, have);
            if (!baseOpen) return first;
            if (st == null) st = Add(save, root);
            if (st.Opened == null) st.Opened = new List<int>();
            st.Opened.Add((int)first);
            st.Picked = (int)first;
            return first;
        }

        /// <summary>
        /// 나머지 언어 버전을 한꺼번에 연다. 특별 이벤트에 성공했을 때 이 함수 하나만 부르면 된다(알림과 저장은 부른 쪽에서).
        /// 새로 열렸으면 true. 곡이 잠겨 있거나, 버전이 없는 곡이거나, 이미 다 열었으면 false.
        /// 버전 번호를 하나씩 적지 않고 "다 열림"으로 남긴다: 나중에 언어가 더해져도 이벤트를 다시 하지 않고 바로 고를 수 있다.
        /// </summary>
        public static bool OpenAll(SaveData save, BandSongId song, Language language)
        {
            return OpenAll(save, song, language, BandSongBook.IsUnlocked(save, BaseOf(song)), Ready);
        }

        public static bool OpenAll(SaveData save, BandSongId song, Language language, bool baseOpen, IList<BandSongVersion> have)
        {
            var root = BaseOf(song);
            if (!baseOpen || !HasAny(root, have)) return false;
            Ensure(save, root, language, true, have); // 곡을 아직 한 번도 안 골랐어도 처음 버전이 정해지게
            var st = Find(save, root);
            if (st.AllOpen) return false;
            st.AllOpen = true;
            return true;
        }

        /// <summary>버전을 고른다. 열리지 않은 버전이면 바꾸지 않고 false.</summary>
        public static bool Pick(SaveData save, BandSongId version)
        {
            if (!IsOpen(save, version)) return false;
            Find(save, BaseOf(version)).Picked = (int)version;
            return true;
        }

        /// <summary>
        /// 무대 창 "노래 언어" 칸에 보일 버전들을 담는다. 둘 이상 열리기 전에는 비운다:
        /// 곡이 처음 열렸을 때 고르는 화면이 끼어들지 않고 바로 공연하게 한다(사용자 결정).
        /// </summary>
        public static void Choices(SaveData save, BandSongId song, IList<BandSongVersion> have, List<BandSongId> result)
        {
            result.Clear();
            var root = BaseOf(song);
            int open = 0;
            for (int i = 0; i < have.Count; i++)
            {
                if (have[i].Base != root) continue;
                result.Add(have[i].Id);
                if (IsOpen(save, have[i].Id)) open++;
            }
            if (open < 2) result.Clear();
        }

#if UNITY_EDITOR || LABI_TESTER
        /// <summary>시험용 저장(공연 테스트 메뉴)에서 모든 버전을 연다. 안 그러면 테스트에서 고른 버전이 잠겨 시작되지 않는다.</summary>
        public static void OpenAllForTest(SaveData save)
        {
            foreach (var v in Ready) OpenAll(save, v.Base, v.Language, true, Ready);
        }
#endif

        private static BandSongVersionState Add(SaveData save, BandSongId root)
        {
            if (save.BandSongVersions == null) save.BandSongVersions = new List<BandSongVersionState>();
            var st = new BandSongVersionState { Song = (int)root };
            save.BandSongVersions.Add(st);
            return st;
        }

        /// <summary>이 언어로 부르는 버전. 그 언어 파일이 없으면 표의 맨 앞 버전, 파일이 하나도 없으면 바탕 곡. 저장은 건드리지 않는다.</summary>
        public static BandSongId ForLanguage(BandSongId song, Language language, IList<BandSongVersion> have)
        {
            var root = BaseOf(song);
            return HasAny(root, have) ? First(root, language, have) : root;
        }

        /// <summary>처음 나올 버전: 게임 언어와 같은 것, 없으면 표의 맨 앞(한국어).</summary>
        private static BandSongId First(BandSongId root, Language language, IList<BandSongVersion> have)
        {
            BandSongId? first = null;
            for (int i = 0; i < have.Count; i++)
            {
                if (have[i].Base != root) continue;
                if (have[i].Language == language) return have[i].Id;
                if (!first.HasValue) first = have[i].Id;
            }
            return first.Value;
        }

        private static bool Has(BandSongId version, IList<BandSongVersion> have)
        {
            for (int i = 0; i < have.Count; i++) if (have[i].Id == version) return true;
            return false;
        }

        private static bool HasAny(BandSongId root, IList<BandSongVersion> have)
        {
            for (int i = 0; i < have.Count; i++) if (have[i].Base == root) return true;
            return false;
        }
    }
}
