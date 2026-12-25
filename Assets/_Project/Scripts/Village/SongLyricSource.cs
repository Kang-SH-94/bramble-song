// 역할: 가사 파일(Localization/Resources/SongLyrics.txt)을 처음 쓸 때 한 번 읽어 두고, 악보에 맞는 가사를 찾아 준다.
// 붙이는 곳: 없음 (정적 도구). 공연(BandConcert)과 미리 듣기(BandConcertPlayer)가 곡을 시작할 때 For를 부른다.
// 새 노래를 넣을 때: 가사 파일에 그 악보 Id로 덩어리를 더한다. 가사가 없는 곡은 넣지 않아도 된다(자막이 안 나온다).
using System.Collections.Generic;
using BrambleSong.Logic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BrambleSong.Village
{
    public static class SongLyricSource
    {
        private const string FileName = "SongLyrics";

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): ResetStatics가 Play마다 되돌린다
        private static Dictionary<string, SongLyrics> table;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { table = null; }

        /// <summary>그 악보의 가사, 없으면 null(연주곡이거나 가사가 없는 곡).</summary>
        public static SongLyrics For(BandScore score)
        {
            if (score == null) return null;
            if (table == null)
            {
                var asset = Resources.Load<TextAsset>(FileName);
                if (asset == null) Debug.LogError("가사 파일을 찾지 못함: Resources/" + FileName);
                table = asset != null ? SongLyrics.ParseAll(asset.text) : new Dictionary<string, SongLyrics>();
            }
            SongLyrics found;
            return table.TryGetValue(score.Id, out found) ? found : null;
        }
    }
}
