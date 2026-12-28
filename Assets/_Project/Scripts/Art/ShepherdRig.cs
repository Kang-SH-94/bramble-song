// 역할: 목동을 그림 네 장 대신 뼈대로 움직여 그린다 — 걸음, 팔 흔들기, 숨쉬기, 눈 깜빡임, 머리카락·배낭·옷자락이 늦게 따라오는 흔들림.
// 붙이는 곳: 코드가 붙인다. Actor.Create(서식지)와 VillageWalker(마을)가 Attach를 부르고, 프레임마다 Tick을 부른다.
//   움직임 계산은 엔진 없는 ShepherdRigMotion·ShepherdRigSpec, 그림은 Resources/NewArt/shepherd_rig_m·f.bytes(art-authoring/shepherd-rig 도구).
// 왜: 목동 움직임이 많이 부족하다는 지적(12-25)과 확정한 "움직임 비교" 시안. 스위치는 NewArtRules.ShepherdRigEnabled.
// 원래 몸(SpriteRenderer)은 지우지 않고 그리기만 끈다: 그림 크기·그림자·투명도·앞뒤 순서를 보는 다른 코드가 그대로 돌고, 뼈대를 못 쓰면 바로 옛 걷기로 돌아간다.
// 성능: 목동 한 명 = 그림판 한 장, 그리기 한 번, 점 약 600개를 옮기는 계산뿐. 처음에 한 번 만들고 매 프레임 새 메모리를 만들지 않는다(작업 규칙 1번).
using BrambleSong.Logic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrambleSong.Art
{
    // 몸 자리·투명도가 정해진 뒤(Actor.LateUpdate)에 맞춘다.
    [DefaultExecutionOrder(50)]
    public sealed class ShepherdRig : MonoBehaviour, IRigBody
    {
        /// <summary>원본 그림 1칸의 세계 크기. 옛 목동 그림(두 배 그림판에서 92칸)과 키가 같다.</summary>
        private const float SourceScale = ShepherdRigView.GameHeight / ShepherdRigView.SourceHeight / Units.HiResArtPixelsPerUnit;
        private const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;

        private readonly ShepherdRigMotion motion = new ShepherdRigMotion();
        private readonly RigAffine[] bones = new RigAffine[ShepherdRigView.BoneCount];
        private SpriteRenderer body;
        private string spriteKey;
        private ShepherdRigView[] views;
        // 악기를 든 그물: 악기마다 처음 들 때 한 번만 만든다(대부분 한두 가지만 쓴다). 번호 = HeldInstrument.
        private readonly ShepherdRigView[][] heldViews = new ShepherdRigView[ShepherdPlayPose.InstrumentCount + 1][];
        private readonly Mesh[][] heldMeshes = new Mesh[ShepherdPlayPose.InstrumentCount + 1][];
        // 방향 × 빛(0 오른쪽 보기, 1 왼쪽 보기). 점 자리만 매 프레임 바뀌고, 그림 자리(UV)는 그대로다.
        private readonly Mesh[] meshes = new Mesh[ShepherdRigView.Count * 2];
        private Vector3[] points;
        private float[] xs, ys;
        private Texture2D texture;
        private int outfit; // 그림판에 입힌 옷 조합(OutfitTintSprites.WornCombo)
        private OutfitSet set; // 입은 의상 세트. 세트마다 부위·관절이 달라 그물부터 새로 만든다
        private Material material;
        private MeshFilter filter;
        private MeshRenderer drawn;
        private Color shownColor;

        /// <summary>지금 뼈대로 그리는지. false면 주인이 옛 그림 걷기를 한다.</summary>
        public bool Active { get; private set; }
        /// <summary>실제로 그리는 것(GroundBlend가 화면에 보이는지 묻는다).</summary>
        public Renderer DrawnBy { get { return drawn; } }
        /// <summary>목동은 뛸 때 주인이 몸 오브젝트를 올리므로(Lift) 따로 떠 있는 높이가 없다.</summary>
        public float FloatHeight { get { return 0f; } }
        /// <summary>방금 Tick에서 발이 땅에 닿았는지(발소리).</summary>
        public bool Stepped { get { return Active && motion.Stepped; } }
        /// <summary>뛰어오른 높이(세계 칸). 주인이 몸을 이만큼 올린다(그림자는 땅에 남는다).</summary>
        public float Lift { get { return Active ? motion.Lift * SourceScale : 0f; } }

        /// <summary>목동 몸 그림에 붙인다. 목동이 아니거나 스위치가 꺼졌거나 그림·셰이더가 없으면 null(옛 걷기 그대로).</summary>
        public static ShepherdRig Attach(SpriteRenderer body, string spriteKey)
        {
            if (body == null || !NewArtRules.UsesShepherdRig(spriteKey)) return null;
            var rig = body.gameObject.AddComponent<ShepherdRig>();
            rig.body = body;
            rig.Use(spriteKey);
            return rig;
        }

        /// <summary>그림이 바뀌었을 수 있을 때(옷장, 남녀) 다시 정한다. 옷 색이 바뀌었으면 그림판만 새 색으로 갈아 끼운다.</summary>
        public void Use(string key)
        {
            bool sameArt = NewArtRules.UsesShepherdRig(key) && SpriteRegistry.Frame(key, "idle", 0) == NewArtSprites.Find(key + ".idle.0");
            if (sameArt && (spriteKey != key || set != OutfitTintSprites.WornSet)) { Clear(); sameArt = Build(key); }
            else if (sameArt && outfit != OutfitTintSprites.WornCombo) Dress();
            Show(sameArt && drawn != null);
        }

        private bool Build(string key)
        {
            bool female = key == ShepherdLookRules.FemaleBase;
            var shader = Shader.Find("Sprites/Default"); // 늘 빌드에 들어가는 셰이더(GraphicsSettings)
            texture = shader != null ? LoadArt(female, out outfit) : null;
            if (texture == null) return false;
            spriteKey = key;
            set = OutfitTintSprites.WornSet;
            material = new Material(shader) { mainTexture = texture, color = Color.white };
            views = ShepherdRigView.Build(female, set);
            MakeMeshes(views, meshes);
            var go = new GameObject("Rig");
            go.transform.SetParent(body.transform, false);
            filter = go.AddComponent<MeshFilter>();
            drawn = go.AddComponent<MeshRenderer>();
            drawn.sharedMaterial = material;
            drawn.shadowCastingMode = ShadowCastingMode.Off;
            drawn.receiveShadows = false;
            shownColor = Color.white;
            Draw();
            return true;
        }

        /// <summary>지금 입은 옷의 부위 그림판. 부른 쪽이 다 쓰면 지운다. 큰 장면의 목동(ShepherdStand)도 같은 그림을 쓴다.</summary>
        internal static Texture2D LoadArt(bool female, out int outfit)
        {
            outfit = OutfitTintSprites.WornCombo;
            var set = OutfitTintSprites.WornSet;
            if (set == OutfitSet.StarStage) return NewArtSprites.LoadRigTexture(female ? "NewArt/shepherd_rig_star_f" : "NewArt/shepherd_rig_star_m");
            if (set == OutfitSet.VelvetNight) return NewArtSprites.LoadRigTexture(female ? "NewArt/shepherd_rig_velvet_f" : "NewArt/shepherd_rig_velvet_m");
            return OutfitTintSprites.LoadRig(female ? "NewArt/shepherd_rig_f" : "NewArt/shepherd_rig_m", female, outfit);
        }

        // 부위 자리는 그대로라 그물은 두고 그림판만 바꾼다
        private void Dress()
        {
            var next = LoadArt(spriteKey == ShepherdLookRules.FemaleBase, out outfit);
            if (next == null) return;
            Destroy(texture);
            texture = next;
            material.mainTexture = next;
        }

        private void MakeMeshes(ShepherdRigView[] from, Mesh[] to)
        {
            int most = points != null ? points.Length : 0;
            for (int v = 0; v < from.Length; v++)
            {
                most = Mathf.Max(most, from[v].VertexCount);
                for (int left = 0; left < 2; left++) to[v * 2 + left] = MakeMesh(from[v], left == 1);
            }
            if (points != null && points.Length >= most) return;
            points = new Vector3[most];
            xs = new float[most];
            ys = new float[most];
        }

        private Mesh MakeMesh(ShepherdRigView view, bool left)
        {
            var uv = new Vector2[view.VertexCount];
            var white = new Color32[view.VertexCount];
            for (int i = 0; i < uv.Length; i++)
            {
                uv[i] = left ? new Vector2(view.LeftU[i], view.LeftV[i]) : new Vector2(view.U[i], view.V[i]);
                white[i] = new Color32(255, 255, 255, 255); // 셰이더가 점 색을 곱하므로 흰색을 넣어 둔다
            }
            var mesh = new Mesh { name = "ShepherdRig" };
            mesh.MarkDynamic();
            mesh.vertices = new Vector3[view.VertexCount];
            mesh.uv = uv;
            mesh.colors32 = white;
            mesh.triangles = view.Triangles;
            // 그물의 앞뒤 순서는 이 상자의 가운데로 정해진다. 옛 몸 그림과 같은 자리(발밑 또는 그림 가운데)에 두어, 나무·이웃과의 순서가 그대로이게 한다.
            // 자세마다 상자를 다시 재면 걸을 때 순서가 흔들린다.
            float middle = body.spriteSortPoint == SpriteSortPoint.Center && body.sprite != null ? body.sprite.bounds.center.y : 0f;
            mesh.bounds = new Bounds(new Vector3(0f, middle, 0f), new Vector3(3f, 5f, 0.1f));
            return mesh;
        }

        /// <summary>
        /// 한 프레임 움직인다. 주인이 멈춤(일시정지)이 아닐 때만 부른다. walk는 걷는 빠르기(0 서 있음, 1 보통), suffix는 앞·뒷모습("_down"/"_up").
        /// 돌려주는 값은 지금 걸음과 가장 비슷한 옛 걷기 장(0~3): 주인이 몸 그림을 이 장으로 두면 발밑 그림자가 걸음을 따라간다.
        /// </summary>
        public int Tick(float dt, float walk, string suffix, bool flipX)
        {
            if (!Active) return 0;
            motion.Step(dt, walk, suffix == "_down" ? ShepherdRigView.Front : suffix == "_up" ? ShepherdRigView.Back : ShepherdRigView.Side, flipX);
            Draw();
            return motion.WalkFrame;
        }

        /// <summary>
        /// 악기를 든다(None이면 내려놓는다). sounding이면 beat(노래의 박)에 맞춰 연주한다. 매 프레임 Tick보다 먼저 부른다.
        /// 악기를 든 모습으로 그리면 true, 스위치가 꺼졌거나 맨손이면 false.
        /// </summary>
        public bool Hold(HeldInstrument held, bool sounding, float beat)
        {
            if (!Active) return false;
            if (!NewArtRules.ShepherdPlayEnabled) held = HeldInstrument.None;
            int i = (int)held;
            if (i > 0) NeedHeld(held);
            motion.Hold(held, sounding, beat);
            return i > 0;
        }

        // 이 악기를 든 그물(None이면 앞으로 뻗는 맨손 그물)을 처음 쓸 때 한 번만 만든다
        private void NeedHeld(HeldInstrument held)
        {
            int i = (int)held;
            if (heldViews[i] != null) return;
            heldViews[i] = ShepherdRigView.BuildHeld(spriteKey == ShepherdLookRules.FemaleBase, held, set);
            heldMeshes[i] = new Mesh[meshes.Length];
            MakeMeshes(heldViews[i], heldMeshes[i]);
        }
        /// <summary>기뻐서 한 번 뛴다.</summary>
        public void Cheer() { if (Active) motion.Cheer(); }
        /// <summary>몸을 굽혀 줍는다(low: 땅바닥, 아니면 덤불 높이). 뼈대로 보여 줄 수 없으면 false.</summary>
        public bool Pick(bool low)
        {
            if (!Active || !NewArtRules.ShepherdPickEnabled) return false;
            NeedHeld(HeldInstrument.None);
            motion.Pick(low);
            return true;
        }

        private void Draw()
        {
            int held = (int)motion.Held;
            // 앞·뒷모습으로 주울 때는 팔뚝이 몸 앞에 있는 그물(0번)을 쓴다
            bool heldMesh = held > 0 || (motion.ReachesInFront && heldViews[0] != null); // 줍는 중에 옷을 갈아입으면 그물이 비어 있을 수 있다
            var view = (heldMesh ? heldViews[held] : views)[motion.View];
            motion.Pose(view.Joints, bones);
            view.Skin(bones, SourceScale, motion.EyesShut, xs, ys);
            // 왼쪽 보기는 좌우를 뒤집고, 빛을 반대로 그려 둔 그림을 쓴다: 뒤집혀도 햇빛은 왼쪽 위에서 온다.
            float side = motion.FlipX ? -1f : 1f;
            for (int i = 0; i < view.VertexCount; i++) points[i] = new Vector3(xs[i] * side, ys[i], 0f);
            var mesh = (heldMesh ? heldMeshes[held] : meshes)[motion.View * 2 + (motion.FlipX ? 1 : 0)];
            mesh.SetVertices(points, 0, view.VertexCount, Quiet);
            if (filter.sharedMesh != mesh) filter.sharedMesh = mesh;
        }

        private void Show(bool on)
        {
            Active = on;
            if (body != null) body.forceRenderingOff = on;
            if (drawn != null) drawn.enabled = on && body.enabled;
        }

        private void LateUpdate()
        {
            if (!Active || body == null) return;
            // 다른 코드는 몸 그림(SpriteRenderer)만 안다: 켜짐·투명도·그리는 층을 그대로 따라간다.
            if (drawn.enabled != body.enabled) drawn.enabled = body.enabled;
            if (drawn.sortingOrder != body.sortingOrder) drawn.sortingOrder = body.sortingOrder;
            if (drawn.sortingLayerID != body.sortingLayerID) drawn.sortingLayerID = body.sortingLayerID;
            var c = body.color;
            if (c != shownColor) { shownColor = c; material.color = c; }
        }

        private void Clear()
        {
            if (drawn != null) Destroy(drawn.gameObject);
            drawn = null;
            Clear(meshes);
            for (int i = 0; i < heldMeshes.Length; i++)
            {
                if (heldMeshes[i] != null) Clear(heldMeshes[i]);
                heldMeshes[i] = null;
                heldViews[i] = null;
            }
            motion.Hold(HeldInstrument.None, false, 0f); // 남녀가 바뀌면 새 그물을 만들 때까지 맨손
            if (material != null) Destroy(material);
            if (texture != null) Destroy(texture);
            material = null;
            texture = null;
            spriteKey = null;
        }

        private static void Clear(Mesh[] list)
        {
            for (int i = 0; i < list.Length; i++) { if (list[i] != null) Destroy(list[i]); list[i] = null; }
        }

        private void OnDestroy() { Clear(); }
    }
}
