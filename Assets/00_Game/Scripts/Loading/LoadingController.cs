using UnityEngine;

public class LoadingController : MonoBehaviour
{
    private const float SceneReadyProgress = 0.9f;

    [SerializeField] private LoadingBar bar;
    [SerializeField, Min(0f)] private float loadingDuration = 2f;
    [SerializeField] private ThreadPriority loadPriority = ThreadPriority.BelowNormal;

    private void Start()
    {
        bar.Init();
        RunAsync().Forget();
    }

    private async Awaitable RunAsync()
    {
        float progress = 0f;

        SceneTransitionManager transition = SceneTransitionManager.Instance;
        ThreadPriority previousPriority = Application.backgroundLoadingPriority;
        Application.backgroundLoadingPriority = loadPriority;

        AsyncOperation operation;

        try
        {
            operation = transition.PreloadScene(SceneName.GAME_PLAY);
            if (operation == null) return;

            float elapsed = 0f;

            while (progress < 1f)
            {
                await Awaitable.NextFrameAsync(destroyCancellationToken);
                elapsed += Time.unscaledDeltaTime;

                float timeProgress = loadingDuration > 0f ? elapsed / loadingDuration : 1f;
                float loadProgress = operation.progress / SceneReadyProgress;

                progress = Mathf.Max(progress, Mathf.Min(timeProgress, loadProgress, 1f));
                bar.Show(progress);
            }
        }
        finally
        {
            Application.backgroundLoadingPriority = previousPriority;
        }

        transition.LoadScene(operation);
    }
}
