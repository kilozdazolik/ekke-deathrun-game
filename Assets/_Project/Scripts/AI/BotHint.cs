using UnityEngine;

namespace Deathrun
{
    // a Maneuvert csak a SimulationPlanner adja, jelzőre nem állítható be
    public enum BotAction { Jump, DoubleJump, Slide, Wait, Maneuver }

    [RequireComponent(typeof(BoxCollider2D))]
    public class BotHint : MonoBehaviour
    {
        [SerializeField] private BotAction action = BotAction.Jump;
        [SerializeField] private float duration = 0.5f; 

        public BotAction Action => action;
        public float Duration => duration;

        private void Reset()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = action switch
            {
                BotAction.Jump => Color.green,
                BotAction.DoubleJump => Color.cyan,
                BotAction.Slide => Color.yellow,
                _ => Color.red
            };

            Bounds b = GetComponent<BoxCollider2D>().bounds;
            Gizmos.DrawWireCube(b.center, b.size);
        }
    }
}
