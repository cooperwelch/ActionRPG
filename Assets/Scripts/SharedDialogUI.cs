using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SharedDialogUI : MonoBehaviour
{
    public static SharedDialogUI Instance { get; private set; }

    public static bool IsOpen => Instance != null && Instance.isOpen;

    [SerializeField] private GameObject confirmPanel;
    [SerializeField] private TMP_Text confirmText;
    [SerializeField] private List<MainMenuOptionRow> confirmOptions = new List<MainMenuOptionRow>();
    [SerializeField] private Image confirmCursor;
    [SerializeField] private GameObject messagePanel;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private float cursorOffsetFromOptionLeft = 6f;

    private UIListNavigator navigator;
    private int confirmIndex;
    private bool confirmOpen;
    private bool messageOpen;
    private bool managePlayerFreeze;
    private Action<bool> confirmCallback;
    private Action messageCallback;
    private Vector2 cursorSize = new Vector2(8f, 8f);
    private int openedFrame = -1;

    private bool isOpen => confirmOpen || messageOpen;

    private bool IgnoreOpenFrameInput => Time.frameCount <= openedFrame;

    private void Awake()
    {
        Instance = this;
        navigator = new UIListNavigator(this);

        if (confirmCursor != null && confirmCursor.rectTransform.sizeDelta.x > 0f)
        {
            cursorSize = confirmCursor.rectTransform.sizeDelta;
        }

        CloseImmediate();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }

        GameplayUI.IsConfirmDialogOpen = false;
    }

    private void Update()
    {
        if (messageOpen)
        {
            HandleMessageDialog();
            return;
        }

        if (confirmOpen)
        {
            HandleConfirmDialog();
        }
    }

    public void ShowConfirm(string message, Action<bool> onComplete, bool managePlayerFreeze = true)
    {
        CloseImmediate();

        this.managePlayerFreeze = managePlayerFreeze;
        confirmCallback = onComplete;
        messageCallback = null;
        confirmOpen = true;
        confirmIndex = 0;
        navigator.Prepare(0);

        if (confirmText != null)
        {
            confirmText.text = message;
        }

        if (confirmPanel != null)
        {
            confirmPanel.SetActive(true);
        }

        if (messagePanel != null)
        {
            messagePanel.SetActive(false);
        }

        GameplayUI.IsConfirmDialogOpen = true;
        openedFrame = Time.frameCount;
        if (managePlayerFreeze)
        {
            GameplayUI.FreezePlayer();
        }

        RefreshConfirm();
    }

    public void ShowMessage(string message, Action onComplete = null, bool managePlayerFreeze = true)
    {
        CloseImmediate();

        this.managePlayerFreeze = managePlayerFreeze;
        messageCallback = onComplete;
        confirmCallback = null;
        messageOpen = true;

        if (messageText != null)
        {
            messageText.text = message;
        }

        if (messagePanel != null)
        {
            messagePanel.SetActive(true);
        }

        if (confirmPanel != null)
        {
            confirmPanel.SetActive(false);
        }

        GameplayUI.IsConfirmDialogOpen = true;
        openedFrame = Time.frameCount;
        if (managePlayerFreeze)
        {
            GameplayUI.FreezePlayer();
        }
    }

    public void Close()
    {
        bool shouldUnfreeze = managePlayerFreeze && isOpen;
        CloseImmediate();
        if (shouldUnfreeze)
        {
            GameplayUI.UnfreezePlayer();
        }
    }

    private void HandleConfirmDialog()
    {
        if (IgnoreOpenFrameInput)
        {
            return;
        }

        if (GameplayUI.CancelPressed())
        {
            CompleteConfirm(false);
            return;
        }

        if (navigator.TickVertical(confirmOptions.Count) || navigator.TickHorizontal(confirmOptions.Count))
        {
            confirmIndex = navigator.Index;
            RefreshConfirm();
        }

        if (!GameplayUI.ConfirmPressed())
        {
            return;
        }

        CompleteConfirm(confirmIndex == 0);
    }

    private void HandleMessageDialog()
    {
        if (IgnoreOpenFrameInput)
        {
            return;
        }

        if (GameplayUI.ConfirmPressed())
        {
            CompleteMessage();
        }
    }

    private void CompleteConfirm(bool confirmed)
    {
        Action<bool> callback = confirmCallback;
        bool shouldUnfreeze = managePlayerFreeze;

        confirmCallback = null;
        confirmOpen = false;
        if (confirmPanel != null)
        {
            confirmPanel.SetActive(false);
        }

        GameplayUI.IsConfirmDialogOpen = messageOpen;
        GameplayUI.NotifyClosed();
        callback?.Invoke(confirmed);

        if (shouldUnfreeze && !isOpen)
        {
            GameplayUI.UnfreezePlayer();
        }
    }

    private void CompleteMessage()
    {
        Action callback = messageCallback;
        bool shouldUnfreeze = managePlayerFreeze;

        messageCallback = null;
        messageOpen = false;
        if (messagePanel != null)
        {
            messagePanel.SetActive(false);
        }

        GameplayUI.IsConfirmDialogOpen = confirmOpen;
        GameplayUI.NotifyClosed();
        callback?.Invoke();

        if (shouldUnfreeze && !isOpen)
        {
            GameplayUI.UnfreezePlayer();
        }
    }

    private void CloseImmediate()
    {
        bool wasOpen = isOpen;
        confirmOpen = false;
        messageOpen = false;
        confirmCallback = null;
        messageCallback = null;
        openedFrame = -1;

        if (confirmPanel != null)
        {
            confirmPanel.SetActive(false);
        }

        if (messagePanel != null)
        {
            messagePanel.SetActive(false);
        }

        GameplayUI.IsConfirmDialogOpen = false;
        if (wasOpen)
        {
            GameplayUI.NotifyClosed();
        }
    }

    private void RefreshConfirm()
    {
        for (int i = 0; i < confirmOptions.Count; i++)
        {
            if (confirmOptions[i] != null)
            {
                confirmOptions[i].Refresh(i == confirmIndex, false);
            }
        }

        RebuildConfirmLayout();
        PositionConfirmCursor();
    }

    private void RebuildConfirmLayout()
    {
        if (confirmOptions.Count == 0 || confirmOptions[0] == null)
        {
            return;
        }

        for (int i = 0; i < confirmOptions.Count; i++)
        {
            if (confirmOptions[i] == null)
            {
                continue;
            }

            RectTransform labelRect = confirmOptions[i].LabelRectTransform;
            if (labelRect != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(labelRect);
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(confirmOptions[i].RectTransform);
        }

        RectTransform optionsRoot = confirmOptions[0].RectTransform.parent as RectTransform;
        if (optionsRoot != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(optionsRoot);
        }
    }

    private void PositionConfirmCursor()
    {
        if (confirmCursor == null || confirmIndex < 0 || confirmIndex >= confirmOptions.Count)
        {
            return;
        }

        MainMenuOptionRow option = confirmOptions[confirmIndex];
        if (option == null)
        {
            return;
        }

        UIMenuCursor.PositionLeftOf(
            confirmCursor,
            option.LabelRectTransform,
            cursorOffsetFromOptionLeft,
            cursorSize
        );
    }
}
