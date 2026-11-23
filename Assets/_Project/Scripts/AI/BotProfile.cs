using UnityEngine;

namespace Deathrun
{
    // Egy bot "személyisége": ettől lesz egyik bot óvatos, a másik vakmerő.
    [CreateAssetMenu(fileName = "BotProfile", menuName = "Deathrun/Bot Profile")]
    public class BotProfile : ScriptableObject
    {
        private static BotProfile _default;

        [Header("Perception")]
        // a külvilágot ennyivel később látja; körönként sorsolt érték a két határ között
        [field: SerializeField] public Vector2 ReactionTime { get; private set; } = new Vector2(0.2f, 0.35f);
        // a mért távolságok szorzója pillanatképenként 1 ± ennyi
        [field: SerializeField, Range(0f, 0.3f)] public float MeasurementNoise { get; private set; } = 0.05f;
        [field: SerializeField] public float SightMultiplier { get; private set; } = 1f;

        [Header("Execution")]
        // az elrugaszkodás és a csúszás helye legfeljebb ennyi méterrel tér el az ideálistól
        [field: SerializeField] public float Inaccuracy { get; private set; } = 0.25f;

        [Header("Caution")]
        [field: SerializeField, Range(0f, 1f)] public float Courage { get; private set; } = 0.5f;
        // legfeljebb ennyi másodpercet vár egy gyanús hely előtt
        [field: SerializeField] public float Patience { get; private set; } = 1.5f;
        // ekkora eséllyel tud egy csapdáról, mielőtt elsütnék
        [field: SerializeField, Range(0f, 1f)] public float MapKnowledge { get; private set; } = 0.5f;

        public static BotProfile Default
        {
            get
            {
                if (_default == null)
                {
                    _default = CreateInstance<BotProfile>();
                    _default.name = "Default";
                }

                return _default;
            }
        }
    }
}
