using NUnit.Framework;

namespace Colony.Core.Tests
{
    // 깊이별 분위기: 판에서 몇 번째 구역인지로 정한다(구역 모양과 상관없이). 구역 수에 비례해 나뉘고, 둥지 중심은 언제나 가장 짙다.
    public class AtmosphereTests
    {
        [Test]
        public void Depth_picks_the_atmosphere()
        {
            Assert.AreEqual(AtmosphereKind.Emergency, Atmosphere.For(1, 9));
            Assert.AreEqual(AtmosphereKind.Emergency, Atmosphere.For(4, 9));
            Assert.AreEqual(AtmosphereKind.Spreading, Atmosphere.For(5, 9));
            Assert.AreEqual(AtmosphereKind.Spreading, Atmosphere.For(6, 9));
            Assert.AreEqual(AtmosphereKind.Nest, Atmosphere.For(7, 9));
            Assert.AreEqual(AtmosphereKind.Nest, Atmosphere.For(9, 9));
            Assert.AreEqual(AtmosphereKind.Core, Atmosphere.For(10, 9));
        }

        [Test]
        public void Atmosphere_scales_with_the_zone_count()
        {
            Assert.AreEqual(AtmosphereKind.Emergency, Atmosphere.For(1, 3));
            Assert.AreEqual(AtmosphereKind.Spreading, Atmosphere.For(2, 3));
            Assert.AreEqual(AtmosphereKind.Nest, Atmosphere.For(3, 3));
            Assert.AreEqual(AtmosphereKind.Core, Atmosphere.For(4, 3));
        }
    }
}
