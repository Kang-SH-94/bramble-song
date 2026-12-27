// 역할: 서식지의 흔적 길을 화면에 놓고, 흔적 살피기(다음 흔적 보이기, 괴물·악기 알려 주기, 끝 덤불 열기)를 맡는다.
// 붙이는 곳: 없음. HabitatController가 Begin에서 만들고(평범한 클래스), 매 프레임 UpdateVisuals를 부른다.
// 규칙(어디에 몇 개, 무엇을 알려 주는지)은 Logic/TrailRules가 정하고 여기서는 그림과 글만 붙인다.
using System.Collections.Generic;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong
{
    public sealed class HabitatTrail
    {
        public const float ReadRange = 2f;

        private sealed class Mark
        {
            public GridPoint Cell;
            public Vector2 Pos;
            public SpriteRenderer Renderer;
            /// <summary>안 읽은 흔적 위의 반짝임(작은 흔적 그림은 어두운 바닥에서 안 보여서 따로 띄운다).</summary>
            public SpriteRenderer Glint;
            public bool Revealed;
            public bool Read;
        }

        public TrailPlan Plan { get; private set; }
        /// <summary>끝 덤불까지 다 따라갔는지.</summary>
        public bool Finished { get; private set; }
        private readonly List<Mark> marks = new List<Mark>();
        private static readonly Color Fresh = Color.white;
        private static readonly Color Old = new Color(0.75f, 0.7f, 0.6f, 0.7f);

        public static HabitatTrail Create(Transform parent, TrailPlan plan, bool showAll)
        {
            if (plan == null) return null;
            var t = new HabitatTrail { Plan = plan };
            string key = HabitatController.ClueKey(plan.SpeciesId);
            for (int i = 0; i < plan.Marks.Count; i++)
            {
                var c = plan.Marks[i];
                var m = new Mark { Cell = c, Pos = new Vector2(c.X + 0.5f, c.Y + 0.3f) };
                m.Renderer = HabitatWorld.Place(parent, key, m.Pos);
                m.Renderer.sortingOrder = -60; // 바닥에 붙은 단서(덤불 단서와 같은 층)
                // 반짝임: 배경과 확실히 다른 밝은 금빛(작업 규칙 10번: 단서는 한눈에 읽혀야).
                m.Glint = HabitatWorld.Place(parent, "clue.glint", m.Pos + new Vector2(0, 0.45f));
                m.Glint.sortingOrder = -58;
                // 처음엔 첫 흔적만 보인다. 가시여우·동굴박쥐(단서 능력) 동료가 있으면 길 전체가 보인다.
                m.Revealed = i == 0 || showAll;
                m.Renderer.enabled = m.Revealed;
                m.Glint.enabled = m.Revealed;
                t.marks.Add(m);
            }
            return t;
        }

        /// <summary>플레이어 곁의 아직 안 읽은(보이는) 흔적 번호. 없으면 -1.</summary>
        public int NearestReadable(Vector2 player)
        {
            return NearestReadable(player, ReadRange);
        }

        /// <summary>range 안에서 가장 가까운 안 읽은(보이는) 흔적. 가락은 멀리 퍼지니 HearRange로 부른다.</summary>
        public int NearestReadable(Vector2 player, float range)
        {
            int best = -1;
            float bd = range;
            for (int i = 0; i < marks.Count; i++)
            {
                var m = marks[i];
                if (!m.Revealed || m.Read) continue;
                float d = Vector2.Distance(player, m.Pos);
                if (d < bd)
                {
                    bd = d;
                    best = i;
                }
            }
            return best;
        }

        /// <summary>흔적 하나의 자리(안내 말풍선이 덮지 않게).</summary>
        public Vector2 PosOf(int index) { return marks[index].Pos; }

        /// <summary>메아리 노래: 흔적이 모두 보인다.</summary>
        public void RevealAll()
        {
            foreach (var m in marks) m.Revealed = true;
        }

        /// <summary>보이는 흔적 중 아직 안 읽은 첫 자리(시험용 키 F6).</summary>
        public bool NextUnreadPos(out Vector2 pos)
        {
            for (int i = 0; i < marks.Count; i++)
                if (marks[i].Revealed && !marks[i].Read)
                {
                    pos = marks[i].Pos;
                    return true;
                }
            pos = Vector2.zero;
            return false;
        }

        /// <summary>흔적 하나를 읽는다. 다음 흔적을 보이고, 알려 줄 글을 돌려준다. 마지막이면 Finished가 켜진다.</summary>
        public string Read(int index, SaveData save)
        {
            var m = marks[index];
            m.Read = true;
            var clue = TrailRules.ClueAt(index);
            GridPoint next = index + 1 < marks.Count ? marks[index + 1].Cell : Plan.Den;
            if (index + 1 < marks.Count) marks[index + 1].Revealed = true;
            string dir = DirectionName(TrailRules.DirectionKey(m.Cell, next));
            switch (clue)
            {
                case TrailClue.Species:
                    return Hud.Format("trail.species", "{0}의 흔적이에요. 금빛 털이 섞여 있어요! {1} 쪽으로 이어져요.", HintText.MetName(save, Plan.SpeciesId), dir);
                case TrailClue.Instrument:
                {
                    // 따라온 보람: 좋아하는 악기를 미리 알아서 덤불 앞에서 바로 꺼낸다.
                    var spec = MonsterCatalog.Get(Plan.SpeciesId);
                    if (spec != null) save.DexFor(spec.Id).KnowsInstrument = true;
                    var inst = spec != null ? HintText.InstrumentName(spec.LikedInstrument) : "";
                    return Hud.Format("trail.instrument", "흔적 둘레에 {0} 소리를 좋아하는 라비의 표시가 있어요. {1} 쪽으로 이어져요.", inst, dir);
                }
                case TrailClue.Den:
                    Finished = true;
                    return Hud.Format("trail.den", "흔적이 {0} 쪽 덤불로 들어갔어요! 살금살금 다가가 보세요.", dir);
                default:
                    return Hud.Format("trail.direction", "반짝이는 흔적이에요. {0} 쪽으로 이어져요.", dir);
            }
        }

        /// <summary>방향 이름(번역표). 번역이 없을 때 보일 한국어를 같이 둔다.</summary>
        public static string DirectionName(string key)
        {
            string ko;
            switch (key)
            {
                case "dir.n": ko = "위"; break;
                case "dir.ne": ko = "오른쪽 위"; break;
                case "dir.e": ko = "오른쪽"; break;
                case "dir.se": ko = "오른쪽 아래"; break;
                case "dir.s": ko = "아래"; break;
                case "dir.sw": ko = "왼쪽 아래"; break;
                case "dir.w": ko = "왼쪽"; break;
                case "dir.nw": ko = "왼쪽 위"; break;
                default: ko = "바로 옆"; break;
            }
            return Hud.Text(key, ko);
        }

        public void UpdateVisuals(float elapsed)
        {
            for (int i = 0; i < marks.Count; i++)
            {
                var m = marks[i];
                if (m.Renderer.enabled != m.Revealed) m.Renderer.enabled = m.Revealed;
                bool glint = m.Revealed && !m.Read;
                if (m.Glint.enabled != glint) m.Glint.enabled = glint;
                if (!m.Revealed) continue;
                var col = m.Read ? Old : Fresh;
                if (m.Renderer.color != col) m.Renderer.color = col;
                // 반짝임은 한 픽셀씩 천천히 오르내려 눈에 띄게(깜빡임 대신, 작업 규칙 10번: 눈이 편하게).
                if (glint)
                {
                    float bob = Mathf.Sin(elapsed * 3f + i) > 0 ? 1f / Units.PixelsPerUnit : 0;
                    m.Glint.transform.position = m.Pos + new Vector2(0, 0.45f + bob);
                }
            }
        }
    }
}
