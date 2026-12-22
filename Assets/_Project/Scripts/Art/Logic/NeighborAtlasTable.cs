// 역할: 새 화풍 마을 이웃 그림 묶음(neighbor_atlas)의 칸 표. 그림 키 → 아틀라스 안 자리(왼쪽 아래 기준 픽셀). 엔진 없는 규칙 코드.
// 붙이는 곳: 없음. NewArtSprites가 읽는다. 이 파일은 그림 도구(art-authoring/neighbors/build.py)가 만든다: 손으로 고치지 않는다.
namespace BrambleSong.Logic
{
    public static class NeighborAtlasTable
    {
        public const int AtlasWidth = 256, AtlasHeight = 256;

        public static readonly NewArtAtlasTable.Entry[] Entries =
        {
            new NewArtAtlasTable.Entry("neighbor.bori.idle.0", 0, 202, 58, 54),
            new NewArtAtlasTable.Entry("neighbor.bori.idle.1", 60, 202, 58, 54),
            new NewArtAtlasTable.Entry("neighbor.bori.idle.2", 120, 202, 58, 54),
            new NewArtAtlasTable.Entry("neighbor.bori.idle.3", 180, 202, 58, 54),
            new NewArtAtlasTable.Entry("neighbor.daon.idle.0", 108, 52, 42, 42),
            new NewArtAtlasTable.Entry("neighbor.daon.idle.1", 152, 52, 42, 42),
            new NewArtAtlasTable.Entry("neighbor.daon.idle.2", 196, 52, 42, 42),
            new NewArtAtlasTable.Entry("neighbor.daon.idle.3", 0, 1, 42, 42),
            new NewArtAtlasTable.Entry("neighbor.miru.idle.0", 208, 151, 44, 49),
            new NewArtAtlasTable.Entry("neighbor.miru.idle.1", 0, 96, 44, 49),
            new NewArtAtlasTable.Entry("neighbor.miru.idle.2", 46, 96, 44, 49),
            new NewArtAtlasTable.Entry("neighbor.miru.idle.3", 92, 96, 44, 49),
            new NewArtAtlasTable.Entry("neighbor.peddler.idle.0", 0, 147, 50, 53),
            new NewArtAtlasTable.Entry("neighbor.peddler.idle.1", 52, 147, 50, 53),
            new NewArtAtlasTable.Entry("neighbor.peddler.idle.2", 104, 147, 50, 53),
            new NewArtAtlasTable.Entry("neighbor.peddler.idle.3", 156, 147, 50, 53),
            new NewArtAtlasTable.Entry("neighbor.soso.idle.0", 138, 96, 52, 49),
            new NewArtAtlasTable.Entry("neighbor.soso.idle.1", 192, 96, 52, 49),
            new NewArtAtlasTable.Entry("neighbor.soso.idle.2", 0, 45, 52, 49),
            new NewArtAtlasTable.Entry("neighbor.soso.idle.3", 54, 45, 52, 49),
        };
    }
}
