using System;
using System.Collections.Generic;
using UnityEngine;

namespace PCBuilder2D
{
    /// <summary>
    /// Загружает каталог комплектующих и список заказов из JSON-файлов в Resources/Data.
    /// </summary>
    public static class CatalogLoader
    {
        private static List<PCComponentData> cachedComponents;
        private static List<OrderData> cachedOrders;

        public static List<PCComponentData> GetAllComponents()
        {
            if (cachedComponents != null) return cachedComponents;

            cachedComponents = new List<PCComponentData>();
            TextAsset jsonAsset = Resources.Load<TextAsset>("Data/components");
            if (jsonAsset == null)
            {
                Debug.LogError("[CatalogLoader] Не найден файл Resources/Data/components.json");
                return cachedComponents;
            }

            ComponentCatalogData catalog = JsonUtility.FromJson<ComponentCatalogData>(jsonAsset.text);
            if (catalog != null && catalog.components != null)
            {
                cachedComponents.AddRange(catalog.components);
            }

            return cachedComponents;
        }

        public static List<PCComponentData> GetByCategory(ComponentCategory category)
        {
            List<PCComponentData> all = GetAllComponents();
            List<PCComponentData> result = new List<PCComponentData>();
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].GetCategoryEnum() == category)
                {
                    result.Add(all[i]);
                }
            }
            return result;
        }

        public static PCComponentData FindById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            List<PCComponentData> all = GetAllComponents();
            for (int i = 0; i < all.Count; i++)
            {
                if (string.Equals(all[i].id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return all[i];
                }
            }
            return null;
        }

        public static List<OrderData> GetAllOrders()
        {
            if (cachedOrders != null) return cachedOrders;

            cachedOrders = new List<OrderData>();
            TextAsset jsonAsset = Resources.Load<TextAsset>("Data/orders");
            if (jsonAsset == null)
            {
                Debug.LogError("[CatalogLoader] Не найден файл Resources/Data/orders.json");
                return cachedOrders;
            }

            OrderCatalogData catalog = JsonUtility.FromJson<OrderCatalogData>(jsonAsset.text);
            if (catalog != null && catalog.orders != null)
            {
                cachedOrders.AddRange(catalog.orders);
            }

            return cachedOrders;
        }

        public static OrderData FindOrderById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            List<OrderData> all = GetAllOrders();
            for (int i = 0; i < all.Count; i++)
            {
                if (string.Equals(all[i].id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return all[i];
                }
            }
            return null;
        }

        public static void ClearCache()
        {
            cachedComponents = null;
            cachedOrders = null;
        }
    }
}
