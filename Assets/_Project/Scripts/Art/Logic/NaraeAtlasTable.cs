// 역할: 나래(별보다 크게 퀘스트) 그림 묶음(narae_atlas)의 칸 표. 그림 키 → 아틀라스 안 자리(왼쪽 아래 기준 픽셀). 엔진 없는 규칙 코드.
// 붙이는 곳: 없음. NewArtSprites가 읽는다. 이 파일은 그림 도구(art-authoring/louder-stars/build_ingame.py)가 만든다: 손으로 고치지 않는다.
namespace BrambleSong.Logic
{
    public static class NaraeAtlasTable
    {
        public const int AtlasWidth = 256, AtlasHeight = 64;

        public static readonly NewArtAtlasTable.Entry[] Entries =
        {
            new NewArtAtlasTable.Entry("neighbor.narae.idle.0", 0, 21, 28, 43),
            new NewArtAtlasTable.Entry("neighbor.narae.idle.1", 30, 21, 28, 43),
            new NewArtAtlasTable.Entry("neighbor.narae.idle.2", 60, 21, 28, 43),
            new NewArtAtlasTable.Entry("neighbor.narae.idle.3", 90, 21, 28, 43),
            new NewArtAtlasTable.Entry("neighbor.narae_smile.idle.0", 120, 21, 28, 43),
            new NewArtAtlasTable.Entry("neighbor.narae_smile.idle.1", 150, 21, 28, 43),
            new NewArtAtlasTable.Entry("neighbor.narae_smile.idle.2", 180, 21, 28, 43),
            new NewArtAtlasTable.Entry("neighbor.narae_smile.idle.3", 210, 21, 28, 43),
        };
    }
}
