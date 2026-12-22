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
            new Entry("habitat.glade.bush", 374, 299, 64, 47),
            new Entry("habitat.glade.bush.rustle.0", 440, 299, 64, 47),
            new Entry("habitat.glade.bush.rustle.1", 0, 249, 64, 47),
            new Entry("habitat.glade.flowers", 389, 222, 28, 25),
            new Entry("habitat.glade.ground.alt.0", 458, 264, 32, 32),
            new Entry("habitat.glade.ground.alt.1", 0, 215, 32, 32),
            new Entry("habitat.glade.ground.alt.2", 34, 215, 32, 32),
            new Entry("habitat.glade.log", 0, 189, 70, 24),
            new Entry("habitat.glade.reed", 325, 262, 52, 34),
            new Entry("habitat.glade.rock", 68, 216, 46, 31),
            new Entry("habitat.glade.tree", 0, 398, 108, 114),
            new Entry("monster.bird.idle.0", 72, 189, 23, 24),
            new Entry("monster.bird.idle_down.0", 97, 189, 20, 24),
            new Entry("monster.bird.idle_up.0", 119, 189, 20, 24),
            new Entry("monster.butterfly.idle.0", 293, 219, 29, 28),
            new Entry("monster.butterfly.idle_down.0", 324, 219, 31, 28),
            new Entry("monster.butterfly.idle_up.0", 357, 219, 30, 28),
            new Entry("monster.fox.idle.0", 236, 261, 38, 35),
            new Entry("monster.fox.idle_down.0", 276, 261, 24, 35),
            new Entry("monster.fox.idle_up.0", 302, 261, 21, 35),
            new Entry("monster.hawk.idle.0", 66, 257, 36, 39),
            new Entry("monster.hawk.idle_down.0", 104, 257, 17, 39),
            new Entry("monster.hawk.idle_up.0", 123, 257, 19, 39),
            new Entry("monster.hedgehog.idle.0", 419, 222, 25, 25),
            new Entry("monster.hedgehog.idle_down.0", 446, 222, 21, 25),
            new Entry("monster.hedgehog.idle_up.0", 469, 222, 23, 25),
            new Entry("monster.moth.idle.0", 211, 219, 27, 28),
            new Entry("monster.moth.idle_down.0", 240, 219, 23, 28),
            new Entry("monster.moth.idle_up.0", 265, 219, 26, 28),
            new Entry("monster.mouse.idle.0", 141, 190, 23, 23),
            new Entry("monster.mouse.idle_down.0", 166, 190, 17, 23),
            new Entry("monster.mouse.idle_up.0", 185, 190, 18, 23),
            new Entry("monster.owl.idle.0", 379, 263, 30, 33),
            new Entry("monster.owl.idle_down.0", 411, 263, 23, 33),
            new Entry("monster.owl.idle_up.0", 436, 263, 20, 33),
            new Entry("monster.sheep.idle.0", 144, 259, 37, 37),
            new Entry("monster.sheep.idle_down.0", 183, 259, 25, 37),
            new Entry("monster.sheep.idle_up.0", 210, 259, 24, 37),
            new Entry("monster.squirrel.idle.0", 116, 217, 32, 30),
            new Entry("monster.squirrel.idle_down.0", 150, 217, 26, 30),
            new Entry("monster.squirrel.idle_up.0", 178, 217, 31, 30),
            new Entry("player.idle.0", 262, 464, 36, 48),
            new Entry("player.idle.1", 300, 464, 36, 48),
            new Entry("player.idle_down.0", 474, 464, 32, 48),
            new Entry("player.idle_down.1", 0, 348, 32, 48),
            new Entry("player.idle_up.0", 178, 348, 34, 48),
            new Entry("player.idle_up.1", 214, 348, 34, 48),
            new Entry("player.walk.0", 110, 464, 36, 48),
            new Entry("player.walk.1", 148, 464, 36, 48),
            new Entry("player.walk.2", 186, 464, 36, 48),
            new Entry("player.walk.3", 224, 464, 36, 48),
            new Entry("player.walk_down.0", 338, 464, 32, 48),
            new Entry("player.walk_down.1", 372, 464, 32, 48),
            new Entry("player.walk_down.2", 406, 464, 32, 48),
            new Entry("player.walk_down.3", 440, 464, 32, 48),
            new Entry("player.walk_up.0", 34, 348, 34, 48),
            new Entry("player.walk_up.1", 70, 348, 34, 48),
            new Entry("player.walk_up.2", 106, 348, 34, 48),
            new Entry("player.walk_up.3", 142, 348, 34, 48),
            new Entry("player_f.idle.0", 386, 348, 32, 48),
            new Entry("player_f.idle.1", 420, 348, 32, 48),
            new Entry("player_f.idle_down.0", 102, 298, 32, 48),
            new Entry("player_f.idle_down.1", 136, 298, 32, 48),
            new Entry("player_f.idle_up.0", 306, 298, 32, 48),
            new Entry("player_f.idle_up.1", 340, 298, 32, 48),
            new Entry("player_f.walk.0", 250, 348, 32, 48),
            new Entry("player_f.walk.1", 284, 348, 32, 48),
            new Entry("player_f.walk.2", 318, 348, 32, 48),
            new Entry("player_f.walk.3", 352, 348, 32, 48),
            new Entry("player_f.walk_down.0", 454, 348, 32, 48),
            new Entry("player_f.walk_down.1", 0, 298, 32, 48),
            new Entry("player_f.walk_down.2", 34, 298, 32, 48),
            new Entry("player_f.walk_down.3", 68, 298, 32, 48),
            new Entry("player_f.walk_up.0", 170, 298, 32, 48),
            new Entry("player_f.walk_up.1", 204, 298, 32, 48),
            new Entry("player_f.walk_up.2", 238, 298, 32, 48),
            new Entry("player_f.walk_up.3", 272, 298, 32, 48),
        };
    }
}
