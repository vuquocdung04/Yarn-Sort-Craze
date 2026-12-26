using System;
using DG.Tweening;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YarnSortCraze;

public class NewObstacleBox : BaseBox, IPopupScale
{
    [Header("Title")]
    [SerializeField] private SkeletonGraphic title;
    [SpineAnimation(dataField: "title")] [SerializeField] private string appearAnimation = "appear";
    [SpineAnimation(dataField: "title")] [SerializeField] private string idleAnimation = "idle";

    [Header("Glow")]
    [SerializeField] private RectTransform glowRoot;
    [SerializeField] private ParticleFx glow;

    [Header("Obstacle")]
    [SerializeField] private Image picture;
    [SerializeField] private TMP_Text txtName;
    [SerializeField] private TMP_Text txtDescription;
    [SerializeField] private Button btnContinue;
    [SerializeField] private RectTransform continueRoot;

    [Header("Timing")]
    [SerializeField] private float pictureDelay = 0.25f;
    [SerializeField] private float stagger = 0.15f;
    [SerializeField] private float popDuration = 0.4f;
    [SerializeField] private float glowHideDuration = 0.12f;

    private Action onClosed;
    private Sequence intro;

    public override bool ShowsTopBar => false;

    public void Setup(ObstacleEntry obstacle, Action closed)
    {
        picture.sprite = obstacle.picture;
        LocalizedTMP.Bind(txtName).SetKey(obstacle.titleKey);
        LocalizedTMP.Bind(txtDescription).SetKey(obstacle.descriptionKey);
        onClosed = closed;
    }

    protected override void Init() => btnContinue.onClick.AddListener(Continue);

    protected override void InitState()
    {
        intro?.Kill();
        btnContinue.interactable = true;

        title.Initialize(false);
        title.AnimationState.SetAnimation(0, appearAnimation, false);
        title.AnimationState.AddAnimation(0, idleAnimation, true, 0f);

        intro = DOTween.Sequence().SetLink(gameObject);
        Pop(picture.rectTransform, 0);
        Pop(txtName.rectTransform, 1);
        Pop(txtDescription.rectTransform, 2);
        Pop(continueRoot, 3);

        glowRoot.localScale = Vector3.zero;
        intro.InsertCallback(pictureDelay, glow.Play);
        intro.Insert(pictureDelay, glowRoot.DOScale(1f, popDuration).SetEase(Ease.OutCubic));
    }

    protected override void OnDestroy()
    {
        intro?.Kill();
        base.OnDestroy();
    }

    private void Pop(RectTransform item, int order)
    {
        item.localScale = Vector3.zero;
        intro.Insert(pictureDelay + stagger * order, item.DOScale(1f, popDuration).SetEase(Ease.OutBack));
    }

    private void Continue()
    {
        btnContinue.interactable = false;
        intro?.Kill();
        intro = DOTween.Sequence().SetLink(gameObject);
        intro.Append(glowRoot.DOScale(0f, glowHideDuration).SetEase(Ease.OutQuad));
        intro.AppendCallback(glow.Stop);

        Close();
        onClosed?.Invoke();
        onClosed = null;
    }
}
