using UnityEngine;

namespace Deathrun
{
    public class StickmanAnimator : MonoBehaviour
    {
        [Header("References")]
        // interfész típusú mezőt a Unity nem tud szerializálni, ezért az Awake-ben keressük meg
        private IRunnerView _runner;
        [SerializeField] private Transform facing;
        [SerializeField] private Transform torso, head;
        [SerializeField] private Transform upperArmL, lowerArmL, upperArmR, lowerArmR;
        [SerializeField] private Transform upperLegL, lowerLegL, upperLegR, lowerLegR;

        [Header("Run")]
        [SerializeField] private float strideFrequency = 1.65f;
        [SerializeField] private float fullRunSpeed = 7f;
        [SerializeField] private float legSwing = 52f;
        [SerializeField] private float kneeBend = 100f;
        [SerializeField] private float armSwing = 78f;     // Sokkal nagyobb karlengés, hogy kilógjon a törzsből
        [SerializeField] private float runElbow = 70f;     // Alap könyökszög (dinamikusan nyílik futás közben)
        [SerializeField] private float runLean = 18f;
        [SerializeField] private float runBob = 0.09f;

        [Header("Crouch")]
        [SerializeField] private float crouchStrideMultiplier = 2.4f; // Gyorsabb fázis guggolva, hogy látványos legyen a lépés

        [Header("Air & Impact")]
        [SerializeField] private float flipDuration = 0.45f;
        [SerializeField] private float landSquashAmount = 0.22f;
        [SerializeField] private float landRecoverySpeed = 10f;

        [Header("Smoothness (Spring Time)")]
        [SerializeField] private float coreSmoothTime = 0.05f;
        [SerializeField] private float extremitySmoothTime = 0.08f;

        private float _phase;
        private float _facingDir = 1f;
        private float _torsoBaseY;

        private Pose _current;
        private Pose _velocities;

        private int _lastAirJumps;
        private float _flipTimer;
        private bool _wasGrounded = true;
        private float _lastVelY;
        private float _landImpact;

        private struct Pose
        {
            public float Torso, Head, UArmL, LArmL, UArmR, LArmR, ULegL, LLegL, ULegR, LLegR, Drop;

            public static Pose Lerp(Pose a, Pose b, float t) => new Pose
            {
                Torso = Mathf.Lerp(a.Torso, b.Torso, t), Head = Mathf.Lerp(a.Head, b.Head, t),
                UArmL = Mathf.Lerp(a.UArmL, b.UArmL, t), LArmL = Mathf.Lerp(a.LArmL, b.LArmL, t),
                UArmR = Mathf.Lerp(a.UArmR, b.UArmR, t), LArmR = Mathf.Lerp(a.LArmR, b.LArmR, t),
                ULegL = Mathf.Lerp(a.ULegL, b.ULegL, t), LLegL = Mathf.Lerp(a.LLegL, b.LLegL, t),
                ULegR = Mathf.Lerp(a.ULegR, b.ULegR, t), LLegR = Mathf.Lerp(a.LLegR, b.LLegR, t),
                Drop = Mathf.Lerp(a.Drop, b.Drop, t)
            };

            public static Pose SmoothDamp(Pose current, Pose target, ref Pose velocity, float coreTime, float extremityTime, float dt)
            {
                return new Pose
                {
                    Torso = Mathf.SmoothDampAngle(current.Torso, target.Torso, ref velocity.Torso, coreTime, Mathf.Infinity, dt),
                    Head = Mathf.SmoothDampAngle(current.Head, target.Head, ref velocity.Head, extremityTime, Mathf.Infinity, dt),

                    UArmL = Mathf.SmoothDampAngle(current.UArmL, target.UArmL, ref velocity.UArmL, coreTime, Mathf.Infinity, dt),
                    LArmL = Mathf.SmoothDampAngle(current.LArmL, target.LArmL, ref velocity.LArmL, extremityTime, Mathf.Infinity, dt),

                    UArmR = Mathf.SmoothDampAngle(current.UArmR, target.UArmR, ref velocity.UArmR, coreTime, Mathf.Infinity, dt),
                    LArmR = Mathf.SmoothDampAngle(current.LArmR, target.LArmR, ref velocity.LArmR, extremityTime, Mathf.Infinity, dt),

                    ULegL = Mathf.SmoothDampAngle(current.ULegL, target.ULegL, ref velocity.ULegL, coreTime, Mathf.Infinity, dt),
                    LLegL = Mathf.SmoothDampAngle(current.LLegL, target.LLegL, ref velocity.LLegL, extremityTime, Mathf.Infinity, dt),

                    ULegR = Mathf.SmoothDampAngle(current.ULegR, target.ULegR, ref velocity.ULegR, coreTime, Mathf.Infinity, dt),
                    LLegR = Mathf.SmoothDampAngle(current.LLegR, target.LLegR, ref velocity.LLegR, extremityTime, Mathf.Infinity, dt),

                    Drop = Mathf.SmoothDamp(current.Drop, target.Drop, ref velocity.Drop, coreTime, Mathf.Infinity, dt)
                };
            }
        }

        private void Awake()
        {
            // saját magán és a szülőkön keresi; a Stickman a Runner gyereke, a RunnerController a gyökéren van
            _runner = GetComponentInParent<IRunnerView>();
            if (_runner == null)
                Debug.LogError($"{name}: nem található IRunnerView a szülők között.", this);

            _torsoBaseY = torso.localPosition.y;
            _current = IdlePose();
        }

        private void Start()
        {
            _lastAirJumps = _runner.AirJumpsLeft;
            _wasGrounded = _runner.IsGrounded;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector2 v = _runner.Velocity;

            // --- 1. Irányváltás ---
            if (_runner.IsOnWall) _facingDir = _runner.WallSide;
            else if (Mathf.Abs(v.x) > 0.1f) _facingDir = Mathf.Sign(v.x);
            facing.localScale = new Vector3(_facingDir, 1f, 1f);

            // --- 2. Landolási becsapódás ---
            if (!_wasGrounded && _runner.IsGrounded)
            {
                float impactFactor = Mathf.Clamp01(Mathf.Abs(_lastVelY) / 14f);
                _landImpact = impactFactor;
            }
            _wasGrounded = _runner.IsGrounded;
            _lastVelY = v.y;
            _landImpact = Mathf.MoveTowards(_landImpact, 0f, dt * landRecoverySpeed);

            // --- 3. Dupla ugrás és szaltó ---
            int airJumps = _runner.AirJumpsLeft;
            if (!_runner.IsGrounded && airJumps < _lastAirJumps)
            {
                _flipTimer = flipDuration;
            }
            _lastAirJumps = airJumps;

            // --- 4. Lépésfázis (guggolásnál felgyorsítva, hogy látszódjon a séta) ---
            float freqMult = (_runner.State == RunnerState.Crouching) ? crouchStrideMultiplier : 1f;
            _phase += Mathf.Abs(v.x) * strideFrequency * freqMult * dt;
            if (_phase > Mathf.PI * 200f) _phase -= Mathf.PI * 200f;

            // --- 5. Célpóz kiválasztása ---
            Pose target = ChoosePose(v);
            if (_landImpact > 0.001f && _runner.IsGrounded && _runner.State != RunnerState.Sliding)
            {
                ApplyLandingSquash(ref target, _landImpact);
            }

            // --- 6. Rugós simítás ---
            _current = Pose.SmoothDamp(_current, target, ref _velocities, coreSmoothTime, extremitySmoothTime, dt);

            // --- 7. Szaltó ---
            float flipAngle = 0f;
            if (_flipTimer > 0f)
            {
                _flipTimer -= dt;
                float progress = 1f - Mathf.Clamp01(_flipTimer / flipDuration);
                float easedProgress = 1f - Mathf.Pow(1f - progress, 3f);
                flipAngle = -360f * easedProgress;
            }

            Apply(_current, flipAngle);
        }

        private Pose ChoosePose(Vector2 v)
        {
            if (_flipTimer > 0f) return TuckPose();
            if (_runner.IsOnWall) return WallPose(v);
            if (_runner.State == RunnerState.Sliding) return SlidePose();
            if (_runner.State == RunnerState.Crouching) return CrouchPose(v);

            if (!_runner.IsGrounded)
            {
                float fall = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.5f, -5.5f, v.y));
                return Pose.Lerp(JumpPose(), FallPose(), fall);
            }

            float run = Mathf.Clamp01(Mathf.Abs(v.x) / fullRunSpeed);
            return Pose.Lerp(IdlePose(), RunPose(run), run);
        }

        private void ApplyLandingSquash(ref Pose p, float impact)
        {
            p.Drop += impact * landSquashAmount;
            p.Torso -= impact * 18f;
            p.Head += impact * 12f;
            p.ULegL += impact * 25f;
            p.LLegL -= impact * 50f;
            p.ULegR += impact * 25f;
            p.LLegR -= impact * 50f;
            p.UArmL -= impact * 25f;
            p.UArmR -= impact * 25f;
        }

        // ---------------- PÓZOK ----------------

        private Pose IdlePose()
        {
            float t = Time.time * 2f;
            float breathe = Mathf.Sin(t) * 2.5f;
            float breatheDelayed = Mathf.Sin(t - 0.6f) * 2f;

            return new Pose
            {
                Torso = breathe * 0.4f,
                Head = -breatheDelayed * 0.5f,
                UArmL = 12f + breatheDelayed, LArmL = 16f + breathe,
                UArmR = -10f - breatheDelayed, LArmR = 16f + breathe,
                ULegL = 7f, LLegL = -5f,
                ULegR = -7f, LLegR = -5f,
                Drop = (Mathf.Sin(t) + 1f) * 0.008f
            };
        }

        private Pose RunPose(float speedRatio)
        {
            float s = Mathf.Sin(_phase);

            // Magas térdemelés előrelendüléskor
            float kneeLiftL = Mathf.Max(0f, Mathf.Cos(_phase - 0.25f));
            float kneeLiftR = Mathf.Max(0f, Mathf.Cos(_phase + Mathf.PI - 0.25f));

            float lLegL = -(10f + kneeBend * (0.12f + 0.88f * kneeLiftL * kneeLiftL));
            float lLegR = -(10f + kneeBend * (0.12f + 0.88f * kneeLiftR * kneeLiftR));

            // Kéz: erősen kileng előre és hátra. 
            // Amikor a kar előre lendül, az alkar behajlik (felüt), amikor hátra, akkor kinyílik, hogy jól látszódjon!
            float uArmL = -s * armSwing + 12f;
            float uArmR = s * armSwing + 12f;

            float armWaveL = Mathf.Sin(_phase - 0.35f);
            float armWaveR = -armWaveL;

            // Dinamikus könyök: előre lendítve ~105 fok, hátra lendítve kinyílik ~25 fokra
            float lArmL = runElbow + Mathf.Max(0f, -armWaveL) * 35f - Mathf.Max(0f, armWaveL) * 45f;
            float lArmR = runElbow + Mathf.Max(0f, -armWaveR) * 35f - Mathf.Max(0f, armWaveR) * 45f;

            float bobWave = (1f - Mathf.Cos(_phase * 2f)) * 0.5f;
            float torsoOscillation = Mathf.Sin(_phase * 2f) * 3f;

            return new Pose
            {
                Torso = (-runLean + torsoOscillation) * speedRatio,
                Head = (runLean * 0.7f - torsoOscillation * 0.5f) * speedRatio,

                UArmL = uArmL, LArmL = lArmL,
                UArmR = uArmR, LArmR = lArmR,

                ULegL = s * legSwing + 8f, LLegL = lLegL,
                ULegR = -s * legSwing + 8f, LLegR = lLegR,

                Drop = runBob * bobWave * speedRatio
            };
        }

        // Ugrás: Guggoló/felhúzott lábak a levegőben, széttárt nyújtott karok (egyik előre, másik hátra)
        private Pose JumpPose() => new Pose
        {
            Torso = -14f, Head = 12f,
            // Bal kar előre-felfelé kinyújtva, jobb kar hátra-lefelé szétnyitva
            UArmL = 65f, LArmL = 12f,
            UArmR = -70f, LArmR = 15f,
            // Mindkét láb magasan felhúzva a mellkashoz (guggolós ugrás)
            ULegL = 95f, LLegL = -125f,
            ULegR = 75f, LLegR = -115f,
            Drop = 0.1f
        };

        // Esés: Karok szét és fel a levegőben, lábak lassan kinyílnak a landoláshoz
        private Pose FallPose()
        {
            float wind = Mathf.Sin(Time.time * 15f) * 5f;
            return new Pose
            {
                Torso = 6f, Head = -10f,
                // Széttárt, szinte nyújtott karok a levegőben
                UArmL = 110f + wind, LArmL = 10f,
                UArmR = -85f - wind, LArmR = 10f,
                // Az egyik láb még félig felhúzva, a másik már nyúlik a talaj felé
                ULegL = 55f + wind * 0.4f, LLegL = -75f,
                ULegR = 15f - wind * 0.4f, LLegR = -35f
            };
        }

        private Pose TuckPose() => new Pose
        {
            Torso = -30f, Head = -20f,
            UArmL = 50f, LArmL = 115f, UArmR = 40f, LArmR = 115f,
            ULegL = 110f, LLegL = -140f, ULegR = 100f, LLegR = -135f
        };

        // Guggolás és Lopakodás (Sneak walk): Mély súlypont, nagy és látványos lépések
        private Pose CrouchPose(Vector2 v)
        {
            float move = Mathf.Clamp01(Mathf.Abs(v.x) / 1.5f); // Már kis sebességnél is teljes guggoló animáció
            float s = Mathf.Sin(_phase);
            float c = Mathf.Cos(_phase);

            // Sokkal nagyobb láblengés (40 fok), hogy tisztán látszódjon a séta
            float legSwingCrouch = s * 40f * move;

            // Amikor a láb előrelép, a lábszár kinyúlik; amikor hátul van, behajlik
            float kneeL = -125f + Mathf.Max(0f, c) * 55f * move;
            float kneeR = -125f + Mathf.Max(0f, -c) * 55f * move;

            // Lopakodó karmozgás
            float armSwingCrouch = -s * 35f * move;
            float bob = (1f - Mathf.Cos(_phase * 2f)) * 0.06f * move;

            return new Pose
            {
                Torso = -38f + Mathf.Sin(_phase * 2f) * 4f * move,
                Head = 32f,
                // Az egyik kéz elöl egyensúlyoz, a másik hátul, és séta közben cserélnek
                UArmL = 25f + armSwingCrouch, LArmL = 65f - armSwingCrouch * 0.4f,
                UArmR = -20f - armSwingCrouch, LArmR = 75f + armSwingCrouch * 0.4f,

                ULegL = 68f + legSwingCrouch, LLegL = kneeL,
                ULegR = 52f - legSwingCrouch, LLegR = kneeR,

                Drop = 0.48f + bob
            };
        }

        // Slide: Parkour/Akció becsúszás (hátradőlve, egyik láb nyújtva elöl, másik maga alá húzva)
        private Pose SlidePose() => new Pose
        {
            Torso = 48f, Head = -32f,
            // Bal kar előre nyúl egyensúlyozni, jobb kar hátra a föld felé
            UArmL = 35f, LArmL = 20f,
            UArmR = -75f, LArmR = 15f,
            // Bal láb teljesen előre nyújtva csúszik, jobb láb erősen behajlítva alatta
            ULegL = 55f, LLegL = -8f,
            ULegR = 25f, LLegR = -115f,
            Drop = 0.64f
        };

        // Falmászás / Falon csúszás: A karakter a fal felé fordulva tapad
        private Pose WallPose(Vector2 v)
        {
            // Mivel a _facingDir = _runner.WallSide, a pozitív szögek a faltól ELFELÉ, 
            // a negatív szögek pedig a FAL FELÉ mutatnak (vagy fordítva, a WallSide előjelétől függően).
            // Itt egy aktív, falon rugózó / csúszó pózt hozunk létre:
            float climbWave = Mathf.Sin(Time.time * 10f) * Mathf.Clamp01(Mathf.Abs(v.y) / 3f);

            return new Pose
            {
                Torso = -12f, Head = 18f, // Nézzünk felfelé / a falra
                // Egyik kéz magasan fent fogja a falat, másik mellkasnál támaszt
                UArmL = 140f + climbWave * 20f, LArmL = 25f,
                UArmR = 65f - climbWave * 20f, LArmR = 85f,
                // Mindkét láb felhúzva, talppal a falnak feszülve
                ULegL = 80f - climbWave * 15f, LLegL = -110f,
                ULegR = 40f + climbWave * 15f, LLegR = -85f,
                Drop = 0.05f
            };
        }

        // ---------------- ALKALMAZÁS ----------------

        private void Apply(Pose p, float flipAngle)
        {
            SetZ(torso, p.Torso + flipAngle);
            SetZ(head, p.Head);

            SetZ(upperArmL, p.UArmL);
            SetZ(lowerArmL, p.LArmL);
            SetZ(upperArmR, p.UArmR);
            SetZ(lowerArmR, p.LArmR);

            SetZ(upperLegL, p.ULegL - p.Torso);
            SetZ(lowerLegL, p.LLegL);
            SetZ(upperLegR, p.ULegR - p.Torso);
            SetZ(lowerLegR, p.LLegR);

            Vector3 pos = torso.localPosition;
            pos.y = _torsoBaseY - p.Drop;
            torso.localPosition = pos;
        }

        private static void SetZ(Transform joint, float z)
        {
            joint.localRotation = Quaternion.Euler(0f, 0f, z);
        }
    }
}
