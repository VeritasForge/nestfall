using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 문(위로 미끄러지는 문짝)과 구역 시작 감지.
    public class DoorTests
    {
        GameObject _root;

        [SetUp]
        public void SetUp() => _root = new GameObject("TestRoot");

        [TearDown]
        public void TearDown() => Object.Destroy(_root);

        // 원점의 문틀 안에 4×4m 문짝. 문짝 앞뒤로 조준선을 쏴서 막히는지 본다.
        Door MakeDoor(bool startOpen)
        {
            var frame = new GameObject("Door");
            frame.SetActive(false);                                    // 수치를 넣기 전에 Awake가 돌지 않게
            frame.transform.SetParent(_root.transform);
            var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = "Panel";
            panel.transform.SetParent(frame.transform, false);
            panel.transform.localPosition = new Vector3(0f, 2f, 0f);
            panel.transform.localScale = new Vector3(4f, 4f, 0.3f);
            var door = frame.AddComponent<Door>();
            TestRig.SetField(door, "panel", panel.transform);
            TestRig.SetField(door, "startOpen", startOpen);
            frame.SetActive(true);
            return door;
        }

        static bool Blocked() => Physics.Raycast(new Vector3(0f, 1f, -3f), Vector3.forward, 6f);

        [UnityTest]
        public IEnumerator Closed_door_blocks_and_open_door_does_not()
        {
            var door = MakeDoor(startOpen: false);
            yield return new WaitForSeconds(0.1f);
            Assert.IsFalse(door.IsOpen);
            Assert.IsTrue(Blocked());
            door.Open();
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(door.IsOpen);
            Assert.IsFalse(Blocked());
            door.Close();
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(Blocked());
        }

        [UnityTest]
        public IEnumerator Door_can_start_open()
        {
            var door = MakeDoor(startOpen: true);
            yield return new WaitForSeconds(0.1f);
            Assert.IsTrue(door.IsOpen);
            Assert.IsFalse(Blocked());
        }

        [UnityTest]
        public IEnumerator Trigger_reports_once_when_the_player_steps_in()
        {
            var area = new GameObject("Start Trigger");
            area.transform.SetParent(_root.transform);
            area.transform.position = new Vector3(0f, 2f, 5f);
            area.AddComponent<BoxCollider>().size = new Vector3(6f, 4f, 2f);
            var trigger = area.AddComponent<ZoneTrigger>();
            var player = new GameObject("Player").transform;
            player.SetParent(_root.transform);
            int entered = 0;
            trigger.PlayerEntered += () => entered++;
            trigger.Watch(player);
            yield return null;
            Assert.AreEqual(0, entered);
            player.position = new Vector3(0f, 0f, 5f);                // 순간 이동해도 잡는다
            yield return null;
            yield return null;
            Assert.AreEqual(1, entered);
            player.position = new Vector3(0f, 0f, -5f);
            yield return null;
            player.position = new Vector3(0f, 0f, 5f);
            yield return null;
            Assert.AreEqual(1, entered);                               // 다시 들어와도 한 번뿐
        }
    }
}
