// 역할: 밤 언덕의 나래와 버섯고슴도치. 그림을 놓고, 가까이 가면 노래를 멈추고, 가락을 끝까지 불러 주면 만나고, 고슴도치가 마음을 여는 모습을 보인다.
// 붙이는 곳: 없음 (보통 C# 클래스). HabitatEvents가 NaraeHill 사건일 때 만들고 매 프레임 Update를 부른다.
// 듣고 따라 부르는 놀이 자체는 노래하는 돌(HabitatEvents)의 것을 그대로 쓴다. 단계와 저장은 NaraeSongRules가 정한다.
// 왜 두 번 부르나: 첫 번째는 나래에게("네 노래를 들었다"), 두 번째는 나래와 함께 고슴도치에게 들려준다(테이밍 창 없이, 나래의 친구가 된다).
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using BrambleSong.Village;
using UnityEngine;

namespace BrambleSong
{
    public sealed class NaraeHill
    {
        /// <summary>노래를 들을 수 있는 거리(타일)와, 이보다 가까우면 놀라 멈추는 거리. 만난 뒤에는 가까워도 된다.</summary>
        public const float HearRange = 4.5f, ShyRange = 2f;
        private const float NoticeRange = 8f;
        // 고슴도치가 처음 서는 곳과 마음을 연 뒤 서는 곳(나래에게서 오른쪽으로 몇 타일). 한 토막 맞힐 때마다 조금씩 다가온다.
        private const float FriendFar = 2.4f, FriendNear = 0.9f;
        private const float FriendWalkSpeed = 0.7f; // 물 흐르듯 천천히(통통 튀지 않게, 사용자 소감)
        private const float FriendAppearDelay = 2.6f; // 만난 말을 읽을 틈

        private readonly SpriteRenderer narae;
        private readonly Vector2 pos;
        private SpriteRenderer friend;
        private float friendX;
        private float friendAt = -1;
        private bool noticed, shyTold, friendTold;

        public NaraeHill(Transform parent, Vector2 pos, SaveData save)
        {
            this.pos = pos;
            narae = HabitatWorld.Place(parent, "neighbor.narae.idle.0", pos);
            narae.gameObject.AddComponent<NeighborIdle>().Setup("narae", false, 0f);
            // 지난밤에 만나고 돌아간 사람은 고슴도치부터 이어서 한다.
            if (NaraeSongRules.Stage(save) == NaraeStage.Friend) PlaceFriend(parent);
        }

        public Vector2 Top { get { return HabitatController.TopOf(narae, pos, 1.5f); } }
        private Vector2 FriendTop { get { return friend != null ? HabitatController.TopOf(friend, friend.transform.position, 1f) : Top; } }

        /// <summary>지금 여기서 귀를 기울일 수 있는지. 아직 못 만났으면 조금 떨어져야 하고, 고슴도치가 나오기를 기다리는 동안은 안 된다.</summary>
        public bool CanListen(SaveData save, Vector2 player)
        {
            float d = Vector2.Distance(player, pos);
            if (d > HearRange || friendAt >= 0) return false;
            var stage = NaraeSongRules.Stage(save);
            return stage == NaraeStage.Friend || (stage == NaraeStage.Hill && d >= ShyRange);
        }

        public void Update(HabitatController ctrl, SaveData save, float dt, bool busy)
        {
            var stage = NaraeSongRules.Stage(save);
            float d = Vector2.Distance(ctrl.Player.transform.position, pos);
            if (!noticed && d < NoticeRange && ctrl.InView(pos, 0.5f))
            {
                noticed = true;
                if (stage == NaraeStage.Hill) ctrl.SayAt(Hud.Text("narae.hill.appear", "작은 노랫소리가 들려요. 놀라지 않게 조금 떨어져서 귀를 기울여 봐요."), Top);
            }
            if (stage == NaraeStage.Hill && !busy && !shyTold && d < ShyRange)
            {
                shyTold = true;
                ctrl.SayAt(Hud.Text("narae.hill.shy", "인기척에 노래가 뚝 멈췄어요. 몇 걸음 떨어져서 들어 봐요."), Top);
            }
            if (d > HearRange) shyTold = false; // 멀어졌다 다시 다가오면 한 번 더 알려 준다
            if (friendAt >= 0 && ctrl.Elapsed >= friendAt)
            {
                friendAt = -1;
                PlaceFriend(narae.transform.parent);
                AudioService.PlaySfx(SoundKeys.BushRustle, 0.7f);
            }
            if (friend == null) return;
            if (!friendTold && stage == NaraeStage.Friend && d < NoticeRange && ctrl.InView(friend.transform.position, 0.5f))
            {
                friendTold = true;
                ctrl.SayAt(Hud.Text("narae.friend.appear", "버섯고슴도치가 가시를 세우고 웅크렸어요. 나래와 함께 노래를 들려줘요."), FriendTop);
            }
            var p = friend.transform.position;
            float x = Mathf.MoveTowards(p.x, pos.x + friendX, FriendWalkSpeed * dt);
            if (x != p.x) friend.transform.position = new Vector3(x, p.y, p.z);
        }

        /// <summary>따라 부르기에서 한 토막 맞혔다: 고슴도치가 조금 다가온다.</summary>
        public void Step(int done, int total)
        {
            if (friend != null) friendX = Mathf.Lerp(FriendFar, FriendNear, done / (float)total);
        }

        /// <summary>가락을 끝까지 불렀다. 더 할 것이 남았으면 true(다시 들을 수 있게 돌려놓는다).</summary>
        public bool Finished(HabitatController ctrl, SaveData save)
        {
            AudioService.PlaySfx(SoundKeys.CalmHarmony);
            if (NaraeSongRules.Meet(save))
            {
                ctrl.Root.StoreSave();
                ctrl.SayAt(Hud.Text("narae.hill.met", "나래: 내 노래를 끝까지 불러 준 사람은 처음이에요. 라비들은 내가 노래하자 모두 달아났는데…"), Top);
                friendAt = ctrl.Elapsed + FriendAppearDelay;
                PlayJournal.Write("나래", "언덕에서 만남");
                return true;
            }
            if (!NaraeSongRules.Befriend(save)) return false;
            ctrl.Root.StoreSave();
            narae.GetComponent<NeighborIdle>().Setup("narae_smile", false, 0f); // 목도리를 내리고 웃는다
            HabitatFx.Hearts(ctrl.transform, FriendTop);
            ctrl.SayAt(Hud.Text("narae.friend.done", "나래: 달아나지 않았어… 내 노래를 듣고 있었구나! 마을에 내려가서도 불러 볼게요."), Top);
            // 목동 머리 위 띠로 띄우면 바로 옆 나래와 고슴도치를 덮어 가장 중요한 순간이 안 보인다: 이 줄만 구석에 둔다.
            ctrl.Say(Hud.Text("narae.friend.reward", "버섯고슴도치가 가시를 눕히고 나래의 친구가 됐어요!"));
            PlayJournal.Write("나래", "고슴도치와 친구");
            return false;
        }

        private void PlaceFriend(Transform parent)
        {
            friendX = FriendFar;
            friend = HabitatWorld.Place(parent, "monster." + NaraeSongRules.FriendLabi + ".idle.0", pos + new Vector2(FriendFar, -0.1f));
            friend.flipX = true; // 옆모습 그림은 오른쪽을 본다: 왼쪽의 나래를 바라보게
            BrambleSong.Art.GroundBlend.Attach(friend, friend.transform); // 발밑 그림자와 풀
        }
    }
}
