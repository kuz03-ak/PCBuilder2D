using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PCBuilder2D
{
    /// <summary>
    /// Интерактивная посадочная зона (слот) внутри 2D-корпуса системного блока.
    /// Принимает drag-and-drop деталей, подсвечивает статус совместимости и анимирует установку.
    /// </summary>
    public class ComponentSlotView : MonoBehaviour, IDropHandler, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public ComponentCategory Category { get; private set; }

        private Image backgroundImg;
        private Outline borderOutline;
        private Image componentImg;
        private Text placeholderText;
        private Text installedBadgeText;
        private Button removeButton;

        private PCComponentData currentComponent;
        private Action<ComponentCategory> onSelectCategoryCallback;

        private bool isHovered;
        private bool hideBadgeOverride;
        private float punchTimer;
        private float blinkErrorTimer;
        private IssueSeverity? currentIssue;

        public RectTransform SpriteRect => componentImg != null ? componentImg.rectTransform : null;

        public void SetBadgeHidden(bool hidden)
        {
            hideBadgeOverride = hidden;
            RefreshVisuals();
        }

        public void Initialize(
            ComponentCategory category,
            Action<ComponentCategory> onSelectCategory)
        {
            Category = category;
            onSelectCategoryCallback = onSelectCategory;

            backgroundImg = gameObject.AddComponent<Image>();
            backgroundImg.sprite = UIFactory.GetWhiteSprite();
            backgroundImg.color = new Color(0.12f, 0.16f, 0.24f, 0.55f);

            borderOutline = UIFactory.AddBorder(gameObject, UIFactory.BorderSubtle, 2f);

            // Спрайт установленной детали
            GameObject iconGo = new GameObject("PartSprite");
            iconGo.transform.SetParent(transform, false);
            RectTransform iconRt = iconGo.AddComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.03f, 0.03f);
            iconRt.anchorMax = new Vector2(0.97f, 0.97f);
            iconRt.offsetMin = Vector2.zero;
            iconRt.offsetMax = Vector2.zero;
            componentImg = iconGo.AddComponent<Image>();
            componentImg.preserveAspect = (category != ComponentCategory.Case
                && category != ComponentCategory.Motherboard
                && category != ComponentCategory.GPU
                && category != ComponentCategory.PSU
                && category != ComponentCategory.Cooler);
            componentImg.raycastTarget = false;
            componentImg.enabled = false;

            // Подпись пустого слота
            placeholderText = UIFactory.CreateText(
                transform,
                "Placeholder",
                CategoryLabels.GetShortName(category),
                category == ComponentCategory.Case ? 20 : 13,
                new Color(0.75f, 0.83f, 0.95f, 0.85f),
                TextAnchor.MiddleCenter,
                FontStyle.Bold);

            // Подпись установленной детали (маленький шильдик снизу)
            RectTransform badgePanel = UIFactory.CreatePanel(
                transform,
                "InstalledBadge",
                new Color(0.05f, 0.07f, 0.12f, 0.82f),
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(2f, 2f),
                new Vector2(-2f, 20f));
            badgePanel.GetComponent<Image>().raycastTarget = false;
            installedBadgeText = UIFactory.CreateText(
                badgePanel,
                "BadgeLabel",
                string.Empty,
                11,
                UIFactory.TextPrimary,
                TextAnchor.MiddleCenter,
                FontStyle.Normal);
            badgePanel.gameObject.SetActive(false);

            // Кнопка снятия компонента (в правом верхнем углу слота)
            removeButton = UIFactory.CreateButton(
                transform,
                "RemoveBtn",
                "×",
                new Color(0.85f, 0.22f, 0.24f, 0.92f),
                Color.white,
                14,
                FontStyle.Bold);
            RectTransform rmRt = removeButton.GetComponent<RectTransform>();
            rmRt.anchorMin = new Vector2(1f, 1f);
            rmRt.anchorMax = new Vector2(1f, 1f);
            rmRt.pivot = new Vector2(1f, 1f);
            rmRt.anchoredPosition = new Vector2(-3f, -3f);
            rmRt.sizeDelta = new Vector2(22f, 22f);
            removeButton.onClick.AddListener(() => BuildManager.Instance?.RemoveComponent(Category));
            removeButton.gameObject.SetActive(false);

            DragContext.OnDragStateChanged += HandleDragStateChanged;
            RefreshVisuals();
        }

        private void OnDestroy()
        {
            DragContext.OnDragStateChanged -= HandleDragStateChanged;
        }

        private void Update()
        {
            if (punchTimer > 0f)
            {
                punchTimer -= Time.deltaTime;
                float t = Mathf.Clamp01(punchTimer / 0.22f);
                float scale = 1f + Mathf.Sin(t * Mathf.PI) * 0.08f;
                componentImg.rectTransform.localScale = new Vector3(scale, scale, 1f);
                if (punchTimer <= 0f)
                {
                    componentImg.rectTransform.localScale = Vector3.one;
                }
            }

            if (blinkErrorTimer > 0f)
            {
                blinkErrorTimer -= Time.deltaTime;
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 16f);
                borderOutline.effectColor = Color.Lerp(UIFactory.AccentRed, Color.white, pulse * 0.4f);
                if (blinkErrorTimer <= 0f)
                {
                    RefreshVisuals();
                }
            }
        }

        public void SetComponent(PCComponentData data, bool animate)
        {
            currentComponent = data;
            if (data != null && animate)
            {
                punchTimer = 0.22f;
            }
            RefreshVisuals();
        }

        public void SetValidationStatus(IssueSeverity? severity)
        {
            currentIssue = severity;
            RefreshVisuals();
        }

        public void TriggerErrorBlink()
        {
            blinkErrorTimer = 2.4f;
        }

        public void OnDrop(PointerEventData eventData)
        {
            if (!DragContext.IsDragging) return;
            PCComponentData dragged = DragContext.CurrentComponent;
            if (dragged == null) return;

            if (dragged.GetCategoryEnum() == Category)
            {
                BuildManager.Instance?.InstallComponent(dragged);
            }
            else
            {
                // Если бросили корпус/деталь прямо на область корпуса, всё равно можно мягко подсказать
                AudioManager.Instance?.PlayError();
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Right)
            {
                if (currentComponent != null)
                {
                    BuildManager.Instance?.RemoveComponent(Category);
                }
                return;
            }

            if (eventData.button == PointerEventData.InputButton.Left)
            {
                AudioManager.Instance?.PlayClick();
                onSelectCategoryCallback?.Invoke(Category);
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            isHovered = true;
            RefreshVisuals();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            isHovered = false;
            RefreshVisuals();
        }

        private void HandleDragStateChanged(PCComponentData dragged)
        {
            if (backgroundImg != null)
            {
                if (dragged != null)
                {
                    // Во время перетаскивания перехватывает луч только целевой слот,
                    // чтобы перекрывающиеся слоты (например, CPU и Кулер) не мешали друг другу.
                    backgroundImg.raycastTarget = (dragged.GetCategoryEnum() == Category);
                }
                else
                {
                    backgroundImg.raycastTarget = true;
                }
            }
            RefreshVisuals();
        }

        public void RefreshVisuals()
        {
            bool hasPart = currentComponent != null;
            componentImg.enabled = hasPart;
            placeholderText.enabled = !hasPart;

            if (installedBadgeText != null)
            {
                bool showBadge = hasPart && Category != ComponentCategory.Case && !hideBadgeOverride;
                installedBadgeText.transform.parent.gameObject.SetActive(showBadge);
                if (showBadge)
                {
                    installedBadgeText.text = currentComponent.name;
                }
            }

            if (removeButton != null)
            {
                removeButton.gameObject.SetActive(hasPart && isHovered);
            }

            if (hasPart)
            {
                Sprite sp = UIFactory.LoadSprite(currentComponent.spriteKey);
                componentImg.sprite = sp != null ? sp : UIFactory.GetWhiteSprite();
                componentImg.color = sp != null
                    ? Color.white
                    : UIFactory.ParseHexColor(currentComponent.accentHex, UIFactory.AccentCyan);
            }

            // Определение цвета рамки и фона
            Color bgColor = hasPart
                ? new Color(0.08f, 0.11f, 0.17f, Category == ComponentCategory.Case ? 0.35f : 0.15f)
                : new Color(0.11f, 0.16f, 0.25f, isHovered ? 0.80f : 0.55f);

            Color borderColor = hasPart ? new Color(0.25f, 0.45f, 0.65f, 0.65f) : UIFactory.BorderSubtle;

            if (DragContext.IsDragging && DragContext.CurrentComponent != null)
            {
                PCComponentData dragged = DragContext.CurrentComponent;
                if (dragged.GetCategoryEnum() == Category)
                {
                    bool orderOk = BuildManager.Instance == null ||
                                   BuildManager.Instance.CanInstallCategoryNow(Category, out _);
                    bool compatOk = BuildManager.Instance == null ||
                                    CompatibilityValidator.CheckCandidateCompatibility(
                                        dragged, BuildManager.Instance.InstalledComponents, out _);

                    if (orderOk && compatOk)
                    {
                        borderColor = UIFactory.AccentGreen;
                        bgColor = new Color(0.13f, 0.77f, 0.37f, isHovered ? 0.42f : 0.24f);
                    }
                    else
                    {
                        borderColor = UIFactory.AccentRed;
                        bgColor = new Color(0.94f, 0.27f, 0.27f, isHovered ? 0.40f : 0.22f);
                    }
                }
            }
            else if (currentIssue.HasValue && hasPart)
            {
                borderColor = currentIssue.Value == IssueSeverity.Error
                    ? UIFactory.AccentRed
                    : UIFactory.AccentAmber;
            }
            else if (isHovered)
            {
                borderColor = UIFactory.AccentCyan;
            }

            backgroundImg.color = bgColor;
            if (blinkErrorTimer <= 0f)
            {
                borderOutline.effectColor = borderColor;
            }
        }
    }
}
