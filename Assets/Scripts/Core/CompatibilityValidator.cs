using System;
using System.Collections.Generic;
using UnityEngine;

namespace PCBuilder2D
{
    [Serializable]
    public class ValidationIssue
    {
        public IssueSeverity severity;
        public ComponentCategory primaryCategory;
        public string message;

        public ValidationIssue(IssueSeverity severity, ComponentCategory primaryCategory, string message)
        {
            this.severity = severity;
            this.primaryCategory = primaryCategory;
            this.message = message;
        }
    }

    public class BuildValidationReport
    {
        public List<ValidationIssue> issues = new List<ValidationIssue>();
        public int installedCount;
        public int totalPrice;
        public int estimatedWatts;
        public int recommendedPsuWatts;
        public int installedPsuWatts;
        public int cpuScore;
        public int gpuScore;
        public int ramGb;
        public int storageGb;
        public int overallPerformanceScore;
        public bool hasErrors;
        public bool hasWarnings;
        public bool isComplete;

        public bool CanPowerOn => isComplete && !hasErrors;

        public int ErrorCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < issues.Count; i++)
                {
                    if (issues[i].severity == IssueSeverity.Error) count++;
                }
                return count;
            }
        }

        public int WarningCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < issues.Count; i++)
                {
                    if (issues[i].severity == IssueSeverity.Warning) count++;
                }
                return count;
            }
        }

        public bool HasIssueForCategory(ComponentCategory category, out IssueSeverity worstSeverity)
        {
            worstSeverity = IssueSeverity.Warning;
            bool found = false;
            for (int i = 0; i < issues.Count; i++)
            {
                if (issues[i].primaryCategory == category)
                {
                    if (!found || issues[i].severity == IssueSeverity.Error)
                    {
                        worstSeverity = issues[i].severity;
                        found = true;
                    }
                }
            }
            return found;
        }
    }

    /// <summary>
    /// Выполняет проверку совместимости комплектующих, расчёт энергопотребления и баланса конфигурации.
    /// </summary>
    public static class CompatibilityValidator
    {
        private const int BaseSystemOverheadWatts = 25;
        private const float PsuSafetyMultiplier = 1.30f;
        private const int MaxBalancedScoreGap = 28;

        public static BuildValidationReport Validate(IReadOnlyDictionary<ComponentCategory, PCComponentData> installed)
        {
            BuildValidationReport report = new BuildValidationReport();
            if (installed == null) return report;

            installed.TryGetValue(ComponentCategory.Case, out PCComponentData pcCase);
            installed.TryGetValue(ComponentCategory.Motherboard, out PCComponentData mb);
            installed.TryGetValue(ComponentCategory.CPU, out PCComponentData cpu);
            installed.TryGetValue(ComponentCategory.Cooler, out PCComponentData cooler);
            installed.TryGetValue(ComponentCategory.RAM, out PCComponentData ram);
            installed.TryGetValue(ComponentCategory.GPU, out PCComponentData gpu);
            installed.TryGetValue(ComponentCategory.Storage, out PCComponentData storage);
            installed.TryGetValue(ComponentCategory.PSU, out PCComponentData psu);

            int totalPrice = 0;
            int totalTdp = BaseSystemOverheadWatts;
            int installedCount = 0;

            foreach (var kvp in installed)
            {
                if (kvp.Value == null) continue;
                installedCount++;
                totalPrice += kvp.Value.price;

                // Для кулера поле tdpWatts означает максимальную рассеиваемую мощность, а не потребление
                if (kvp.Key != ComponentCategory.Cooler)
                {
                    totalTdp += kvp.Value.tdpWatts;
                }
            }

            report.installedCount = installedCount;
            report.totalPrice = totalPrice;
            report.estimatedWatts = installedCount > 0 ? totalTdp : 0;
            report.recommendedPsuWatts = installedCount > 0
                ? Mathf.CeilToInt((totalTdp * PsuSafetyMultiplier) / 10f) * 10
                : 0;
            report.installedPsuWatts = psu != null ? psu.psuWatts : 0;
            report.cpuScore = cpu != null ? cpu.performanceScore : 0;
            report.gpuScore = gpu != null ? gpu.performanceScore : 0;
            report.ramGb = ram != null ? ram.capacityGb : 0;
            report.storageGb = storage != null ? storage.capacityGb : 0;
            report.isComplete = installedCount == CategoryLabels.All.Length;

            // 1. Проверка недостающих обязательных компонентов
            for (int i = 0; i < CategoryLabels.All.Length; i++)
            {
                ComponentCategory cat = CategoryLabels.All[i];
                if (!installed.ContainsKey(cat) || installed[cat] == null)
                {
                    report.issues.Add(new ValidationIssue(
                        IssueSeverity.Error,
                        cat,
                        $"Не установлен компонент: {CategoryLabels.GetRussianName(cat)}"));
                }
            }

            // 2. Форм-фактор материнской платы и корпуса
            if (pcCase != null && mb != null && !pcCase.SupportsFormFactor(mb.formFactor))
            {
                report.issues.Add(new ValidationIssue(
                    IssueSeverity.Error,
                    ComponentCategory.Motherboard,
                    $"Плата формата {mb.formFactor} не помещается в корпус {pcCase.name} (поддержка: {pcCase.formFactor})."));
            }

            // 3. Сокет CPU и материнской платы
            if (mb != null && cpu != null &&
                !string.Equals(mb.socket, cpu.socket, StringComparison.OrdinalIgnoreCase))
            {
                report.issues.Add(new ValidationIssue(
                    IssueSeverity.Error,
                    ComponentCategory.CPU,
                    $"Несовместимый сокет: процессор ({cpu.socket}) не подходит к плате ({mb.socket})."));
            }

            // 4. Сокет кулера и процессора / платы
            string targetSocket = cpu != null ? cpu.socket : (mb != null ? mb.socket : null);
            if (cooler != null && !string.IsNullOrEmpty(targetSocket) && !cooler.SupportsSocket(targetSocket))
            {
                report.issues.Add(new ValidationIssue(
                    IssueSeverity.Error,
                    ComponentCategory.Cooler,
                    $"Кулер {cooler.name} не поддерживает крепление под сокет {targetSocket}."));
            }

            // 5. Высота кулера и габариты корпуса
            if (pcCase != null && cooler != null && cooler.heightMm > pcCase.maxCoolerHeightMm)
            {
                report.issues.Add(new ValidationIssue(
                    IssueSeverity.Error,
                    ComponentCategory.Cooler,
                    $"Кулер ({cooler.heightMm} мм) выше лимита корпуса ({pcCase.maxCoolerHeightMm} мм) — крышка не закроется."));
            }

            // 6. Тип ОЗУ (DDR4 / DDR5)
            if (mb != null && ram != null &&
                !string.Equals(mb.memoryType, ram.memoryType, StringComparison.OrdinalIgnoreCase))
            {
                report.issues.Add(new ValidationIssue(
                    IssueSeverity.Error,
                    ComponentCategory.RAM,
                    $"Несовместимый тип ОЗУ: плата требует {mb.memoryType}, установлена {ram.memoryType}."));
            }

            // 7. Длина видеокарты и корпус
            if (pcCase != null && gpu != null && gpu.lengthMm > pcCase.maxGpuLengthMm)
            {
                report.issues.Add(new ValidationIssue(
                    IssueSeverity.Error,
                    ComponentCategory.GPU,
                    $"Видеокарта ({gpu.lengthMm} мм) не влезает в корпус (макс. {pcCase.maxGpuLengthMm} мм)."));
            }

            // 8. Интерфейс накопителя (M.2)
            if (mb != null && storage != null &&
                storage.storageInterface != null &&
                storage.storageInterface.IndexOf("M.2", StringComparison.OrdinalIgnoreCase) >= 0 &&
                !mb.hasM2Slot)
            {
                report.issues.Add(new ValidationIssue(
                    IssueSeverity.Error,
                    ComponentCategory.Storage,
                    $"На плате {mb.name} отсутствует разъём M.2 для накопителя {storage.name}."));
            }

            // 9. Проверка мощности БП
            if (psu != null && report.recommendedPsuWatts > 0)
            {
                if (psu.psuWatts < report.estimatedWatts)
                {
                    report.issues.Add(new ValidationIssue(
                        IssueSeverity.Error,
                        ComponentCategory.PSU,
                        $"Мощности БП ({psu.psuWatts} Вт) не хватает даже на базовую нагрузку ({report.estimatedWatts} Вт)."));
                }
                else if (psu.psuWatts < report.recommendedPsuWatts)
                {
                    report.issues.Add(new ValidationIssue(
                        IssueSeverity.Error,
                        ComponentCategory.PSU,
                        $"Недостаточный запас мощности БП: {psu.psuWatts} Вт при рекомендуемых {report.recommendedPsuWatts} Вт (с запасом 30%)."));
                }
            }

            // 10. Проверка эффективности охлаждения (предупреждение о перегреве)
            if (cpu != null && cooler != null && cooler.tdpWatts < cpu.tdpWatts)
            {
                report.issues.Add(new ValidationIssue(
                    IssueSeverity.Warning,
                    ComponentCategory.Cooler,
                    $"Риск перегрева: TDP процессора ({cpu.tdpWatts} Вт) превышает возможности кулера ({cooler.tdpWatts} Вт)."));
            }

            // 11. Проверка баланса CPU / GPU («узкое горлышко»)
            if (cpu != null && gpu != null)
            {
                int gap = Mathf.Abs(cpu.performanceScore - gpu.performanceScore);
                if (gap > MaxBalancedScoreGap)
                {
                    ComponentCategory weakCat = cpu.performanceScore < gpu.performanceScore
                        ? ComponentCategory.CPU
                        : ComponentCategory.GPU;
                    string weakLabel = weakCat == ComponentCategory.CPU ? "процессор" : "видеокарта";
                    report.issues.Add(new ValidationIssue(
                        IssueSeverity.Warning,
                        weakCat,
                        $"Дисбаланс конфигурации («узкое горлышко»): {weakLabel} заметно слабее остальной системы (разница {gap} б.)."));
                }
            }

            // Подсчёт флагов и итогового индекса производительности
            for (int i = 0; i < report.issues.Count; i++)
            {
                if (report.issues[i].severity == IssueSeverity.Error) report.hasErrors = true;
                else report.hasWarnings = true;
            }

            if (cpu != null && gpu != null)
            {
                int ramBonus = Mathf.Clamp((report.ramGb / 16) * 3, 0, 10);
                int ssdBonus = (storage != null && storage.storageInterface != null &&
                                storage.storageInterface.Contains("M.2")) ? 5 : 0;
                report.overallPerformanceScore = Mathf.Clamp(
                    Mathf.RoundToInt(cpu.performanceScore * 0.45f + gpu.performanceScore * 0.45f) + ramBonus + ssdBonus,
                    0, 100);
            }

            return report;
        }

        /// <summary>
        /// Проверяет, вызовет ли конкретная деталь конфликт с уже установленными компонентами.
        /// Используется для подсветки карточек в каталоге.
        /// </summary>
        public static bool CheckCandidateCompatibility(
            PCComponentData candidate,
            IReadOnlyDictionary<ComponentCategory, PCComponentData> currentInstalled,
            out string conflictReason)
        {
            conflictReason = string.Empty;
            if (candidate == null || currentInstalled == null) return true;

            ComponentCategory cat = candidate.GetCategoryEnum();
            currentInstalled.TryGetValue(ComponentCategory.Case, out PCComponentData pcCase);
            currentInstalled.TryGetValue(ComponentCategory.Motherboard, out PCComponentData mb);
            currentInstalled.TryGetValue(ComponentCategory.CPU, out PCComponentData cpu);
            currentInstalled.TryGetValue(ComponentCategory.Cooler, out PCComponentData cooler);
            currentInstalled.TryGetValue(ComponentCategory.RAM, out PCComponentData ram);
            currentInstalled.TryGetValue(ComponentCategory.GPU, out PCComponentData gpu);
            currentInstalled.TryGetValue(ComponentCategory.Storage, out PCComponentData storage);

            switch (cat)
            {
                case ComponentCategory.Case:
                    if (mb != null && !candidate.SupportsFormFactor(mb.formFactor))
                    {
                        conflictReason = $"Не вмещает плату {mb.formFactor}";
                        return false;
                    }
                    if (gpu != null && gpu.lengthMm > candidate.maxGpuLengthMm)
                    {
                        conflictReason = $"GPU ({gpu.lengthMm} мм) длиннее макс. {candidate.maxGpuLengthMm} мм";
                        return false;
                    }
                    if (cooler != null && cooler.heightMm > candidate.maxCoolerHeightMm)
                    {
                        conflictReason = $"Кулер ({cooler.heightMm} мм) выше макс. {candidate.maxCoolerHeightMm} мм";
                        return false;
                    }
                    break;

                case ComponentCategory.Motherboard:
                    if (pcCase != null && !pcCase.SupportsFormFactor(candidate.formFactor))
                    {
                        conflictReason = $"Формат {candidate.formFactor} не подходит к корпусу {pcCase.formFactor}";
                        return false;
                    }
                    if (cpu != null && !string.Equals(candidate.socket, cpu.socket, StringComparison.OrdinalIgnoreCase))
                    {
                        conflictReason = $"Сокет {candidate.socket} ≠ CPU {cpu.socket}";
                        return false;
                    }
                    if (ram != null && !string.Equals(candidate.memoryType, ram.memoryType, StringComparison.OrdinalIgnoreCase))
                    {
                        conflictReason = $"Требует {candidate.memoryType}, стоит {ram.memoryType}";
                        return false;
                    }
                    if (storage != null && storage.storageInterface != null &&
                        storage.storageInterface.Contains("M.2") && !candidate.hasM2Slot)
                    {
                        conflictReason = "Нет слота M.2 для выбранного SSD";
                        return false;
                    }
                    break;

                case ComponentCategory.CPU:
                    if (mb != null && !string.Equals(mb.socket, candidate.socket, StringComparison.OrdinalIgnoreCase))
                    {
                        conflictReason = $"Сокет {candidate.socket} ≠ плата {mb.socket}";
                        return false;
                    }
                    if (cooler != null && !cooler.SupportsSocket(candidate.socket))
                    {
                        conflictReason = $"Кулер не поддерживает {candidate.socket}";
                        return false;
                    }
                    break;

                case ComponentCategory.Cooler:
                    string sock = cpu != null ? cpu.socket : (mb != null ? mb.socket : null);
                    if (!string.IsNullOrEmpty(sock) && !candidate.SupportsSocket(sock))
                    {
                        conflictReason = $"Нет крепления под {sock}";
                        return false;
                    }
                    if (pcCase != null && candidate.heightMm > pcCase.maxCoolerHeightMm)
                    {
                        conflictReason = $"Высота {candidate.heightMm} мм > {pcCase.maxCoolerHeightMm} мм";
                        return false;
                    }
                    break;

                case ComponentCategory.RAM:
                    if (mb != null && !string.Equals(mb.memoryType, candidate.memoryType, StringComparison.OrdinalIgnoreCase))
                    {
                        conflictReason = $"Плата поддерживает {mb.memoryType}";
                        return false;
                    }
                    break;

                case ComponentCategory.GPU:
                    if (pcCase != null && candidate.lengthMm > pcCase.maxGpuLengthMm)
                    {
                        conflictReason = $"Длина {candidate.lengthMm} мм > лимита {pcCase.maxGpuLengthMm} мм";
                        return false;
                    }
                    break;

                case ComponentCategory.Storage:
                    if (mb != null && candidate.storageInterface != null &&
                        candidate.storageInterface.Contains("M.2") && !mb.hasM2Slot)
                    {
                        conflictReason = "У платы нет разъёма M.2";
                        return false;
                    }
                    break;

                case ComponentCategory.PSU:
                    BuildValidationReport tmp = Validate(currentInstalled);
                    if (tmp.recommendedPsuWatts > 0 && candidate.psuWatts < tmp.recommendedPsuWatts)
                    {
                        conflictReason = $"Мало мощности (нужно ≥ {tmp.recommendedPsuWatts} Вт)";
                        return false;
                    }
                    break;
            }

            return true;
        }
    }
}
