using UnityEngine;

namespace Deathrun
{
    public class TrapdoorTrap : Trap
    {
        [SerializeField] private Collider2D floorCollider;
        [SerializeField] private SpriteRenderer floorRenderer;

        protected override void OnActivate()
        {
            floorCollider.enabled = false;
            floorRenderer.enabled = false;
        }

        protected override void OnReset()
        {
            floorCollider.enabled = true;
            floorRenderer.enabled = true;
        }
    }
}
