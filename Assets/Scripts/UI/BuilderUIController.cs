using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PCBuilder2D
{
    /// <summary>
    /// Главный контроллер рабочей сцены конструктора ПК:
    /// верхний HUD, каталог комплектующих слева, 2D-стенд корпуса в центре и диагностика справа.
    /// </summary>
    public class BuilderUIController : MonoBehaviour
    {
        private Canvas rootCanvas;
        private ComponentCategory selectedCategory = ComponentCategory.Case;

        // Верхняя панель HUD
        private Text modeTitleText;
        private Text priceHudText;
        private Text powerHudText;
        private Text statusHudText;
        private Text soundBtnText;

        private enum CatalogSortMode
        {
            PriceAsc,
            PriceDesc,
            PerformanceDesc,
            NameAsc
        }

        // Каталог слева
        private readonly Dictionary<ComponentCategory, Button> categoryTabButtons =
            new Dictionary<ComponentCategory, Button>();
        private RectTransform catalogListContent;
        private Text catalogHeaderText;
        private bool onlyCompatibleFilter;
        private Button compatFilterButton;
        private Text compatFilterButtonText;
        private InputField searchInputField;
        private Button clearSearchButton;
        private string searchQuery = string.Empty;
        private CatalogSortMode sortMode = CatalogSortMode.PriceAsc;
        private Button sortButton;
        private Text sortButtonText;
        private RectTransform quickFiltersContainer;
        private string activeSubFilter = "ALL";

        // Центр
        private CaseWorkbenchView workbenchView;
        private Button powerButton;
        private Text powerButtonText;
        private Image powerButtonImage;
        private Text toastText;
        private Image toastBg;
        private float toastTimer;

        // Правая панель инспектора и диагностики
        private Text orderRequirementsText;
        private Text metricsText;
        private Image cpuBarFill;
        private Image gpuBarFill;
        private Image psuBarFill;
        private RectTransform issuesListContent;

        // Модальные окна
        private ReportModalController reportModal;
        private PauseMenuController pauseMenu;

        private void Start()
        {
            EnsureCoreManagers();
            BuildFullInterface();
            SubscribeEvents();
            SelectCategory(ComponentCategory.Case);
            RefreshAll(BuildManager.Instance.LastReport);
        }

        private void EnsureCoreManagers()
        {
            if (AudioManager.Instance == null)
            {
                GameObject audioGo = new GameObject("AudioManager");
                audioGo.AddComponent<AudioManager>();
            }

            if (BuildManager.Instance == null)
            {
                GameObject bmGo = new GameObject("BuildManager");
                bmGo.AddComponent<BuildManager>();
            }
        }

        private void BuildFullInterface()
        {
            rootCanvas = UIFactory.CreateMainCanvas("BuilderCanvas");

            // Основной фон
            RectTransform bg = UIFactory.CreatePanel(
                rootCanvas.transform, "RootBackground", UIFactory.BgDark, Vector2.zero, Vector2.one);

            BuildTopHud(bg);
            BuildLeftCatalogPanel(bg);
            BuildCenterWorkbenchArea(bg);
            BuildRightDiagnosticsPanel(bg);

            // Модальное окно отчёта
            GameObject reportGo = new GameObject("ReportModalController");
            reportGo.transform.SetParent(rootCanvas.transform, false);
            reportModal = reportGo.AddComponent<ReportModalController>();
            reportModal.BuildModal(rootCanvas.transform);

            // Меню паузы
            GameObject pauseGo = new GameObject("PauseMenuController");
            pauseGo.transform.SetParent(rootCanvas.transform, false);
            pauseMenu = pauseGo.AddComponent<PauseMenuController>();
            pauseMenu.BuildPauseMenu(rootCanvas.transform);
        }

        private void BuildTopHud(Transform parent)
        {
            RectTransform hud = UIFactory.CreatePanel(
                parent, "TopHUD", UIFactory.PanelDark,
                new Vector2(0f, 0.92f), new Vector2(1f, 1f));
            UIFactory.AddBorder(hud.gameObject, UIFactory.BorderSubtle, 1.5f);

            string modeStr = BuildManager.Instance.IsOrderMode
                ? $"ЗАКАЗ #{BuildManager.Instance.ActiveOrder.orderNumber}: {BuildManager.Instance.ActiveOrder.title}"
                : "РЕЖИМ: СВОБОДНАЯ СБОРКА";

            modeTitleText = UIFactory.CreateText(
                hud, "ModeTitle", modeStr, 15, UIFactory.AccentCyan, TextAnchor.MiddleLeft, FontStyle.Bold);
            modeTitleText.rectTransform.anchorMin = new Vector2(0.010f, 0.1f);
            modeTitleText.rectTransform.anchorMax = new Vector2(0.255f, 0.9f);

            priceHudText = UIFactory.CreateText(
                hud, "PriceHud", "Цена: 0 ₽", 14, UIFactory.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            priceHudText.rectTransform.anchorMin = new Vector2(0.262f, 0.1f);
            priceHudText.rectTransform.anchorMax = new Vector2(0.415f, 0.9f);

            powerHudText = UIFactory.CreateText(
                hud, "PowerHud", "TDP: 0 Вт | БП: —", 13, UIFactory.TextSecondary, TextAnchor.MiddleLeft);
            powerHudText.rectTransform.anchorMin = new Vector2(0.420f, 0.1f);
            powerHudText.rectTransform.anchorMax = new Vector2(0.575f, 0.9f);

            statusHudText = UIFactory.CreateText(
                hud, "StatusHud", "Деталей: 0/8", 13, UIFactory.AccentAmber, TextAnchor.MiddleCenter, FontStyle.Bold);
            statusHudText.rectTransform.anchorMin = new Vector2(0.580f, 0.1f);
            statusHudText.rectTransform.anchorMax = new Vector2(0.728f, 0.9f);

            // Кнопки управления справа в HUD
            AddHudButton(hud, "Сохранить", UIFactory.PanelLight, 0.735f, 0.798f, () => BuildManager.Instance.SaveBuild());
            AddHudButton(hud, "Загрузить", UIFactory.PanelLight, 0.802f, 0.865f, () => BuildManager.Instance.LoadSavedBuild());
            AddHudButton(hud, "Очистить", new Color(0.42f, 0.18f, 0.22f, 1f), 0.862f, 0.912f, () => BuildManager.Instance.ClearBuild());

            Button soundBtn = AddHudButton(hud, "Звук+", UIFactory.PanelLight, 0.916f, 0.958f, ToggleSound);
            soundBtnText = soundBtn.GetComponentInChildren<Text>();
            UpdateSoundBtnText();

            AddHudButton(hud, "Esc", UIFactory.AccentCyan, 0.962f, 0.992f, () =>
            {
                AudioManager.Instance?.PlayClick();
                BuildManager.Instance?.TogglePause();
            });
        }

        private Button AddHudButton(
            Transform hud,
            string label,
            Color color,
            float xMin,
            float xMax,
            UnityEngine.Events.UnityAction onClick)
        {
            Color textColor = color == UIFactory.AccentCyan ? new Color(0.04f, 0.08f, 0.12f, 1f) : UIFactory.TextPrimary;
            Button btn = UIFactory.CreateButton(hud, "HudBtn_" + label, label, color, textColor, 13, FontStyle.Bold);
            UIFactory.SetAnchors(btn.GetComponent<RectTransform>(), new Vector2(xMin, 0.16f), new Vector2(xMax, 0.84f));
            btn.onClick.AddListener(onClick);
            return btn;
        }

        private void BuildLeftCatalogPanel(Transform parent)
        {
            RectTransform left = UIFactory.CreatePanel(
                parent, "LeftCatalogPanel", UIFactory.PanelDark,
                new Vector2(0.008f, 0.015f), new Vector2(0.285f, 0.905f));
            UIFactory.AddBorder(left.gameObject, UIFactory.BorderSubtle, 1.5f);

            catalogHeaderText = UIFactory.CreateText(
                left, "CatalogHeader", "КАТАЛОГ", 14, UIFactory.AccentCyan, TextAnchor.MiddleLeft, FontStyle.Bold);
            catalogHeaderText.rectTransform.anchorMin = new Vector2(0.03f, 0.948f);
            catalogHeaderText.rectTransform.anchorMax = new Vector2(0.47f, 0.992f);

            compatFilterButton = UIFactory.CreateButton(
                left, "CompatFilterBtn", "Фильтр: Все", UIFactory.PanelLight, UIFactory.TextPrimary, 12, FontStyle.Bold);
            UIFactory.SetAnchors(compatFilterButton.GetComponent<RectTransform>(),
                new Vector2(0.49f, 0.950f), new Vector2(0.975f, 0.990f));
            compatFilterButtonText = compatFilterButton.GetComponentInChildren<Text>();
            compatFilterButton.onClick.AddListener(() =>
            {
                onlyCompatibleFilter = !onlyCompatibleFilter;
                AudioManager.Instance?.PlayClick();
                UpdateCompatFilterVisual();
                PopulateCatalogItems();
            });

            // Сетка 4x2 кнопок категорий (адаптивная через 2 строки с HorizontalLayoutGroup)
            RectTransform tabsArea = UIFactory.CreatePanel(
                left, "CategoryTabs", new Color(0f, 0f, 0f, 0f),
                new Vector2(0.025f, 0.835f), new Vector2(0.975f, 0.942f));
            tabsArea.GetComponent<Image>().raycastTarget = false;

            VerticalLayoutGroup tabsVlg = tabsArea.gameObject.AddComponent<VerticalLayoutGroup>();
            tabsVlg.spacing = 5f;
            tabsVlg.childControlWidth = true;
            tabsVlg.childControlHeight = true;
            tabsVlg.childForceExpandWidth = true;
            tabsVlg.childForceExpandHeight = true;

            for (int row = 0; row < 2; row++)
            {
                GameObject rowGo = new GameObject("TabRow_" + row);
                rowGo.transform.SetParent(tabsArea, false);
                rowGo.AddComponent<RectTransform>();
                HorizontalLayoutGroup hlg = rowGo.AddComponent<HorizontalLayoutGroup>();
                hlg.spacing = 5f;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = true;
                hlg.childForceExpandHeight = true;

                for (int col = 0; col < 4; col++)
                {
                    int idx = row * 4 + col;
                    if (idx >= CategoryLabels.All.Length) break;
                    ComponentCategory cat = CategoryLabels.All[idx];
                    Button tabBtn = UIFactory.CreateButton(
                        rowGo.transform, "Tab_" + cat, CategoryLabels.GetShortName(cat),
                        UIFactory.PanelLight, UIFactory.TextPrimary, 12, FontStyle.Bold);
                    ComponentCategory captured = cat;
                    tabBtn.onClick.AddListener(() =>
                    {
                        AudioManager.Instance?.PlayClick();
                        SelectCategory(captured);
                    });
                    categoryTabButtons[cat] = tabBtn;
                }
            }

            // Строка поиска + кнопка сортировки
            searchInputField = UIFactory.CreateInputField(left, "SearchInput", "Поиск по названию, сокету, DDR...", 12);
            UIFactory.SetAnchors(searchInputField.GetComponent<RectTransform>(),
                new Vector2(0.025f, 0.782f), new Vector2(0.635f, 0.825f));
            searchInputField.onValueChanged.AddListener(val =>
            {
                searchQuery = val != null ? val.Trim() : string.Empty;
                if (clearSearchButton != null)
                {
                    clearSearchButton.gameObject.SetActive(!string.IsNullOrEmpty(searchQuery));
                }
                PopulateCatalogItems();
            });

            clearSearchButton = UIFactory.CreateButton(
                searchInputField.transform, "ClearSearchBtn", "×",
                new Color(0.28f, 0.34f, 0.45f, 0.9f), UIFactory.TextPrimary, 13, FontStyle.Bold);
            UIFactory.SetAnchors(clearSearchButton.GetComponent<RectTransform>(),
                new Vector2(0.89f, 0.12f), new Vector2(0.985f, 0.88f));
            clearSearchButton.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                searchInputField.text = string.Empty;
            });
            clearSearchButton.gameObject.SetActive(false);

            sortButton = UIFactory.CreateButton(
                left, "SortBtn", "Сорт: Цена ↑", UIFactory.PanelLight, UIFactory.TextPrimary, 12, FontStyle.Bold);
            UIFactory.SetAnchors(sortButton.GetComponent<RectTransform>(),
                new Vector2(0.650f, 0.782f), new Vector2(0.975f, 0.825f));
            sortButtonText = sortButton.GetComponentInChildren<Text>();
            sortButton.onClick.AddListener(CycleSortMode);

            // Контекстные быстрые фильтры по характеристикам (сокет, DDR4/DDR5, ATX/mATX и т.д.)
            quickFiltersContainer = UIFactory.CreatePanel(
                left, "QuickFiltersRow", new Color(0f, 0f, 0f, 0f),
                new Vector2(0.025f, 0.736f), new Vector2(0.975f, 0.774f));
            quickFiltersContainer.GetComponent<Image>().raycastTarget = false;

            HorizontalLayoutGroup qfHlg = quickFiltersContainer.gameObject.AddComponent<HorizontalLayoutGroup>();
            qfHlg.spacing = 4f;
            qfHlg.childControlWidth = true;
            qfHlg.childControlHeight = true;
            qfHlg.childForceExpandWidth = true;
            qfHlg.childForceExpandHeight = true;

            // Прокручиваемый список карточек комплектующих
            catalogListContent = CreateScrollList(
                left, "CatalogScroll",
                new Vector2(0.025f, 0.015f), new Vector2(0.975f, 0.726f), 8f);
        }

        private void BuildCenterWorkbenchArea(Transform parent)
        {
            RectTransform center = UIFactory.CreatePanel(
                parent, "CenterWorkbenchArea", new Color(0f, 0f, 0f, 0f),
                new Vector2(0.292f, 0.015f), new Vector2(0.715f, 0.905f));
            center.GetComponent<Image>().raycastTarget = false;

            // 2D-стенд корпуса
            GameObject wbGo = new GameObject("CaseWorkbenchView");
            wbGo.transform.SetParent(center, false);
            RectTransform wbRt = wbGo.AddComponent<RectTransform>();
            UIFactory.SetAnchors(wbRt, Vector2.zero, Vector2.one);
            workbenchView = wbGo.AddComponent<CaseWorkbenchView>();
            workbenchView.BuildWorkbench(center, SelectCategory);

            // Всплывающее уведомление (тост) над нижней панелью
            RectTransform toastRt = UIFactory.CreatePanel(
                center, "ToastPanel", new Color(0.07f, 0.11f, 0.18f, 0.92f),
                new Vector2(0.08f, 0.125f), new Vector2(0.92f, 0.175f));
            toastBg = toastRt.GetComponent<Image>();
            toastBg.raycastTarget = false;
            toastText = UIFactory.CreateText(
                toastRt, "ToastText", "", 13, UIFactory.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
            toastRt.gameObject.SetActive(false);

            // Нижняя панель кнопок запуска ПК и отчёта
            RectTransform actionBar = UIFactory.CreatePanel(
                center, "ActionBar", UIFactory.PanelDark,
                new Vector2(0.02f, 0.005f), new Vector2(0.98f, 0.095f));
            UIFactory.AddBorder(actionBar.gameObject, UIFactory.BorderSubtle, 1.5f);

            powerButton = UIFactory.CreateButton(
                actionBar, "PowerButton", "▶  ЗАПУСТИТЬ ПК (POST)",
                UIFactory.AccentGreen, new Color(0.04f, 0.08f, 0.12f, 1f), 16, FontStyle.Bold);
            UIFactory.SetAnchors(powerButton.GetComponent<RectTransform>(), new Vector2(0.03f, 0.15f), new Vector2(0.62f, 0.85f));
            powerButtonImage = powerButton.GetComponent<Image>();
            powerButtonText = powerButton.GetComponentInChildren<Text>();
            powerButton.onClick.AddListener(OnPowerButtonClicked);

            Button reportBtn = UIFactory.CreateButton(
                actionBar, "ReportButton", "Итоговый отчёт",
                UIFactory.AccentCyan, new Color(0.04f, 0.08f, 0.12f, 1f), 15, FontStyle.Bold);
            UIFactory.SetAnchors(reportBtn.GetComponent<RectTransform>(), new Vector2(0.65f, 0.15f), new Vector2(0.97f, 0.85f));
            reportBtn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                reportModal.ShowReport(BuildManager.Instance.LastReport, BuildManager.Instance.ActiveOrder);
            });
        }

        private void BuildRightDiagnosticsPanel(Transform parent)
        {
            RectTransform right = UIFactory.CreatePanel(
                parent, "RightDiagnosticsPanel", UIFactory.PanelDark,
                new Vector2(0.722f, 0.015f), new Vector2(0.992f, 0.905f));
            UIFactory.AddBorder(right.gameObject, UIFactory.BorderSubtle, 1.5f);

            float nextTop = 0.985f;

            // Блок заказа (если активен режим заказов)
            if (BuildManager.Instance.IsOrderMode)
            {
                RectTransform orderBox = UIFactory.CreatePanel(
                    right, "OrderBox", UIFactory.CardBg,
                    new Vector2(0.03f, 0.72f), new Vector2(0.97f, nextTop));
                UIFactory.AddBorder(orderBox.gameObject, UIFactory.AccentCyan, 1.5f);

                orderRequirementsText = UIFactory.CreateText(
                    orderBox, "OrderReqs", "", 13, UIFactory.TextPrimary, TextAnchor.UpperLeft);
                orderRequirementsText.rectTransform.offsetMin = new Vector2(10f, 6f);
                orderRequirementsText.rectTransform.offsetMax = new Vector2(-10f, -6f);
                nextTop = 0.705f;
            }

            // Блок показателей системы и прогресс-баров
            float metricsBottom = BuildManager.Instance.IsOrderMode ? 0.45f : 0.68f;
            RectTransform metricsBox = UIFactory.CreatePanel(
                right, "MetricsBox", UIFactory.CardBg,
                new Vector2(0.03f, metricsBottom), new Vector2(0.97f, nextTop));
            UIFactory.AddBorder(metricsBox.gameObject, UIFactory.BorderSubtle, 1f);

            Text mHeader = UIFactory.CreateText(
                metricsBox, "MHeader", "ПАРАМЕТРЫ СБОРКИ", 14, UIFactory.AccentCyan, TextAnchor.MiddleLeft, FontStyle.Bold);
            mHeader.rectTransform.anchorMin = new Vector2(0.04f, 0.84f);
            mHeader.rectTransform.anchorMax = new Vector2(0.96f, 0.97f);

            cpuBarFill = CreateMetricBar(metricsBox, "CPU", 0.64f, 0.78f, UIFactory.AccentCyan);
            gpuBarFill = CreateMetricBar(metricsBox, "GPU", 0.46f, 0.60f, UIFactory.AccentGreen);
            psuBarFill = CreateMetricBar(metricsBox, "БП / TDP", 0.28f, 0.42f, UIFactory.AccentAmber);

            metricsText = UIFactory.CreateText(
                metricsBox, "MetricsSummary", "", 13, UIFactory.TextSecondary, TextAnchor.MiddleLeft);
            metricsText.rectTransform.anchorMin = new Vector2(0.04f, 0.04f);
            metricsText.rectTransform.anchorMax = new Vector2(0.96f, 0.26f);

            // Блок списка проверки совместимости
            Text diagHeader = UIFactory.CreateText(
                right, "DiagHeader", "ПРОВЕРКА СОВМЕСТИМОСТИ", 14, UIFactory.AccentCyan, TextAnchor.MiddleLeft, FontStyle.Bold);
            diagHeader.rectTransform.anchorMin = new Vector2(0.03f, metricsBottom - 0.055f);
            diagHeader.rectTransform.anchorMax = new Vector2(0.97f, metricsBottom - 0.01f);

            issuesListContent = CreateScrollList(
                right, "IssuesScroll",
                new Vector2(0.03f, 0.018f), new Vector2(0.97f, metricsBottom - 0.06f), 6f);
        }

        private Image CreateMetricBar(Transform parent, string label, float yMin, float yMax, Color fillColor)
        {
            Text lbl = UIFactory.CreateText(parent, "Lbl_" + label, label, 12, UIFactory.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            lbl.rectTransform.anchorMin = new Vector2(0.04f, yMin);
            lbl.rectTransform.anchorMax = new Vector2(0.28f, yMax);

            RectTransform barBg = UIFactory.CreatePanel(
                parent, "BarBg_" + label, new Color(0.07f, 0.10f, 0.16f, 1f),
                new Vector2(0.30f, yMin + 0.02f), new Vector2(0.95f, yMax - 0.02f));

            RectTransform fillRt = UIFactory.CreatePanel(
                barBg, "Fill", fillColor, Vector2.zero, new Vector2(0f, 1f));
            return fillRt.GetComponent<Image>();
        }

        private RectTransform CreateScrollList(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            float spacing)
        {
            GameObject scrollGo = new GameObject(name);
            scrollGo.transform.SetParent(parent, false);
            RectTransform scrollRt = scrollGo.AddComponent<RectTransform>();
            UIFactory.SetAnchors(scrollRt, anchorMin, anchorMax);

            Image scrollBg = scrollGo.AddComponent<Image>();
            scrollBg.sprite = UIFactory.GetWhiteSprite();
            scrollBg.color = new Color(0.07f, 0.09f, 0.15f, 0.65f);

            ScrollRect sr = scrollGo.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.scrollSensitivity = 28f;
            sr.movementType = ScrollRect.MovementType.Clamped;

            GameObject viewport = new GameObject("Viewport");
            viewport.transform.SetParent(scrollGo.transform, false);
            RectTransform vpRt = viewport.AddComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = new Vector2(4f, 4f);
            vpRt.offsetMax = new Vector2(-4f, -4f);
            viewport.AddComponent<RectMask2D>();
            sr.viewport = vpRt;

            GameObject content = new GameObject("Content");
            content.transform.SetParent(viewport.transform, false);
            RectTransform contentRt = content.AddComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = new Vector2(0f, 0f);

            VerticalLayoutGroup vlg = content.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = spacing;
            vlg.padding = new RectOffset(4, 4, 4, 4);
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter fitter = content.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.content = contentRt;
            return contentRt;
        }

        private void SubscribeEvents()
        {
            if (BuildManager.Instance == null) return;
            BuildManager.Instance.OnBuildChanged += RefreshAll;
            BuildManager.Instance.OnPowerStateChanged += HandlePowerChanged;
            BuildManager.Instance.OnNotification += ShowToast;
        }

        private void OnDestroy()
        {
            if (BuildManager.Instance == null) return;
            BuildManager.Instance.OnBuildChanged -= RefreshAll;
            BuildManager.Instance.OnPowerStateChanged -= HandlePowerChanged;
            BuildManager.Instance.OnNotification -= ShowToast;
        }

        private void Update()
        {
            if (toastTimer > 0f)
            {
                toastTimer -= Time.deltaTime;
                if (toastTimer <= 0f && toastBg != null)
                {
                    toastBg.gameObject.SetActive(false);
                }
            }
        }

        public void SelectCategory(ComponentCategory category)
        {
            selectedCategory = category;
            activeSubFilter = "ALL";
            RefreshCategoryTabs();
            RebuildQuickFilters();
            PopulateCatalogItems();
        }

        private void RefreshAll(BuildValidationReport report)
        {
            if (report == null) return;

            RefreshCategoryTabs();
            PopulateCatalogItems();
            RefreshTopHud(report);
            RefreshMetrics(report);
            RefreshOrderPanel(report);
            RefreshIssuesList(report);
            UpdatePowerButtonVisuals();
        }

        private void RefreshCategoryTabs()
        {
            foreach (var kvp in categoryTabButtons)
            {
                ComponentCategory cat = kvp.Key;
                Button btn = kvp.Value;
                bool isSelected = cat == selectedCategory;
                bool isInstalled = BuildManager.Instance.GetInstalled(cat) != null;

                Image img = btn.GetComponent<Image>();
                Text txt = btn.GetComponentInChildren<Text>();

                string prefix = isInstalled ? "✓ " : "";
                txt.text = prefix + CategoryLabels.GetShortName(cat);

                if (isSelected)
                {
                    img.color = UIFactory.AccentCyan;
                    txt.color = new Color(0.04f, 0.08f, 0.12f, 1f);
                }
                else if (isInstalled)
                {
                    img.color = new Color(0.11f, 0.30f, 0.22f, 1f);
                    txt.color = UIFactory.TextPrimary;
                }
                else
                {
                    img.color = UIFactory.PanelLight;
                    txt.color = UIFactory.TextPrimary;
                }
            }
        }

        private void PopulateCatalogItems()
        {
            for (int i = catalogListContent.childCount - 1; i >= 0; i--)
            {
                Destroy(catalogListContent.GetChild(i).gameObject);
            }

            List<PCComponentData> allInCategory = CatalogLoader.GetByCategory(selectedCategory);
            PCComponentData installedInCat = BuildManager.Instance.GetInstalled(selectedCategory);

            // Фильтрация по совместимости, быстрому фильтру и строке поиска
            List<PCComponentData> items = new List<PCComponentData>();
            for (int i = 0; i < allInCategory.Count; i++)
            {
                PCComponentData item = allInCategory[i];
                bool isCurrent = installedInCat != null && installedInCat.id == item.id;
                bool isCompat = CompatibilityValidator.CheckCandidateCompatibility(
                    item, BuildManager.Instance.InstalledComponents, out _);

                if (onlyCompatibleFilter && !isCompat && !isCurrent) continue;
                if (!MatchesSubFilter(item, activeSubFilter)) continue;
                if (!MatchesSearch(item, searchQuery)) continue;

                items.Add(item);
            }

            // Сортировка
            SortCatalogItems(items);

            if (catalogHeaderText != null)
            {
                catalogHeaderText.text = $"КАТАЛОГ ({items.Count}/{allInCategory.Count})";
            }

            if (items.Count == 0)
            {
                CreateEmptyCatalogNotice();
                return;
            }

            for (int i = 0; i < items.Count; i++)
            {
                PCComponentData item = items[i];
                bool isCurrent = installedInCat != null && installedInCat.id == item.id;
                bool isCompat = CompatibilityValidator.CheckCandidateCompatibility(
                    item, BuildManager.Instance.InstalledComponents, out string conflict);

                GameObject cardGo = new GameObject("Item_" + item.id);
                cardGo.transform.SetParent(catalogListContent, false);
                RectTransform cardRt = cardGo.AddComponent<RectTransform>();
                cardRt.sizeDelta = new Vector2(0f, 108f);

                LayoutElement le = cardGo.AddComponent<LayoutElement>();
                le.preferredHeight = 108f;

                Image bg = cardGo.AddComponent<Image>();
                bg.sprite = UIFactory.GetWhiteSprite();
                bg.color = isCurrent ? UIFactory.CardSelected : UIFactory.CardBg;

                Color border = isCurrent
                    ? UIFactory.AccentGreen
                    : (isCompat ? UIFactory.BorderSubtle : UIFactory.AccentRed);
                UIFactory.AddBorder(cardGo, border, isCurrent ? 2f : 1.2f);

                // Поддержка перетаскивания (drag-and-drop)
                DraggableCatalogItem dragComp = cardGo.AddComponent<DraggableCatalogItem>();
                dragComp.Initialize(item, rootCanvas);

                // Миниатюра спрайта слева
                RectTransform thumbBox = UIFactory.CreatePanel(
                    cardRt, "ThumbBox", new Color(0.08f, 0.11f, 0.17f, 1f),
                    new Vector2(0.025f, 0.12f), new Vector2(0.24f, 0.88f));
                thumbBox.GetComponent<Image>().raycastTarget = false;

                GameObject iconGo = new GameObject("Icon");
                iconGo.transform.SetParent(thumbBox, false);
                RectTransform iconRt = iconGo.AddComponent<RectTransform>();
                UIFactory.SetAnchors(iconRt, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f));
                Image iconImg = iconGo.AddComponent<Image>();
                Sprite sp = UIFactory.LoadSprite(item.spriteKey);
                iconImg.sprite = sp != null ? sp : UIFactory.GetWhiteSprite();
                iconImg.preserveAspect = true;
                iconImg.color = sp != null ? Color.white : UIFactory.ParseHexColor(item.accentHex, UIFactory.AccentCyan);
                iconImg.raycastTarget = false;

                // Название и характеристики
                Text nameTxt = UIFactory.CreateText(
                    cardRt, "Name", item.name, 14, UIFactory.TextPrimary, TextAnchor.UpperLeft, FontStyle.Bold);
                nameTxt.rectTransform.anchorMin = new Vector2(0.26f, 0.67f);
                nameTxt.rectTransform.anchorMax = new Vector2(0.97f, 0.93f);

                Text specTxt = UIFactory.CreateText(
                    cardRt, "Specs", item.GetShortSpecs(), 12, UIFactory.TextSecondary, TextAnchor.UpperLeft);
                specTxt.rectTransform.anchorMin = new Vector2(0.26f, 0.42f);
                specTxt.rectTransform.anchorMax = new Vector2(0.97f, 0.67f);

                // Статус совместимости
                string badge = isCurrent
                    ? "✓ Установлено"
                    : (isCompat ? "✓ Совместимо" : "[!] " + conflict);
                Color badgeColor = isCurrent
                    ? UIFactory.AccentGreen
                    : (isCompat ? new Color(0.45f, 0.86f, 0.60f, 1f) : UIFactory.AccentRed);

                Text compatTxt = UIFactory.CreateText(
                    cardRt, "Compat", badge, 11, badgeColor, TextAnchor.MiddleLeft, FontStyle.Bold);
                compatTxt.rectTransform.anchorMin = new Vector2(0.26f, 0.08f);
                compatTxt.rectTransform.anchorMax = new Vector2(0.68f, 0.36f);

                // Цена
                Text priceTxt = UIFactory.CreateText(
                    cardRt, "Price", $"{item.price:N0} ₽", 14, UIFactory.AccentAmber, TextAnchor.MiddleRight, FontStyle.Bold);
                priceTxt.rectTransform.anchorMin = new Vector2(0.66f, 0.42f);
                priceTxt.rectTransform.anchorMax = new Vector2(0.97f, 0.67f);

                // Кнопка быстрой установки / снятия
                PCComponentData capturedItem = item;
                Button actionBtn = UIFactory.CreateButton(
                    cardRt, "InstallBtn",
                    isCurrent ? "Снять" : "Установить",
                    isCurrent ? new Color(0.55f, 0.20f, 0.22f, 1f) : UIFactory.AccentCyan,
                    isCurrent ? UIFactory.TextPrimary : new Color(0.04f, 0.08f, 0.12f, 1f),
                    12, FontStyle.Bold);
                UIFactory.SetAnchors(actionBtn.GetComponent<RectTransform>(), new Vector2(0.69f, 0.08f), new Vector2(0.97f, 0.36f));
                actionBtn.onClick.AddListener(() =>
                {
                    if (isCurrent) BuildManager.Instance.RemoveComponent(capturedItem.GetCategoryEnum());
                    else BuildManager.Instance.InstallComponent(capturedItem);
                });
            }
        }

        private void RefreshTopHud(BuildValidationReport report)
        {
            if (BuildManager.Instance.IsOrderMode)
            {
                int limit = BuildManager.Instance.ActiveOrder.maxBudget;
                priceHudText.text = $"Цена: {report.totalPrice:N0} / {limit:N0} ₽";
                priceHudText.color = report.totalPrice <= limit ? UIFactory.TextPrimary : UIFactory.AccentRed;
            }
            else
            {
                priceHudText.text = $"Цена: {report.totalPrice:N0} ₽";
                priceHudText.color = UIFactory.TextPrimary;
            }

            string psuStr = report.installedPsuWatts > 0 ? $"{report.installedPsuWatts} Вт" : "—";
            powerHudText.text = $"Нагрузка: {report.estimatedWatts} Вт | БП: {psuStr}";

            if (report.CanPowerOn)
            {
                statusHudText.text = report.hasWarnings
                    ? $"Готов ({report.WarningCount} предупр.)"
                    : "Готов к запуску ✓";
                statusHudText.color = report.hasWarnings ? UIFactory.AccentAmber : UIFactory.AccentGreen;
            }
            else
            {
                statusHudText.text = $"Собрано {report.installedCount}/8 • Ошибок: {report.ErrorCount}";
                statusHudText.color = UIFactory.AccentRed;
            }
        }

        private void RefreshMetrics(BuildValidationReport report)
        {
            SetBarFill(cpuBarFill, report.cpuScore / 100f);
            SetBarFill(gpuBarFill, report.gpuScore / 100f);

            float psuRatio = report.installedPsuWatts > 0
                ? Mathf.Clamp01((float)report.estimatedWatts / report.installedPsuWatts)
                : 0f;
            SetBarFill(psuBarFill, psuRatio);
            psuBarFill.color = (report.installedPsuWatts > 0 && report.installedPsuWatts < report.recommendedPsuWatts)
                ? UIFactory.AccentRed
                : UIFactory.AccentAmber;

            metricsText.text =
                $"Индекс ПК: {report.overallPerformanceScore}/100  •  ОЗУ: {report.ramGb} ГБ  •  SSD: {report.storageGb} ГБ  •  Рек. БП: {report.recommendedPsuWatts} Вт";
        }

        private void SetBarFill(Image fillImg, float normalized)
        {
            if (fillImg == null) return;
            RectTransform rt = fillImg.rectTransform;
            rt.anchorMax = new Vector2(Mathf.Clamp01(normalized), 1f);
        }

        private void RefreshOrderPanel(BuildValidationReport report)
        {
            if (!BuildManager.Instance.IsOrderMode || orderRequirementsText == null) return;

            OrderData order = BuildManager.Instance.ActiveOrder;
            OrderEvaluationResult eval = OrderEvaluator.Evaluate(order, BuildManager.Instance.InstalledComponents, report);

            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine($"ЗАКАЗ #{order.orderNumber}: {order.clientName}");
            for (int i = 0; i < eval.checks.Count; i++)
            {
                string mark = eval.checks[i].passed ? "✓" : "✗";
                sb.AppendLine($"{mark} {eval.checks[i].label}");
            }
            orderRequirementsText.text = sb.ToString();
        }

        private void RefreshIssuesList(BuildValidationReport report)
        {
            for (int i = issuesListContent.childCount - 1; i >= 0; i--)
            {
                Destroy(issuesListContent.GetChild(i).gameObject);
            }

            if (report.issues.Count == 0)
            {
                CreateIssueCard("✓ Все компоненты полностью совместимы. Можно запускать ПК!", UIFactory.AccentGreen);
                return;
            }

            for (int i = 0; i < report.issues.Count; i++)
            {
                ValidationIssue issue = report.issues[i];
                Color color = issue.severity == IssueSeverity.Error ? UIFactory.AccentRed : UIFactory.AccentAmber;
                string prefix = issue.severity == IssueSeverity.Error ? "[X] " : "[!] ";
                CreateIssueCard(prefix + issue.message, color);
            }
        }

        private void CreateIssueCard(string text, Color accentColor)
        {
            GameObject go = new GameObject("IssueCard");
            go.transform.SetParent(issuesListContent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0f, 52f);

            LayoutElement le = go.AddComponent<LayoutElement>();
            le.preferredHeight = 52f;

            Image bg = go.AddComponent<Image>();
            bg.sprite = UIFactory.GetWhiteSprite();
            bg.color = new Color(accentColor.r * 0.16f, accentColor.g * 0.16f, accentColor.b * 0.16f, 0.85f);
            UIFactory.AddBorder(go, accentColor, 1.2f);

            Text txt = UIFactory.CreateText(go.transform, "Msg", text, 12, UIFactory.TextPrimary, TextAnchor.MiddleLeft);
            txt.rectTransform.offsetMin = new Vector2(10f, 4f);
            txt.rectTransform.offsetMax = new Vector2(-10f, -4f);
        }

        private void OnPowerButtonClicked()
        {
            if (BuildManager.Instance.IsPowerOn)
            {
                BuildManager.Instance.PowerOff();
            }
            else
            {
                BuildValidationReport report = BuildManager.Instance.TryPowerOn();
                reportModal.ShowReport(report, BuildManager.Instance.ActiveOrder);
            }
            UpdatePowerButtonVisuals();
        }

        private void HandlePowerChanged(bool isOn, BuildValidationReport report)
        {
            UpdatePowerButtonVisuals();
        }

        private void UpdatePowerButtonVisuals()
        {
            if (powerButtonImage == null || powerButtonText == null) return;
            bool isOn = BuildManager.Instance != null && BuildManager.Instance.IsPowerOn;
            powerButtonImage.color = isOn ? UIFactory.AccentRed : UIFactory.AccentGreen;
            powerButtonText.text = isOn ? "■  ВЫКЛЮЧИТЬ ПК" : "▶  ЗАПУСТИТЬ ПК (POST)";
            powerButtonText.color = isOn ? UIFactory.TextPrimary : new Color(0.04f, 0.08f, 0.12f, 1f);
        }

        private void ShowToast(string message, bool isError)
        {
            if (toastBg == null || toastText == null) return;
            toastText.text = message;
            toastText.color = isError ? new Color(1f, 0.72f, 0.72f, 1f) : new Color(0.76f, 0.96f, 0.84f, 1f);
            toastBg.color = isError
                ? new Color(0.32f, 0.08f, 0.10f, 0.94f)
                : new Color(0.07f, 0.22f, 0.16f, 0.94f);
            toastBg.gameObject.SetActive(true);
            toastTimer = 3.2f;
        }

        private void ToggleSound()
        {
            AudioManager.Instance?.ToggleMute();
            AudioManager.Instance?.PlayClick();
            UpdateSoundBtnText();
        }

        private void UpdateSoundBtnText()
        {
            if (soundBtnText != null && AudioManager.Instance != null)
            {
                soundBtnText.text = AudioManager.Instance.IsMuted ? "Звук-" : "Звук+";
            }
        }

        private void UpdateCompatFilterVisual()
        {
            if (compatFilterButton == null || compatFilterButtonText == null) return;
            Image img = compatFilterButton.GetComponent<Image>();
            if (onlyCompatibleFilter)
            {
                img.color = UIFactory.AccentGreen;
                compatFilterButtonText.text = "Фильтр: Совмест.";
                compatFilterButtonText.color = new Color(0.04f, 0.08f, 0.12f, 1f);
            }
            else
            {
                img.color = UIFactory.PanelLight;
                compatFilterButtonText.text = "Фильтр: Все";
                compatFilterButtonText.color = UIFactory.TextPrimary;
            }
        }

        private void CycleSortMode()
        {
            AudioManager.Instance?.PlayClick();
            sortMode = (CatalogSortMode)(((int)sortMode + 1) % 4);
            if (sortButtonText != null)
            {
                switch (sortMode)
                {
                    case CatalogSortMode.PriceAsc: sortButtonText.text = "Сорт: Цена ↑"; break;
                    case CatalogSortMode.PriceDesc: sortButtonText.text = "Сорт: Цена ↓"; break;
                    case CatalogSortMode.PerformanceDesc: sortButtonText.text = "Сорт: Мощь ↓"; break;
                    case CatalogSortMode.NameAsc: sortButtonText.text = "Сорт: А → Я"; break;
                }
            }
            PopulateCatalogItems();
        }

        private void SortCatalogItems(List<PCComponentData> items)
        {
            switch (sortMode)
            {
                case CatalogSortMode.PriceAsc:
                    items.Sort((a, b) => a.price.CompareTo(b.price));
                    break;
                case CatalogSortMode.PriceDesc:
                    items.Sort((a, b) => b.price.CompareTo(a.price));
                    break;
                case CatalogSortMode.PerformanceDesc:
                    items.Sort((a, b) =>
                    {
                        int cmp = GetSortPowerMetric(b).CompareTo(GetSortPowerMetric(a));
                        return cmp != 0 ? cmp : a.price.CompareTo(b.price);
                    });
                    break;
                case CatalogSortMode.NameAsc:
                    items.Sort((a, b) => string.Compare(a.name, b.name, System.StringComparison.OrdinalIgnoreCase));
                    break;
            }
        }

        private int GetSortPowerMetric(PCComponentData item)
        {
            switch (item.GetCategoryEnum())
            {
                case ComponentCategory.CPU:
                case ComponentCategory.GPU:
                    return item.performanceScore;
                case ComponentCategory.Cooler:
                    return item.tdpWatts;
                case ComponentCategory.RAM:
                case ComponentCategory.Storage:
                    return item.capacityGb;
                case ComponentCategory.PSU:
                    return item.psuWatts;
                case ComponentCategory.Case:
                    return item.maxGpuLengthMm;
                default:
                    return item.price;
            }
        }

        private void RebuildQuickFilters()
        {
            if (quickFiltersContainer == null) return;
            for (int i = quickFiltersContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(quickFiltersContainer.GetChild(i).gameObject);
            }

            (string key, string label)[] filters = GetSubFiltersForCategory(selectedCategory);
            for (int i = 0; i < filters.Length; i++)
            {
                string key = filters[i].key;
                string label = filters[i].label;
                bool active = activeSubFilter == key;

                Button btn = UIFactory.CreateButton(
                    quickFiltersContainer,
                    "QuickFilter_" + key,
                    label,
                    active ? UIFactory.AccentCyan : UIFactory.CardBg,
                    active ? new Color(0.04f, 0.08f, 0.12f, 1f) : UIFactory.TextSecondary,
                    11,
                    FontStyle.Bold);

                btn.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayClick();
                    activeSubFilter = key;
                    RebuildQuickFilters();
                    PopulateCatalogItems();
                });
            }
        }

        private (string key, string label)[] GetSubFiltersForCategory(ComponentCategory cat)
        {
            switch (cat)
            {
                case ComponentCategory.Case:
                    return new[] { ("ALL", "Все"), ("FF_MATX", "mATX"), ("FF_ATX", "ATX") };
                case ComponentCategory.Motherboard:
                    return new[] { ("ALL", "Все"), ("SOCK_AM4", "AM4"), ("SOCK_AM5", "AM5"), ("SOCK_LGA1700", "LGA1700"), ("MEM_DDR4", "DDR4"), ("MEM_DDR5", "DDR5") };
                case ComponentCategory.CPU:
                    return new[] { ("ALL", "Все"), ("SOCK_AM4", "AM4"), ("SOCK_AM5", "AM5"), ("SOCK_LGA1700", "LGA1700") };
                case ComponentCategory.Cooler:
                    return new[] { ("ALL", "Все"), ("SOCK_AM4", "AM4"), ("SOCK_AM5", "AM5"), ("SOCK_LGA1700", "LGA1700"), ("COOL_LOW", "≤152мм") };
                case ComponentCategory.RAM:
                    return new[] { ("ALL", "Все"), ("MEM_DDR4", "DDR4"), ("MEM_DDR5", "DDR5"), ("CAP_32", "≥32ГБ") };
                case ComponentCategory.GPU:
                    return new[] { ("ALL", "Все"), ("BRAND_NVIDIA", "NVIDIA"), ("BRAND_AMD", "AMD"), ("GPU_SHORT", "≤280мм") };
                case ComponentCategory.Storage:
                    return new[] { ("ALL", "Все"), ("IF_NVME", "M.2 NVMe"), ("IF_SATA", "SATA"), ("CAP_1000", "≥1ТБ") };
                case ComponentCategory.PSU:
                    return new[] { ("ALL", "Все"), ("PSU_LOW", "≤550Вт"), ("PSU_MID", "650-750Вт"), ("PSU_HIGH", "≥850Вт") };
                default:
                    return new[] { ("ALL", "Все") };
            }
        }

        private bool MatchesSubFilter(PCComponentData item, string filterKey)
        {
            if (string.IsNullOrEmpty(filterKey) || filterKey == "ALL") return true;

            switch (filterKey)
            {
                case "FF_MATX": return string.Equals(item.formFactor, "mATX", System.StringComparison.OrdinalIgnoreCase);
                case "FF_ATX": return string.Equals(item.formFactor, "ATX", System.StringComparison.OrdinalIgnoreCase);
                case "SOCK_AM4": return item.SupportsSocket("AM4");
                case "SOCK_AM5": return item.SupportsSocket("AM5");
                case "SOCK_LGA1700": return item.SupportsSocket("LGA1700");
                case "MEM_DDR4": return string.Equals(item.memoryType, "DDR4", System.StringComparison.OrdinalIgnoreCase);
                case "MEM_DDR5": return string.Equals(item.memoryType, "DDR5", System.StringComparison.OrdinalIgnoreCase);
                case "COOL_LOW": return item.heightMm <= 152;
                case "CAP_32": return item.capacityGb >= 32;
                case "BRAND_NVIDIA": return string.Equals(item.brand, "NVIDIA", System.StringComparison.OrdinalIgnoreCase);
                case "BRAND_AMD": return string.Equals(item.brand, "AMD", System.StringComparison.OrdinalIgnoreCase);
                case "GPU_SHORT": return item.lengthMm <= 280;
                case "IF_NVME": return item.storageInterface != null && item.storageInterface.IndexOf("NVMe", System.StringComparison.OrdinalIgnoreCase) >= 0;
                case "IF_SATA": return item.storageInterface != null && item.storageInterface.IndexOf("SATA", System.StringComparison.OrdinalIgnoreCase) >= 0;
                case "CAP_1000": return item.capacityGb >= 1000;
                case "PSU_LOW": return item.psuWatts <= 550;
                case "PSU_MID": return item.psuWatts >= 600 && item.psuWatts <= 750;
                case "PSU_HIGH": return item.psuWatts >= 850;
                default: return true;
            }
        }

        private bool MatchesSearch(PCComponentData item, string query)
        {
            if (string.IsNullOrEmpty(query)) return true;
            return ContainsIgnoreCase(item.name, query)
                || ContainsIgnoreCase(item.brand, query)
                || ContainsIgnoreCase(item.socket, query)
                || ContainsIgnoreCase(item.memoryType, query)
                || ContainsIgnoreCase(item.formFactor, query)
                || ContainsIgnoreCase(item.storageInterface, query)
                || ContainsIgnoreCase(item.GetShortSpecs(), query);
        }

        private bool ContainsIgnoreCase(string source, string value)
        {
            return !string.IsNullOrEmpty(source) &&
                   source.IndexOf(value, System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void CreateEmptyCatalogNotice()
        {
            GameObject go = new GameObject("EmptyNotice");
            go.transform.SetParent(catalogListContent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0f, 110f);
            LayoutElement le = go.AddComponent<LayoutElement>();
            le.preferredHeight = 110f;

            Image bg = go.AddComponent<Image>();
            bg.sprite = UIFactory.GetWhiteSprite();
            bg.color = UIFactory.CardBg;
            UIFactory.AddBorder(go, UIFactory.BorderSubtle, 1.2f);

            Text msg = UIFactory.CreateText(
                go.transform, "Msg", "По заданным фильтрам ничего не найдено.",
                13, UIFactory.TextSecondary, TextAnchor.MiddleCenter);
            UIFactory.SetAnchors(msg.rectTransform, new Vector2(0.05f, 0.45f), new Vector2(0.95f, 0.90f));

            Button resetBtn = UIFactory.CreateButton(
                go.transform, "ResetFiltersBtn", "Сбросить фильтры и поиск",
                UIFactory.AccentCyan, new Color(0.04f, 0.08f, 0.12f, 1f), 12, FontStyle.Bold);
            UIFactory.SetAnchors(resetBtn.GetComponent<RectTransform>(), new Vector2(0.18f, 0.12f), new Vector2(0.82f, 0.42f));
            resetBtn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                onlyCompatibleFilter = false;
                activeSubFilter = "ALL";
                searchQuery = string.Empty;
                if (searchInputField != null) searchInputField.text = string.Empty;
                UpdateCompatFilterVisual();
                RebuildQuickFilters();
                PopulateCatalogItems();
            });
        }
    }
}
