// 역할: 임시 그림 목록(PlaceholderArt)이 실제 종만 가리키는지 검사한다. 그림을 바꿔 끼운 뒤 목록에서 빠뜨리지 않게 하는 자리.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class PlaceholderArtTests
    {
        [Test]
        public void PlaceholderIdsAreRealSpecies()
        {
            foreach (var id in PlaceholderArt.Ids)
                Assert.IsNotNull(MonsterCatalog.Get(id), id + " 은 괴물 표에 없다(그림을 바꿨으면 목록에서 지운다)");
            Assert.IsFalse(PlaceholderArt.IsPlaceholder("fox"));
        }
    }
}
