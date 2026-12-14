using UnityEngine;

namespace Colony.Game
{
    // 발소리(플레이어에 붙는다): 땅에 서서 움직이는 동안 0.38초마다 한 번. 서 있거나 공중이면 나지 않는다.
    public sealed class Footsteps : MonoBehaviour
    {
        public const float StepSeconds = 0.38f;
        const float MovingSpeed = 1.5f;   // m/s, 이보다 느리면 서 있는 것으로 본다

        [SerializeField] CharacterController controller;

        float _walked;

        void Awake()
        {
            if (controller == null) controller = GetComponent<CharacterController>();
        }

        void Update()
        {
            if (controller == null || !controller.enabled) return;
            var velocity = controller.velocity;
            float speed = new Vector2(velocity.x, velocity.z).magnitude;
            if (!controller.isGrounded || speed < MovingSpeed)
            {
                _walked = 0f;
                return;
            }
            _walked += Time.deltaTime;
            if (_walked < StepSeconds) return;
            _walked -= StepSeconds;
            SoundBoard.Play2D(SoundCue.Footstep);
        }
    }
}
