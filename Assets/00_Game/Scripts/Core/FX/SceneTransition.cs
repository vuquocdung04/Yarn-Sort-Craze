using UnityEngine;

public abstract class SceneTransition : MonoBehaviour
{
    public virtual void Init() => Hide();
    public virtual void SetLoaded() { }
    public abstract void Prepare();
    public abstract void Hide();
    public abstract void SetCovered();
    public abstract Awaitable Cover(float duration);
    public abstract Awaitable Reveal(float duration);
}
