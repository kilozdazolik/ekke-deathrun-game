using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

public class MovingTrap : Trap
{
    [FormerlySerializedAs("spikes")]     [SerializeField] private Transform movingPart;
    [FormerlySerializedAs("riseHeight")] [SerializeField] private float distance = 1f;
    [SerializeField] private float riseTime = 0.08f;
    [SerializeField] private float stayTime = 1f;
    [SerializeField] private float lowerTime = 0.5f;
    [SerializeField] private Vector2 direction = Vector2.up;

    private Vector3 _hiddenPos;
    private Coroutine _routine;

    private void Awake()
    {
        _hiddenPos = movingPart.localPosition;
    }

    protected override void OnActivate()
    {
        if (_routine != null) StopCoroutine(_routine);
        _routine = StartCoroutine(Strike());
    }

    protected override void OnReset()
    {
        if (_routine != null) StopCoroutine(_routine);
        movingPart.localPosition = _hiddenPos;
    }

    private IEnumerator Strike()
    {
        Vector3 shownPos = _hiddenPos + (Vector3)direction.normalized * distance;

        yield return Move(_hiddenPos, shownPos, riseTime);   // kiugrik
        yield return new WaitForSeconds(stayTime);           // kint marad
        yield return Move(shownPos, _hiddenPos, lowerTime);  // visszahúzódik
    }

    private IEnumerator Move(Vector3 from, Vector3 to, float duration)
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            movingPart.localPosition = Vector3.Lerp(from, to, t);
            yield return null;   // várj a következő képkockáig
        }
    }
    
}