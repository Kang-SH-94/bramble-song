// 역할: 큰 화면 장면(우두머리전)에 목동을 뼈대 그림으로 세운다. 지금 입은 옷과 든 악기 그대로, 왼쪽을 보고 박에 맞춰 연주한다.
// 붙이는 곳: 없음 (BossSceneCast가 만들고 지운다). 움직임은 세계의 목동(ShepherdRig)과 같은 ShepherdRigMotion이다.
// 왜 그물을 바로 그리나: 세계의 목동은 화면 칸(OnGUI)보다 늘 아래에 그려져 풍경 그림에 덮인다. 칸을 그리는 차례에 그물을 직접 그려야 풍경 위, 안내 칸 아래에 선다.
// 성능: 그림판 한 장·그리기 한 번. 처음 그릴 때 한 번 만들고 매 프레임 새 메모리를 만들지 않는다.
using BrambleSong.Logic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrambleSong.Art
{
    public sealed class ShepherdStand
    {
        private const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;

        private readonly ShepherdRigMotion motion = new ShepherdRigMotion();
        private readonly RigAffine[] bones = new RigAffine[ShepherdRigView.BoneCount];
        private readonly HeldInstrument held;
        private ShepherdRigView view;
        private Mesh mesh;
        private Material material;
        private Texture2D texture;
        private Vector3[] points;
        private float[] xs, ys;
        private bool built;
        private float lastTime;

        public ShepherdStand(HeldInstrument held) { this.held = NewArtRules.ShepherdPlayEnabled ? held : HeldInstrument.None; }

        /// <summary>(x, foot)는 발 자리, height는 키(화면 픽셀). time은 멈추면 같이 멈추는 시계. Repaint 때만 부른다.</summary>
        public void Draw(float x, float foot, float height, float time, bool playing, float beat)
        {
            if (!built) Build(time);
            if (mesh == null) { DrawPicture(x, foot, height); return; }
            float dt = Mathf.Clamp(time - lastTime, 0f, 0.05f);
            lastTime = time;
            motion.Hold(held, playing, beat);
            motion.Step(dt, 0f, ShepherdRigView.Side, true);
            motion.Pose(view.Joints, bones);
            view.Skin(bones, height / ShepherdRigView.SourceHeight, motion.EyesShut, xs, ys);
            float side = motion.FlipX ? -1f : 1f;
            for (int i = 0; i < view.VertexCount; i++) points[i] = new Vector3(xs[i] * side, -ys[i], 0f); // 화면 칸은 아래로 갈수록 y가 커진다
            mesh.SetVertices(points, 0, view.VertexCount, Quiet);
            if (material.SetPass(0)) Graphics.DrawMeshNow(mesh, Matrix4x4.Translate(new Vector3(x, foot, 0f)));
        }

        private void Build(float time)
        {
            built = true; // 못 만들어도 매 프레임 다시 하지 않는다
            lastTime = time;
            string key = ShepherdArt.Base;
            var shader = NewArtRules.UsesShepherdRig(key) ? Shader.Find("Sprites/Default") : null; // 늘 빌드에 들어가는 셰이더(GraphicsSettings)
            if (shader == null) return;
            bool female = key == ShepherdLookRules.FemaleBase;
            int combo;
            texture = ShepherdRig.LoadArt(female, out combo);
            if (texture == null) return;
            var set = OutfitTintSprites.WornSet;
            view = (held == HeldInstrument.None ? ShepherdRigView.Build(female, set) : ShepherdRigView.BuildHeld(female, held, set))[ShepherdRigView.Side];
            material = new Material(shader) { mainTexture = texture, color = Color.white };
            int n = view.VertexCount;
            points = new Vector3[n];
            xs = new float[n];
            ys = new float[n];
            var uv = new Vector2[n];
            var white = new Color32[n];
            for (int i = 0; i < n; i++)
            {
                uv[i] = new Vector2(view.LeftU[i], view.LeftV[i]); // 왼쪽 보기용 그림: 뒤집혀도 햇빛은 왼쪽 위에서 온다
                white[i] = new Color32(255, 255, 255, 255);
            }
            mesh = new Mesh { name = "ShepherdStand" };
            mesh.MarkDynamic();
            mesh.vertices = points;
            mesh.uv = uv;
            mesh.colors32 = white;
            mesh.triangles = view.Triangles;
            // 처음부터 왼쪽을 본 채 악기를 들고 있게: 돌아서고 꺼내는 동작을 미리 지나 보낸다
            motion.Hold(held, false, 0f);
            for (int i = 0; i < 30; i++) motion.Step(0.05f, 0f, ShepherdRigView.Side, true);
        }

        // 뼈대를 못 쓸 때(스위치·그림 없음): 옷장 큰 그림의 첫 칸을 세운다
        private static void DrawPicture(float x, float foot, float height)
        {
            var tex = LabiGroup.ShepherdPicture();
            if (tex == null) return;
            float w = height * LabiGroupRules.ShepherdAspect;
            GUI.DrawTextureWithTexCoords(new Rect(x - w / 2, foot - height, w, height), tex, new Rect(1f / OutfitTintSprites.PortraitFrames, 0, -1f / OutfitTintSprites.PortraitFrames, 1));
        }

        /// <summary>코드로 만든 것은 Unity가 저절로 지우지 않는다.</summary>
        public void Dispose()
        {
            if (mesh == null && built) OutfitTintSprites.DropPortrait();
            if (mesh != null) Object.Destroy(mesh);
            if (material != null) Object.Destroy(material);
            if (texture != null) Object.Destroy(texture);
            mesh = null;
            material = null;
            texture = null;
        }
    }
}
