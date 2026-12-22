// 역할: 새 화풍 마을 그림 묶음(village_atlas)의 칸 표. 그림 키 → 아틀라스 안 자리(왼쪽 아래 기준 픽셀). 엔진 없는 규칙 코드.
// 붙이는 곳: 없음. NewArtSprites가 읽는다. 이 파일은 그림 도구(art-authoring/village-game/build.py)가 만든다: 손으로 고치지 않는다.
namespace BrambleSong.Logic
{
    public static class VillageAtlasTable
    {
        public const int AtlasWidth = 1024, AtlasHeight = 512;

        /// <summary>땅 그림(village_bg)을 구울 때의 배치 지문(VillageArtLayout.Fingerprint). 다르면 도구를 다시 돌린다.</summary>
        public const int LayoutFingerprint = 1981956326;

        public static readonly NewArtAtlasTable.Entry[] Entries =
        {
            new NewArtAtlasTable.Entry("building.cabin", 446, 407, 128, 105),
            new NewArtAtlasTable.Entry("building.house.0", 540, 262, 112, 97),
            new NewArtAtlasTable.Entry("building.house.1", 136, 400, 144, 112),
            new NewArtAtlasTable.Entry("building.house.2", 576, 409, 140, 103),
            new NewArtAtlasTable.Entry("building.nursery.lv1", 248, 176, 92, 78),
            new NewArtAtlasTable.Entry("building.nursery.lv2", 912, 279, 92, 80),
            new NewArtAtlasTable.Entry("building.nursery.lv3", 818, 278, 92, 81),
            new NewArtAtlasTable.Entry("building.plot", 62, 129, 112, 43),
            new NewArtAtlasTable.Entry("building.ranch.lv1", 718, 409, 118, 103),
            new NewArtAtlasTable.Entry("building.ranch.lv2", 838, 409, 180, 103),
            new NewArtAtlasTable.Entry("building.ranch.lv3", 0, 256, 212, 103),
            new NewArtAtlasTable.Entry("building.stage.lv1", 0, 174, 122, 80),
            new NewArtAtlasTable.Entry("building.stage.lv2", 124, 174, 122, 80),
            new NewArtAtlasTable.Entry("building.stage.lv3", 378, 261, 160, 98),
            new NewArtAtlasTable.Entry("building.workshop.lv1", 654, 275, 162, 84),
            new NewArtAtlasTable.Entry("building.workshop.lv2", 282, 400, 162, 112),
            new NewArtAtlasTable.Entry("building.workshop.lv3", 214, 256, 162, 103),
            new NewArtAtlasTable.Entry("village.bench", 130, 99, 38, 22),
            new NewArtAtlasTable.Entry("village.bigtree", 0, 361, 134, 151),
            new NewArtAtlasTable.Entry("village.board", 0, 123, 46, 49),
            new NewArtAtlasTable.Entry("village.bridge", 552, 187, 122, 67),
            new NewArtAtlasTable.Entry("village.bush", 208, 133, 46, 39),
            new NewArtAtlasTable.Entry("village.fence", 754, 148, 42, 24),
            new NewArtAtlasTable.Entry("village.fence.post", 798, 148, 10, 24),
            new NewArtAtlasTable.Entry("village.fence.run.0", 550, 144, 42, 28),
            new NewArtAtlasTable.Entry("village.fence.run.1", 414, 137, 42, 35),
            new NewArtAtlasTable.Entry("village.fence.run.10", 742, 197, 12, 57),
            new NewArtAtlasTable.Entry("village.fence.run.11", 756, 198, 12, 56),
            new NewArtAtlasTable.Entry("village.fence.run.12", 770, 198, 14, 56),
            new NewArtAtlasTable.Entry("village.fence.run.13", 888, 202, 34, 52),
            new NewArtAtlasTable.Entry("village.fence.run.14", 458, 140, 40, 32),
            new NewArtAtlasTable.Entry("village.fence.run.15", 500, 143, 48, 29),
            new NewArtAtlasTable.Entry("village.fence.run.16", 786, 198, 10, 56),
            new NewArtAtlasTable.Entry("village.fence.run.17", 798, 198, 10, 56),
            new NewArtAtlasTable.Entry("village.fence.run.18", 810, 148, 50, 24),
            new NewArtAtlasTable.Entry("village.fence.run.19", 862, 148, 50, 24),
            new NewArtAtlasTable.Entry("village.fence.run.2", 986, 204, 30, 50),
            new NewArtAtlasTable.Entry("village.fence.run.20", 914, 148, 36, 24),
            new NewArtAtlasTable.Entry("village.fence.run.21", 952, 148, 36, 24),
            new NewArtAtlasTable.Entry("village.fence.run.22", 0, 97, 42, 24),
            new NewArtAtlasTable.Entry("village.fence.run.23", 44, 97, 42, 24),
            new NewArtAtlasTable.Entry("village.fence.run.24", 810, 198, 10, 56),
            new NewArtAtlasTable.Entry("village.fence.run.25", 822, 198, 10, 56),
            new NewArtAtlasTable.Entry("village.fence.run.26", 834, 198, 10, 56),
            new NewArtAtlasTable.Entry("village.fence.run.3", 966, 203, 18, 51),
            new NewArtAtlasTable.Entry("village.fence.run.4", 874, 201, 12, 53),
            new NewArtAtlasTable.Entry("village.fence.run.5", 846, 199, 26, 55),
            new NewArtAtlasTable.Entry("village.fence.run.6", 256, 133, 42, 39),
            new NewArtAtlasTable.Entry("village.fence.run.7", 630, 145, 44, 27),
            new NewArtAtlasTable.Entry("village.fence.run.8", 676, 145, 40, 27),
            new NewArtAtlasTable.Entry("village.fence.run.9", 300, 136, 42, 36),
            new NewArtAtlasTable.Entry("village.fence.side", 88, 97, 10, 24),
            new NewArtAtlasTable.Entry("village.flower", 170, 104, 24, 17),
            new NewArtAtlasTable.Entry("village.flowerbed", 196, 108, 64, 13),
            new NewArtAtlasTable.Entry("village.grass", 262, 109, 18, 12),
            new NewArtAtlasTable.Entry("village.ground", 676, 190, 64, 64),
            new NewArtAtlasTable.Entry("village.hedge", 718, 146, 34, 26),
            new NewArtAtlasTable.Entry("village.lamp", 48, 124, 12, 48),
            new NewArtAtlasTable.Entry("village.planter", 100, 97, 28, 24),
            new NewArtAtlasTable.Entry("village.rock", 594, 144, 34, 28),
            new NewArtAtlasTable.Entry("village.sign", 176, 131, 30, 41),
            new NewArtAtlasTable.Entry("village.stall.empty", 388, 186, 80, 68),
            new NewArtAtlasTable.Entry("village.stall.open", 470, 186, 80, 68),
            new NewArtAtlasTable.Entry("village.tree", 342, 180, 44, 74),
            new NewArtAtlasTable.Entry("village.vegbed", 344, 136, 68, 36),
            new NewArtAtlasTable.Entry("village.well", 924, 202, 40, 52),
        };
    }
}
