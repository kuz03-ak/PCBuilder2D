using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PCBuilder2D
{
    /// <summary>
    /// Центральный менеджер состояния приложения, текущей сборки ПК и режимов работы.
    /// </summary>
    public class BuildManager : MonoBehaviour
    {
        public static BuildManager Instance { get; private set; }

        public const string PrefSelectedOrderId = "PCBuilder_SelectedOrderId";
        public const string PrefSavedBuildJson = "PCBuilder_SavedBuild";

        private readonly Dictionary<ComponentCategory, PCComponentData> installed =
            new Dictionary<ComponentCategory, PCComponentData>();

        public AppState CurrentState { get; private set; } = AppState.Building;
        public OrderData ActiveOrder { get; private set; }
        public bool IsOrderMode => ActiveOrder != null;
        public bool IsPowerOn { get; private set; }
        public BuildValidationReport LastReport { get; private set; }
        public IReadOnlyDictionary<ComponentCategory, PCComponentData> InstalledComponents => installed;

        public event Action<BuildValidationReport> OnBuildChanged;
        public event Action<ComponentCategory, PCComponentData> OnComponentInstalled;
        public event Action<ComponentCategory> OnComponentRemoved;
        public event Action<bool, BuildValidationReport> OnPowerStateChanged;
        public event Action<AppState> OnStateChanged;
        public event Action<string, bool> OnNotification;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            string orderId = PlayerPrefs.GetString(PrefSelectedOrderId, string.Empty);
            ActiveOrder = string.IsNullOrEmpty(orderId) ? null : CatalogLoader.FindOrderById(orderId);
            LastReport = CompatibilityValidator.Validate(installed);
        }

        private void Start()
        {
            SetState(AppState.Building);
            RevalidateAndNotify();
        }

        public bool CanInstallCategoryNow(ComponentCategory category, out string reason)
        {
            reason = string.Empty;

            if (category == ComponentCategory.Case)
            {
                return true;
            }

            if (!installed.ContainsKey(ComponentCategory.Case))
            {
                reason = "Сначала установите корпус системного блока.";
                return false;
            }

            bool requiresMotherboard =
                category == ComponentCategory.CPU ||
                category == ComponentCategory.Cooler ||
                category == ComponentCategory.RAM ||
                category == ComponentCategory.GPU ||
                category == ComponentCategory.Storage;

            if (requiresMotherboard && !installed.ContainsKey(ComponentCategory.Motherboard))
            {
                reason = "Сначала установите материнскую плату в корпус.";
                return false;
            }

            if (category == ComponentCategory.Cooler && !installed.ContainsKey(ComponentCategory.CPU))
            {
                reason = "Сначала установите процессор в сокет материнской платы.";
                return false;
            }

            return true;
        }

        public bool InstallComponent(PCComponentData component)
        {
            if (component == null) return false;

            if (IsPowerOn)
            {
                PowerOff();
            }

            ComponentCategory cat = component.GetCategoryEnum();
            if (!CanInstallCategoryNow(cat, out string orderReason))
            {
                AudioManager.Instance?.PlayError();
                OnNotification?.Invoke(orderReason, true);
                return false;
            }

            installed[cat] = component;
            AudioManager.Instance?.PlayInstall();
            OnComponentInstalled?.Invoke(cat, component);

            RevalidateAndNotify();

            if (LastReport.HasIssueForCategory(cat, out IssueSeverity sev) && sev == IssueSeverity.Error)
            {
                OnNotification?.Invoke($"Установлено с конфликтом: {component.name}", true);
            }
            else
            {
                OnNotification?.Invoke($"Установлено: {component.name}", false);
            }

            return true;
        }

        public bool RemoveComponent(ComponentCategory category)
        {
            if (!installed.ContainsKey(category)) return false;

            if (IsPowerOn)
            {
                PowerOff();
            }

            string removedName = installed[category].name;
            installed.Remove(category);
            OnComponentRemoved?.Invoke(category);

            // Каскадное снятие зависимых деталей для реалистичной сборки
            if (category == ComponentCategory.Case)
            {
                List<ComponentCategory> toRemove = new List<ComponentCategory>(installed.Keys);
                for (int i = 0; i < toRemove.Count; i++)
                {
                    installed.Remove(toRemove[i]);
                    OnComponentRemoved?.Invoke(toRemove[i]);
                }
            }
            else if (category == ComponentCategory.Motherboard)
            {
                ComponentCategory[] dependent =
                {
                    ComponentCategory.CPU,
                    ComponentCategory.Cooler,
                    ComponentCategory.RAM,
                    ComponentCategory.GPU,
                    ComponentCategory.Storage
                };
                for (int i = 0; i < dependent.Length; i++)
                {
                    if (installed.Remove(dependent[i]))
                    {
                        OnComponentRemoved?.Invoke(dependent[i]);
                    }
                }
            }
            else if (category == ComponentCategory.CPU)
            {
                if (installed.Remove(ComponentCategory.Cooler))
                {
                    OnComponentRemoved?.Invoke(ComponentCategory.Cooler);
                }
            }

            AudioManager.Instance?.PlayRemove();
            RevalidateAndNotify();
            OnNotification?.Invoke($"Снято: {removedName}", false);
            return true;
        }

        public void ClearBuild()
        {
            if (IsPowerOn) PowerOff();

            List<ComponentCategory> keys = new List<ComponentCategory>(installed.Keys);
            installed.Clear();
            for (int i = 0; i < keys.Count; i++)
            {
                OnComponentRemoved?.Invoke(keys[i]);
            }

            AudioManager.Instance?.PlayRemove();
            RevalidateAndNotify();
            OnNotification?.Invoke("Стенд очищен. Выберите корпус для новой сборки.", false);
        }

        public BuildValidationReport TryPowerOn()
        {
            RevalidateAndNotify();

            if (LastReport.CanPowerOn)
            {
                IsPowerOn = true;
                AudioManager.Instance?.PlayPostSuccess();
                AudioManager.Instance?.SetFanLoopActive(true);
                SetState(AppState.PowerTest);
                OnPowerStateChanged?.Invoke(true, LastReport);
                OnNotification?.Invoke("POST пройден успешно! Система запущена.", false);
            }
            else
            {
                IsPowerOn = false;
                AudioManager.Instance?.PlayPostFail();
                AudioManager.Instance?.SetFanLoopActive(false);
                OnPowerStateChanged?.Invoke(false, LastReport);
                OnNotification?.Invoke($"Запуск невозможен: обнаружено ошибок — {LastReport.ErrorCount}.", true);
            }

            return LastReport;
        }

        public void PowerOff()
        {
            if (!IsPowerOn) return;
            IsPowerOn = false;
            AudioManager.Instance?.PlayClick();
            AudioManager.Instance?.SetFanLoopActive(false);
            if (CurrentState == AppState.PowerTest)
            {
                SetState(AppState.Building);
            }
            OnPowerStateChanged?.Invoke(false, LastReport);
            OnNotification?.Invoke("Питание ПК отключено.", false);
        }

        public void TogglePower()
        {
            if (IsPowerOn) PowerOff();
            else TryPowerOn();
        }

        public void TogglePause()
        {
            if (CurrentState == AppState.Paused)
            {
                SetState(IsPowerOn ? AppState.PowerTest : AppState.Building);
            }
            else if (CurrentState == AppState.Building || CurrentState == AppState.PowerTest)
            {
                SetState(AppState.Paused);
            }
        }

        public void SetState(AppState newState)
        {
            CurrentState = newState;
            OnStateChanged?.Invoke(newState);
        }

        public PCComponentData GetInstalled(ComponentCategory category)
        {
            installed.TryGetValue(category, out PCComponentData comp);
            return comp;
        }

        public void SaveBuild()
        {
            SavedBuildData data = new SavedBuildData();
            foreach (var kvp in installed)
            {
                data.entries.Add(new SavedBuildEntry
                {
                    category = kvp.Key.ToString(),
                    componentId = kvp.Value.id
                });
            }

            string json = JsonUtility.ToJson(data);
            PlayerPrefs.SetString(PrefSavedBuildJson, json);
            PlayerPrefs.Save();
            AudioManager.Instance?.PlayClick();
            OnNotification?.Invoke($"Сборка сохранена ({data.entries.Count}/8 компонентов).", false);
        }

        public bool LoadSavedBuild()
        {
            string json = PlayerPrefs.GetString(PrefSavedBuildJson, string.Empty);
            if (string.IsNullOrEmpty(json))
            {
                AudioManager.Instance?.PlayError();
                OnNotification?.Invoke("Нет сохранённой конфигурации.", true);
                return false;
            }

            SavedBuildData data = JsonUtility.FromJson<SavedBuildData>(json);
            if (data == null || data.entries == null || data.entries.Count == 0)
            {
                OnNotification?.Invoke("Сохранённая конфигурация пуста.", true);
                return false;
            }

            ClearBuild();
            for (int i = 0; i < data.entries.Count; i++)
            {
                PCComponentData comp = CatalogLoader.FindById(data.entries[i].componentId);
                if (comp != null)
                {
                    installed[comp.GetCategoryEnum()] = comp;
                    OnComponentInstalled?.Invoke(comp.GetCategoryEnum(), comp);
                }
            }

            RevalidateAndNotify();
            AudioManager.Instance?.PlayInstall();
            OnNotification?.Invoke($"Загружена сохранённая сборка ({installed.Count}/8).", false);
            return true;
        }

        public void LoadNextOrder()
        {
            if (ActiveOrder == null)
            {
                LoadMainMenu();
                return;
            }

            List<OrderData> orders = CatalogLoader.GetAllOrders();
            int nextIndex = -1;
            for (int i = 0; i < orders.Count; i++)
            {
                if (orders[i].id == ActiveOrder.id && i + 1 < orders.Count)
                {
                    nextIndex = i + 1;
                    break;
                }
            }

            AudioManager.Instance?.SetFanLoopActive(false);
            if (nextIndex >= 0)
            {
                PlayerPrefs.SetString(PrefSelectedOrderId, orders[nextIndex].id);
                PlayerPrefs.Save();
                SceneManager.LoadScene("Builder");
            }
            else
            {
                LoadMainMenu();
            }
        }

        public void LoadMainMenu()
        {
            AudioManager.Instance?.SetFanLoopActive(false);
            AudioManager.Instance?.PlayClick();
            SceneManager.LoadScene("MainMenu");
        }

        private void RevalidateAndNotify()
        {
            LastReport = CompatibilityValidator.Validate(installed);
            OnBuildChanged?.Invoke(LastReport);
        }
    }
}
