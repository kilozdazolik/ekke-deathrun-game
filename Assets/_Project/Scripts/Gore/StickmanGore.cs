using System.Collections.Generic;
using UnityEngine;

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

    private void Awake()
    {
        _ragdoll = GetComponent<StickmanRagdoll>();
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

        if (rule.Impale && source != null && IsAbove(source)) BeginImpale(source);

        DetachLimbs(_arms, _random.RangeInclusive(rule.Arms.x, rule.Arms.y), rule);
        DetachLimbs(_legs, _random.RangeInclusive(rule.Legs.x, rule.Legs.y), rule);

        if (_random.Chance(rule.HeadChance))
            _ragdoll.Detach(_head, Kick(_head, rule.Force));
    }

    public void ResetGore()
    {
        _pinned.Clear();
        _spike = null;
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
            if (_pinned.Count >= MaxPins) return;
        }
    }

    private void Update()
    {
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
            _ragdoll.Detach(part, Kick(part, rule.Force));
        }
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
