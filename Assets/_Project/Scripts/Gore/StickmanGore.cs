using System.Collections.Generic;
using UnityEngine;

namespace Deathrun
{
    // Halálkor a halálnem szabálya szerint leválasztja a végtagokat, vagy a tüskére ragasztja a testet.
    [RequireComponent(typeof(StickmanRagdoll))]
    public class StickmanGore : MonoBehaviour
    {
        private struct Limb
        {
            public Rigidbody2D Upper;
            public Rigidbody2D Lower;
        }

        [SerializeField] private GoreRules rules;

        // ennyivel lejjebb húzódó tüske már elengedi a ráragadt testet
        private const float ReleaseDrop = 0.05f;
        // a futó közepének ennyivel a tüske szélein belül kell lennie, hogy a tetején haljon meg, ne oldalról
        private const float ImpaleInset = 0.1f;
        // a halál után eddig ragad a tüskére, ami hozzáér (a test addig dől rá)
        private const float ImpaleWindow = 0.5f;
        private const int MaxPins = 2;

        // vér 1-es Blood szabálynál; a szabály ezt szorozza
        private const int DeathDrops = 42;
        private const int DetachDrops = 17;
        private const float BleedRate = 55f;
        private const float BleedSeconds = 1.5f;
        // ennyi idő alatt szenesedik el a test
        private const float CharSeconds = 0.6f;

        private StickmanRagdoll _ragdoll;
        private Rigidbody2D _torso;
        private Rigidbody2D _head;
        private Limb[] _arms;
        private Limb[] _legs;
        private Collider2D[] _partColliders;
        private readonly BotRandom _random = new BotRandom(0);

        private readonly List<Rigidbody2D> _pinned = new List<Rigidbody2D>();
        private Collider2D _spike;
        private float _impaleUntil;
        private float _spikeY;
        private float _blood;
        private RunnerAppearance _appearance;
        private float _char;
        private float _charStart;

        private void Awake()
        {
            _ragdoll = GetComponent<StickmanRagdoll>();
            _appearance = GetComponentInParent<RunnerAppearance>();
            if (rules == null) rules = GoreRules.Default;

            Transform torso = transform.Find("Facing/Torso");
            _torso = torso.GetComponent<Rigidbody2D>();
            _head = Part(torso, "Head");
            _arms = new[] { LimbOf(torso, "UpperArmL", "LowerArmL"), LimbOf(torso, "UpperArmR", "LowerArmR") };
            _legs = new[] { LimbOf(torso, "UpperLegL", "LowerLegL"), LimbOf(torso, "UpperLegR", "LowerLegR") };
            _partColliders = torso.GetComponentsInChildren<Collider2D>();
        }

        private static Rigidbody2D Part(Transform root, string path) => root.Find(path).GetComponent<Rigidbody2D>();

        private static Limb LimbOf(Transform torso, string upper, string lower)
        {
            return new Limb { Upper = Part(torso, upper), Lower = Part(torso, upper + "/" + lower) };
        }

        // A RunnerHealth hívja a ragdoll indítása után. A mag a halálból jön, így ugyanaz a halál
        // mindenhol ugyanúgy néz ki (később a szerver küldheti).
        public void Apply(DeathCause cause, Collider2D source, int seed)
        {
            if (!rules.TryGet(cause, out GoreRules.Rule rule)) return;
            _random.Reseed(seed);

            // az égés nem gore, kikapcsolt gore mellett is látszik
            _char = rule.Char;
            _charStart = Time.time;
            if (rule.Knockback > 0f && source != null) Knock(source, rule.Knockback);
            if (!GoreSettings.Enabled) return;

            _blood = rule.Blood;
            Spray(_torso.position, Vector2.up, DeathDrops);

            if (rule.Impale && source != null && IsAbove(source)) BeginImpale(source);

            DetachLimbs(_arms, _random.RangeInclusive(rule.Arms.x, rule.Arms.y), rule);
            DetachLimbs(_legs, _random.RangeInclusive(rule.Legs.x, rule.Legs.y), rule);

            if (_random.Chance(rule.HeadChance))
                Detach(_head, rule.Force);
        }

        public void ResetGore()
        {
            _pinned.Clear();
            _spike = null;
            _char = 0f;
            if (_appearance != null) _appearance.Char(0f);
        }

        private void FixedUpdate()
        {
            if (_spike == null || Time.time > _impaleUntil || _pinned.Count >= MaxPins) return;

            foreach (Collider2D part in _partColliders)
            {
                Rigidbody2D body = part.attachedRigidbody;
                if (_pinned.Contains(body) || !part.Distance(_spike).isOverlapped) continue;

                _ragdoll.Pin(body);
                _pinned.Add(body);
                if (BloodSplatter.Active != null && _blood > 0f)
                    BloodSplatter.Active.Bleed(body.transform, Vector2.zero, Vector2.up, BleedRate * _blood, BleedSeconds * 2f);
                if (_pinned.Count >= MaxPins) return;
            }
        }

        private void Update()
        {
            if (_char > 0f && _appearance != null)
            {
                float progress = Mathf.Clamp01((Time.time - _charStart) / CharSeconds);
                _appearance.Char(_char * progress);
                if (progress >= 1f) _char = 0f;
            }

            if (_spike == null) return;

            // a halál pillanatában a tüske még emelkedhet, ezért a legmagasabb állásához mérjük
            float y = _spike.transform.position.y;
            _spikeY = Mathf.Max(_spikeY, y);
            if (y > _spikeY - ReleaseDrop) return;

            foreach (Rigidbody2D body in _pinned)
                _ragdoll.Unpin(body);

            ResetGore();
        }

        // a két végtagból count darab; egynél véletlenszerű, melyik
        private void DetachLimbs(Limb[] limbs, int count, GoreRules.Rule rule)
        {
            if (count <= 0) return;

            int first = _random.RangeInclusive(0, limbs.Length - 1);
            for (int i = 0; i < Mathf.Min(count, limbs.Length); i++)
            {
                Limb limb = limbs[(first + i) % limbs.Length];
                Rigidbody2D part = _random.Chance(rule.LowerOnlyChance) ? limb.Lower : limb.Upper;
                Detach(part, rule.Force);
            }
        }

        // A csonkból és a levált részből is spriccel, aztán egy ideig csöpög a vér.
        private void Detach(Rigidbody2D part, float force)
        {
            Vector2 kick = Kick(part, force);
            _ragdoll.Detach(part, kick);

            BloodSplatter blood = BloodSplatter.Active;
            if (blood == null || _blood <= 0f) return;

            HingeJoint2D joint = part.GetComponent<HingeJoint2D>();
            Transform stump = joint.connectedBody.transform;
            Vector2 stumpPoint = joint.connectedAnchor;
            Vector2 outward = stump.InverseTransformDirection(kick);

            blood.Spray(stump.TransformPoint(stumpPoint), kick, Drops(DetachDrops));
            blood.Bleed(stump, stumpPoint, outward, BleedRate * _blood, BleedSeconds * _blood);
            blood.Bleed(part.transform, joint.anchor, -(Vector2)part.transform.InverseTransformDirection(kick), BleedRate * _blood * 0.5f, BleedSeconds * _blood);
        }

        private int Drops(int full) => Mathf.RoundToInt(full * _blood);

        private void Spray(Vector2 position, Vector2 direction, int full)
        {
            if (BloodSplatter.Active != null && _blood > 0f)
                BloodSplatter.Active.Spray(position, direction, Drops(full));
        }

        private void Knock(Collider2D source, float impulse)
        {
            float side = Mathf.Sign(_torso.position.x - source.bounds.center.x);
            _torso.AddForce(new Vector2(side, 0.3f) * impulse, ForceMode2D.Impulse);
        }

        // a törzstől kifelé és kicsit felfelé, véletlen erősséggel
        private Vector2 Kick(Rigidbody2D part, float force)
        {
            Vector2 outward = (part.position - _torso.position).normalized + Vector2.up * 0.5f;
            return outward.normalized * force * _random.Range(0.7f, 1.3f);
        }

        // a futó közepe a tüske fölött van (ráesett, vagy alatta nőtt ki a tüske), nem oldalról futott bele
        private bool IsAbove(Collider2D spike)
        {
            Bounds bounds = spike.bounds;
            float x = _torso.position.x;
            return x >= bounds.min.x + ImpaleInset && x <= bounds.max.x - ImpaleInset;
        }

        // A futót a saját (élő) collidere ölte meg, a testrészek még nem értek a tüskéhez:
        // a következő fél másodpercben az ragad rá, ami beleér.
        private void BeginImpale(Collider2D spike)
        {
            _spike = spike;
            _impaleUntil = Time.time + ImpaleWindow;
            _spikeY = spike.transform.position.y;
        }
    }
}
