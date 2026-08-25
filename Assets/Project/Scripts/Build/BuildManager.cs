using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Xử lý việc chọn loại tháp ở shop rồi bấm lên đế để xây.
///
/// Lưu ý: project bật Active Input Handling = "Input System Package (New)",
/// nên KHÔNG dùng được UnityEngine.Input kiểu cũ — phải đọc chuột qua
/// <see cref="Mouse.current"/>, nếu không sẽ ném lỗi ngay lúc chạy.
/// </summary>
public class BuildManager : MonoBehaviour
{
    private const float DemolishRefundRate = 0.2f;

    public static BuildManager Instance { get; private set; }

    [Header("Tham chiếu")]
    [Tooltip("Prefab tháp dùng chung cho cả 3 loại. Sprite và chỉ số lấy từ TowerStats.")]
    [SerializeField] private GameObject towerPrefab;

    [SerializeField] private Camera gameCamera;

    [Header("Phá tháp")]
    [Tooltip("Icon cho nút xẻng bật chế độ phá tháp.")]
    [SerializeField] private Sprite demolishIcon;

    /// <summary>Loại tháp đang chọn mua. null = không đang mua gì.</summary>
    public TowerStats SelectedTower { get; private set; }
    public bool IsDemolitionMode { get; private set; }

    public event Action<TowerStats> OnSelectionChanged;

    private TowerSlot hoveredSlot;
    private Image demolishButtonBackground;

    private static readonly Color DemolishButtonNormalColor =
        new Color(0.16f, 0.11f, 0.07f, 0.93f);

    private static readonly Color DemolishButtonActiveColor =
        new Color(0.65f, 0.16f, 0.12f, 0.95f);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (gameCamera == null)
        {
            gameCamera = Camera.main;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Start()
    {
        CreateDemolishButton();
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
        {
            ClearHover();
            return;
        }

        if (Mouse.current == null)
            return;

        // Bấm nút trong shop thì không được coi là bấm xuống map.
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            ClearHover();
            return;
        }

        UpdateHover();

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            HandleLeftClick();
        }

        // Chuột phải = bỏ chọn, khỏi phải bấm lại đúng nút đang sáng.
        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            CancelCurrentMode();
        }
    }

    // ───────────────────────────── Chọn tháp ─────────────────────────────

    /// <summary>Nút trong shop gọi hàm này. Bấm lại đúng nút đang chọn thì bỏ chọn.</summary>
    public void SelectTower(TowerStats stats)
    {
        IsDemolitionMode = false;
        SelectedTower = SelectedTower == stats ? null : stats;

        if (SelectedTower == null)
        {
            ClearHover();
        }

        OnSelectionChanged?.Invoke(SelectedTower);
        RefreshDemolishButton();
    }

    /// <summary>Bật/tắt chế độ phá. Nút xẻng trên HUD gọi hàm này.</summary>
    public void ToggleDemolitionMode()
    {
        IsDemolitionMode = !IsDemolitionMode;

        if (IsDemolitionMode && SelectedTower != null)
        {
            SelectedTower = null;
            OnSelectionChanged?.Invoke(null);
        }

        ClearHover();
        RefreshDemolishButton();
    }

    private void CancelCurrentMode()
    {
        bool wasSelectingTower = SelectedTower != null;

        SelectedTower = null;
        IsDemolitionMode = false;
        ClearHover();

        if (wasSelectingTower)
        {
            OnSelectionChanged?.Invoke(null);
        }

        RefreshDemolishButton();
    }

    // ───────────────────────────── Chuột ─────────────────────────────

    private Vector3 GetMouseWorldPosition()
    {
        Vector2 screenPosition = Mouse.current.position.ReadValue();
        Vector3 world = gameCamera.ScreenToWorldPoint(screenPosition);
        world.z = 0f;
        return world;
    }

    private TowerSlot FindSlotUnderMouse()
    {
        Vector3 mouseWorld = GetMouseWorldPosition();

        TowerSlot nearest = null;
        float nearestDistance = float.MaxValue;

        var slots = TowerSlot.AllSlots;

        for (int i = 0; i < slots.Count; i++)
        {
            TowerSlot slot = slots[i];

            if (slot == null)
                continue;

            float distance = Vector2.Distance(mouseWorld, slot.transform.position);

            if (distance <= slot.ClickRadius && distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = slot;
            }
        }

        return nearest;
    }

    private void UpdateHover()
    {
        TowerSlot slot = (SelectedTower != null || IsDemolitionMode)
            ? FindSlotUnderMouse()
            : null;

        if (slot == hoveredSlot)
            return;

        if (hoveredSlot != null)
        {
            SetSlotHighlight(hoveredSlot, false);
        }

        hoveredSlot = slot;

        if (hoveredSlot != null)
        {
            SetSlotHighlight(hoveredSlot, true);
        }
    }

    private void ClearHover()
    {
        if (hoveredSlot != null)
        {
            SetSlotHighlight(hoveredSlot, false);
            hoveredSlot = null;
        }
    }

    private void SetSlotHighlight(TowerSlot slot, bool active)
    {
        if (IsDemolitionMode)
        {
            slot.SetDemolitionHighlight(active);
            return;
        }

        bool canAfford = SelectedTower != null
                         && GameManager.Instance != null
                         && GameManager.Instance.CanAfford(SelectedTower.cost);

        slot.SetHighlight(active, canAfford);
    }

    private void HandleLeftClick()
    {
        TowerSlot slot = FindSlotUnderMouse();

        if (slot == null)
            return;

        if (IsDemolitionMode)
        {
            TryDemolish(slot);
            return;
        }

        if (SelectedTower == null)
            return;

        TryBuild(slot);
    }

    // ───────────────────────────── Xây ─────────────────────────────

    public bool TryBuild(TowerSlot slot)
    {
        if (slot == null || SelectedTower == null)
            return false;

        if (!slot.IsEmpty)
        {
            AudioManager.Instance?.PlayError();
            return false;
        }

        if (towerPrefab == null)
        {
            Debug.LogError("[BuildManager] Chưa gán Tower Prefab.", this);
            return false;
        }

        if (GameManager.Instance == null || !GameManager.Instance.SpendCoins(SelectedTower.cost))
        {
            AudioManager.Instance?.PlayError();
            return false;
        }

        GameObject towerObject = Instantiate(towerPrefab, slot.transform.position, Quaternion.identity);
        towerObject.name = $"Tower_{SelectedTower.displayName}";

        Tower tower = towerObject.GetComponent<Tower>();

        if (tower == null)
        {
            Debug.LogError("[BuildManager] Tower Prefab thiếu component Tower.", towerPrefab);
            Destroy(towerObject);
            return false;
        }

        tower.Initialize(SelectedTower);
        slot.SetBuiltTower(tower);

        AudioManager.Instance?.PlayBuild();

        // Xây xong thì bỏ chọn, tránh bấm nhầm phát nữa mất tiền oan.
        SelectTower(null);

        return true;
    }

    // ───────────────────────────── Phá tháp ─────────────────────────────

    public bool TryDemolish(TowerSlot slot)
    {
        if (slot == null || slot.IsEmpty)
        {
            AudioManager.Instance?.PlayError();
            return false;
        }

        Tower tower = slot.BuiltTower;
        TowerStats towerStats = tower != null ? tower.Stats : null;

        int refund = towerStats != null
            ? Mathf.FloorToInt(towerStats.cost * DemolishRefundRate)
            : 0;

        slot.ClearBuiltTower();

        if (tower != null)
        {
            Destroy(tower.gameObject);
        }

        if (refund > 0)
        {
            GameManager.Instance?.AddCoins(refund);
        }

        CancelCurrentMode();
        return true;
    }

    private void CreateDemolishButton()
    {
        TowerShopButton shopButton = FindFirstObjectByType<TowerShopButton>();
        Transform shopContainer = shopButton != null
            ? shopButton.transform.parent
            : null;
        Canvas canvas = FindFirstObjectByType<Canvas>();

        if ((shopContainer == null && canvas == null) || demolishIcon == null)
            return;

        GameObject buttonObject = new GameObject(
            "DemolishButton",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button)
        );

        buttonObject.transform.SetParent(
            shopContainer != null ? shopContainer : canvas.transform,
            false
        );

        RectTransform rect = buttonObject.GetComponent<RectTransform>();

        if (shopContainer != null)
        {
            // Là một ô thứ tư, đặt ngay sau Pháo trong thanh mua tháp.
            rect.sizeDelta = new Vector2(220f, 150f);

            LayoutElement layout = buttonObject.AddComponent<LayoutElement>();
            layout.preferredWidth = 220f;
            layout.preferredHeight = 150f;
        }
        else
        {
            // Fallback cho scene chưa có shop.
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-28f, -28f);
            rect.sizeDelta = new Vector2(84f, 84f);
        }

        demolishButtonBackground = buttonObject.GetComponent<Image>();
        demolishButtonBackground.color = DemolishButtonNormalColor;

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = demolishButtonBackground;
        button.onClick.AddListener(ToggleDemolitionMode);

        GameObject iconObject = new GameObject(
            "Icon",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );
        iconObject.transform.SetParent(buttonObject.transform, false);

        RectTransform iconRect = iconObject.GetComponent<RectTransform>();

        if (shopContainer != null)
        {
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = new Vector2(0f, 22f);
            iconRect.sizeDelta = new Vector2(80f, 80f);
        }
        else
        {
            iconRect.anchorMin = Vector2.zero;
            iconRect.anchorMax = Vector2.one;
            iconRect.offsetMin = new Vector2(8f, 8f);
            iconRect.offsetMax = new Vector2(-8f, -8f);
        }

        Image iconImage = iconObject.GetComponent<Image>();
        iconImage.sprite = demolishIcon;
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;

        if (shopContainer != null)
        {
            CreateDemolishButtonLabel(buttonObject.transform);
        }
    }

    private static void CreateDemolishButtonLabel(Transform parent)
    {
        GameObject labelObject = new GameObject(
            "Label",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Text)
        );
        labelObject.transform.SetParent(parent, false);

        RectTransform rect = labelObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 12f);
        rect.sizeDelta = new Vector2(-12f, 42f);

        Text label = labelObject.GetComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 20;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = new Color(1f, 0.83f, 0.36f);
        label.text = "Phá tháp\nHoàn 20%";
        label.raycastTarget = false;
    }

    private void RefreshDemolishButton()
    {
        if (demolishButtonBackground != null)
        {
            demolishButtonBackground.color = IsDemolitionMode
                ? DemolishButtonActiveColor
                : DemolishButtonNormalColor;
        }
    }
}
