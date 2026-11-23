using UnityEngine;

namespace Deathrun
{
    public class StickmanRagdoll : MonoBehaviour
    {
        [SerializeField] private StickmanAnimator stickmanAnimator;
        [SerializeField] private Rigidbody2D torsoBody;
        [SerializeField] private float deathKick = 3f;

        private Rigidbody2D[] _parts;
        private HingeJoint2D[] _joints;
        private Vector3[] _startPositions;
        private Quaternion[] _startRotations;

        private void Awake()
        {
            _parts = GetComponentsInChildren<Rigidbody2D>();
            _joints = GetComponentsInChildren<HingeJoint2D>();
            // Az automatikus horgonyt a Unity a testrészek fizikai helyéből számolja újra, ami élet közben
            // (kikapcsolt fizikánál) elavul: halálkor a csuklók méterekre szétugranának. A prefab értéke a jó.
            foreach (HingeJoint2D joint in _joints)
                joint.autoConfigureConnectedAnchor = false;

            _startPositions = new Vector3[_parts.Length];
            _startRotations = new Quaternion[_parts.Length];

            for (int i = 0; i < _parts.Length; i++)
            {
                _startPositions[i] = _parts[i].transform.localPosition;
                _startRotations[i] = _parts[i].transform.localRotation;
            }

            SetPhysics(false);
        }

        public void Activate(Vector2 inheritedVelocity)
        {
            stickmanAnimator.enabled = false;
            SetPhysics(true);

            foreach (Rigidbody2D part in _parts)
                part.linearVelocity = inheritedVelocity;     // a halál pillanatának lendületével repül tovább

            torsoBody.AddForce(Vector2.up * deathKick, ForceMode2D.Impulse);
        }

        // a testrész leválik a szülőjéről, és a lökéssel elrepül
        public void Detach(Rigidbody2D part, Vector2 impulse)
        {
            HingeJoint2D joint = part.GetComponent<HingeJoint2D>();
            if (joint != null) joint.enabled = false;

            part.AddForce(impulse, ForceMode2D.Impulse);
        }

        // a testrész a helyén marad (például a tüskén), a többi a csuklóin lóg róla
        public void Pin(Rigidbody2D part)
        {
            part.bodyType = RigidbodyType2D.Kinematic;
            part.linearVelocity = Vector2.zero;
            part.angularVelocity = 0f;
        }

        public void Unpin(Rigidbody2D part)
        {
            part.bodyType = RigidbodyType2D.Dynamic;
        }

        public void ResetPose()
        {
            foreach (HingeJoint2D joint in _joints)
                joint.enabled = true;

            foreach (Rigidbody2D part in _parts)
                part.bodyType = RigidbodyType2D.Dynamic;

            SetPhysics(false);

            for (int i = 0; i < _parts.Length; i++)
            {
                _parts[i].transform.localPosition = _startPositions[i];
                _parts[i].transform.localRotation = _startRotations[i];
            }

            stickmanAnimator.enabled = true;
        }

        private void SetPhysics(bool on)
        {
            foreach (Rigidbody2D part in _parts)
            {
                part.simulated = on;
                part.linearVelocity = Vector2.zero;
                part.angularVelocity = 0f;
            }
        }
    }
}
