// 역할: 음악 플레이어의 규칙. 들을 수 있는 노래(열린 곡·열린 언어 버전), 재생 목록 고치기, 다음·이전 곡 고르기(순서대로·섞기·한 곡 반복), 쉬는 때.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). MusicPlayer(소리)·MusicPlayerHud(위쪽 작은 칸)·MusicPlayerScreen(목록 창)이 부른다. EditMode 테스트 MusicPlayerTests.
// 왜: 노래가 공연할 때만 들려 아깝다(사용자 요청). 연 노래를 돌아다니며 듣고, 새 노래를 여는 보람도 커진다.
// 저장에는 BandSongId 숫자를 적는다. 언어 버전이 있는 곡은 버전 번호를 적어 한 목록에 여러 언어를 함께 둘 수 있다.
using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    /// <summary>다음 곡을 고르는 방식. 저장에 숫자로 들어가므로 끝에만 더한다.</summary>
    public enum PlayerMode { InOrder = 0, Shuffle = 1, RepeatOne = 2 }

    /// <summary>위쪽 칸의 모습. 저장에 숫자로 들어가므로 끝에만 더한다.</summary>
    public enum PlayerView { Small = 0, Open = 1, Hidden = 2 }

    /// <summary>플레이어가 저절로 쉬는 까닭이 되는 지금 상태.</summary>
    public struct PlayerScene
    {
        /// <summary>테이밍·공연·보스전·미리 듣기처럼 그 소리만 들려야 하는 때(AudioService.InCalmFocus).</summary>
        public bool SoundFocus;
        /// <summary>이야기 장면(도입·엔딩)이 떠 있다.</summary>
        public bool Story;
        /// <summary>서식지에서 악기를 꺼내 들었다: 내 연주와 반주가 노래와 섞이면 안 된다.</summary>
        public bool InstrumentOut;
        /// <summary>사나운 라비가 알아챘다: 전투 음악이 위험을 알려야 한다.</summary>
        public bool Danger;
        /// <summary>타이틀 화면이다.</summary>
        public bool Title;
    }

    public static class MusicPlayerRules
    {
        /// <summary>기능 스위치(작업 규칙 9번). 끄면 위쪽 칸·목록 창·키가 모두 사라지고 배경음악만 나온다.</summary>
        [NoAutoStaticsCleanup] // 상수 스위치
        public static readonly bool Enabled = true;

        public const int ModeCount = 3;

        /// <summary>쉬었다가 다시 나오기까지 기다리는 시간(초). 끝난 놀이의 마지막 소리와 겹치지 않게.</summary>
        public const float ResumeDelay = 1.2f;

        public static bool ShouldRest(PlayerScene s) { return s.SoundFocus || s.Story || s.InstrumentOut || s.Danger || s.Title; }

        /// <summary>통째로 들을 소리가 있는 곡인지. 조합식 곡(달빛)은 공연 때 라비 편성으로만 만들어져 뺀다.</summary>
        public static bool HasSound(BandSongId id) { return BandScoreBook.Get(id) != null; }

        /// <summary>지금 틀 수 있는지. 언어 버전이 있는 곡의 바탕 번호는 틀지 않는다(어느 언어인지 모른다).</summary>
        public static bool IsPlayable(SaveData save, BandSongId id)
        {
            return HasSound(id) && !HasVersions(id) && BandSongBook.IsUnlocked(save, id);
        }

        private static bool HasVersions(BandSongId id)
        {
            var ready = BandSongVersions.Ready;
            for (int i = 0; i < ready.Count; i++) if (ready[i].Base == id) return true;
            return false;
        }

        /// <summary>가진 노래 전부(곡 목록 차례). 언어 버전은 열린 것만 하나씩 따로 담는다.</summary>
        public static void Library(SaveData save, Language language, List<BandSongId> result)
        {
            result.Clear();
            var ready = BandSongVersions.Ready;
            foreach (var id in BandSongBook.Order)
            {
                if (!HasSound(id) || !BandSongBook.IsUnlocked(save, id)) continue;
                if (!HasVersions(id)) { result.Add(id); continue; }
                BandSongVersions.Ensure(save, id, language); // 아직 한 번도 안 고른 곡이면 게임 언어 버전이 열린다
                for (int i = 0; i < ready.Count; i++)
                    if (ready[i].Base == id && BandSongVersions.IsOpen(save, ready[i].Id)) result.Add(ready[i].Id);
            }
        }

        /// <summary>아직 못 연 노래(잠긴 채로 보여 준다).</summary>
        public static void Locked(SaveData save, List<BandSongId> result)
        {
            result.Clear();
            foreach (var id in BandSongBook.Order)
                if (HasSound(id) && !BandSongBook.IsUnlocked(save, id)) result.Add(id);
        }

        /// <summary>곡 길이(초).</summary>
        public static double Seconds(BandSongId id)
        {
            var data = BandSongBook.Get(id);
            return data.Bars * BandSongBook.StepsPerBar * data.StepSeconds;
        }

        public static double TotalSeconds(IList<BandSongId> songs)
        {
            double sum = 0;
            for (int i = 0; i < songs.Count; i++) sum += Seconds(songs[i]);
            return sum;
        }

        // ---------- 재생 목록 ----------

        /// <summary>실제로 트는 차례. 목록이 비어 있으면 가진 노래를 모두 튼다(처음 켠 사람이 아무것도 안 짜도 바로 들리게).</summary>
        public static void Queue(SaveData save, Language language, List<BandSongId> result)
        {
            Playlist(save, result);
            if (result.Count == 0) Library(save, language, result);
        }

        /// <summary>내가 짠 목록. 지금 틀 수 없는 번호(다른 저장에서 온 값 등)는 건너뛴다.</summary>
        public static void Playlist(SaveData save, List<BandSongId> result)
        {
            result.Clear();
            for (int i = 0; i < save.PlayerSongs.Count; i++)
            {
                var id = (BandSongId)save.PlayerSongs[i];
                if (IsPlayable(save, id)) result.Add(id);
            }
        }

        public static bool InList(SaveData save, BandSongId id) { return save.PlayerSongs.Contains((int)id); }

        /// <summary>목록에 넣거나 뺀다(같은 곡은 한 번만). 넣었으면 true. 틀 수 없는 곡은 넣지 않는다.</summary>
        public static bool Toggle(SaveData save, BandSongId id)
        {
            if (save.PlayerSongs.Remove((int)id)) return false;
            if (!IsPlayable(save, id)) return false;
            save.PlayerSongs.Add((int)id);
            return true;
        }

        /// <summary>가진 노래를 모두 담는다. 이미 짠 차례는 그대로 두고 빠진 곡만 뒤에 붙인다.</summary>
        public static void AddAll(SaveData save, IList<BandSongId> library)
        {
            for (int i = 0; i < library.Count; i++)
                if (!InList(save, library[i])) save.PlayerSongs.Add((int)library[i]);
        }

        /// <summary>곡을 before 앞으로 옮긴다(null = 맨 뒤). 목록 창에서 끌어다 놓을 때. 차례가 바뀌었으면 true.</summary>
        public static bool MoveBefore(SaveData save, BandSongId id, BandSongId? before)
        {
            int from = save.PlayerSongs.IndexOf((int)id);
            if (from < 0 || before == id) return false;
            save.PlayerSongs.RemoveAt(from);
            int to = before.HasValue ? save.PlayerSongs.IndexOf((int)before.Value) : save.PlayerSongs.Count;
            if (to < 0) to = save.PlayerSongs.Count;
            save.PlayerSongs.Insert(to, (int)id);
            return to != from;
        }

        public static PlayerMode ModeOf(SaveData save)
        {
            return save.PlayerMode >= 0 && save.PlayerMode < ModeCount ? (PlayerMode)save.PlayerMode : PlayerMode.InOrder;
        }

        public static PlayerMode NextMode(PlayerMode mode) { return (PlayerMode)(((int)mode + 1) % ModeCount); }
    }

    /// <summary>
    /// 다음·이전 곡 고르기. 섞기는 카드 섞듯 한 바퀴 차례를 정해 두고 돈다: 매번 주사위를 굴리면 방금 들은 곡이 또 나온다.
    /// 한 바퀴를 다 돌면 다시 섞고, 새 바퀴 첫 곡은 방금 들은 곡이 아니게 한다.
    /// </summary>
    public sealed class PlayerQueue
    {
        private readonly List<BandSongId> order = new List<BandSongId>();
        private readonly Func<int, int> random;

        /// <param name="random">0 이상 n 미만의 수를 주는 함수(테스트에서는 정해진 값을 준다).</param>
        public PlayerQueue(Func<int, int> random) { this.random = random; }

        /// <summary>다음에 틀 곡. ended = 곡이 끝나 저절로 넘어감(한 곡 반복은 이때만 같은 곡). 틀 곡이 없으면 null.</summary>
        public BandSongId? Next(IList<BandSongId> songs, BandSongId? now, PlayerMode mode, bool ended)
        {
            if (songs.Count == 0) return null;
            if (ended && mode == PlayerMode.RepeatOne && now.HasValue) return now;
            if (mode != PlayerMode.Shuffle) return songs[(IndexOf(songs, now) + 1) % songs.Count];
            Sync(songs, now);
            int at = IndexOf(order, now) + 1;
            if (at >= order.Count)
            {
                Mix(songs);
                if (order.Count > 1 && now.HasValue && order[0] == now.Value) Swap(0, 1 + random(order.Count - 1));
                at = 0;
            }
            return order[at];
        }

        /// <summary>앞 곡. 맨 앞이면 끝 곡으로 돈다.</summary>
        public BandSongId? Previous(IList<BandSongId> songs, BandSongId? now, PlayerMode mode)
        {
            if (songs.Count == 0) return null;
            IList<BandSongId> list = songs;
            if (mode == PlayerMode.Shuffle) { Sync(songs, now); list = order; }
            int at = IndexOf(list, now);
            return list[at <= 0 ? list.Count - 1 : at - 1];
        }

        // 섞은 차례가 지금 목록과 다른 곡들이면(처음, 목록을 고침) 다시 섞는다. 지금 듣는 곡이 맨 앞이라 나머지를 모두 듣게 된다.
        private void Sync(IList<BandSongId> songs, BandSongId? now)
        {
            bool same = order.Count == songs.Count;
            for (int i = 0; same && i < songs.Count; i++) same = order.Contains(songs[i]);
            if (same) return;
            Mix(songs);
            int at = IndexOf(order, now);
            if (at > 0) Swap(0, at);
        }

        private void Mix(IList<BandSongId> songs)
        {
            order.Clear();
            order.AddRange(songs);
            for (int i = order.Count - 1; i > 0; i--) Swap(i, random(i + 1));
        }

        private void Swap(int a, int b)
        {
            var keep = order[a];
            order[a] = order[b];
            order[b] = keep;
        }

        private static int IndexOf(IList<BandSongId> list, BandSongId? id)
        {
            if (id.HasValue) for (int i = 0; i < list.Count; i++) if (list[i] == id.Value) return i;
            return -1;
        }
    }
}
