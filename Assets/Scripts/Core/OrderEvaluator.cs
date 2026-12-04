using System;
using System.Collections.Generic;

namespace PCBuilder2D
{
    public class OrderRequirementCheck
    {
        public string label;
        public bool passed;

        public OrderRequirementCheck(string label, bool passed)
        {
            this.label = label;
            this.passed = passed;
        }
    }

    public class OrderEvaluationResult
    {
        public bool orderPassed;
        public int starRating; // 0..3
        public int scorePoints;
        public List<OrderRequirementCheck> checks = new List<OrderRequirementCheck>();
        public string summary;
    }

    /// <summary>
    /// Оценивает соответствие собранной конфигурации требованиям выбранного заказа.
    /// </summary>
    public static class OrderEvaluator
    {
        public static OrderEvaluationResult Evaluate(
            OrderData order,
            IReadOnlyDictionary<ComponentCategory, PCComponentData> installed,
            BuildValidationReport validation)
        {
            OrderEvaluationResult result = new OrderEvaluationResult();
            if (order == null || validation == null) return result;

            bool systemStarts = validation.CanPowerOn;
            result.checks.Add(new OrderRequirementCheck(
                "Все 8 компонентов установлены и совместимы (ПК запускается)",
                systemStarts));

            bool budgetOk = validation.totalPrice <= order.maxBudget;
            result.checks.Add(new OrderRequirementCheck(
                $"Бюджет: {validation.totalPrice:N0} ₽ / {order.maxBudget:N0} ₽",
                budgetOk));

            bool cpuOk = validation.cpuScore >= order.minCpuScore;
            result.checks.Add(new OrderRequirementCheck(
                $"Производительность CPU: {validation.cpuScore} / мин. {order.minCpuScore}",
                cpuOk));

            bool gpuOk = validation.gpuScore >= order.minGpuScore;
            result.checks.Add(new OrderRequirementCheck(
                $"Производительность GPU: {validation.gpuScore} / мин. {order.minGpuScore}",
                gpuOk));

            bool ramOk = validation.ramGb >= order.minRamGb;
            result.checks.Add(new OrderRequirementCheck(
                $"Объём ОЗУ: {validation.ramGb} ГБ / мин. {order.minRamGb} ГБ",
                ramOk));

            bool storageOk = validation.storageGb >= order.minStorageGb;
            result.checks.Add(new OrderRequirementCheck(
                $"Объём SSD: {validation.storageGb} ГБ / мин. {order.minStorageGb} ГБ",
                storageOk));

            bool nvmeOk = true;
            if (order.requireNvme)
            {
                installed.TryGetValue(ComponentCategory.Storage, out PCComponentData ssd);
                nvmeOk = ssd != null && ssd.storageInterface != null &&
                         ssd.storageInterface.IndexOf("NVMe", StringComparison.OrdinalIgnoreCase) >= 0;
                result.checks.Add(new OrderRequirementCheck(
                    "Скоростной накопитель M.2 NVMe",
                    nvmeOk));
            }

            bool noWarningsOk = !validation.hasWarnings;
            if (order.requireBalanced)
            {
                result.checks.Add(new OrderRequirementCheck(
                    "Отсутствие перегрева и дисбаланса CPU/GPU",
                    noWarningsOk));
            }

            bool allRequiredPassed = systemStarts && budgetOk && cpuOk && gpuOk && ramOk && storageOk && nvmeOk;
            result.orderPassed = allRequiredPassed && (!order.requireBalanced || noWarningsOk);

            if (!systemStarts)
            {
                result.starRating = 0;
                result.scorePoints = 0;
                result.summary = "ПК не прошёл процедуру запуска (POST). Устраните критические ошибки совместимости.";
                return result;
            }

            if (!allRequiredPassed)
            {
                result.starRating = 1;
                result.scorePoints = 350;
                result.summary = "Компьютер успешно запустился, но часть требований заказчика не выполнена.";
                return result;
            }

            int economyBonus = Math.Max(0, (order.maxBudget - validation.totalPrice) / 100);
            if (!validation.hasWarnings)
            {
                result.starRating = 3;
                result.scorePoints = 1000 + economyBonus;
                result.summary = "Идеальное выполнение заказа: система полностью совместима, сбалансирована и укладывается в бюджет!";
            }
            else
            {
                result.starRating = 2;
                result.scorePoints = 720 + economyBonus / 2;
                result.summary = "Заказ выполнен, но в сборке есть предупреждения по охлаждению или балансу.";
            }

            return result;
        }
    }
}
