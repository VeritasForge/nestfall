namespace Colony.Core
{
    // 사격 버튼 입력을 실제 사격으로 넘길지 정한다.
    // 풀린 마우스를 다시 잡으려고 누른 클릭은 쏘지 않고, 그 버튼을 뗄 때까지 사격을 막는다.
    public sealed class FireGate
    {
        bool _heldSinceLock;

        public bool Allow(bool aiming, bool fireHeld, bool lockedThisFrame)
        {
            if (lockedThisFrame) _heldSinceLock = true;
            if (!fireHeld) _heldSinceLock = false;
            return aiming && fireHeld && !_heldSinceLock;
        }
    }
}
