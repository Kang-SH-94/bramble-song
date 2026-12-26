// 역할: 서식지 화면의 오늘의 노래 표시. 왼쪽 위 작은 칸("오늘의 노래: 바람의 노래")과, 바람의 노래일 때 라비 쪽으로 날아가는 나뭇잎.
// 붙이는 곳: 없음(평범한 클래스). HabitatScreen이 하나 들고 OnGUI에서 부른다.
// 왜 HUD 층인가: 세계 그림으로 그리면 밤에 시간대 빛이 곱해져 잎이 안 보인다(작업 규칙 10번).
using BrambleSong.Logic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BrambleSong
{
    public sealed class HabitatSongHud
    {
        private const float ChipH = 22f, LeafW = 12f, LeafH = 5f; // 논리 픽셀
        private const float ChestHeight = 0.8f;                   // 잎이 나는 높이(목동 발에서 칸)
        private static readonly Color NewLeaf = new Color32(255, 226, 122, 255), KnownLeaf = new Color32(216, 240, 176, 255), LeafEdge = new Color32(73, 99, 43, 255);

        // 글은 노래·언어가 바뀔 때만 다시 만든다(매 프레임 글 합치기 금지).
        private string chipText;
        private int chipSong = -1;
        private Language chipLang;

        /// <summary>오늘의 노래 칸. 그린 칸의 아래 끝을 돌려준다(없으면 y 그대로).</summary>
        public float DrawChip(HabitatController ctrl, float x, float y, float s)
        {
            var song = ctrl.TodaySong;
            if (!song.HasValue) return y;
            var lang = BrambleSong.Localization.Loc.Current;
            if (chipText == null || chipSong != (int)song.Value || chipLang != lang)
            {
                chipSong = (int)song.Value;
                chipLang = lang;
                chipText = Hud.Format("todaysong.now", "오늘의 노래: {0}", Hud.Text(SongRules.NameKey(song.Value), song.Value.ToString()));
            }
            var st = Hud.Style(11, TextAnchor.MiddleLeft);
            var r = new Rect(x, y, Mathf.Ceil(Hud.TextWidth(chipText, st) + 38 * s), ChipH * s);
            Hud.Box(r, 0.85f);
            UiSkin.Icon(new Rect(r.x + 10 * s, r.y + 7 * s, 8 * s, 8 * s), UiIcon.Note, UiSkin.Accent);
            UiSkin.Label(new Rect(r.x + 24 * s, r.y, r.width - 30 * s, r.height), chipText, st, UiSkin.Text);
            return r.yMax;
        }

        /// <summary>바람의 노래 나뭇잎. 목동 곁에서 라비 쪽으로 작은 잎이 날아간다(가까이 가면 멈춘다).</summary>
        public void DrawLeaves(HabitatController ctrl, GameRoot root, float s)
        {
            if (!ctrl.WindActive || Event.current.type != EventType.Repaint) return;
            Vector2 from = (Vector2)ctrl.Player.transform.position + new Vector2(0, ChestHeight);
            Vector2 to = ctrl.WindTarget - from;
            var color = ctrl.Wind == WindTell.NewLabi ? NewLeaf : KnownLeaf;
            var old = GUI.color;
            var matrix = GUI.matrix;
            var leaf = LeafTexture.Get();
            for (int i = 0; i < WindLeafRules.Count; i++)
            {
                WindLeafRules.Leaf(i, ctrl.Elapsed, to.x, to.y, ctrl.WindBubble, out float x, out float y, out float angle, out float alpha);
                if (alpha <= 0) continue;
                var p = root.View.WorldToGui(new Vector3(from.x + x, from.y + y, 0));
                // 화면은 아래로 갈수록 y가 커져 각도를 뒤집는다.
                GUIUtility.RotateAroundPivot(-angle * Mathf.Rad2Deg, p);
                GUI.color = new Color(LeafEdge.r, LeafEdge.g, LeafEdge.b, alpha);
                GUI.DrawTexture(new Rect(p.x - (LeafW / 2 + 1) * s, p.y - (LeafH / 2 + 1) * s, (LeafW + 2) * s, (LeafH + 2) * s), leaf);
                GUI.color = new Color(color.r, color.g, color.b, alpha);
                GUI.DrawTexture(new Rect(p.x - LeafW / 2 * s, p.y - LeafH / 2 * s, LeafW * s, LeafH * s), leaf);
                GUI.matrix = matrix;
            }
            GUI.color = old;
        }

        public void Dispose() { LeafTexture.Release(); }
    }

    /// <summary>끝이 뾰족한 잎 모양 흰 그림. 색은 그릴 때 입힌다. 코드로 만들어 용량이 들지 않는다.</summary>
    internal static class LeafTexture
    {
        [NoAutoStaticsCleanup] // ResetStatics에서 되돌린다
        private static Texture2D texture;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { texture = null; }

        public static Texture2D Get()
        {
            if (texture != null) return texture;
            const int w = 48, h = 20;
            texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float half = Mathf.Sin((x + 0.5f) / w * Mathf.PI) * (h / 2f - 0.5f); // 양 끝으로 갈수록 가늘다
                    float edge = Mathf.Clamp01(half - Mathf.Abs(y + 0.5f - h / 2f) + 0.5f);
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(edge * 255));
                }
            texture.SetPixels32(px);
            texture.Apply(false, true);
            return texture;
        }

        public static void Release()
        {
            if (texture != null) Object.Destroy(texture);
            texture = null;
        }
    }
}
