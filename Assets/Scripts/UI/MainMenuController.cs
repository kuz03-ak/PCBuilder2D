using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PCBuilder2D
{
    /// <summary>
    /// Контроллер главного меню: запуск свободной сборки, выбор заказов, справка и настройка звука.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        private GameObject mainPanel;
        private GameObject ordersPanel;
        private GameObject helpPanel;
        private Text soundButtonText;

        private void Start()
        {
            EnsureAudioManager();
            AudioManager.Instance?.SetFanLoopActive(false);
            BuildUI();
            UpdateSoundLabel();
        }

        private void EnsureAudioManager()
        {
            if (AudioManager.Instance == null)
            {
                GameObject audioGo = new GameObject("AudioManager");
                audioGo.AddComponent<AudioManager>();
            }
        }

        private void BuildUI()
        {
            Canvas canvas = UIFactory.CreateMainCanvas("MainMenuCanvas");

            // Фон с лёгким техно-оформлением
            RectTransform bg = UIFactory.CreatePanel(
                canvas.transform,
                "Background",
                UIFactory.BgDark,
                Vector2.zero,
                Vector2.one);

            // Декоративный фон-превью корпуса (полупрозрачный справа/по центру)
            Sprite caseSprite = UIFactory.LoadSprite("case_mid");
            if (caseSprite != null)
            {
                GameObject decoGo = new GameObject("DecoChassis");
                decoGo.transform.SetParent(bg, false);
                RectTransform decoRt = decoGo.AddComponent<RectTransform>();
                UIFactory.SetAnchors(decoRt, new Vector2(0.55f, 0.08f), new Vector2(0.95f, 0.92f));
                Image decoImg = decoGo.AddComponent<Image>();
                decoImg.sprite = caseSprite;
                decoImg.preserveAspect = true;
                decoImg.color = new Color(1f, 1f, 1f, 0.14f);
                decoImg.raycastTarget = false;
            }

            // Главная карточка меню
            RectTransform card = UIFactory.CreatePanel(
                bg,
                "MainCard",
                UIFactory.PanelDark,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f));
            card.sizeDelta = new Vector2(540f, 520f);
            UIFactory.AddBorder(card.gameObject, UIFactory.AccentCyan, 2f);
            mainPanel = card.gameObject;

            Text title = UIFactory.CreateText(
                card, "Title", "PC BUILDER 2D", 40, UIFactory.AccentCyan, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.anchorMin = new Vector2(0.05f, 0.80f);
            title.rectTransform.anchorMax = new Vector2(0.95f, 0.95f);

            Text subtitle = UIFactory.CreateText(
                card, "Subtitle",
                "Интерактивный 2D-конструктор персонального компьютера",
                16, UIFactory.TextSecondary, TextAnchor.MiddleCenter);
            subtitle.rectTransform.anchorMin = new Vector2(0.05f, 0.71f);
            subtitle.rectTransform.anchorMax = new Vector2(0.95f, 0.81f);

            CreateMenuButton(card, "Свободная сборка (Конструктор)", UIFactory.AccentGreen,
                new Vector2(0.10f, 0.55f), new Vector2(0.90f, 0.67f), StartFreeBuild);

            CreateMenuButton(card, "Заказы клиентов (Режим тренажёра)", UIFactory.AccentCyan,
                new Vector2(0.10f, 0.41f), new Vector2(0.90f, 0.53f), () => ShowSubPanel(ordersPanel));

            CreateMenuButton(card, "Справка и правила сборки", UIFactory.PanelLight,
                new Vector2(0.10f, 0.27f), new Vector2(0.90f, 0.39f), () => ShowSubPanel(helpPanel));

            Button soundBtn = CreateMenuButton(card, "Звук: ВКЛ", UIFactory.PanelLight,
                new Vector2(0.10f, 0.14f), new Vector2(0.48f, 0.24f), ToggleSound);
            soundButtonText = soundBtn.GetComponentInChildren<Text>();

            CreateMenuButton(card, "Выход", new Color(0.55f, 0.18f, 0.20f, 1f),
                new Vector2(0.52f, 0.14f), new Vector2(0.90f, 0.24f), QuitApp);

            Text footer = UIFactory.CreateText(
                card, "Footer",
                "Курсовой проект • Разработка мультимедийных приложений • Unity 2D / C#",
                12, UIFactory.TextSecondary, TextAnchor.MiddleCenter);
            footer.rectTransform.anchorMin = new Vector2(0.05f, 0.02f);
            footer.rectTransform.anchorMax = new Vector2(0.95f, 0.10f);

            BuildOrdersPanel(bg);
            BuildHelpPanel(bg);
        }

        private void BuildOrdersPanel(Transform parent)
        {
            RectTransform panel = UIFactory.CreatePanel(
                parent,
                "OrdersPanel",
                UIFactory.PanelDark,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f));
            panel.sizeDelta = new Vector2(880f, 560f);
            UIFactory.AddBorder(panel.gameObject, UIFactory.AccentCyan, 2f);
            ordersPanel = panel.gameObject;

            Text header = UIFactory.CreateText(
                panel, "Header", "Выберите заказ клиента", 28, UIFactory.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
            header.rectTransform.anchorMin = new Vector2(0.05f, 0.87f);
            header.rectTransform.anchorMax = new Vector2(0.95f, 0.97f);

            List<OrderData> orders = CatalogLoader.GetAllOrders();
            float cardWidth = 0.295f;
            float gap = 0.025f;
            float startX = 0.032f;

            for (int i = 0; i < orders.Count && i < 3; i++)
            {
                OrderData order = orders[i];
                float xMin = startX + i * (cardWidth + gap);
                float xMax = xMin + cardWidth;

                RectTransform oCard = UIFactory.CreatePanel(
                    panel, "OrderCard_" + order.id, UIFactory.CardBg,
                    new Vector2(xMin, 0.18f), new Vector2(xMax, 0.84f));
                UIFactory.AddBorder(oCard.gameObject, UIFactory.BorderSubtle, 1.5f);

                Text num = UIFactory.CreateText(
                    oCard, "Num", $"ЗАКАЗ #{order.orderNumber} • {order.clientName}", 13,
                    UIFactory.AccentCyan, TextAnchor.MiddleLeft, FontStyle.Bold);
                num.rectTransform.anchorMin = new Vector2(0.06f, 0.86f);
                num.rectTransform.anchorMax = new Vector2(0.94f, 0.96f);

                Text oTitle = UIFactory.CreateText(
                    oCard, "Title", order.title, 18, UIFactory.TextPrimary, TextAnchor.UpperLeft, FontStyle.Bold);
                oTitle.rectTransform.anchorMin = new Vector2(0.06f, 0.70f);
                oTitle.rectTransform.anchorMax = new Vector2(0.94f, 0.85f);

                Text desc = UIFactory.CreateText(
                    oCard, "Desc", order.description, 13, UIFactory.TextSecondary, TextAnchor.UpperLeft);
                desc.rectTransform.anchorMin = new Vector2(0.06f, 0.44f);
                desc.rectTransform.anchorMax = new Vector2(0.94f, 0.69f);

                string reqs =
                    $"• Бюджет: до {order.maxBudget:N0} ₽\n" +
                    $"• CPU ≥ {order.minCpuScore}  |  GPU ≥ {order.minGpuScore}\n" +
                    $"• ОЗУ ≥ {order.minRamGb} ГБ  |  SSD ≥ {order.minStorageGb} ГБ" +
                    (order.requireNvme ? "\n• Требуется M.2 NVMe" : "") +
                    (order.requireBalanced ? "\n• Без перегрева и дисбаланса" : "");

                Text reqText = UIFactory.CreateText(
                    oCard, "Reqs", reqs, 13, UIFactory.TextPrimary, TextAnchor.UpperLeft);
                reqText.rectTransform.anchorMin = new Vector2(0.06f, 0.18f);
                reqText.rectTransform.anchorMax = new Vector2(0.94f, 0.43f);

                string capturedId = order.id;
                CreateMenuButton(oCard, "Принять заказ", UIFactory.AccentGreen,
                    new Vector2(0.08f, 0.04f), new Vector2(0.92f, 0.15f),
                    () => StartOrder(capturedId));
            }

            CreateMenuButton(panel, "Назад в меню", UIFactory.PanelLight,
                new Vector2(0.35f, 0.04f), new Vector2(0.65f, 0.13f),
                () => ShowSubPanel(null));

            ordersPanel.SetActive(false);
        }

        private void BuildHelpPanel(Transform parent)
        {
            RectTransform panel = UIFactory.CreatePanel(
                parent,
                "HelpPanel",
                UIFactory.PanelDark,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f));
            panel.sizeDelta = new Vector2(720f, 520f);
            UIFactory.AddBorder(panel.gameObject, UIFactory.AccentCyan, 2f);
            helpPanel = panel.gameObject;

            Text header = UIFactory.CreateText(
                panel, "Header", "Управление и правила сборки", 26, UIFactory.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
            header.rectTransform.anchorMin = new Vector2(0.05f, 0.86f);
            header.rectTransform.anchorMax = new Vector2(0.95f, 0.96f);

            string helpBody =
                "1. ПОРЯДОК СБОРКИ:\n" +
                "   • Сначала установите Корпус, затем Материнскую плату, после — Процессор, Кулер, ОЗУ, SSD и Видеокарту. Блок питания можно ставить сразу в корпус.\n\n" +
                "2. УПРАВЛЕНИЕ:\n" +
                "   • Перетащите карточку компонента мышью прямо в слот на корпусе, либо нажмите кнопку «Установить».\n" +
                "   • Левый клик по слоту на корпусе открывает нужную категорию в каталоге.\n" +
                "   • Правый клик по слоту (или кнопка «×») снимает установленный компонент.\n" +
                "   • Клавиша Esc открывает меню паузы.\n\n" +
                "3. ПРОВЕРКА СОВМЕСТИМОСТИ И ЗАПУСК (POST):\n" +
                "   • Система проверяет сокет CPU/платы/кулера, тип ОЗУ (DDR4/DDR5), форм-фактор корпуса, длину GPU, высоту кулера, наличие M.2 и запас мощности БП (+30%).\n" +
                "   • Нажмите «ЗАПУСТИТЬ ПК», чтобы проверить запуск: при успехе раскрутятся кулеры и появится итоговый отчёт.";

            Text body = UIFactory.CreateText(
                panel, "Body", helpBody, 15, UIFactory.TextPrimary, TextAnchor.UpperLeft);
            body.rectTransform.anchorMin = new Vector2(0.06f, 0.17f);
            body.rectTransform.anchorMax = new Vector2(0.94f, 0.84f);

            CreateMenuButton(panel, "Понятно, назад", UIFactory.AccentCyan,
                new Vector2(0.35f, 0.04f), new Vector2(0.65f, 0.13f),
                () => ShowSubPanel(null));

            helpPanel.SetActive(false);
        }

        private Button CreateMenuButton(
            Transform parent,
            string label,
            Color bgColor,
            Vector2 anchorMin,
            Vector2 anchorMax,
            UnityEngine.Events.UnityAction onClick)
        {
            Color textColor = (bgColor == UIFactory.AccentCyan || bgColor == UIFactory.AccentGreen)
                ? new Color(0.04f, 0.08f, 0.12f, 1f)
                : UIFactory.TextPrimary;

            Button btn = UIFactory.CreateButton(parent, "Btn_" + label, label, bgColor, textColor, 16, FontStyle.Bold);
            RectTransform rt = btn.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            btn.onClick.AddListener(onClick);
            return btn;
        }

        private void ShowSubPanel(GameObject target)
        {
            AudioManager.Instance?.PlayClick();
            mainPanel.SetActive(target == null);
            ordersPanel.SetActive(target == ordersPanel);
            helpPanel.SetActive(target == helpPanel);
        }

        private void StartFreeBuild()
        {
            AudioManager.Instance?.PlayClick();
            PlayerPrefs.SetString(BuildManager.PrefSelectedOrderId, string.Empty);
            PlayerPrefs.Save();
            SceneManager.LoadScene("Builder");
        }

        private void StartOrder(string orderId)
        {
            AudioManager.Instance?.PlayClick();
            PlayerPrefs.SetString(BuildManager.PrefSelectedOrderId, orderId);
            PlayerPrefs.Save();
            SceneManager.LoadScene("Builder");
        }

        private void ToggleSound()
        {
            AudioManager.Instance?.ToggleMute();
            AudioManager.Instance?.PlayClick();
            UpdateSoundLabel();
        }

        private void UpdateSoundLabel()
        {
            if (soundButtonText != null && AudioManager.Instance != null)
            {
                soundButtonText.text = AudioManager.Instance.IsMuted ? "Звук: ВЫКЛ" : "Звук: ВКЛ";
            }
        }

        private void QuitApp()
        {
            AudioManager.Instance?.PlayClick();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
