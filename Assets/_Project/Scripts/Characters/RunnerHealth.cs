using UnityEngine;

namespace Deathrun
{
    public class RunnerHealth : MonoBehaviour
    {
        public event System.Action<RunnerHealth> Died;
        public event System.Action<RunnerHealth> Respawned;
        // bármelyik futó halála (képernyőrázás, hit-stop); a játék logikája a példány eseményét használja
        public static event System.Action<RunnerHealth> AnyDied;

        // a projektben a Play mód nem tölti újra a domaint, így az előző futás feliratkozói itt maradnának
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => AnyDied = null;
        public bool IsAlive { get; private set; } = true;
        public DeathCause LastCause { get; private set; }

        [SerializeField] private RunnerController controller;
        [SerializeField] private StickmanRagdoll ragdoll;

        private Rigidbody2D _rb;
        private StickmanGore _gore;
        private Vector3 _spawnPosition;
        private int _deaths;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _gore = ragdoll.GetComponent<StickmanGore>();
            _spawnPosition = transform.position;
        }

        public void Kill() => Kill(DeathCause.Generic, null);

        // source: ami megölte (például a tüske collidere), ebből tudja a gore, hol történt
        public void Kill(DeathCause cause, Collider2D source)
        {
            if (!IsAlive) return;
            IsAlive = false;
            LastCause = cause;
            _deaths++;

            controller.enabled = false;
            Vector2 deathVelocity = _rb.linearVelocity;   // a lendületet átadjuk a ragdollnak
            _rb.linearVelocity = Vector2.zero;
            _rb.simulated = false;

            ragdoll.Activate(deathVelocity);
            if (_gore != null) _gore.Apply(cause, source, DeathSeed());
            Died?.Invoke(this);
            AnyDied?.Invoke(this);
        }

        // a halál helyéből és sorszámából: minden gépen ugyanaz, így később a hálózaton sem kell átküldeni
        private int DeathSeed()
        {
            return unchecked(Mathf.RoundToInt(transform.position.x * 100f) * 31 + _deaths);
        }

        public void Respawn()
        {
            transform.position = _spawnPosition;
            _rb.simulated = true;
            _rb.linearVelocity = Vector2.zero;
            if (_gore != null) _gore.ResetGore();
            ragdoll.ResetPose();
            controller.enabled = true;
            IsAlive = true;
            Respawned?.Invoke(this);
        }
    }
}
