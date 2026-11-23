using UnityEngine;

namespace Deathrun
{
    // Halálnemenként: mely testrészek válnak le, mekkora eséllyel és lökéssel.
    [CreateAssetMenu(fileName = "GoreRules", menuName = "Deathrun/Gore Rules")]
    public class GoreRules : ScriptableObject
    {
        [System.Serializable]
        public struct Rule
        {
            public DeathCause Cause;
            // ennyi kar és ennyi láb válik le (a két határ között sorsolva)
            public Vector2Int Arms;
            public Vector2Int Legs;
            [Range(0f, 1f)] public float HeadChance;
            // ekkora eséllyel csak az alkar vagy a lábszár válik le, nem az egész végtag
            [Range(0f, 1f)] public float LowerOnlyChance;
            // a levált rész lökése (impulzus)
            public float Force;
            // a tüske tetején meghaló futó testrésze a tüskére ragad
            public bool Impale;
            // a vér mennyisége: 0 = nincs, 1 = a legtöbb
            [Range(0f, 1f)] public float Blood;
            // mennyire szenesedik el a test (láva): 0 = semennyire, 1 = teljesen fekete
            [Range(0f, 1f)] public float Char;
        // a test lökése a halál okától elfelé (például a nyíl hátravágja)
        public float Knockback;
        }

        private static GoreRules _default;

        [SerializeField] private Rule[] rules =
        {
            new Rule { Cause = DeathCause.Generic, Arms = new Vector2Int(1, 2), Legs = new Vector2Int(1, 1), LowerOnlyChance = 0.3f, Force = 4f, Blood = 0.6f },
            new Rule { Cause = DeathCause.Crush, Arms = new Vector2Int(2, 2), Legs = new Vector2Int(1, 2), HeadChance = 0.5f, LowerOnlyChance = 0.2f, Force = 6f, Blood = 1f },
            new Rule { Cause = DeathCause.Spikes, Impale = true, Blood = 0.4f },
            new Rule { Cause = DeathCause.Burn, Char = 1f },
            new Rule { Cause = DeathCause.Fall },
            new Rule { Cause = DeathCause.Slice, Arms = new Vector2Int(1, 2), Legs = new Vector2Int(1, 2), HeadChance = 0.35f, LowerOnlyChance = 0.4f, Force = 5f, Blood = 1f },
            new Rule { Cause = DeathCause.Pierce, Arms = new Vector2Int(0, 1), Blood = 0.5f, Force = 3f, Knockback = 6f }
        };

        public static GoreRules Default
        {
            get
            {
                if (_default == null)
                {
                    _default = CreateInstance<GoreRules>();
                    _default.name = "Default";
                }

                return _default;
            }
        }

        public bool TryGet(DeathCause cause, out Rule rule)
        {
            foreach (Rule r in rules)
            {
                if (r.Cause != cause) continue;

                rule = r;
                return true;
            }

            rule = default;
            return false;
        }
    }
}
