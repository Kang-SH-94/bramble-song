// 역할: 목장 마당 작업대 그림 묶음(ranch_yard_atlas)의 칸 표. 그림 키 → 아틀라스 안 자리(왼쪽 아래 기준 픽셀). 엔진 없는 규칙 코드.
// 붙이는 곳: 없음. NewArtSprites가 읽는다. 이 파일은 그림 도구(art-authoring/ranch-yard/pack.py)가 만든다: 손으로 고치지 않는다.
namespace BrambleSong.Logic
{
    public static class RanchYardAtlasTable
    {
        public const int AtlasWidth = 256, AtlasHeight = 256;

        public static readonly NewArtAtlasTable.Entry[] Entries =
        {
            new NewArtAtlasTable.Entry("village.yard.carry", 0, 52, 75, 55),
            new NewArtAtlasTable.Entry("village.yard.logs", 0, 26, 42, 24),
            new NewArtAtlasTable.Entry("village.yard.mic", 149, 58, 17, 49),
            new NewArtAtlasTable.Entry("village.yard.saw", 131, 173, 95, 83),
            new NewArtAtlasTable.Entry("village.yard.soil", 0, 172, 129, 84),
            new NewArtAtlasTable.Entry("village.yard.song", 168, 82, 52, 25),
            new NewArtAtlasTable.Entry("village.yard.spinner", 76, 113, 75, 57),
            new NewArtAtlasTable.Entry("village.yard.stone", 77, 57, 70, 50),
            new NewArtAtlasTable.Entry("village.yard.tuner", 153, 113, 70, 57),
            new NewArtAtlasTable.Entry("village.yard.weaver", 0, 109, 74, 61),
        };
    }
}
