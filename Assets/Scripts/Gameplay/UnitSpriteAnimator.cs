using UnityEngine;

namespace ArcaneTowers.Gameplay
{
    /// <summary>
    /// Frame-by-frame 2D sprite animator for full-body units with dedicated Walk and Attack frame arrays.
    /// Editable directly in Inspector (swap any Sprite[] frames with zero code changes).
    /// </summary>
    public class UnitSpriteAnimator : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private SpriteRenderer targetRenderer;

        [Header("Animation Frames")]
        [SerializeField] private Sprite[] walkFrames;
        [SerializeField] private Sprite[] attackFrames;

        [Header("Timing")]
        [SerializeField] private float walkFps = 7.5f;
        [SerializeField] private float attackFps = 11f;

        private float walkTimer;
        private int walkIndex;
        private bool isAttacking;
        private float attackTimer;
        private int attackIndex;

        public Sprite[] WalkFrames => walkFrames;
        public Sprite[] AttackFrames => attackFrames;
        public bool IsPlayingAttack => isAttacking;

        private void Awake()
        {
            if (targetRenderer == null)
            {
                targetRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            ApplyFrame(walkFrames, 0);
        }

        public void TriggerAttack()
        {
            if (attackFrames == null || attackFrames.Length == 0)
            {
                return;
            }

            isAttacking = true;
            attackTimer = 0f;
            attackIndex = 0;
            ApplyFrame(attackFrames, 0);
        }

        public void Tick(bool isMoving, bool alwaysAnimateWalk, float deltaTime)
        {
            if (isAttacking)
            {
                if (attackFrames == null || attackFrames.Length == 0)
                {
                    isAttacking = false;
                }
                else
                {
                    attackTimer += deltaTime * Mathf.Max(1f, attackFps);
                    int nextIdx = Mathf.FloorToInt(attackTimer);
                    if (nextIdx >= attackFrames.Length)
                    {
                        isAttacking = false;
                        ApplyFrame(walkFrames, walkIndex);
                    }
                    else if (nextIdx != attackIndex)
                    {
                        attackIndex = nextIdx;
                        ApplyFrame(attackFrames, attackIndex);
                    }
                    return;
                }
            }

            if (walkFrames == null || walkFrames.Length == 0)
            {
                return;
            }

            if (isMoving || alwaysAnimateWalk)
            {
                walkTimer += deltaTime * Mathf.Max(1f, walkFps);
                int nextWalk = Mathf.FloorToInt(walkTimer) % walkFrames.Length;
                if (nextWalk != walkIndex)
                {
                    walkIndex = nextWalk;
                    ApplyFrame(walkFrames, walkIndex);
                }
            }
            else if (walkIndex != 0)
            {
                walkIndex = 0;
                walkTimer = 0f;
                ApplyFrame(walkFrames, 0);
            }
        }

        private void ApplyFrame(Sprite[] frames, int index)
        {
            if (targetRenderer == null || frames == null || frames.Length == 0)
            {
                return;
            }

            int clamped = Mathf.Clamp(index, 0, frames.Length - 1);
            if (frames[clamped] != null)
            {
                targetRenderer.sprite = frames[clamped];
            }
        }
    }
}
