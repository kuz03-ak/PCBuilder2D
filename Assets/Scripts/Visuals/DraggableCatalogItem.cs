using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PCBuilder2D
{
    /// <summary>
    /// Общий контекст текущего перетаскиваемого элемента из каталога.
    /// </summary>
    public static class DragContext
    {
        public static PCComponentData CurrentComponent { get; private set; }
        public static bool IsDragging => CurrentComponent != null;

        public static event Action<PCComponentData> OnDragStateChanged;

        public static void BeginDrag(PCComponentData component)
        {
            CurrentComponent = component;
            OnDragStateChanged?.Invoke(component);
        }

        public static void EndDrag()
        {
            CurrentComponent = null;
            OnDragStateChanged?.Invoke(null);
        }
    }

    /// <summary>
    /// Карточка комплектующей в каталоге с поддержкой перетаскивания (drag-and-drop) на сцену корпуса.
    /// </summary>
    public class DraggableCatalogItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private PCComponentData componentData;
        private Canvas rootCanvas;
        private GameObject dragGhost;
        private RectTransform ghostRect;

        public void Initialize(PCComponentData data, Canvas canvas)
        {
            componentData = data;
            rootCanvas = canvas;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (componentData == null || rootCanvas == null) return;

            DragContext.BeginDrag(componentData);

            dragGhost = new GameObject("DragGhost");
            dragGhost.transform.SetParent(rootCanvas.transform, false);
            dragGhost.transform.SetAsLastSibling();

            ghostRect = dragGhost.AddComponent<RectTransform>();
            ghostRect.sizeDelta = new Vector2(130, 90);

            CanvasGroup cg = dragGhost.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.alpha = 0.88f;

            Image bg = dragGhost.AddComponent<Image>();
            Sprite partSprite = UIFactory.LoadSprite(componentData.spriteKey);
            if (partSprite != null)
            {
                bg.sprite = partSprite;
                bg.preserveAspect = true;
                bg.color = Color.white;
            }
            else
            {
                bg.sprite = UIFactory.GetWhiteSprite();
                bg.color = UIFactory.ParseHexColor(componentData.accentHex, UIFactory.AccentCyan);
            }

            UpdateGhostPosition(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            UpdateGhostPosition(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (dragGhost != null)
            {
                Destroy(dragGhost);
                dragGhost = null;
            }
            DragContext.EndDrag();
        }

        private void UpdateGhostPosition(PointerEventData eventData)
        {
            if (ghostRect == null || rootCanvas == null) return;
            RectTransform canvasRt = rootCanvas.transform as RectTransform;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    canvasRt, eventData.position, eventData.pressEventCamera, out Vector2 localPos))
            {
                ghostRect.anchoredPosition = localPos;
            }
        }

        private void OnDisable()
        {
            if (dragGhost != null)
            {
                Destroy(dragGhost);
                dragGhost = null;
                DragContext.EndDrag();
            }
        }
    }
}
