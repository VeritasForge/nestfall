using NUnit.Framework;

namespace Colony.Core.Tests
{
    // 조작법 한 장: 5단계 설계 4절의 표에 6단계의 조준·수류탄·칼·근접 공격·더블 점프를 더하고 지도(M)까지 15줄, 화면에는 한 줄에 두 항목씩 8줄.
    public class ControlsTextTests
    {
        [Test]
        public void Rows_match_the_design()
        {
            CollectionAssert.AreEqual(new[]
            {
                ("이동", "W A S D"), ("둘러보기", "마우스"), ("사격", "왼쪽 클릭"), ("조준", "오른쪽 클릭"), ("재장전", "R"), ("수류탄", "G"),
                ("대시", "Shift"), ("점프", "Space (공중에서 한 번 더)"), ("근접 공격", "F"), ("칼", "4"), ("무기 바꾸기", "1 · 2 · 3"),
                ("사용", "E"), ("지도", "M"), ("마우스 감도", "- / ="), ("멈춤", "Esc"),
            }, ControlsText.Rows);
        }

        [Test]
        public void Body_is_eight_lines()
        {
            Assert.AreEqual(8, ControlsText.Body.Split('\n').Length);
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
