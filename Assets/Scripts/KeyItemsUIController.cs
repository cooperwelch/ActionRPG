using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class KeyItemsUIController : MonoBehaviour
{
    public const int SlotsPerRow = 5;
    public const int RowCount = 2;
    public const int MaxSlots = SlotsPerRow * RowCount;

    [SerializeField] private RectTransform panelRect;
    [SerializeField] private Transform slotContainer;
    [SerializeField] private EquipmentSlotView slotPrefab;
    [SerializeField] private GameObject descriptionPanel;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private float descriptionSpacing = -7f;
    [SerializeField] private Image menuCursor;
    [SerializeField] private float cursorOffsetFromOptionLeft = 4f;
    [SerializeField] private KeyItemCatalog keyItemCatalog;

    private readonly List<EquipmentSlotView> slots = new List<EquipmentSlotView>();
    private readonly List<KeyItemDefinition> acquiredItems = new List<KeyItemDefinition>();
    private RectTransform descriptionPanelRect;
    private Vector2 cursorSize = new Vector2(8f, 8f);

    private void Awake()
    {
        if (panelRect == null)
        {
            panelRect = transform as RectTransform;
        }

        if (descriptionPanel != null)
        {
            descriptionPanelRect = descriptionPanel.transform as RectTransform;
        }

        if (menuCursor != null && menuCursor.rectTransform.sizeDelta.x > 0f)
        {
            cursorSize = menuCursor.rectTransform.sizeDelta;
        }

        if (keyItemCatalog == null)
        {
            Debug.LogWarning("KeyItemsUIController: Key Item Catalog is not assigned.");
        }
    }

    public int AcquiredCount => acquiredItems.Count;

    public void Refresh(int focusedIndex, bool hasFocus)
    {
        RebuildAcquiredList();
        EnsureSlots(acquiredItems.Count);

        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] == null)
            {
                continue;
            }

            bool visible = i < acquiredItems.Count;
            slots[i].gameObject.SetActive(visible);
            if (!visible)
            {
                continue;
            }

            KeyItemDefinition item = acquiredItems[i];
            bool focused = hasFocus && i == focusedIndex;
            slots[i].Bind(item != null ? item.icon : null, false, focused);
        }

        bool showDescription = hasFocus
            && focusedIndex >= 0
            && focusedIndex < acquiredItems.Count
            && acquiredItems[focusedIndex] != null;

        if (descriptionPanel != null)
        {
            descriptionPanel.SetActive(showDescription);
            if (showDescription)
            {
                PositionDescriptionPanel();
            }
        }

        KeyItemDefinition focusedItem = showDescription ? acquiredItems[focusedIndex] : null;
        if (nameText != null)
        {
            nameText.text = focusedItem != null
                ? (string.IsNullOrEmpty(focusedItem.displayName) ? focusedItem.name : focusedItem.displayName)
                : string.Empty;
        }

        if (descriptionText != null)
        {
            descriptionText.text = focusedItem != null ? focusedItem.description : string.Empty;
        }

        PositionCursor(focusedIndex, hasFocus);
    }

    public void HideDescription()
    {
        if (descriptionPanel != null)
        {
            descriptionPanel.SetActive(false);
        }

        if (menuCursor != null)
        {
            menuCursor.enabled = false;
        }
    }

public bool TryMoveFocus(ref int focusedIndex, UIListNavigator navigator)
    {
        if (navigator == null || acquiredItems.Count <= 0)
        {
            return false;
        }

        int previous = Mathf.Clamp(focusedIndex, 0, acquiredItems.Count - 1);
        navigator.SetIndex(previous);

        if (navigator.TickHorizontal(acquiredItems.Count))
        {
            focusedIndex = navigator.Index;
            return focusedIndex != previous;
        }

        int column = previous % SlotsPerRow;
        int row = previous / SlotsPerRow;
        int rowCount = Mathf.Max(1, (acquiredItems.Count + SlotsPerRow - 1) / SlotsPerRow);
        navigator.SetIndex(row);

        if (!navigator.TickVertical(rowCount))
        {
            return false;
        }

        int nextRow = navigator.Index;
        int next = nextRow * SlotsPerRow + column;
        if (next >= acquiredItems.Count)
        {
            int rowStart = nextRow * SlotsPerRow;
            next = Mathf.Min(acquiredItems.Count - 1, rowStart + column);
            if (next < rowStart)
            {
                next = acquiredItems.Count - 1;
            }
        }

        focusedIndex = next;
        navigator.SetIndex(focusedIndex);
        return focusedIndex != previous;
    }

    private void RebuildAcquiredList()
    {
        acquiredItems.Clear();
        if (keyItemCatalog == null)
        {
            return;
        }

        List<KeyItemDefinition> ordered = keyItemCatalog.GetAcquiredInCatalogOrder(PlayerStats.KeyItems);
        acquiredItems.AddRange(ordered);
    }

    private void EnsureSlots(int needed)
    {
        if (slotContainer == null || slotPrefab == null)
        {
            return;
        }

        int target = Mathf.Clamp(needed, 0, MaxSlots);
        while (slots.Count < target)
        {
            EquipmentSlotView slot = Instantiate(slotPrefab, slotContainer);
            slots.Add(slot);
        }
    }

    private void PositionCursor(int focusedIndex, bool showCursor)
    {
        if (menuCursor == null)
        {
            return;
        }

        bool visible = showCursor
            && focusedIndex >= 0
            && focusedIndex < slots.Count
            && focusedIndex < acquiredItems.Count
            && slots[focusedIndex] != null
            && slots[focusedIndex].gameObject.activeInHierarchy;

        menuCursor.enabled = visible;
        if (!visible)
        {
            return;
        }

        RebuildLayout();
        UIMenuCursor.PositionLeftOf(
            menuCursor,
            slots[focusedIndex].RectTransform,
            cursorOffsetFromOptionLeft,
            cursorSize);
    }

    private void RebuildLayout()
    {
        Canvas.ForceUpdateCanvases();

        if (panelRect != null && panelRect.gameObject.activeInHierarchy)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(panelRect);
        }

        if (slotContainer is RectTransform slotRect && slotRect.gameObject.activeInHierarchy)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(slotRect);
        }
    }

    private void PositionDescriptionPanel()
    {
        if (panelRect == null || descriptionPanelRect == null)
        {
            return;
        }

        descriptionPanelRect.anchorMin = panelRect.anchorMin;
        descriptionPanelRect.anchorMax = panelRect.anchorMax;
        descriptionPanelRect.pivot = panelRect.pivot;

        Vector2 size = descriptionPanelRect.sizeDelta;
        size.x = panelRect.sizeDelta.x;
        descriptionPanelRect.sizeDelta = size;

        float underneathY = panelRect.anchoredPosition.y - panelRect.rect.height - descriptionSpacing;
        descriptionPanelRect.anchoredPosition = new Vector2(panelRect.anchoredPosition.x, underneathY);
    }
}
