using UnityEngine;

public class StickmanRagdoll : MonoBehaviour
{
    [SerializeField] private StickmanAnimator stickmanAnimator;
    [SerializeField] private Rigidbody2D torsoBody;
    [SerializeField] private float deathKick = 3f;

    private Rigidbody2D[] _parts;
    private Vector3[] _startPositions;
    private Quaternion[] _startRotations;

    private void Awake()
    {
        _parts = GetComponentsInChildren<Rigidbody2D>();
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

    public void ResetPose()
    {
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