using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PCBuilder2D
{
    /// <summary>
    /// Управляет 2D-стендом открытого системного блока: слотами, вращением кулеров и LED-подсветкой.
    /// </summary>
    public class CaseWorkbenchView : MonoBehaviour
    {
        private readonly Dictionary<ComponentCategory, ComponentSlotView> slots =
            new Dictionary<ComponentCategory, ComponentSlotView>();

        private readonly List<RectTransform> animatedFans = new List<RectTransform>();
        private RectTransform coolerFanRt;
        private RectTransform psuFanRt;
        private readonly List<RectTransform> gpuTwoFans = new List<RectTransform>();
        private readonly List<RectTransform> gpuThreeFans = new List<RectTransform>();
        private RectTransform caseFanTopRt;
        private RectTransform caseFanMidRt;
        private RectTransform caseFanBottomRt;

        private Image ledStripImg;
        private Image powerLedImg;
        private Text powerStatusLabel;

        private float currentFanSpeedDeg;
        private bool targetPowerOn;
        private Color ledAccentColor = UIFactory.AccentCyan;

        public void BuildWorkbench(RectTransform container, Action<ComponentCategory> onSlotSelectCategory)
        {
            // Подложка стенда (рабочий стол)
            RectTransform desk = UIFactory.CreatePanel(
                container,
                "WorkbenchStage",
                new Color(0.08f, 0.11f, 0.18f, 0.92f),
                new Vector2(0.02f, 0.11f),
                new Vector2(0.98f, 0.97f));
            UIFactory.AddBorder(desk.gameObject, UIFactory.BorderSubtle, 2f);

            // Подсказка сверху стенда
            Text hint = UIFactory.CreateText(
                desk,
                "WorkbenchHint",
                "Перетащите деталь из каталога в нужный слот или кликните на слот для выбора категории (ПКМ / × — снять)",
                13,
                UIFactory.TextSecondary,
                TextAnchor.UpperCenter);
            hint.rectTransform.anchorMin = new Vector2(0.02f, 0.92f);
            hint.rectTransform.anchorMax = new Vector2(0.98f, 0.99f);

            // Ограничивающая область под подсказкой + контейнер корпуса с сохранением пропорций
            RectTransform chassisBounds = UIFactory.CreatePanel(
                desk,
                "ChassisBounds",
                new Color(0f, 0f, 0f, 0f),
                new Vector2(0.04f, 0.04f),
                new Vector2(0.96f, 0.90f));
            chassisBounds.GetComponent<Image>().raycastTarget = false;

            RectTransform chassisArea = UIFactory.CreatePanel(
                chassisBounds,
                "ChassisContainer",
                new Color(0f, 0f, 0f, 0f),
                Vector2.zero,
                Vector2.one);
            chassisArea.GetComponent<Image>().raycastTarget = false;
            AspectRatioFitter arf = chassisArea.gameObject.AddComponent<AspectRatioFitter>();
            arf.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            arf.aspectRatio = 1.22f;

            // 1. Корпус (задний слой)
            CreateSlot(chassisArea, ComponentCategory.Case,
                new Vector2(0.00f, 0.00f), new Vector2(1.00f, 1.00f), onSlotSelectCategory);

            // LED-полоса подсветки вдоль верхней кромки корпуса
            RectTransform ledRt = UIFactory.CreatePanel(
                chassisArea,
                "CaseLedStrip",
                new Color(0.22f, 0.74f, 0.97f, 0f),
                new Vector2(0.05f, 0.945f),
                new Vector2(0.93f, 0.965f));
            ledStripImg = ledRt.GetComponent<Image>();
            ledStripImg.raycastTarget = false;

            // Индикатор питания и статус POST в правом верхнем углу корпуса
            RectTransform ledBox = UIFactory.CreatePanel(
                chassisArea,
                "PowerIndicatorBox",
                new Color(0.05f, 0.07f, 0.12f, 0.85f),
                new Vector2(0.75f, 0.85f),
                new Vector2(0.96f, 0.93f));
            UIFactory.AddBorder(ledBox.gameObject, UIFactory.BorderSubtle, 1f);
            ledBox.GetComponent<Image>().raycastTarget = false;

            RectTransform dotRt = UIFactory.CreatePanel(
                ledBox,
                "PowerDot",
                new Color(0.35f, 0.40f, 0.48f, 1f),
                new Vector2(0.08f, 0.25f),
                new Vector2(0.22f, 0.75f));
            powerLedImg = dotRt.GetComponent<Image>();
            powerLedImg.raycastTarget = false;

            powerStatusLabel = UIFactory.CreateText(
                ledBox,
                "PowerText",
                "ВЫКЛ",
                12,
                UIFactory.TextSecondary,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            powerStatusLabel.rectTransform.anchorMin = new Vector2(0.28f, 0f);
            powerStatusLabel.rectTransform.anchorMax = new Vector2(0.96f, 1f);

            // 2. Блок питания (нижний левый кожух, пропорция под 220x128)
            CreateSlot(chassisArea, ComponentCategory.PSU,
                new Vector2(0.06f, 0.08f), new Vector2(0.36f, 0.27f), onSlotSelectCategory);

            // 3. Материнская плата (основная зона)
            CreateSlot(chassisArea, ComponentCategory.Motherboard,
                new Vector2(0.07f, 0.29f), new Vector2(0.68f, 0.90f), onSlotSelectCategory);

            // 4. Процессор (сокет на плате)
            CreateSlot(chassisArea, ComponentCategory.CPU,
                new Vector2(0.24f, 0.62f), new Vector2(0.41f, 0.80f), onSlotSelectCategory);

            // 5. Кулер процессора (квадратный слот поверх сокета CPU)
            CreateSlot(chassisArea, ComponentCategory.Cooler,
                new Vector2(0.23f, 0.59f), new Vector2(0.42f, 0.83f), onSlotSelectCategory);

            // 6. Оперативная память (справа от CPU)
            CreateSlot(chassisArea, ComponentCategory.RAM,
                new Vector2(0.47f, 0.56f), new Vector2(0.61f, 0.85f), onSlotSelectCategory);

            // 7. Накопитель SSD (отсек справа от материнской платы)
            CreateSlot(chassisArea, ComponentCategory.Storage,
                new Vector2(0.70f, 0.42f), new Vector2(0.84f, 0.56f), onSlotSelectCategory);

            // 8. Видеокарта (горизонтально в PCIe-слоте, пропорция под 360x116)
            CreateSlot(chassisArea, ComponentCategory.GPU,
                new Vector2(0.11f, 0.32f), new Vector2(0.65f, 0.49f), onSlotSelectCategory);

            // Крыльчатка кулера CPU — точно в центре спрайта Slot_Cooler
            coolerFanRt = CreateRelativeFan(slots[ComponentCategory.Cooler].SpriteRect, "CoolerFanBlade",
                new Vector2(0.50f, 0.50f), 0.50f, 0.50f);

            // Крыльчатка БП — точно в центре решётки (74/220 = 0.336, 0.50)
            psuFanRt = CreateRelativeFan(slots[ComponentCategory.PSU].SpriteRect, "PsuFanBlade",
                new Vector2(0.336f, 0.50f), 0.33f, 0.56f);

            // Крыльчатки для 2-вентиляторных видеокарт (центры 126/360=0.350 и 266/360=0.739)
            RectTransform gpuSpriteRt = slots[ComponentCategory.GPU].SpriteRect;
            gpuTwoFans.Add(CreateRelativeFan(gpuSpriteRt, "Gpu2Fan_L", new Vector2(0.350f, 0.483f), 0.175f, 0.54f));
            gpuTwoFans.Add(CreateRelativeFan(gpuSpriteRt, "Gpu2Fan_R", new Vector2(0.739f, 0.483f), 0.175f, 0.54f));

            // Крыльчатки для 3-вентиляторных видеокарт (центры 102/360=0.283, 195/360=0.542, 288/360=0.800)
            gpuThreeFans.Add(CreateRelativeFan(gpuSpriteRt, "Gpu3Fan_1", new Vector2(0.283f, 0.483f), 0.165f, 0.52f));
            gpuThreeFans.Add(CreateRelativeFan(gpuSpriteRt, "Gpu3Fan_2", new Vector2(0.542f, 0.483f), 0.165f, 0.52f));
            gpuThreeFans.Add(CreateRelativeFan(gpuSpriteRt, "Gpu3Fan_3", new Vector2(0.800f, 0.483f), 0.165f, 0.52f));

            // 3 передних корпусных вентилятора точно по центру перфорации (461/512 = 0.900)
            caseFanTopRt = CreateRelativeFan(chassisArea, "CaseFanTop", new Vector2(0.900f, 0.72f), 0.085f, 0.105f);
            caseFanMidRt = CreateRelativeFan(chassisArea, "CaseFanMid", new Vector2(0.900f, 0.49f), 0.085f, 0.105f);
            caseFanBottomRt = CreateRelativeFan(chassisArea, "CaseFanBottom", new Vector2(0.900f, 0.26f), 0.085f, 0.105f);

            animatedFans.Add(coolerFanRt);
            animatedFans.Add(psuFanRt);
            animatedFans.AddRange(gpuTwoFans);
            animatedFans.AddRange(gpuThreeFans);
            animatedFans.Add(caseFanTopRt);
            animatedFans.Add(caseFanMidRt);
            animatedFans.Add(caseFanBottomRt);

            SubscribeToBuildManager();
            RefreshSlotProgressionVisibility();
        }

        private void CreateSlot(
            RectTransform parent,
            ComponentCategory category,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Action<ComponentCategory> onSlotSelectCategory)
        {
            GameObject go = new GameObject("Slot_" + category);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            ComponentSlotView slotView = go.AddComponent<ComponentSlotView>();
            slotView.Initialize(category, onSlotSelectCategory);
            slots[category] = slotView;
        }

        private RectTransform CreateRelativeFan(
            RectTransform parent,
            string name,
            Vector2 anchorCenter,
            float relWidth,
            float relHeight)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            Vector2 half = new Vector2(relWidth * 0.5f, relHeight * 0.5f);
            UIFactory.SetAnchors(rt, anchorCenter - half, anchorCenter + half);

            Image img = go.AddComponent<Image>();
            Sprite fanSp = UIFactory.LoadSprite("fan_blade");
            img.sprite = fanSp != null ? fanSp : UIFactory.GetWhiteSprite();
            img.preserveAspect = true;
            img.color = new Color(0.88f, 0.94f, 1f, 0.92f);
            img.raycastTarget = false;
            go.SetActive(false);
            return rt;
        }

        private void SubscribeToBuildManager()
        {
            if (BuildManager.Instance == null) return;
            BuildManager.Instance.OnComponentInstalled += HandleInstalled;
            BuildManager.Instance.OnComponentRemoved += HandleRemoved;
            BuildManager.Instance.OnBuildChanged += HandleBuildChanged;
            BuildManager.Instance.OnPowerStateChanged += HandlePowerChanged;
        }

        private void OnDestroy()
        {
            if (BuildManager.Instance == null) return;
            BuildManager.Instance.OnComponentInstalled -= HandleInstalled;
            BuildManager.Instance.OnComponentRemoved -= HandleRemoved;
            BuildManager.Instance.OnBuildChanged -= HandleBuildChanged;
            BuildManager.Instance.OnPowerStateChanged -= HandlePowerChanged;
        }

        private void Update()
        {
            float targetSpeed = targetPowerOn ? 520f : 0f;
            currentFanSpeedDeg = Mathf.MoveTowards(currentFanSpeedDeg, targetSpeed, Time.deltaTime * 340f);

            if (currentFanSpeedDeg > 1f)
            {
                float deltaAngle = -currentFanSpeedDeg * Time.deltaTime;
                for (int i = 0; i < animatedFans.Count; i++)
                {
                    if (animatedFans[i] != null && animatedFans[i].gameObject.activeSelf)
                    {
                        animatedFans[i].Rotate(0f, 0f, deltaAngle);
                    }
                }
            }

            if (ledStripImg != null)
            {
                float targetAlpha = targetPowerOn ? (0.65f + 0.25f * Mathf.Sin(Time.time * 3.2f)) : 0f;
                Color c = ledAccentColor;
                c.a = Mathf.MoveTowards(ledStripImg.color.a, targetAlpha, Time.deltaTime * 2.5f);
                ledStripImg.color = c;
            }
        }

        private void HandleInstalled(ComponentCategory category, PCComponentData data)
        {
            if (slots.TryGetValue(category, out ComponentSlotView slot))
            {
                slot.SetComponent(data, animate: true);
            }

            if (category == ComponentCategory.Case && data != null)
            {
                ledAccentColor = UIFactory.ParseHexColor(data.accentHex, UIFactory.AccentCyan);
            }

            RefreshFanOverlaysVisibility();
            RefreshSlotProgressionVisibility();
        }

        private void HandleRemoved(ComponentCategory category)
        {
            if (slots.TryGetValue(category, out ComponentSlotView slot))
            {
                slot.SetComponent(null, animate: false);
            }

            RefreshFanOverlaysVisibility();
            RefreshSlotProgressionVisibility();
        }

        private void HandleBuildChanged(BuildValidationReport report)
        {
            foreach (var kvp in slots)
            {
                if (report != null && report.HasIssueForCategory(kvp.Key, out IssueSeverity sev))
                {
                    kvp.Value.SetValidationStatus(sev);
                }
                else
                {
                    kvp.Value.SetValidationStatus(null);
                }
            }
        }

        private void HandlePowerChanged(bool isOn, BuildValidationReport report)
        {
            targetPowerOn = isOn;

            if (isOn)
            {
                powerLedImg.color = UIFactory.AccentGreen;
                powerStatusLabel.text = "POST OK";
                powerStatusLabel.color = UIFactory.AccentGreen;
            }
            else if (report != null && !report.CanPowerOn)
            {
                powerLedImg.color = UIFactory.AccentRed;
                powerStatusLabel.text = "ОШИБКА";
                powerStatusLabel.color = UIFactory.AccentRed;

                // Подсветить миганием все слоты с критическими ошибками
                for (int i = 0; i < report.issues.Count; i++)
                {
                    if (report.issues[i].severity == IssueSeverity.Error &&
                        slots.TryGetValue(report.issues[i].primaryCategory, out ComponentSlotView badSlot))
                    {
                        badSlot.TriggerErrorBlink();
                    }
                }
            }
            else
            {
                powerLedImg.color = new Color(0.35f, 0.40f, 0.48f, 1f);
                powerStatusLabel.text = "ВЫКЛ";
                powerStatusLabel.color = UIFactory.TextSecondary;
            }
        }

        private void RefreshFanOverlaysVisibility()
        {
            if (BuildManager.Instance == null) return;
            bool hasCase = BuildManager.Instance.GetInstalled(ComponentCategory.Case) != null;
            bool hasCooler = BuildManager.Instance.GetInstalled(ComponentCategory.Cooler) != null;
            bool hasPsu = BuildManager.Instance.GetInstalled(ComponentCategory.PSU) != null;
            PCComponentData gpu = BuildManager.Instance.GetInstalled(ComponentCategory.GPU);
            bool hasGpu = gpu != null;
            bool isTripleFanGpu = hasGpu && (gpu.spriteKey == "gpu_ultra" || gpu.spriteKey == "gpu_amd_pro" || gpu.lengthMm >= 325);

            if (caseFanTopRt != null) caseFanTopRt.gameObject.SetActive(hasCase);
            if (caseFanMidRt != null) caseFanMidRt.gameObject.SetActive(hasCase);
            if (caseFanBottomRt != null) caseFanBottomRt.gameObject.SetActive(hasCase);
            if (coolerFanRt != null) coolerFanRt.gameObject.SetActive(hasCooler);
            if (psuFanRt != null) psuFanRt.gameObject.SetActive(hasPsu);

            for (int i = 0; i < gpuTwoFans.Count; i++)
            {
                gpuTwoFans[i].gameObject.SetActive(hasGpu && !isTripleFanGpu);
            }
            for (int i = 0; i < gpuThreeFans.Count; i++)
            {
                gpuThreeFans[i].gameObject.SetActive(hasGpu && isTripleFanGpu);
            }

            // Прячем шильдик CPU, когда сверху установлен кулер, чтобы подписи не накладывались
            if (slots.TryGetValue(ComponentCategory.CPU, out ComponentSlotView cpuSlot))
            {
                cpuSlot.SetBadgeHidden(hasCooler);
            }
        }

        /// <summary>
        /// Пошагово открывает слоты по мере сборки, чтобы CPU и Кулер не перекрывали друг друга
        /// и пользователь сразу видел следующий логичный шаг установки.
        /// </summary>
        private void RefreshSlotProgressionVisibility()
        {
            if (BuildManager.Instance == null) return;

            bool hasCase = BuildManager.Instance.GetInstalled(ComponentCategory.Case) != null;
            bool hasMb = BuildManager.Instance.GetInstalled(ComponentCategory.Motherboard) != null;
            bool hasCpu = BuildManager.Instance.GetInstalled(ComponentCategory.CPU) != null;

            SetSlotActive(ComponentCategory.Case, true);
            SetSlotActive(ComponentCategory.PSU, hasCase);
            SetSlotActive(ComponentCategory.Motherboard, hasCase);
            SetSlotActive(ComponentCategory.CPU, hasMb);
            SetSlotActive(ComponentCategory.RAM, hasMb);
            SetSlotActive(ComponentCategory.GPU, hasMb);
            SetSlotActive(ComponentCategory.Storage, hasMb);
            SetSlotActive(ComponentCategory.Cooler, hasCpu);
        }

        private void SetSlotActive(ComponentCategory cat, bool active)
        {
            if (slots.TryGetValue(cat, out ComponentSlotView slot))
            {
                slot.gameObject.SetActive(active);
            }
        }
    }
}
