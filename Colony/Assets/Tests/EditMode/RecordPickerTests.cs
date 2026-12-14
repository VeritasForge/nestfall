using NUnit.Framework;

namespace Colony.Core.Tests
{
    // 이번 판에 놓을 기록 조각: 못 찾은 것 중 번호가 앞선 것부터(이야기가 순서대로 드러나게).
    public class RecordPickerTests
    {
        [Test]
        public void Picks_the_lowest_unfound_records_first()
        {
            CollectionAssert.AreEqual(new[] { 2, 4 }, RecordPicker.Pick(new[] { 1, 3 }, 12, 2));
            CollectionAssert.AreEqual(new[] { 1, 2 }, RecordPicker.Pick(new int[0], 12, 2));
        }

        [Test]
        public void Picks_fewer_when_few_remain()
        {
            CollectionAssert.AreEqual(new[] { 12 }, RecordPicker.Pick(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 }, 12, 2));
        }

        [Test]
        public void Picks_nothing_when_all_are_found()
        {
            Assert.AreEqual(0, RecordPicker.Pick(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12 }, 12, 2).Count);
        }
    }
}
