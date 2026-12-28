// 역할: 새 화풍 그림(서식지 4곳 + 새 목동)을 쓸지와, 그림 키를 새 그림 묶음 칸 이름으로 바꾸는 규칙. 엔진 없는 규칙 코드.
// 붙이는 곳: 없음. NewArtSprites(그림 찾기)·HabitatTerrain(땅 칠하기)·Actor(위아래 걷기)가 읽는다.
// 왜 스위치: 새 화풍은 숲속 빈터와 목동만 먼저 바뀐다. 마을·다른 서식지·라비는 아직 옛 그림이라 새 목동이 옛 그림과
//   섞여 보인다. 문제가 생기면 코드를 되돌리지 않고 스위치만 꺼서 옛 그림으로 돌아간다(작업 규칙 9번 "새 기능은 끌 수 있게").
namespace BrambleSong.Logic
{
    public static class NewArtRules
    {
        /// <summary>
        /// 세계를 1920×1080 그림판에 두 배 촘촘한 그림으로 그린다(12-23 사용자 결정: 라비·목동·맵 물건까지 두 배).
        /// 켜면 그림판·카메라 격자가 두 배가 되고, 두 배 그림(이름 끝 _2x, 바닥은 _2x_t0~t3 넷으로 나눔)이 있으면 그것을 쓴다.
        /// 두 배 그림이 없는 것은 1배 그림이 그대로 커진다(지금 모습). 두 배 그림을 다 구운 뒤 켠다.
        /// </summary>
        public static readonly bool HiResEnabled = true;
        /// <summary>두 배 그림 이름 끝. 바닥 넷 조각은 HiResTileSuffix[0~3](왼쪽 아래, 오른쪽 아래, 왼쪽 위, 오른쪽 위).</summary>
        public const string HiResSuffix = "_2x";
        public static readonly string[] HiResTileSuffix = { "_2x_t0", "_2x_t1", "_2x_t2", "_2x_t3" };
        /// <summary>바닥 넷 조각 i의 칸 자리(가로 0·1, 세로 0·1, 아래가 0).</summary>
        public static void HiResTileCell(int i, out int col, out int row) { col = i & 1; row = i >> 1; }

        /// <summary>숲속 빈터 바닥·물건을 새 화풍으로.</summary>
        // 12-22 사용자: 6판(구역마다 한 장으로 구운 바닥, 겹침 없는 나무·울타리) "그대로 진행" → 다시 켠다.
        public static readonly bool GladeEnabled = true;

        /// <summary>구역 바닥을 한 장 그림(길·숲·울타리·꽃까지 구운 것)으로 그리는 서식지·구역 수. 그림은 Resources/NewArt/glade_bg_z&lt;구역&gt;.bytes.</summary>
        public const int BakedGladeZones = 3;
        // 미리 만든 이름(부를 때 문자열을 합치지 않게, 작업 규칙 1번)
        private static readonly string[] BakedKeys = { "glade_bg_z0", "glade_bg_z1", "glade_bg_z2" };

        /// <summary>
        /// 이 구역을 구운 바닥 한 장으로 그릴 때 그 그림 이름, 아니면 null(칸마다 칠하는 옛 방식).
        /// 구운 그림은 구역 모양(칸 지도)에 맞춰 그렸다: 구역 모양은 서식지·구역 번호로 늘 같다(ZoneRules.BuildMap 씨앗).
        /// </summary>
        public static string BakedZoneKey(bool glade, bool zoneMap, int zone)
        {
            if (!GladeEnabled || !glade || !zoneMap || zone < 0 || zone >= BakedGladeZones) return null;
            return BakedKeys[zone];
        }

        /// <summary>
        /// 별빛 숲 두 구역을 새 화풍 구운 바닥(천문대·별돌·종꽃까지 그린 한 장)으로(12-23 사용자 "천문대는 1로하자").
        /// 끄면 옛 칸 칠하기. 숲 물건은 모두 바닥에 그렸으니 게임은 따로 놓지 않는다(DrawPropOverBakedGrove).
        /// </summary>
        public static readonly bool GroveEnabled = true;
        private static readonly string[] BakedGroveKeys = { "grove_bg_z0", "grove_bg_z1" };
        /// <summary>
        /// 별빛 숲 구운 바닥 위에 배치 물건을 따로 놓을지: 놓지 않는다. 물건 배치는 들어온 서식지마다 조금 달라
        /// (HabitatLayout 씨앗이 서식지 번호) 바닥 그림(빈터 기준)과 어긋나고, 그 서식지 그림이 밤 숲에 섞였다.
        /// 막는 칸은 어느 서식지에서 와도 같다(벽·상징 건물·좁은 구석 메우기는 지도 모양으로만 정한다).
        /// </summary>
        public static bool DrawPropOverBakedGrove() { return false; }

        /// <summary>샘가·늪·동굴 바닥·물건을 새 화풍으로(12-23 사용자 "나머지는 다 괜찮아 진행해"). 끄면 세 곳 모두 옛 칸 칠하기와 옛 물건 그림.</summary>
        public static readonly bool HabitatsEnabled = true;
        public const string SpringPrefix = "habitat.spring.", SwampPrefix = "habitat.swamp.", CavePrefix = "habitat.cave.";
        /// <summary>뒤지기 자리 그림(물가·나뭇가지·바위틈, 모든 서식지 공용). 덤불 자리는 서식지 키(habitat.&lt;서식지&gt;.bush)를 쓴다.</summary>
        public const string SpotPrefix = "habitat.spot.";

        /// <summary>
        /// 샘가·늪·동굴 구운 바닥 위에서 막지 않는 낱물건(꽃·버섯 그루터기·작은 돌)을 건너뛸지. 갈대는 물 위라 그대로 둔다.
        /// 길(둑길) 바로 옆 칸이나 뒤지기 자리 1칸 안에 놓으면 그림이 둑길·덤불과 겹쳐 튀었다(12-23 사용자 "튀는 오브젝트 다 고쳐").
        /// </summary>
        /// <summary>
        /// 뒤지기 자리 그림을 자리 번호마다 좌우 뒤집고 크기를 조금 달리한다(샘가·늪·동굴). 같은 그림이 똑같이 늘어서 보였다(12-23 시안 지적).
        /// 크기는 0.9·1·1.1배 셋 중 하나. 빈터는 그대로(1배, 안 뒤집음).
        /// </summary>
        public static void SpotLook(HabitatId habitat, int index, out bool flip, out float scale)
        {
            flip = false; scale = 1f;
            if (!HabitatsEnabled || habitat == HabitatId.Glade || index < 0) return;
            flip = (index & 1) == 1;
            int s = index % 3;
            scale = s == 0 ? 1f : s == 1 ? 0.9f : 1.1f;
        }

        public static bool SkipLooseProp(HabitatId habitat, bool isReed, bool nextToPath, bool nearSpot)
        {
            if (!HabitatsEnabled || habitat == HabitatId.Glade || isReed) return false;
            return nextToPath || nearSpot;
        }
        // 서식지 번호(HabitatId) 순서 = 줄 순서. 빈터 줄은 BakedKeys와 같다. 미리 만든 이름(작업 규칙 1번).
        private static readonly string[][] BakedHabitatKeys =
        {
            BakedKeys,
            new[] { "spring_bg_z0", "spring_bg_z1", "spring_bg_z2" },
            new[] { "swamp_bg_z0", "swamp_bg_z1", "swamp_bg_z2" },
            new[] { "cave_bg_z0", "cave_bg_z1", "cave_bg_z2" },
        };

        /// <summary>
        /// 서식지 구역을 구운 바닥 한 장으로 그릴 때 그 그림 이름, 아니면 null. 빈터는 GladeEnabled, 나머지 셋은 HabitatsEnabled를 본다.
        /// 그림은 Resources/NewArt/&lt;서식지&gt;_bg_z&lt;구역&gt;.bytes(구역 칸 지도 × 32px JPG).
        /// </summary>
        public static string BakedHabitatZoneKey(HabitatId habitat, bool zoneMap, int zone)
        {
            // 별빛 숲 구역(구역 번호 3·4)은 어느 서식지에서 들어와도 같은 모양이라 그림 하나(grove_bg_z0·1)를 쓴다
            if (zoneMap && StarGroveRules.IsGroveZone(zone)) return GroveEnabled ? BakedGroveKeys[zone - StarGroveRules.FirstZone] : null;
            int h = (int)habitat;
            if (!zoneMap || zone < 0 || zone >= BakedGladeZones || h < 0 || h >= BakedHabitatKeys.Length) return null;
            bool on = habitat == HabitatId.Glade ? GladeEnabled : HabitatsEnabled;
            return on ? BakedHabitatKeys[h][zone] : null;
        }

        /// <summary>
        /// 구운 바닥 위에 배치 물건(나무·바위·갈대·꽃)을 따로 놓을지. 막힌 벽 칸의 숲·덤불은 바닥에 이미 그렸으니 놓지 않고,
        /// 트인 땅·길 위에 놓인 나무·바위(막는 물건)만 따로 놓는다(바닥에는 안 그렸다).
        /// </summary>
        public static bool DrawPropOverBaked(bool onWallCell) { return !onWallCell; }

        /// <summary>
        /// 서식지별 판단. 샘가·늪·동굴은 트인 땅을 막는 물건(좁은 구석 메우기, 칸마다 나무 하나)도 바닥에 숲 무더기로 구웠다:
        /// 칸마다 나무를 세우면 한 덩어리로 겹쳐 개울을 가렸다(12-23 시안 지적). 그래서 막지 않는 물건(갈대·꽃)만 따로 놓는다.
        /// 빈터는 예전 그대로(막는 나무·바위를 따로 놓는다).
        /// </summary>
        public static bool DrawPropOverBakedHabitat(HabitatId habitat, bool onWallCell, bool blocks)
        {
            if (onWallCell) return false;
            return habitat == HabitatId.Glade || !blocks;
        }
        /// <summary>목동(남·여)을 새 화풍으로. 마을·다른 서식지에서도 바뀐다.</summary>
        public static readonly bool ShepherdEnabled = true;
        /// <summary>
        /// 목동을 그림 네 장 대신 뼈대로 움직인다(ShepherdRig, 12-25 사용자 확정: 목동만, 라비는 다시 디자인하는 중이라 보류).
        /// 끄면 옛 네 장 걷기로 돌아간다. 마을에서 앞·뒷모습으로 걷는 것도 같이 꺼진다.
        /// </summary>
        public static readonly bool ShepherdRigEnabled = true;

        /// <summary>뼈대 목동이 악기를 들고 박에 맞춰 연주하는 자세의 스위치. 끄면 연주하는 동안 옆모습으로 서 있는다.</summary>
        public static readonly bool ShepherdPlayEnabled = true;
        /// <summary>뼈대 목동이 몸을 굽혀 줍는 자세의 스위치. 끄면 줍는 동안 옆모습으로 서 있는다.</summary>
        public static readonly bool ShepherdPickEnabled = true;
        /// <summary>이 그림 키를 뼈대로 그릴지(목동 남·여만).</summary>
        public static bool UsesShepherdRig(string spriteKey)
        {
            return ShepherdRigEnabled && ShepherdEnabled && (spriteKey == ShepherdLookRules.MaleBase || spriteKey == ShepherdLookRules.FemaleBase);
        }
        /// <summary>새 그림이 있는 라비(NewLabi)를 새 화풍으로. 걷기는 몸 전체 튀기(BounceWalkRules).</summary>
        public static readonly bool LabiEnabled = true;
        /// <summary>
        /// 초반 라비(LabiRigTable에 있는 종)를 그림 한 장 튀기기 대신 뼈대로 움직인다(LabiRig, 12-25 사용자 요청). 끄면 튀기기로 돌아가고, 토끼·멧돼지는 옛 그림이 된다.
        /// </summary>
        public static readonly bool LabiRigEnabled = true;
        /// <summary>이 그림 키(monster.&lt;종&gt;…)를 뼈대로 그릴 종의 표, 아니면 null.</summary>
        public static LabiRigEntry LabiRigOf(string spriteKey)
        {
            if (!LabiRigEnabled || !LabiEnabled || spriteKey == null || !spriteKey.StartsWith(MonsterPrefix, System.StringComparison.Ordinal)) return null;
            foreach (var e in LabiRigTable.Entries) if (IsSpecies(spriteKey, e.Species)) return e;
            return null;
        }
        private static bool IsSpecies(string key, string species)
        {
            int end = MonsterPrefix.Length + species.Length;
            return key.Length >= end && string.CompareOrdinal(key, MonsterPrefix.Length, species, 0, species.Length) == 0 && (key.Length == end || key[end] == '.');
        }
        /// <summary>마을 이웃 넷(보리·미루·다온·소소)과 떠돌이 상인을 새 화풍으로. 끄면 이웃은 옛 그림, 상인은 (옛 그림이 없어) 서 있지 않는다.</summary>
        public static readonly bool NeighborsEnabled = true;
        public const string NeighborPrefix = "neighbor.";
        /// <summary>
        /// 캐릭터를 땅과 이어 준다(12-25 사용자 확정): 발 닿는 그림자, 발을 가리는 풀, 걸을 때 풀잎·먼지, 들판 풀포기(GroundBlend·GrassTufts).
        /// 끄면 옛 타원 그림자만 그린다. 테두리·햇빛은 그림 묶음에 이미 그려져 있어 스위치와 상관없다.
        /// </summary>
        public static readonly bool BlendEnabled = true;
        /// <summary>발밑 그림자 칸 이름 앞부분(뒤에 몸 그림 이름). 왼쪽 보기 그림은 몸 그림 이름 + LeftLightSuffix.</summary>
        public const string BlendShadowPrefix = "blend.shadow.", LeftLightSuffix = ".left";
        /// <summary>마을 땅·집·나무·울타리를 새 화풍으로(12-22 사용자 확정 시안). 끄면 옛 그림과 옛 소품 배치로 돌아간다.</summary>
        public static readonly bool VillageEnabled = true;
        public const string VillagePrefix = "village.", BuildingPrefix = "building.";
        /// <summary>마을 땅 한 장(길·개울·연못·물건 그림자까지 구운 것). 배치 표(VillageLayout)로 그렸으니 배치가 바뀌면 다시 굽는다.</summary>
        public const string VillageBackdrop = "village_bg";
        /// <summary>이웃 숨쉬기 장 수와 빠르기. 새 그림은 4장(숨쉬기 + 다온 바람개비·소소 목도리), 옛 그림은 2장. 숨 한 번 길이(1초)는 같다.</summary>
        public static int NeighborIdleFrames { get { return NeighborsEnabled ? 4 : 2; } }
        public static float NeighborIdleFps { get { return NeighborsEnabled ? 4f : 2f; } }

        /// <summary>새 그림(옆·앞·뒤 서 있는 그림 한 장씩)이 준비된 라비.</summary>
        public static readonly string[] NewLabi = { "fox", "sheep", "hawk", "mouse", "bird", "squirrel", "moth", "butterfly", "hedgehog", "owl" };
        public const string MonsterPrefix = "monster.";

        public const string GladePrefix = "habitat.glade.";
        public const string MaleBase = "player.";
        public const string FemaleBase = "player_f.";
        /// <summary>"별빛 무대" 의상을 입은 목동 낱장 이름 앞부분(뒤에 평상복 낱장 이름).</summary>
        public const string StarPrefix = "star.";
        /// <summary>"벨벳 밤무대" 의상을 입은 목동 낱장 이름 앞부분.</summary>
        public const string VelvetPrefix = "velvet.";
        /// <summary>의상 낱장 이름 앞부분. 낱장이 없는 평상복은 null.</summary>
        public static string OutfitPrefix(OutfitSet set) { return set == OutfitSet.StarStage ? StarPrefix : set == OutfitSet.VelvetNight ? VelvetPrefix : null; }
        /// <summary>새 목동 그림에는 아직 연주·줍기·응원 동작이 없다. 옛 픽셀 그림이 섞여 보이지 않게 옆모습 대기 그림으로 대신한다.</summary>
        public const string ActPart = "act.";
        // 미리 합쳐 둔 대신 그림 키(부를 때 문자열을 합치면 새 메모리가 생긴다, 작업 규칙 1번).
        public const string MaleActStandIn = MaleBase + "idle.0", FemaleActStandIn = FemaleBase + "idle.0";

        /// <summary>
        /// 그림 키를 새 그림 묶음의 칸 이름으로. 새 그림을 쓰지 않는 키면 null(옛 그림 표를 본다).
        /// 칸이 실제로 있는지는 has로 본다(묶음에 없는 빈터 그림 — 출구·갈대 등 — 은 옛 그림 그대로).
        /// </summary>
        public static string AtlasKey(string key, System.Func<string, bool> has)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (GladeEnabled && key.StartsWith(GladePrefix, System.StringComparison.Ordinal))
                return has(key) ? key : null;
            if (HabitatsEnabled && key.StartsWith(SpotPrefix, System.StringComparison.Ordinal)) return has(key) ? key : null;
            if (HabitatsEnabled && (key.StartsWith(SpringPrefix, System.StringComparison.Ordinal)
                || key.StartsWith(SwampPrefix, System.StringComparison.Ordinal) || key.StartsWith(CavePrefix, System.StringComparison.Ordinal)))
                return has(key) ? key : null;
            if (key.StartsWith(MonsterPrefix, System.StringComparison.Ordinal)) return LabiKey(key, has);
            if (key.StartsWith(VillagePrefix, System.StringComparison.Ordinal) || key.StartsWith(BuildingPrefix, System.StringComparison.Ordinal))
                return VillageEnabled && has(key) ? key : null;
            if (key.StartsWith(WelcomeAtlasTable.Prefix, System.StringComparison.Ordinal)) return has(key) ? key : null; // 마중 자리
            if (key.StartsWith(OutingAtlasTable.Prefix, System.StringComparison.Ordinal)) return has(key) ? key : null; // 나들이 도구
            if (key.StartsWith(NeighborPrefix, System.StringComparison.Ordinal)) return NeighborsEnabled && has(key) ? key : null;
            if (!ShepherdEnabled) return null;
            if (key.StartsWith(StarPrefix, System.StringComparison.Ordinal) || key.StartsWith(VelvetPrefix, System.StringComparison.Ordinal)) return has(key) ? key : null; // 왼쪽 보기 빛(GroundBlend가 묻는다)
            string b = key.StartsWith(MaleBase, System.StringComparison.Ordinal) ? MaleBase
                : key.StartsWith(FemaleBase, System.StringComparison.Ordinal) ? FemaleBase : null;
            if (b == null) return null;
            if (key.Length > b.Length && string.CompareOrdinal(key, b.Length, ActPart, 0, ActPart.Length) == 0)
                return b == MaleBase ? MaleActStandIn : FemaleActStandIn;
            return has(key) ? key : null;
        }

        /// <summary>새 그림 라비의 종 이름(그 키가 새 그림 라비 것이면), 아니면 null.</summary>
        public static string NewLabiSpecies(string key)
        {
            if (!LabiEnabled || key == null || !key.StartsWith(MonsterPrefix, System.StringComparison.Ordinal)) return null;
            foreach (var sp in NewLabi)
                if (key.Length > MonsterPrefix.Length + sp.Length
                    && string.CompareOrdinal(key, MonsterPrefix.Length, sp, 0, sp.Length) == 0
                    && key[MonsterPrefix.Length + sp.Length] == '.')
                    return sp;
            // 뼈대 그림판에만 있는 라비(토끼·멧돼지)의 서 있는 그림도 새 그림이다(NewArtSprites가 뼈대 그림판에서 잘라 준다)
            var rig = LabiRigOf(key);
            return rig != null && key.Length > MonsterPrefix.Length + rig.Species.Length ? rig.Species : null;
        }

        /// <summary>
        /// 새 그림 라비의 모든 그림 키(대기·걷기·공격·몸짓·루미)를 그 방향의 서 있는 그림 한 장으로. 움직임은 코드가 맡는다.
        /// 루미(색 다른 변종)·몸짓 그림은 아직 새 그림이 없어, 옛 픽셀 그림이 섞이지 않게 같은 그림을 쓴다.
        /// </summary>
        private static string LabiKey(string key, System.Func<string, bool> has)
        {
            var sp = NewLabiSpecies(key);
            if (sp == null) return null;
            string dir = key.Contains("_down") ? "idle_down.0" : key.Contains("_up") ? "idle_up.0" : "idle.0";
            // 왼쪽 보기 빛 그림(GroundBlend가 묻는다). 꼬리를 떼면 오른쪽 빛 그림이 나와 뒤집었을 때 빛이 거꾸로였다.
            if (key.EndsWith(LeftLightSuffix, System.StringComparison.Ordinal)) dir += LeftLightSuffix;
            var k = MonsterPrefix + sp + "." + dir;
            return has(k) ? k : null;
        }

        /// <summary>
        /// 걷는 방향 → 그림 이름 꼬리. 세로로 더 많이 움직이면 앞모습("_down")·뒷모습("_up"), 아니면 옆모습("").
        /// 친구 테스트 지적: 아래로 내려가는데 목동이 옆만 봤다.
        /// </summary>
        public static string FacingSuffix(float moveX, float moveY)
        {
            float ax = moveX < 0 ? -moveX : moveX, ay = moveY < 0 ? -moveY : moveY;
            if (ay <= ax || ay < 0.01f) return "";
            return moveY < 0 ? "_down" : "_up";
        }
    }
}
