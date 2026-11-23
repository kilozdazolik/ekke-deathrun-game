using UnityEngine;

namespace Deathrun
{
    // Az activator bot "személyisége": mennyire gyors, pontos és előrelátó a csapdák elsütésében.
    [CreateAssetMenu(fileName = "ActivatorProfile", menuName = "Deathrun/Activator Profile")]
    public class ActivatorProfile : ScriptableObject
    {
        private static ActivatorProfile _default;

        // legfeljebb ilyen gyorsan fut a folyosón (a futók sebességénél nem gyorsabban)
        [field: SerializeField] public float WalkSpeed { get; private set; } = 6.5f;
        // a döntéstől a gombnyomásig; elsütésenként sorsolt érték a két határ között
        [field: SerializeField] public Vector2 ReactionTime { get; private set; } = new Vector2(0.2f, 0.35f);
        // a gombnyomás legfeljebb ennyi másodperccel korábban vagy később történik az elképzeltnél
        [field: SerializeField] public float TimingError { get; private set; } = 0.15f;
        // 0: akkor dönt, amikor a futó már a csapdánál van, ezért elkésik;
        // 1: a saját reakcióidejével és a csapda indulásával is számol, így pont odaér
        [field: SerializeField, Range(0f, 1f)] public float Anticipation { get; private set; } = 0.6f;
        // ekkora eséllyel nem az első futóra süti el, hanem kivárja a mögötte közel jövőket
        [field: SerializeField, Range(0f, 1f)] public float Patience { get; private set; } = 0.3f;
        // csapdánként ennyit javít a következő elsütésen abból, amennyit korán vagy későn sütött
        [field: SerializeField, Range(0f, 1f)] public float Learning { get; private set; } = 0.5f;
        // ekkora eséllyel lép el a gombtól, mintha továbbmenne, aztán visszajön és elsüti
        [field: SerializeField, Range(0f, 1f)] public float Bluff { get; private set; } = 0.25f;

        public static ActivatorProfile Default
        {
            get
            {
                if (_default == null)
                {
                    _default = CreateInstance<ActivatorProfile>();
                    _default.name = "Default";
                }

                return _default;
            }
        }
    }
}
