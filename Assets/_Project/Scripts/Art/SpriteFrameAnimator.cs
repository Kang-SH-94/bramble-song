// 역할: 그림 키의 동작(대기·걷기)을 SpriteRenderer에 차례로 보여 준다. Animator보다 가볍다(괴물이 많아도 부담이 적다).
// 붙이는 곳: 괴물·플레이어처럼 움직이는 것의 SpriteRenderer가 있는 오브젝트.
// 쓰는 법: SetSprite("monster.fox"), Play("walk"), FacingLeft = true. 걸음 빠르기에 맞춰 PlaybackSpeed를 바꾼다.
using UnityEngine;

namespace BrambleSong.Art
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SpriteFrameAnimator : MonoBehaviour
    {
        [SerializeField, Tooltip("그림 이름(키 앞부분). 예: monster.fox, player")] private string spriteName = "player";
        [SerializeField, Tooltip("처음 틀 동작. 예: idle")] private string startAnimation = "idle";

        private SpriteRenderer spriteRenderer;
        private Sprite[] frames = new Sprite[0];
        private float framesPerSecond;
        private float timer;
        private int frameIndex;
        private string currentAnimation;

        /// <summary>1이면 원래 빠르기. 걸음이 빨라지면 같이 올려 발이 미끄러져 보이지 않게 한다.</summary>
        public float PlaybackSpeed { get; set; } = 1f;

        /// <summary>그림은 오른쪽을 보고 그렸다. 왼쪽으로 갈 때 뒤집는다(그림을 새로 그리지 않고 좌우만 바꾼다).</summary>
        public bool FacingLeft
        {
            get { return spriteRenderer != null && spriteRenderer.flipX; }
            set { if (spriteRenderer != null) spriteRenderer.flipX = value; }
        }

        public string CurrentAnimation { get { return currentAnimation; } }

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void Start()
        {
            if (currentAnimation == null) Play(startAnimation);
        }

        /// <summary>그림 이름을 바꾼다(변종이면 "monster.fox.variant").</summary>
        public void SetSprite(string newSpriteName)
        {
            if (newSpriteName == spriteName && currentAnimation != null) return;
            spriteName = newSpriteName;
            var anim = currentAnimation ?? startAnimation;
            currentAnimation = null;
            Play(anim);
        }

        /// <summary>같은 동작이면 아무것도 안 한다. 그래서 매 프레임 불러도 새 메모리를 쓰지 않는다.</summary>
        public void Play(string animation)
        {
            if (animation == currentAnimation) return;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            currentAnimation = animation;
            // 문자열 합치기는 동작이 바뀔 때만 한 번
            var key = spriteName + "." + animation;
            frames = PixelArtLibrary.FramesOf(key);
            framesPerSecond = PixelArtLibrary.FpsOf(key);
            frameIndex = 0;
            timer = 0f;
            ShowFrame();
        }

        private void Update()
        {
            if (frames.Length < 2 || framesPerSecond <= 0f) return;
            timer += Time.deltaTime * PlaybackSpeed;
            float step = 1f / framesPerSecond;
            while (timer >= step)
            {
                timer -= step;
                frameIndex = (frameIndex + 1) % frames.Length;
                ShowFrame();
            }
        }

        private void ShowFrame()
        {
            if (frames.Length > 0 && frames[frameIndex] != null) spriteRenderer.sprite = frames[frameIndex];
        }
    }
}
