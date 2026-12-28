// 역할: "벨벳 밤무대" 의상을 입은 목동의 관절 자리 표. 엔진 없는 규칙 코드.
// 붙이는 곳: 없음. ShepherdRigView.JointsOf가 의상을 입었을 때 읽는다.
// 그림 도구(art-authoring/shepherd-rig/velvet_rig.py)가 별빛 무대와 같은 몸·같은 칸에 그렸다: 남자는 그대로, 여자는 어깨와 짧아진 치마 끝만 다르다.
namespace BrambleSong.Logic
{
    public static class ShepherdRigVelvetSpec
    {
        public static RigJoints JointsOf(bool female, int view)
        {
            var j = ShepherdRigStarSpec.JointsOf(female, view);
            if (!female) return j;
            j.SkirtTo = 575f;
            j.Hem = new[] { new RigPoint(94f, 628f), new RigPoint(170f, 656f), new RigPoint(250f, 666f), new RigPoint(330f, 656f), new RigPoint(406f, 628f) };
            if (view == ShepherdRigView.Side) return j;
            // 어깨 망토가 없어 팔이 저고리 어깨에서 바로 시작한다
            j.Shoulder1 = new RigPoint(200f, 342f);
            j.Shoulder2 = new RigPoint(300f, 342f);
            return j;
        }
    }
}
