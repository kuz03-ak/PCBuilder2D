using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace PCBuilder2D
{
    /// <summary>
    /// Модальное окно итогового отчёта о тестовом запуске ПК и оценке выполнения заказа.
    /// </summary>
    public class ReportModalController : MonoBehaviour
    {
        private GameObject modalRoot;
        private Text titleText;
        private Text starsText;
        private Text summaryText;
        private Text detailsText;
        private Button nextOrderButton;
        private Outline cardBorder;

        public void BuildModal(Transform canvasParent)
        {
            RectTransform overlay = UIFactory.CreatePanel(
                canvasParent,
                "ReportModalOverlay",
                new Color(0.02f, 0.03f, 0.06f, 0.78f),
                Vector2.zero,
                Vector2.one);
            modalRoot = overlay.gameObject;

            RectTransform card = UIFactory.CreatePanel(
                overlay,
                "ReportCard",
                UIFactory.PanelDark,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f));
            card.sizeDelta = new Vector2(680f, 540f);
            cardBorder = UIFactory.AddBorder(card.gameObject, UIFactory.AccentCyan, 2.5f);

            titleText = UIFactory.CreateText(
                card, "Title", "Результат диагностики", 26, UIFactory.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
            titleText.rectTransform.anchorMin = new Vector2(0.05f, 0.87f);
            titleText.rectTransform.anchorMax = new Vector2(0.95f, 0.96f);

            starsText = UIFactory.CreateText(
                card, "Stars", "", 28, UIFactory.AccentAmber, TextAnchor.MiddleCenter, FontStyle.Bold);
            starsText.rectTransform.anchorMin = new Vector2(0.05f, 0.78f);
            starsText.rectTransform.anchorMax = new Vector2(0.95f, 0.87f);

            summaryText = UIFactory.CreateText(
                card, "Summary", "", 15, UIFactory.TextSecondary, TextAnchor.MiddleCenter);
            summaryText.rectTransform.anchorMin = new Vector2(0.06f, 0.68f);
            summaryText.rectTransform.anchorMax = new Vector2(0.94f, 0.78f);

            RectTransform bodyBox = UIFactory.CreatePanel(
                card, "DetailsBox", UIFactory.CardBg,
                new Vector2(0.05f, 0.16f), new Vector2(0.95f, 0.67f));
            UIFactory.AddBorder(bodyBox.gameObject, UIFactory.BorderSubtle, 1f);

            detailsText = UIFactory.CreateText(
                bodyBox, "DetailsText", "", 14, UIFactory.TextPrimary, TextAnchor.UpperLeft);
            detailsText.rectTransform.offsetMin = new Vector2(14f, 10f);
            detailsText.rectTransform.offsetMax = new Vector2(-14f, -10f);

            // Кнопки снизу
            Button closeBtn = UIFactory.CreateButton(
                card, "BtnClose", "Доработать сборку", UIFactory.PanelLight, UIFactory.TextPrimary, 15);
            UIFactory.SetAnchors(closeBtn.GetComponent<RectTransform>(), new Vector2(0.05f, 0.04f), new Vector2(0.36f, 0.13f));
            closeBtn.onClick.AddListener(Hide);

            nextOrderButton = UIFactory.CreateButton(
                card, "BtnNextOrder", "Следующий заказ", UIFactory.AccentGreen,
                new Color(0.04f, 0.08f, 0.12f, 1f), 15);
            UIFactory.SetAnchors(nextOrderButton.GetComponent<RectTransform>(), new Vector2(0.38f, 0.04f), new Vector2(0.69f, 0.13f));
            nextOrderButton.onClick.AddListener(() => BuildManager.Instance?.LoadNextOrder());

            Button menuBtn = UIFactory.CreateButton(
                card, "BtnMenu", "Главное меню", UIFactory.AccentCyan,
                new Color(0.04f, 0.08f, 0.12f, 1f), 15);
            UIFactory.SetAnchors(menuBtn.GetComponent<RectTransform>(), new Vector2(0.71f, 0.04f), new Vector2(0.95f, 0.13f));
            menuBtn.onClick.AddListener(() => BuildManager.Instance?.LoadMainMenu());

            modalRoot.SetActive(false);
        }

        public void ShowReport(BuildValidationReport report, OrderData activeOrder)
        {
            if (modalRoot == null || report == null) return;

            StringBuilder sb = new StringBuilder();
            bool isOrder = activeOrder != null;

            if (isOrder)
            {
                OrderEvaluationResult eval = OrderEvaluator.Evaluate(activeOrder, BuildManager.Instance.InstalledComponents, report);
                titleText.text = eval.orderPassed ? "ЗАКАЗ ВЫПОЛНЕН!" : "ЗАКАЗ НЕ ВЫПОЛНЕН";
                titleText.color = eval.orderPassed ? UIFactory.AccentGreen : UIFactory.AccentRed;
                cardBorder.effectColor = eval.orderPassed ? UIFactory.AccentGreen : UIFactory.AccentRed;

                starsText.text = FormatStars(eval.starRating) + (eval.scorePoints > 0 ? $"   ({eval.scorePoints} очк.)" : "");
                summaryText.text = eval.summary;

                if (eval.orderPassed)
                {
                    AudioManager.Instance?.PlayVictory();
                }

                sb.AppendLine("ТРЕБОВАНИЯ ЗАКАЗЧИКА:");
                for (int i = 0; i < eval.checks.Count; i++)
                {
                    string mark = eval.checks[i].passed ? "[OK]" : "[X] ";
                    sb.AppendLine($"  {mark} {eval.checks[i].label}");
                }

                if (report.issues.Count > 0)
                {
                    sb.AppendLine();
                    sb.AppendLine("ЗАМЕЧАНИЯ ДИАГНОСТИКИ:");
                    for (int i = 0; i < report.issues.Count && i < 5; i++)
                    {
                        string prefix = report.issues[i].severity == IssueSeverity.Error ? "[ОШИБКА]" : "[ВНИМАНИЕ]";
                        sb.AppendLine($"  {prefix} {report.issues[i].message}");
                    }
                }

                nextOrderButton.gameObject.SetActive(eval.orderPassed);
            }
            else
            {
                bool ok = report.CanPowerOn;
                titleText.text = ok ? "ТЕСТ ЗАПУСКА ПРОЙДЕН (POST OK)" : "ОШИБКА ЗАПУСКА СИСТЕМЫ";
                titleText.color = ok ? UIFactory.AccentGreen : UIFactory.AccentRed;
                cardBorder.effectColor = ok ? UIFactory.AccentGreen : UIFactory.AccentRed;

                int freeStars = !ok ? 0 : (!report.hasWarnings ? 3 : 2);
                starsText.text = ok ? FormatStars(freeStars) : "СБОРКА ТРЕБУЕТ ИСПРАВЛЕНИЙ";
                summaryText.text = ok
                    ? "Компьютер стабильно запустился. Все компоненты физически и электрически совместимы."
                    : "Система не прошла первичную проверку совместимости. Исправьте критические ошибки ниже.";

                sb.AppendLine($"• Итоговая стоимость: {report.totalPrice:N0} ₽");
                sb.AppendLine($"• Установлено компонентов: {report.installedCount} / 8");
                sb.AppendLine($"• Расчётное потребление: {report.estimatedWatts} Вт (рекоменд. БП ≥ {report.recommendedPsuWatts} Вт, установлен: {report.installedPsuWatts} Вт)");
                sb.AppendLine($"• Индекс производительности: {report.overallPerformanceScore} / 100 (CPU {report.cpuScore}, GPU {report.gpuScore}, ОЗУ {report.ramGb} ГБ)");

                if (report.issues.Count > 0)
                {
                    sb.AppendLine();
                    sb.AppendLine("СПИСОК ПРОБЛЕМ И РЕКОМЕНДАЦИЙ:");
                    for (int i = 0; i < report.issues.Count && i < 6; i++)
                    {
                        string prefix = report.issues[i].severity == IssueSeverity.Error ? "[ОШИБКА]" : "[СОВЕТ]";
                        sb.AppendLine($"  {prefix} {report.issues[i].message}");
                    }
                }
                else
                {
                    sb.AppendLine();
                    sb.AppendLine("Конфликтов и предупреждений нет — сбалансированная конфигурация!");
                }

                nextOrderButton.gameObject.SetActive(false);
            }

            detailsText.text = sb.ToString();
            modalRoot.transform.SetAsLastSibling();
            modalRoot.SetActive(true);
        }

        public void Hide()
        {
            AudioManager.Instance?.PlayClick();
            if (modalRoot != null)
            {
                modalRoot.SetActive(false);
            }
        }

        private string FormatStars(int count)
        {
            switch (count)
            {
                case 3: return "★ ★ ★";
                case 2: return "★ ★ ☆";
                case 1: return "★ ☆ ☆";
                default: return "☆ ☆ ☆";
            }
        }
    }
}
