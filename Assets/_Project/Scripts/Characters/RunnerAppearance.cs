using UnityEngine;

public class RunnerAppearance : MonoBehaviour
{
    private SpriteRenderer[] _renderers;

    public Color Color { get; private set; } = Color.white;

    private void Awake()
    {
        _renderers = GetComponentsInChildren<SpriteRenderer>(true);
    }

    public void SetColor(Color color)
    {
        Color = color;
        foreach (SpriteRenderer sprite in _renderers)
            sprite.color = color;
    }
}
