using UnityEngine;

public class RunnerController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 7f;  

    private Rigidbody2D _rb;
    private IRunnerInput _input;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _input = GetComponent<IRunnerInput>();  
    }

    private void FixedUpdate()
    {
        _rb.linearVelocity = new Vector2(_input.Move * moveSpeed, _rb.linearVelocity.y);    
    }
}