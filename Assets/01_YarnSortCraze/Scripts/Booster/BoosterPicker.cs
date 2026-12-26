using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace YarnSortCraze
{
    public class BoosterPicker : MonoBehaviour, IPointerDownHandler
    {
        [SerializeField] private Image mask;
        [SerializeField] private GameObject hiddenWhilePicking;
        [Tooltip("Lớp tối riêng của thanh dưới. Cuộn nằm sau thanh sẽ khoét thủng lớp tối chung nên không dùng chung được.")]
        [SerializeField] private Image barShade;

        [Header("Tip")]
        [SerializeField] private RectTransform tipLayer;
        [SerializeField] private RectTransform tip;
        [SerializeField] private TMP_Text txtTip;
        [SerializeField] private Button btnClose;
        [SerializeField] private float tipDuration = 0.3f;

        private readonly List<ItemDimmer> dimmers = new();
        private Camera worldCamera;
        private GamePlayConfigSO config;
        private Action<Ray> onTapped;
        private float dim;

        public void Init(Camera gameCamera, GamePlayConfigSO gamePlayConfig, Action cancel)
        {
            worldCamera = gameCamera;
            config = gamePlayConfig;
            btnClose.onClick.AddListener(cancel.Invoke);
            SetActive(false);
        }

        public void Begin(string tipKey, Vector3 tipPoint, bool canCancel, Action<Ray> tapped)
        {
            this.DOKill(true);
            onTapped = tapped;
            LocalizedTMP.Bind(txtTip).SetKey(tipKey);
            SetActive(true);
            btnClose.gameObject.SetActive(canCancel);
            mask.rectTransform.offsetMin = new Vector2(0f, barShade.rectTransform.rect.height);

            tip.position = tipLayer.Project(tipPoint);
            tip.anchoredPosition = new Vector2(0f, tip.anchoredPosition.y);
            tip.DOKill();
            tip.localScale = Vector3.zero;
            tip.DOScale(1f, tipDuration).SetEase(Ease.OutBack).SetLink(tip.gameObject);
            FadeTo(config.pickDim);
        }

        public void Dim(Component item) => dimmers.Add(new ItemDimmer(item.gameObject));

        public void End()
        {
            onTapped = null;
            tipLayer.gameObject.SetActive(false);
            hiddenWhilePicking.SetActive(true);
            mask.raycastTarget = false;
            FadeTo(0f).OnComplete(Clear);
        }

        public void OnPointerDown(PointerEventData eventData) => onTapped?.Invoke(worldCamera.ScreenPointToRay(eventData.position));

        private Tween FadeTo(float target)
        {
            this.DOKill();
            return DOVirtual.Float(dim, target, config.pickFadeDuration, SetDim).SetTarget(this).SetLink(gameObject);
        }

        private void SetDim(float amount)
        {
            dim = amount;
            mask.color = barShade.color = new Color(0f, 0f, 0f, amount);
            foreach (ItemDimmer dimmer in dimmers) dimmer.Set(amount);
        }

        private void Clear()
        {
            dimmers.Clear();
            barShade.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }

        private void SetActive(bool active)
        {
            gameObject.SetActive(active);
            barShade.gameObject.SetActive(active);
            tipLayer.gameObject.SetActive(active);
            hiddenWhilePicking.SetActive(!active);
            mask.raycastTarget = active;
        }
    }
}
