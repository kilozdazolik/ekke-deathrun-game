using System.Collections.Generic;
using UnityEngine;

namespace Deathrun
{
    // Spriccelő vércseppek, amelyek a talajba vagy a falba csapódva foltot hagynak.
    // A foltok a meccs végéig megmaradnak, de legfeljebb maxDecals darab: utána a legrégebbi helyére kerül az új.
    [RequireComponent(typeof(ParticleSystem))]
    public class BloodSplatter : MonoBehaviour
    {
        private struct Bleeder
        {
            public Transform Source;
            public Vector2 LocalPoint;
            public Vector2 LocalDirection;
            public float Start;
            public float Duration;
            public float Rate;
            public float Pending;
        }

        public static BloodSplatter Active { get; private set; }

        [Header("Drops")]
        [SerializeField] private Vector2 dropSpeed = new Vector2(2f, 6f);
        [SerializeField] private Vector2 dropSize = new Vector2(0.04f, 0.09f);
        [SerializeField] private float spread = 35f;

        [Header("Decals")]
        [SerializeField] private Sprite decalSprite;
        [SerializeField] private Color decalColor = new Color(0.45f, 0f, 0f, 0.9f);
        [SerializeField] private Vector2 decalSize = new Vector2(0.08f, 0.22f);
        [SerializeField, Range(0f, 1f)] private float decalChance = 0.4f;
        [SerializeField] private int maxDecals = 300;
        [SerializeField] private int decalSortingOrder = 1;

        private ParticleSystem _particles;
        private readonly List<ParticleCollisionEvent> _hits = new List<ParticleCollisionEvent>();
        private readonly List<Bleeder> _bleeders = new List<Bleeder>();
        private SpriteRenderer[] _decals;
        private int _nextDecal;

        private void Awake()
        {
            _particles = GetComponent<ParticleSystem>();
            if (decalSprite == null) decalSprite = CreateBlobSprite();

            _decals = new SpriteRenderer[maxDecals];
            for (int i = 0; i < maxDecals; i++)
            {
                var decal = new GameObject("Decal").AddComponent<SpriteRenderer>();
                decal.transform.SetParent(transform, false);
                decal.sprite = decalSprite;
                decal.color = decalColor;
                decal.sortingOrder = decalSortingOrder;
                decal.enabled = false;
                _decals[i] = decal;
            }
        }

        private void OnEnable() => Active = this;

        private void OnDisable()
        {
            if (Active == this) Active = null;
        }

        public void Spray(Vector2 position, Vector2 direction, int count)
        {
            var drop = new ParticleSystem.EmitParams { position = position, applyShapeToPosition = false };
            for (int i = 0; i < count; i++)
            {
                Vector2 dir = Quaternion.Euler(0f, 0f, Random.Range(-spread, spread)) * direction.normalized;
                drop.velocity = dir * Random.Range(dropSpeed.x, dropSpeed.y);
                drop.startSize = Random.Range(dropSize.x, dropSize.y);
                _particles.Emit(drop, 1);
            }
        }

        // A source-hoz rögzített pontból folyik a vér, és duration alatt elapad.
        // A pont és az irány a source saját koordinátáiban van, így a testtel együtt mozog.
        public void Bleed(Transform source, Vector2 localPoint, Vector2 localDirection, float rate, float duration)
        {
            _bleeders.Add(new Bleeder
            {
                Source = source, LocalPoint = localPoint, LocalDirection = localDirection,
                Start = Time.time, Duration = duration, Rate = rate
            });
        }

        // új kör: a levegőben lévő cseppek és a még vérző csonkok eltűnnek, a foltok maradnak
        public void ClearDrops()
        {
            _bleeders.Clear();
            _particles.Clear();
        }

        // új meccs: a foltok is
        public void Clear()
        {
            ClearDrops();
            foreach (SpriteRenderer decal in _decals)
                decal.enabled = false;
            _nextDecal = 0;
        }

        private void Update()
        {
            for (int i = _bleeders.Count - 1; i >= 0; i--)
            {
                Bleeder bleeder = _bleeders[i];
                float t = (Time.time - bleeder.Start) / bleeder.Duration;
                if (bleeder.Source == null || !bleeder.Source.gameObject.activeInHierarchy || t >= 1f)
                {
                    _bleeders.RemoveAt(i);
                    continue;
                }

                bleeder.Pending += bleeder.Rate * (1f - t) * Time.deltaTime;
                int drops = (int)bleeder.Pending;
                bleeder.Pending -= drops;
                _bleeders[i] = bleeder;

                if (drops > 0)
                {
                    Vector2 point = bleeder.Source.TransformPoint(bleeder.LocalPoint);
                    Vector2 direction = bleeder.Source.TransformDirection(bleeder.LocalDirection);
                    Spray(point, direction, drops);
                }
            }
        }

        private void OnParticleCollision(GameObject other)
        {
            // a csapdák mozognak vagy eltűnnek (csapóajtó), a foltjuk a levegőben maradna
            if (other.GetComponentInParent<Trap>() != null) return;

            int count = _particles.GetCollisionEvents(other, _hits);
            for (int i = 0; i < count; i++)
            {
                if (Random.value < decalChance) AddDecal(_hits[i].intersection, _hits[i].normal);
            }
        }

        private void AddDecal(Vector2 point, Vector2 normal)
        {
            SpriteRenderer decal = _decals[_nextDecal];
            _nextDecal = (_nextDecal + 1) % _decals.Length;

            float size = Random.Range(decalSize.x, decalSize.y);
            // kicsit a felületbe tolva, hogy rátapadjon, ne lebegjen előtte
            decal.transform.position = point - normal * size * 0.3f;
            decal.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            decal.transform.localScale = new Vector3(size, size * Random.Range(0.6f, 1f), 1f);
            decal.enabled = true;
        }

        // Ha nincs saját folt-sprite, egy 1 m-es, lágy szélű kör.
        private static Sprite CreateBlobSprite()
        {
            const int size = 32;
            var texture = new Texture2D(size, size) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            float radius = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius, radius)) / radius;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((1f - distance) * 4f)));
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
