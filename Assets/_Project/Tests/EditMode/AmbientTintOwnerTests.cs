// 역할: 화면이 바뀔 때 새 화면의 시간대 빛을 옛 화면이 지우지 않는지 검사한다(이어하기 뒤 저녁 마을이 대낮처럼 밝던 버그).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class AmbientTintOwnerTests
    {
        [Test]
        public void OldScreenLeavingLateDoesNotResetNewScreensLight()
        {
            var tint = new AmbientTintOwner();
            object oldVillage = new object(), newVillage = new object();
            tint.Claim(oldVillage);
            // Unity 차례: 새 마을이 먼저 만들어지고, 옛 마을의 OnDestroy는 그 프레임 끝에 온다
            tint.Claim(newVillage);
            Assert.IsFalse(tint.Owns(oldVillage), "옛 화면은 더 이상 빛을 바꾸면 안 된다");
            Assert.IsFalse(tint.Release(oldVillage), "옛 화면이 사라져도 밝기를 되돌리면 안 된다");
            Assert.IsTrue(tint.Owns(newVillage));
        }

        [Test]
        public void LastScreenLeavingResetsLight()
        {
            var tint = new AmbientTintOwner();
            var village = new object();
            tint.Claim(village);
            Assert.IsTrue(tint.Release(village));
            Assert.IsFalse(tint.Release(village));
        }
    }
}
