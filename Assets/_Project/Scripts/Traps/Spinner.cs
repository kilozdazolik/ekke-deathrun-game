using UnityEngine;

namespace Deathrun
{
    // Csak látvány: forgatja a fűrészlapot, amíg a csapda élesben jár.
    public class Spinner : MonoBehaviour
    {
        [SerializeField] private Trap trap;
        [SerializeField] private float degreesPerSecond = -900f;

        private void Update()
        {
            if (trap == null || trap.IsDangerous)
                transform.Rotate(0f, 0f, degreesPerSecond * Time.deltaTime);
        }
    }
}
