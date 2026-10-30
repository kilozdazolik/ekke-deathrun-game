using UnityEngine;

public abstract class Trap : MonoBehaviour
{
    [Header("Usage")]
    [SerializeField] private bool reusable = false;   
    [SerializeField] private float cooldown = 3f;     
    
    [ContextMenu("Test Activate")]
    private void TestActivate() => Activate();
    
    [Header("Activation")]
    [SerializeField] private Transform button; 
    public Vector3 ButtonPosition => button != null ? button.position : transform.position;

    private bool _used;        
    private float _readyTime; 
    
    public bool CanActivate => reusable ? Time.time >= _readyTime : !_used;

    public void Activate()
    {
        if (!CanActivate) return;

        _used = true;
        _readyTime = Time.time + cooldown;
        OnActivate();
    }

    protected abstract void OnActivate();
    
    public void ResetTrap()
    {
        _used = false;
        _readyTime = 0f;
        OnReset();
    }

    protected virtual void OnReset() { }
    
    private void OnDrawGizmos()
    {
        if (button == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(button.position, transform.position);
        Gizmos.DrawWireSphere(button.position, 0.3f);
    }
}