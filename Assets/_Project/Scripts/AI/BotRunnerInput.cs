using System.Collections;
using UnityEngine;

[RequireComponent(typeof(BotIdentity))]
public class BotRunnerInput : MonoBehaviour, IRunnerInput
{
    [Header("Personality")]
    // reakcióidő: min és max másodperc
    [SerializeField] private Vector2 reactionDelay = new Vector2(0f, 0.15f);
    // 0.1 = 10% eséllyel elrontja a jelzőt
    [Range(0f, 1f)] [SerializeField] private float mistakeChance = 0.1f;
    [SerializeField] private float doubleJumpDelay = 0.25f;
    // ugrás után ennyi ideig nem figyeli a szakadékot (még a földön lehet)
    [SerializeField] private float postJumpGrace = 0.3f;
    // hibázás után ennyi ideig "vakon" fut tovább, hogy tényleg belefusson
    [SerializeField] private float mistakeCommitTime = 1f;

    [Header("Senses")]
    [SerializeField] private LayerMask hazardLayer;
    [SerializeField] private LayerMask groundLayer;
    // a bot előtti figyelt terület mérete (szélesség, magasság)
    [SerializeField] private Vector2 dangerBoxSize = new Vector2(1f, 1.6f);
    // csúszás közben csak ilyen magasan figyel, hogy átférjen az akadályok alatt
    [SerializeField] private float slideDangerHeight = 0.6f;
    // milyen messze néz előre
    [SerializeField] private float lookAhead = 1f;
    // ennyi ideig áll egy szakadék szélén, mielőtt megpróbálja átugrani
    [SerializeField] private float edgeGiveUpTime = 1f;

    public float Move { get; private set; } = 1f;
    public bool SlideHeld { get; private set; }
    public bool JumpPressed => Time.frameCount == _jumpFrame;

    private RunnerController _controller;
    private RunnerHealth _health;
    private BotRandom _random;
    private int _jumpFrame = -1;
    private int _runningActions;
    private bool _waitingByHint;
    private float _edgeTimer;
    private float _ignoreEdgeUntil;

    private void Awake()
    {
        _controller = GetComponent<RunnerController>();
        _health = GetComponent<RunnerHealth>();
        _random = GetComponent<BotIdentity>().Random;
    }

    private void OnEnable()
    {
        if (_health != null) _health.Died += OnDied;
    }

    private void OnDisable()
    {
        if (_health != null) _health.Died -= OnDied;
        ResetState();
    }

    private void Update()
    {

        if (_waitingByHint)
        {
            Move = 0f;
            return;
        }

        bool danger = SeesDanger();
        bool watchingEdge = _runningActions == 0 && Time.time >= _ignoreEdgeUntil;
        bool atEdge = watchingEdge && _controller.IsGrounded && !SeesGroundAhead();

        if (atEdge)
        {
            _edgeTimer += Time.deltaTime;
            if (_edgeTimer >= edgeGiveUpTime)
            {
                _edgeTimer = 0f;
                StartCoroutine(DoubleJumpAcross());
            }
        }
        else
        {
            _edgeTimer = 0f;
        }

        Move = (danger || atEdge) ? 0f : 1f;
    }


    private bool SeesDanger()
    {
        Vector2 size = dangerBoxSize;
        Vector2 center = (Vector2)transform.position + Vector2.right * lookAhead;
        
        if (SlideHeld)
        {
            size.y = slideDangerHeight;
            center.y = transform.position.y - 0.85f + slideDangerHeight / 2f;
        }

        return Physics2D.OverlapBox(center, size, 0f, hazardLayer);
    }

    private bool SeesGroundAhead()
    {
        Vector2 origin = (Vector2)transform.position + new Vector2(lookAhead, -0.8f);
        return Physics2D.Raycast(origin, Vector2.down, 0.5f, groundLayer);
    }
    

    private void OnTriggerEnter2D(Collider2D other)
    {
        BotHint hint = other.GetComponent<BotHint>();
        if (hint != null)
            StartCoroutine(Perform(hint));
    }

    private IEnumerator Perform(BotHint hint)
    {
        _runningActions++;
        
        yield return new WaitForSeconds(_random.Range(reactionDelay.x, reactionDelay.y));

        if (_random.Chance(mistakeChance))
        {
            _ignoreEdgeUntil = Time.time + mistakeCommitTime;
            _runningActions--;
            yield break;
        }

        switch (hint.Action)
        {
            case BotAction.Jump:
                PressJump();
                yield return new WaitForSeconds(postJumpGrace);
                break;

            case BotAction.DoubleJump:
                PressJump();
                yield return new WaitForSeconds(doubleJumpDelay);
                PressJump();
                yield return new WaitForSeconds(postJumpGrace);
                break;

            case BotAction.Slide:
                SlideHeld = true;
                yield return new WaitForSeconds(hint.Duration);
                SlideHeld = false;
                break;

            case BotAction.Wait:
                _waitingByHint = true;
                yield return new WaitForSeconds(hint.Duration);
                _waitingByHint = false;
                break;
        }

        _runningActions--;
    }

    private IEnumerator DoubleJumpAcross()
    {
        _runningActions++;
        PressJump();
        yield return new WaitForSeconds(doubleJumpDelay);
        PressJump();
        yield return new WaitForSeconds(postJumpGrace);
        _runningActions--;
    }

    private void PressJump()
    {
        _jumpFrame = Time.frameCount + 1;
    }
    

    private void OnDied(RunnerHealth health)
    {
        StopAllCoroutines();
        ResetState();
    }

    private void ResetState()
    {
        _runningActions = 0;
        _waitingByHint = false;
        SlideHeld = false;
        _edgeTimer = 0f;
        _ignoreEdgeUntil = 0f;
        _jumpFrame = -1;
        Move = 1f;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(transform.position + Vector3.right * lookAhead, dangerBoxSize);

        Gizmos.color = Color.yellow;
        Vector3 origin = transform.position + new Vector3(lookAhead, -0.8f, 0f);
        Gizmos.DrawLine(origin, origin + Vector3.down * 0.5f);
    }
}