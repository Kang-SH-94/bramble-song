// 역할: 시험용 화면(노래 테스트·공연 테스트)의 하트·최근 목록을 이 PC에 기억한다. 놀이 저장 파일은 건드리지 않는다.
// 붙이는 곳: 없음. SongTestScreen·BandTestScreen이 부른다. 출시 빌드에는 빠진다.
#if UNITY_EDITOR || LABI_TESTER
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace BrambleSong.UI
{
    internal static class TestMarks
    {
        private const int KeepRecent = 8;

        public static void Load(string key, List<string> list)
        {
            list.Clear();
            string saved = PlayerPrefs.GetString(key, "");
            if (!string.IsNullOrEmpty(saved)) list.AddRange(saved.Split(','));
        }

        public static void Save(string key, List<string> list) { PlayerPrefs.SetString(key, string.Join(",", list)); }

        public static void Load(string key, List<int> list)
        {
            var texts = new List<string>();
            Load(key, texts);
            list.Clear();
            int v;
            foreach (var t in texts) if (int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) list.Add(v);
        }

        public static void Save(string key, List<int> list)
        {
            var texts = new List<string>();
            foreach (int v in list) texts.Add(v.ToString(CultureInfo.InvariantCulture));
            Save(key, texts);
        }

        /// <summary>맨 앞에 넣고 오래된 것은 버린다.</summary>
        public static void AddRecent(List<string> list, string id)
        {
            list.Remove(id);
            list.Insert(0, id);
            if (list.Count > KeepRecent) list.RemoveRange(KeepRecent, list.Count - KeepRecent);
        }
    }
}
#endif
