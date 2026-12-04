using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PCBuilder2D
{
    /// <summary>
    /// Меню паузы, вызываемое по клавише Escape или кнопке в верхней панели.
    /// </summary>
    public class PauseMenuController : MonoBehaviour
    {
        private GameObject pauseRoot;

        public void BuildPauseMenu(Transform canvasParent)
        {
            RectTransform overlay = UIFactory.CreatePanel(
                canvasParent,
                "PauseOverlay",
                new Color(0.02f, 0.03f, 0.06f, 0.78f),
                Vector2.zero,
                Vector2.one);
            pauseRoot = overlay.gameObject;

            RectTransform card = UIFactory.CreatePanel(
                overlay,
                "PauseCard",
                UIFactory.PanelDark,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f));
            card.sizeDelta = new Vector2(380f, 320f);
            UIFactory.AddBorder(card.gameObject, UIFactory.AccentCyan, 2f);

            Text title = UIFactory.CreateText(
                card, "Title", "ПАУЗА", 28, UIFactory.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.anchorMin = new Vector2(0.05f, 0.78f);
            title.rectTransform.anchorMax = new Vector2(0.95f, 0.94f);

            AddPauseButton(card, "Продолжить сборку", UIFactory.AccentGreen,
                new Vector2(0.10f, 0.56f), new Vector2(0.90f, 0.72f),
                () => BuildManager.Instance?.TogglePause());

            AddPauseButton(card, "Очистить стенд", UIFactory.PanelLight,
                new Vector2(0.10f, 0.36f), new Vector2(0.90f, 0.52f),
                () =>
                {
                    BuildManager.Instance?.ClearBuild();
                    BuildManager.Instance?.TogglePause();
                });

            AddPauseButton(card, "Выйти в главное меню", new Color(0.58f, 0.18f, 0.22f, 1f),
                new Vector2(0.10f, 0.12f), new Vector2(0.90f, 0.28f),
                () => BuildManager.Instance?.LoadMainMenu());

            pauseRoot.SetActive(false);

            if (BuildManager.Instance != null)
            {
                BuildManager.Instance.OnStateChanged += HandleStateChanged;
            }
        }

        private void AddPauseButton(
            Transform parent,
            string label,
            Color bg,
            Vector2 min,
            Vector2 max,
            UnityEngine.Events.UnityAction onClick)
        {
            Color textColor = bg == UIFactory.AccentGreen ? new Color(0.04f, 0.08f, 0.12f, 1f) : UIFactory.TextPrimary;
            Button btn = UIFactory.CreateButton(parent, "PauseBtn_" + label, label, bg, textColor, 15, FontStyle.Bold);
            UIFactory.SetAnchors(btn.GetComponent<RectTransform>(), min, max);
            btn.onClick.AddListener(onClick);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null &&
                    EventSystem.current.currentSelectedGameObject.GetComponent<InputField>() != null)
                {
                    EventSystem.current.SetSelectedGameObject(null);
                    return;
                }

                AudioManager.Instance?.PlayClick();
                BuildManager.Instance?.TogglePause();
            }
        }

        private void HandleStateChanged(AppState state)
        {
            if (pauseRoot != null)
            {
                pauseRoot.SetActive(state == AppState.Paused);
                if (state == AppState.Paused)
                {
                    pauseRoot.transform.SetAsLastSibling();
                }
            }
        }

        private void OnDestroy()
        {
            if (BuildManager.Instance != null)
            {
                BuildManager.Instance.OnStateChanged -= HandleStateChanged;
            }
        }
    }
}
