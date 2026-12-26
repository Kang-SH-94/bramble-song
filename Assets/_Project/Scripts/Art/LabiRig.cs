// 역할: 라비를 그림 한 장 튀기기 대신 뼈대로 움직여 그린다 — 종마다 깡충 뛰기·뒤뚱 걷기·네 발 걷기·날갯짓, 늦게 따라오는 귀·꼬리, 가만히 있을 때 숨쉬기와 갸웃.
// 붙이는 곳: 코드가 붙인다. Actor.Create(서식지)와 PenMonster·CompanionFollower(마을)가 Attach를 부르고, 프레임마다 Tick을 부른다.
//   움직임 계산은 엔진 없는 LabiRigMotion·LabiRigView, 종마다의 표와 그림은 LabiRigTable·Resources/NewArt/labi_rig.bytes(art-authoring/labi-rig 도구).
// 왜: 초반 라비에 뼈대 움직임을 넣어 달라는 요청(12-25). 스위치는 NewArtRules.LabiRigEnabled.
// 원래 몸(SpriteRenderer)은 지우지 않고 그리기만 끈다(ShepherdRig와 같은 이유): 그림 크기·그림자·투명도·앞뒤 순서를 보는 다른 코드가 그대로 돈다.
// 성능: 그림판과 재질은 모든 라비가 한 벌을 같이 쓴다. 한 마리 = 점 300~420개를 옮기는 계산과 그리기 한 번이고, 화면 밖이면 점을 옮기지 않는다. 매 프레임 새 메모리를 만들지 않는다(작업 규칙 1번).
using System.Collections.Generic;
using BrambleSong.Logic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrambleSong.Art
{
    // 몸 투명도·켜짐이 정해진 뒤(Actor.LateUpdate)에 맞춘다.
    [DefaultExecutionOrder(50)]
    public sealed class LabiRig : MonoBehaviour, IRigBody
    {
        private const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;

        // 종마다 한 번만 만드는 그물 모양(점마다 뼈 무게). 여러 마리가 같이 읽기만 한다.
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Dictionary<LabiRigEntry, LabiRigView[]> shapes = new Dictionary<LabiRigEntry, LabiRigView[]>();
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Material material;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int born;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            shapes.Clear();
            material = null;
            born = 0;
        }

        private readonly RigAffine[] bones = new RigAffine[LabiRigView.BoneCount];
        // 방향 × 빛(0 오른쪽 보기, 1 왼쪽 보기). 그 방향을 처음 볼 때 만든다.
        private readonly Mesh[] meshes = new Mesh[ShepherdRigView.Count * 2];
        private readonly Color32[] meshColors = new Color32[ShepherdRigView.Count * 2];
        private LabiRigEntry entry;
        private LabiRigMotion motion;
        private LabiRigView[] views;
        private SpriteRenderer body;
        private Transform foot;
        private Vector2 lastFoot;
        private float pace, height, natural;
        private LabiKidShape kid; // 새끼면 큰 머리·짧은 다리 비율, 다 컸으면 null
        private Vector3[] points;
        private Color32[] colors;
        private float[] xs, ys;
        private readonly Sprite[] stills = new Sprite[ShepherdRigView.Count]; // 그 방향의 서 있는 그림(그려지지 않는다: 그림자·머리 높이를 보는 코드용)
        private MeshFilter filter;
        private MeshRenderer drawn;

        public bool Active { get; private set; }
        public Renderer DrawnBy { get { return drawn; } }
        public float FloatHeight { get { return Active ? motion.Lift * height : 0f; } }

        /// <summary>라비 몸 그림에 붙인다. foot은 땅에 닿은 자리(걷는 빠르기를 잰다). 표에 없는 종이거나 스위치가 꺼졌거나 그림이 없으면 null(옛 움직임 그대로).</summary>
        /// <param name="kidSpecies">새끼면 종 이름(새끼 비율로 그린다). 몸 크기는 부른 쪽이 오브젝트 배율(LabiKidShape.Size)로 줄인다.</param>
        public static LabiRig Attach(SpriteRenderer body, Transform foot, string spriteKey, string kidSpecies = null)
        {
            if (body == null) return null;
            var entry = NewArtRules.LabiRigOf(spriteKey);
            if (entry == null || !Prepare()) return null;
            var rig = body.gameObject.AddComponent<LabiRig>();
            if (kidSpecies != null) rig.kid = LabiKidShape.Of(kidSpecies);
            rig.Setup(body, foot, entry, spriteKey);
            return rig;
        }

        private static bool Prepare()
        {
            if (material != null) return true;
            var texture = NewArtSprites.LabiRigTexture();
            var shader = Shader.Find("Sprites/Default"); // 늘 빌드에 들어가는 셰이더(GraphicsSettings)
            if (texture == null || shader == null) return false;
            material = new Material(shader) { name = "LabiRig", mainTexture = texture, color = Color.white };
            return true;
        }

        private void Setup(SpriteRenderer bodyRenderer, Transform footTransform, LabiRigEntry e, string spriteKey)
        {
            stills[ShepherdRigView.Side] = SpriteRegistry.Frame(spriteKey, "idle", 0);
            stills[ShepherdRigView.Front] = SpriteRegistry.Frame(spriteKey, "idle_down", 0);
            stills[ShepherdRigView.Back] = SpriteRegistry.Frame(spriteKey, "idle_up", 0);
            body = bodyRenderer;
            foot = footTransform;
            entry = e;
            lastFoot = foot.position;
            height = e.GameHeight / Units.HiResArtPixelsPerUnit;
            var gait = kid != null ? LabiKidShape.GaitOf(e.Gait) : e.Gait;
            natural = LabiRigMotion.NaturalSpeed(gait, kid != null ? height * kid.Size : height);
            motion = new LabiRigMotion(gait, ++born); // 번호가 달라 무리가 똑같이 움직이지 않는다
            if (!shapes.TryGetValue(e, out views))
            {
                views = new LabiRigView[e.Shapes.Length];
                for (int i = 0; i < views.Length; i++) views[i] = new LabiRigView(e.Shapes[i]);
                shapes[e] = views;
            }
            int count = 0; // 오린 다리가 있는 방향은 점이 더 많다: 가장 많은 방향에 맞춰 한 번만 만든다
            foreach (var v in views) count = Mathf.Max(count, v.VertexCount);
            points = new Vector3[count];
            colors = new Color32[count];
            xs = new float[count];
            ys = new float[count];
            var go = new GameObject("Rig");
            go.transform.SetParent(body.transform, false);
            filter = go.AddComponent<MeshFilter>();
            drawn = go.AddComponent<MeshRenderer>();
            drawn.sharedMaterial = material;
            drawn.shadowCastingMode = ShadowCastingMode.Off;
            drawn.receiveShadows = false;
            Active = true;
            body.forceRenderingOff = true;
            Draw();
            Follow();
        }

        private Mesh MakeMesh(LabiRigView view, bool left)
        {
            var uv = new Vector2[view.VertexCount];
            for (int i = 0; i < uv.Length; i++) uv[i] = left ? new Vector2(view.LeftU[i], view.LeftV[i]) : new Vector2(view.U[i], view.V[i]);
            var mesh = new Mesh { name = "LabiRig" };
            mesh.MarkDynamic();
            mesh.SetVertices(points, 0, view.VertexCount);
            mesh.uv = uv;
            mesh.SetColors(colors, 0, view.VertexCount);
            mesh.triangles = view.Triangles;
            // 앞뒤 순서는 이 상자의 가운데로 정해진다. 옛 몸 그림과 같은 자리(발밑 또는 그림 가운데)에 고정한다: 뛰거나 날아도 순서가 흔들리지 않는다.
            float middle = body.spriteSortPoint == SpriteSortPoint.Center && body.sprite != null ? body.sprite.bounds.center.y : 0f;
            mesh.bounds = new Bounds(new Vector3(0f, middle, 0f), new Vector3(4f, 5f, 0.1f));
            return mesh;
        }

        /// <summary>한 프레임 움직인다. 주인이 멈춤(일시정지)이 아닐 때만 부른다. suffix는 앞·뒷모습("_down"/"_up"), 옆모습이면 "".</summary>
        /// <param name="tilesPerSecond">진짜 빠르기를 아는 주인(그림 격자에 맞춰 놓는 마을 동료)이 준다. 음수면 옮겨 간 거리로 잰다.</param>
        public void Tick(float dt, bool moving, string suffix, bool flipX, float tilesPerSecond = -1f)
        {
            if (!Active || dt <= 0f) return;
            // 걷는 빠르기는 실제로 옮겨 간 거리로 잰다: 천천히 걷는 무리와 뛰어 따라오는 동료의 걸음이 저절로 맞는다.
            Vector2 at = foot.position;
            float moved = tilesPerSecond >= 0f ? tilesPerSecond : (at - lastFoot).magnitude / dt;
            lastFoot = at;
            float want = moving ? Mathf.Clamp(moved / natural, 0.5f, LabiRigMotion.MaxWalk) : 0f;
            pace = moving && pace > 0f ? Mathf.Lerp(pace, want, Mathf.Min(1f, dt * 8f)) : want;
            int view = suffix == "_down" ? ShepherdRigView.Front : suffix == "_up" ? ShepherdRigView.Back : ShepherdRigView.Side;
            motion.Step(dt, pace, view, flipX);
            if (body.sprite != stills[view]) body.sprite = stills[view];
            body.flipX = flipX;
            if (drawn.isVisible) Draw(); // 화면 밖에서는 시간만 흐르고 그물은 쉰다. 상자는 몸을 따라가므로 들어오면 바로 보인다
        }

        /// <summary>기뻐서 두 번 뛴다.</summary>
        public void Cheer() { if (Active) motion.Cheer(); }

        /// <summary>박자에 맞춰 까딱한다.</summary>
        public void Beat() { if (Active) motion.Beat(); }

        /// <summary>덮치기: windup초 동안 몸을 당겨 예고하고 앞으로 내지른다.</summary>
        public void Lunge(float windup) { if (Active) motion.Lunge(windup); }

        private void Draw()
        {
            var view = views[motion.View];
            int at = motion.View * 2 + (motion.FlipX ? 1 : 0);
            Color32 want = body.color;
            if (meshes[at] == null) { Fill(want); meshes[at] = MakeMesh(view, motion.FlipX); meshColors[at] = want; }
            motion.Pose(view.Shape, bones);
            if (kid != null) view.SkinKid(bones, height, kid, motion.View, xs, ys);
            else view.Skin(bones, height, xs, ys);
            // 왼쪽 보기는 좌우를 뒤집고, 빛을 반대로 그려 둔 그림을 쓴다: 뒤집혀도 햇빛은 왼쪽 위에서 온다.
            float side = motion.FlipX ? -1f : 1f, up = motion.Lift * height;
            for (int i = 0; i < view.VertexCount; i++) points[i] = new Vector3(xs[i] * side, ys[i] + up, 0f);
            var mesh = meshes[at];
            mesh.SetVertices(points, 0, view.VertexCount, Quiet);
            if (filter.sharedMesh != mesh) filter.sharedMesh = mesh;
        }

        private void Fill(Color32 c) { for (int i = 0; i < colors.Length; i++) colors[i] = c; }

        private void LateUpdate() { if (Active && body != null) Follow(); }

        /// <summary>다른 코드는 몸 그림(SpriteRenderer)만 안다: 켜짐·투명도·그리는 층을 그대로 따라간다. 투명도는 점 색에 넣어 재질을 같이 쓴다.</summary>
        private void Follow()
        {
            if (drawn.enabled != body.enabled) drawn.enabled = body.enabled;
            if (drawn.sortingOrder != body.sortingOrder) drawn.sortingOrder = body.sortingOrder;
            if (drawn.sortingLayerID != body.sortingLayerID) drawn.sortingLayerID = body.sortingLayerID;
            int at = motion.View * 2 + (motion.FlipX ? 1 : 0);
            Color32 c = body.color;
            var had = meshColors[at];
            if (meshes[at] == null || (c.r == had.r && c.g == had.g && c.b == had.b && c.a == had.a)) return;
            Fill(c);
            meshes[at].SetColors(colors, 0, views[motion.View].VertexCount, Quiet);
            meshColors[at] = c;
        }

        private void OnDestroy()
        {
            for (int i = 0; i < meshes.Length; i++) if (meshes[i] != null) Destroy(meshes[i]);
        }
    }
}
