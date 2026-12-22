// 역할: 새 화풍 그림 묶음(glade_atlas)의 칸 표. 그림 키 → 아틀라스 안 자리(왼쪽 아래 기준 픽셀). 엔진 없는 규칙 코드.
// 붙이는 곳: 없음. NewArtSprites가 읽는다. 이 파일은 그림 도구(art-authoring/newart-glade/build.py)가 만든다: 손으로 고치지 않는다.
namespace BrambleSong.Logic
{
    public static class NewArtAtlasTable
    {
        public const int AtlasWidth = 512, AtlasHeight = 512;

        public struct Entry
        {
            public readonly string Key;
            public readonly int X, Y, W, H;
            public Entry(string key, int x, int y, int w, int h) { Key = key; X = x; Y = y; W = w; H = h; }
        }

        public static readonly Entry[] Entries =
        {
            new Entry("habitat.glade.bush", 114, 460, 80, 52),
            new Entry("habitat.glade.bush.rustle.0", 196, 460, 80, 52),
            new Entry("habitat.glade.bush.rustle.1", 278, 460, 80, 52),
            new Entry("habitat.glade.flowers", 84, 218, 38, 27),
            new Entry("habitat.glade.ground.alt.0", 415, 263, 32, 32),
            new Entry("habitat.glade.ground.alt.1", 449, 263, 32, 32),
            new Entry("habitat.glade.ground.alt.2", 0, 213, 32, 32),
            new Entry("habitat.glade.log", 124, 223, 72, 22),
            new Entry("habitat.glade.reed", 361, 263, 52, 32),
            new Entry("habitat.glade.rock", 34, 215, 48, 30),
            new Entry("habitat.glade.tree", 0, 397, 112, 115),
            new Entry("monster.fox.idle.0", 272, 260, 38, 35),
            new Entry("monster.fox.idle_down.0", 312, 260, 24, 35),
            new Entry("monster.fox.idle_up.0", 338, 260, 21, 35),
            new Entry("monster.hawk.idle.0", 102, 256, 36, 39),
            new Entry("monster.hawk.idle_down.0", 140, 256, 17, 39),
            new Entry("monster.hawk.idle_up.0", 159, 256, 19, 39),
            new Entry("monster.sheep.idle.0", 180, 258, 37, 37),
            new Entry("monster.sheep.idle_down.0", 219, 258, 25, 37),
            new Entry("monster.sheep.idle_up.0", 246, 258, 24, 37),
            new Entry("player.idle.0", 0, 347, 36, 48),
            new Entry("player.idle.1", 38, 347, 36, 48),
            new Entry("player.idle_down.0", 212, 347, 32, 48),
            new Entry("player.idle_down.1", 246, 347, 32, 48),
            new Entry("player.idle_up.0", 424, 347, 34, 48),
            new Entry("player.idle_up.1", 460, 347, 34, 48),
            new Entry("player.walk.0", 360, 464, 36, 48),
            new Entry("player.walk.1", 398, 464, 36, 48),
            new Entry("player.walk.2", 436, 464, 36, 48),
            new Entry("player.walk.3", 474, 464, 36, 48),
            new Entry("player.walk_down.0", 76, 347, 32, 48),
            new Entry("player.walk_down.1", 110, 347, 32, 48),
            new Entry("player.walk_down.2", 144, 347, 32, 48),
            new Entry("player.walk_down.3", 178, 347, 32, 48),
            new Entry("player.walk_up.0", 280, 347, 34, 48),
            new Entry("player.walk_up.1", 316, 347, 34, 48),
            new Entry("player.walk_up.2", 352, 347, 34, 48),
            new Entry("player.walk_up.3", 388, 347, 34, 48),
            new Entry("player_f.idle.0", 136, 297, 32, 48),
            new Entry("player_f.idle.1", 170, 297, 32, 48),
            new Entry("player_f.idle_down.0", 340, 297, 32, 48),
            new Entry("player_f.idle_down.1", 374, 297, 32, 48),
            new Entry("player_f.idle_up.0", 34, 247, 32, 48),
            new Entry("player_f.idle_up.1", 68, 247, 32, 48),
            new Entry("player_f.walk.0", 0, 297, 32, 48),
            new Entry("player_f.walk.1", 34, 297, 32, 48),
            new Entry("player_f.walk.2", 68, 297, 32, 48),
            new Entry("player_f.walk.3", 102, 297, 32, 48),
            new Entry("player_f.walk_down.0", 204, 297, 32, 48),
            new Entry("player_f.walk_down.1", 238, 297, 32, 48),
            new Entry("player_f.walk_down.2", 272, 297, 32, 48),
            new Entry("player_f.walk_down.3", 306, 297, 32, 48),
            new Entry("player_f.walk_up.0", 408, 297, 32, 48),
            new Entry("player_f.walk_up.1", 442, 297, 32, 48),
            new Entry("player_f.walk_up.2", 476, 297, 32, 48),
            new Entry("player_f.walk_up.3", 0, 247, 32, 48),
        };
    }
}
