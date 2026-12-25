// 역할: 마을 이웃(넷 + 나래)의 머리와 그 위 느낌표가 차지하는 화면 칸을 한 프레임에 한 번 계산해 둔다.
// 붙이는 곳: 없음. VillageScreen이 하나 들고 있고, 건물 이름표(VillagePlotSigns)가 이 칸을 피해 위로 비킨다.
// 왜: 게시판·공방 이름표가 곁에 선 소소·미루 얼굴을 덮어 퀘스트 느낌표도 가렸다(12-23 화면 확인).
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class VillagePeopleBoxes
    {
        /// <summary>머리로 치는 높이(그림 키에서의 몫). 몸통 아래쪽은 이름표가 걸려도 얼굴이 보인다.</summary>
        private const float HeadShare = 0.6f;

        public readonly float[] Left, Top, Width, Height;
        // 그림을 놓을 때 한 번 잰 세계 값: 머리 가운데 x, 위 끝, 머리 칸 너비, 키
        private readonly float[] worldX, worldTop, worldWidth, worldHeight;

        public VillagePeopleBoxes(int count)
        {
            Left = new float[count]; Top = new float[count]; Width = new float[count]; Height = new float[count];
            worldX = new float[count]; worldTop = new float[count]; worldWidth = new float[count]; worldHeight = new float[count];
        }

        public float HeadTop(int i) { return worldTop[i]; }

        /// <summary>머리 한가운데(세계 x). 그림 가운데가 아니다: 목도리·망치까지 든 그림은 머리가 옆으로 비켜 있다.</summary>
        public float HeadX(int i) { return worldX[i]; }

        /// <summary>그림을 놓은 뒤 부른다(기준점은 발밑 가운데).</summary>
        public void Set(int i, SpriteRenderer sr)
        {
            var sp = sr.sprite;
            var at = sr.transform.position;
            worldX[i] = at.x + NeighborHeadRules.OffsetX(i);
            worldHeight[i] = sp != null ? (sp.rect.height - sp.pivot.y) / sp.pixelsPerUnit : 1.75f; // 그림을 못 읽으면 말풍선과 같은 높이
            worldWidth[i] = NeighborHeadRules.HalfWidth * 2;
            worldTop[i] = at.y + worldHeight[i];
        }

        /// <summary>마을을 떠난 사람(나래).</summary>
        public void Remove(int i) { worldWidth[i] = 0; }

        /// <summary>화면 칸을 다시 계산한다. marks가 켜진 사람은 느낌표 높이만큼 위로 늘린다.</summary>
        public void Refresh(LowResView view, float s, bool[] marks)
        {
            for (int i = 0; i < Left.Length; i++)
            {
                if (worldWidth[i] <= 0) { Width[i] = 0; continue; }
                Vector2 a = view.WorldToGui(new Vector3(worldX[i] - worldWidth[i] / 2, worldTop[i], 0));
                Vector2 b = view.WorldToGui(new Vector3(worldX[i] + worldWidth[i] / 2, worldTop[i] - worldHeight[i] * HeadShare, 0));
                float mark = marks[i] ? NeighborQuestMarker.TotalHeight * s : 0;
                Left[i] = a.x;
                Top[i] = a.y - mark;
                Width[i] = b.x - a.x;
                Height[i] = b.y - a.y + mark;
            }
        }
    }
}
