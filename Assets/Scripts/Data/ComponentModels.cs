using System;
using System.Collections.Generic;

namespace PCBuilder2D
{
    public enum ComponentCategory
    {
        Case = 0,
        Motherboard = 1,
        CPU = 2,
        Cooler = 3,
        RAM = 4,
        GPU = 5,
        Storage = 6,
        PSU = 7
    }

    public enum AppState
    {
        MainMenu,
        Building,
        PowerTest,
        Paused,
        OrderResult
    }

    public enum IssueSeverity
    {
        Error,
        Warning
    }

    [Serializable]
    public class PCComponentData
    {
        public string id;
        public string name;
        public string brand;
        public string category;
        public int price;
        public int tdpWatts;
        public int performanceScore;

        // Характеристики совместимости
        public string socket;
        public string[] supportedSockets;
        public string memoryType;
        public string formFactor;
        public string[] supportedFormFactors;
        public int maxGpuLengthMm;
        public int maxCoolerHeightMm;
        public int lengthMm;
        public int heightMm;
        public int capacityGb;
        public int psuWatts;
        public string storageInterface;
        public bool hasM2Slot;

        // Визуал и описание
        public string spriteKey;
        public string accentHex;
        public string description;

        public ComponentCategory GetCategoryEnum()
        {
            if (Enum.TryParse(category, true, out ComponentCategory parsed))
            {
                return parsed;
            }
            return ComponentCategory.Case;
        }

        public bool SupportsSocket(string targetSocket)
        {
            if (string.IsNullOrEmpty(targetSocket)) return true;
            if (!string.IsNullOrEmpty(socket) &&
                string.Equals(socket, targetSocket, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (supportedSockets != null)
            {
                for (int i = 0; i < supportedSockets.Length; i++)
                {
                    if (string.Equals(supportedSockets[i], targetSocket, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public bool SupportsFormFactor(string targetFormFactor)
        {
            if (string.IsNullOrEmpty(targetFormFactor)) return true;
            if (!string.IsNullOrEmpty(formFactor) &&
                string.Equals(formFactor, targetFormFactor, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (supportedFormFactors != null)
            {
                for (int i = 0; i < supportedFormFactors.Length; i++)
                {
                    if (string.Equals(supportedFormFactors[i], targetFormFactor, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public string GetShortSpecs()
        {
            switch (GetCategoryEnum())
            {
                case ComponentCategory.Case:
                    return $"{formFactor} | GPU ≤ {maxGpuLengthMm} мм | Кулер ≤ {maxCoolerHeightMm} мм";
                case ComponentCategory.Motherboard:
                    return $"{socket} | {memoryType} | {formFactor}" + (hasM2Slot ? " | M.2" : " | без M.2");
                case ComponentCategory.CPU:
                    return $"{socket} | TDP {tdpWatts} Вт | Индекс {performanceScore}";
                case ComponentCategory.Cooler:
                    string socks = supportedSockets != null ? string.Join("/", supportedSockets) : socket;
                    return $"До {tdpWatts} Вт | В: {heightMm} мм | {socks}";
                case ComponentCategory.RAM:
                    return $"{memoryType} | {capacityGb} ГБ";
                case ComponentCategory.GPU:
                    return $"Длина {lengthMm} мм | TDP {tdpWatts} Вт | Индекс {performanceScore}";
                case ComponentCategory.Storage:
                    return $"{storageInterface} | {capacityGb} ГБ";
                case ComponentCategory.PSU:
                    return $"Мощность {psuWatts} Вт | 80+";
                default:
                    return description;
            }
        }
    }

    [Serializable]
    public class ComponentCatalogData
    {
        public PCComponentData[] components;
    }

    [Serializable]
    public class OrderData
    {
        public string id;
        public int orderNumber;
        public string title;
        public string clientName;
        public string description;
        public int maxBudget;
        public int minCpuScore;
        public int minGpuScore;
        public int minRamGb;
        public int minStorageGb;
        public bool requireNvme;
        public bool requireBalanced;
    }

    [Serializable]
    public class OrderCatalogData
    {
        public OrderData[] orders;
    }

    [Serializable]
    public class SavedBuildEntry
    {
        public string category;
        public string componentId;
    }

    [Serializable]
    public class SavedBuildData
    {
        public List<SavedBuildEntry> entries = new List<SavedBuildEntry>();
    }

    public static class CategoryLabels
    {
        public static readonly ComponentCategory[] All =
        {
            ComponentCategory.Case,
            ComponentCategory.Motherboard,
            ComponentCategory.CPU,
            ComponentCategory.Cooler,
            ComponentCategory.RAM,
            ComponentCategory.GPU,
            ComponentCategory.Storage,
            ComponentCategory.PSU
        };

        public static string GetRussianName(ComponentCategory category)
        {
            switch (category)
            {
                case ComponentCategory.Case: return "Корпус";
                case ComponentCategory.Motherboard: return "Материнская плата";
                case ComponentCategory.CPU: return "Процессор";
                case ComponentCategory.Cooler: return "Охлаждение";
                case ComponentCategory.RAM: return "ОЗУ";
                case ComponentCategory.GPU: return "Видеокарта";
                case ComponentCategory.Storage: return "Накопитель";
                case ComponentCategory.PSU: return "Блок питания";
                default: return category.ToString();
            }
        }

        public static string GetShortName(ComponentCategory category)
        {
            switch (category)
            {
                case ComponentCategory.Case: return "Корпус";
                case ComponentCategory.Motherboard: return "Плата";
                case ComponentCategory.CPU: return "CPU";
                case ComponentCategory.Cooler: return "Кулер";
                case ComponentCategory.RAM: return "ОЗУ";
                case ComponentCategory.GPU: return "GPU";
                case ComponentCategory.Storage: return "SSD";
                case ComponentCategory.PSU: return "БП";
                default: return category.ToString();
            }
        }
    }
}
