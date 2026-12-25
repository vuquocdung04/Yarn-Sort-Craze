using UnityEngine;

public abstract class SceneTransition : MonoBehaviour
{
    public abstract void Prepare();
    public abstract void Hide();
    public abstract void SetCovered();
    public abstract Awaitable Cover(float duration);
    public abstract Awaitable Reveal(float duration);
}
