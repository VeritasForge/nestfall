using NUnit.Framework;

namespace Colony.Core.Tests
{
    // 조작법 한 장: 설계 4절의 표 그대로 11줄, 화면에는 한 줄에 두 항목씩 6줄.
    public class ControlsTextTests
    {
        [Test]
        public void Rows_match_the_design()
        {
            CollectionAssert.AreEqual(new[]
            {
                ("이동", "W A S D"), ("조준", "마우스"), ("사격", "왼쪽 클릭"), ("재장전", "R"), ("대시", "Shift"), ("점프", "Space"),
                ("근접 공격", "F"), ("무기 바꾸기", "1 · 2 · 3"), ("사용", "E"), ("마우스 감도", "- / ="), ("멈춤", "Esc"),
            }, ControlsText.Rows);
        }

        [Test]
        public void Body_is_six_lines()
        {
            Assert.AreEqual(6, ControlsText.Body.Split('\n').Length);
        }

        [Test]
        public void Body_shows_every_row()
        {
            foreach (var row in ControlsText.Rows)
            {
                StringAssert.Contains(row.Action, ControlsText.Body);
                StringAssert.Contains(row.Keys, ControlsText.Body);
            }
        }
    }
}
