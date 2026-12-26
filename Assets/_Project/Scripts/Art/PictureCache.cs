// 역할: 카드에 쓰는 큰 그림(곡 그림 SongArt, 라비 수채 그림 RabiPoses)을 Resources의 .bytes에서 필요할 때 하나씩 읽어 둔다.
// 붙이는 곳: 없음 (정적 도구). 찾기 창(FinderScreen)과 무대 창(StagePanel)이 그릴 때 Get을 부르고, 창을 닫을 때 ReleaseAll을 부른다.
// 성능: 한 프레임에 한 장만 읽는다(한꺼번에 풀면 창을 여는 순간 멈칫한다). 정한 장수를 넘으면 가장 오래 안 쓴 것부터 지운다.
// 왜 .bytes인가: 그림 자산으로 두면 Unity가 .meta를 다시 써서 변경 목록에 뜬다(PortraitPngLoader와 같은 이유, 작업 규칙 4번).
using System.Collections.Generic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    public static class PictureCache
    {
        private const int Keep = 64; // 곡 23장 + 라비 카드 한 화면이 넉넉히 들어간다

        private sealed class Entry
        {
            public Texture2D Texture; // 파일이 없으면 null로 남겨 다시 찾지 않는다
            public int LastUsed;
        }

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>();
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int loadedFrame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            entries.Clear(); // 지난 Play의 텍스처는 Play가 끝나며 이미 지워졌다
            loadedFrame = -1;
        }

        /// <summary>그림. 아직 못 읽었거나 파일이 없으면 null(부르는 쪽은 빈 칸을 그린다).</summary>
        public static Texture2D Get(string path) { return Get(path, path, null); }

        /// <summary>루미(색 다른 라비) 털빛으로 바꾼 큰 그림. key는 부르는 쪽이 한 번 만들어 둔 이름이다(매 프레임 글을 합치지 않게).</summary>
        public static Texture2D GetLumi(string key, string path, string species) { return Get(key, path, species); }

        private static Texture2D Get(string key, string path, string lumi)
        {
            if (string.IsNullOrEmpty(key)) return null;
            Entry e;
            if (entries.TryGetValue(key, out e))
            {
                e.LastUsed = Time.frameCount;
                return e.Texture;
            }
            if (loadedFrame == Time.frameCount) return null; // 이번 프레임 몫은 썼다
            loadedFrame = Time.frameCount;
            if (entries.Count >= Keep) DropOldest();
            e = new Entry { LastUsed = Time.frameCount, Texture = Load(path, lumi) };
            entries[key] = e;
            return e.Texture;
        }

        /// <summary>첫 그림 파일이 없는 것으로 밝혀지면 둘째 그림을 준다(정면 그림이 없는 라비).</summary>
        public static Texture2D Get(string path, string fallback)
        {
            var tex = Get(path);
            Entry e;
            return tex == null && entries.TryGetValue(path, out e) ? Get(fallback) : tex;
        }

        /// <summary>그림 이름 뒤에 붙이면 읽을 때 한 번 바꿔 준다: 빈 둘레 자르기, 새끼 비율(LabiKidPicture), 루미 색. 글 합치기는 부르는 쪽이 미리 해 둔다.</summary>
        public const string Cut = "#cut", Kid = "#kid", Lumi = "#lumi";

        private static Texture2D Load(string path, string lumi)
        {
            int mark = path.IndexOf('#');
            if (mark >= 0) return LoadShaped(path, path.Substring(0, mark));
            var asset = Resources.Load<TextAsset>(path);
            if (asset == null) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true); // 밉맵: 작은 카드로 줄여도 자글거리지 않게
            bool ok = tex.LoadImage(asset.bytes, lumi == null); // 루미는 픽셀을 바꿔야 하므로 CPU 사본을 잠깐 남긴다
            Resources.UnloadAsset(asset);
            if (!ok) { Object.Destroy(tex); return null; }
            if (lumi != null)
            {
                var raw = tex.GetRawTextureData();
                BrambleSong.Logic.LumiPortraitRules.RecolorAll(raw, lumi);
                tex.LoadRawTextureData(raw);
                tex.Apply(true, true); // 줄인 그림(밉맵)도 새 색으로 만들고 CPU 사본은 버린다
            }
            tex.name = path;
            tex.filterMode = FilterMode.Trilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }

        // 큰 라비 그림(RabiPoses/종/자세)을 새끼나 루미로 바꿔 읽는다. 바꾼 뒤에는 CPU 사본을 버린다.
        private static Texture2D LoadShaped(string path, string file)
        {
            var asset = Resources.Load<TextAsset>(file);
            if (asset == null) return null;
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            bool ok = source.LoadImage(asset.bytes, false);
            Resources.UnloadAsset(asset);
            if (!ok) { Object.Destroy(source); return null; }
            string[] parts = file.Split('/');
            string species = parts.Length > 1 ? parts[parts.Length - 2] : "";
            var raw = source.GetRawTextureData();
            if (path.Contains(Lumi)) BrambleSong.Logic.LumiPortraitRules.RecolorAll(raw, species);
            int w, h;
            raw = BrambleSong.Logic.LabiKidPicture.Shape(raw, source.width, source.height, path.Contains(Kid) ? BrambleSong.Logic.LabiKidPicture.ChinOf(species) : 0f, out w, out h);
            Object.Destroy(source);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            tex.SetPixelData(raw, 0);
            tex.Apply(true, true);
            tex.name = path;
            tex.filterMode = FilterMode.Trilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }

        private static void DropOldest()
        {
            string oldest = null;
            int used = int.MaxValue;
            foreach (var p in entries)
                if (p.Value.LastUsed < used) { used = p.Value.LastUsed; oldest = p.Key; }
            if (oldest == null) return;
            if (entries[oldest].Texture != null) Object.Destroy(entries[oldest].Texture);
            entries.Remove(oldest);
        }

        /// <summary>모두 지운다(창을 닫을 때). 다른 창이 아직 쓰면 다음에 그릴 때 다시 읽는다.</summary>
        public static void ReleaseAll()
        {
            foreach (var p in entries.Values) if (p.Texture != null) Object.Destroy(p.Texture);
            entries.Clear();
        }

        /// <summary>그림을 칸에 꽉 채워 그린다(비율을 지키고 넘치는 쪽을 자른다). r은 화면 픽셀.</summary>
        public static void DrawCover(Rect r, Texture2D tex, Color tint)
        {
            if (tex == null || Event.current.type != EventType.Repaint) return;
            r = UiSkin.Snapped(r);
            float want = r.width / r.height, have = (float)tex.width / tex.height;
            var uv = have > want ? new Rect((1 - want / have) / 2, 0, want / have, 1) : new Rect(0, (1 - have / want) / 2, 1, have / want);
            Draw(r, tex, uv, tint);
        }

        /// <summary>그림 전체가 칸에 들어가게 그린다(라비처럼 잘리면 안 되는 그림). 발이 칸 아래에 닿는다.</summary>
        public static void DrawFit(Rect r, Texture2D tex, Color tint)
        {
            if (tex == null || Event.current.type != EventType.Repaint) return;
            float k = Mathf.Min(r.width / tex.width, r.height / tex.height);
            float w = tex.width * k, h = tex.height * k;
            Draw(UiSkin.Snapped(new Rect(r.center.x - w / 2, r.yMax - h, w, h)), tex, new Rect(0, 0, 1, 1), tint);
        }

        /// <summary>DrawFit과 같고, flip이면 좌우를 뒤집는다(마주 보는 두 라비).</summary>
        public static void DrawFit(Rect r, Texture2D tex, Color tint, bool flip)
        {
            if (!flip) { DrawFit(r, tex, tint); return; }
            if (tex == null || Event.current.type != EventType.Repaint) return;
            float k = Mathf.Min(r.width / tex.width, r.height / tex.height), w = tex.width * k, h = tex.height * k;
            Draw(UiSkin.Snapped(new Rect(r.center.x - w / 2, r.yMax - h, w, h)), tex, new Rect(1, 0, -1, 1), tint);
        }

        /// <summary>칸에 꼭 맞춰 그린다(칸 비율을 그림에 맞게 잡아 둔 경우).</summary>
        public static void DrawStretch(Rect r, Texture2D tex, Color tint)
        {
            if (tex == null || Event.current.type != EventType.Repaint) return;
            Draw(UiSkin.Snapped(r), tex, new Rect(0, 0, 1, 1), tint);
        }

        private static void Draw(Rect r, Texture2D tex, Rect uv, Color tint)
        {
            var old = GUI.color;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(r, tex, uv);
            GUI.color = old;
        }
    }
}
