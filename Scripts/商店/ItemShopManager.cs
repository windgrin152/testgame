using UnityEngine;
using UnityEngine.UI;
using System;
using TMPro;

/// <summary>
/// 道具商店管理器 - 自动展示道具数据库中的道具
/// 支持批量购买、叠加、自动添加到背包
/// </summary>
public class ItemShopManager : MonoBehaviour
{
    public static ItemShopManager instance;

    [Header("道具数据库")]
    public ItemDatabase itemDatabase;

    [Header("商店配置")]
    public GameObject shopPanel;           // 道具商店面板
    public GameObject equipmentPanel;      // 装备商店面板
    public Button closeButton;             // 道具商店关闭按钮
    public Button equipCloseButton;        // 装备商店关闭按钮
    public Transform contentRoot;           // 格子容器（ScrollView的Content）
    public GameObject shopSlotPrefab;      // 商店格子预制体

    [Header("对话框配置")]
    public GameObject confirmDialog;       // 购买确认对话框
    public Image dialogIcon;
    public TMP_Text dialogNameText;
    public TMP_Text dialogPriceText;
    public TMP_InputField dialogCountInput;
    public TMP_Text dialogTotalPriceText;
    public Button confirmButton;
    public Button cancelButton;
    public TMP_Text dialogErrorText;

    [Header("金币显示")]
    public TMP_Text goldText;

    [Header("自动生成设置")]
    public bool autoGenerateOnStart = true;

    [Header("生成的格子（运行时）")]
    public ShopSlotUI[] shopSlots;

    private ItemData pendingItem;          // 待购买道具
    private int pendingCount = 1;           // 待购买数量

    void Awake()
    {
        instance = this;
        HideConfirmDialog();
    }

    void Start()
    {
        RegisterButtons();
        if (autoGenerateOnStart && itemDatabase != null)
        {
            GenerateShopSlots();
        }
        UpdateGoldDisplay();
    }

    // ==================== 按钮注册 ====================

    /// <summary>
    /// 注册对话框按钮事件
    /// </summary>
    void RegisterButtons()
    {
        // 道具商店关闭按钮
        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(CloseShop);
        }

        // 装备商店关闭按钮
        if (equipCloseButton != null)
        {
            equipCloseButton.onClick.RemoveAllListeners();
            equipCloseButton.onClick.AddListener(CloseShop);
        }

        if (confirmButton != null)
        {
            confirmButton.onClick.RemoveAllListeners();
            confirmButton.onClick.AddListener(OnConfirmPurchase);
        }

        if (cancelButton != null)
        {
            cancelButton.onClick.RemoveAllListeners();
            cancelButton.onClick.AddListener(OnCancelPurchase);
        }

        if (dialogCountInput != null)
        {
            dialogCountInput.onValueChanged.RemoveAllListeners();
            dialogCountInput.onValueChanged.AddListener(_ => OnCountChanged());
        }
    }

    // ==================== 自动生成商店格子 ====================

    /// <summary>
    /// 根据道具数据库自动生成商店格子
    /// </summary>
    public void GenerateShopSlots()
    {
        if (itemDatabase == null || itemDatabase.allItems == null)
        {
            Debug.LogWarning("[ItemShopManager] 道具数据库为空");
            return;
        }

        // 获取消耗品种类的道具
        var consumables = GetConsumableItems();
        if (consumables.Count == 0)
        {
            Debug.Log("[ItemShopManager] 没有找到可出售的消耗品");
            return;
        }

        // 创建对应数量的格子
        shopSlots = new ShopSlotUI[consumables.Count];

        for (int i = 0; i < consumables.Count; i++)
        {
            CreateShopSlot(consumables[i], i);
        }

        Debug.Log($"[ItemShopManager] 生成了 {shopSlots.Length} 个商店格子");
    }

    /// <summary>
    /// 获取所有可出售的消耗品
    /// </summary>
    System.Collections.Generic.List<ItemData> GetConsumableItems()
    {
        var list = new System.Collections.Generic.List<ItemData>();
        foreach (var item in itemDatabase.allItems)
        {
            if (item != null && item.type == ItemType.Consumable)
            {
                list.Add(item);
            }
        }
        return list;
    }

    /// <summary>
    /// 创建单个商店格子
    /// </summary>
    void CreateShopSlot(ItemData item, int index)
    {
        if (shopSlotPrefab == null || contentRoot == null)
        {
            Debug.LogWarning("[ItemShopManager] 商店格子预制体或容器未设置");
            return;
        }

        GameObject slotObj = Instantiate(shopSlotPrefab, contentRoot);
        ShopSlotUI slotUI = slotObj.GetComponent<ShopSlotUI>();

        if (slotUI == null)
        {
            Debug.LogWarning("[ItemShopManager] 预制体缺少 ShopSlotUI 组件");
            return;
        }

        slotUI.Setup(item, index);
        shopSlots[index] = slotUI;

        Debug.Log($"[ItemShopManager] 创建格子: {item.itemName}");
    }

    /// <summary>
    /// 刷新单个格子显示
    /// </summary>
    public void RefreshSlot(ShopSlotUI slot)
    {
        if (slot == null || slot.itemData == null) return;

        if (slot.iconImage != null)
        {
            slot.iconImage.sprite = slot.itemData.icon;
            slot.iconImage.enabled = slot.itemData.icon != null;
        }

        if (slot.priceText != null)
        {
            slot.priceText.text = $"{slot.itemData.price}";
        }

        if (slot.nameText != null)
        {
            slot.nameText.text = slot.itemData.itemName;
        }

        if (slot.countText != null)
        {
            int ownedCount = GetOwnedCount(slot.itemData.id);
            slot.UpdateOwnedCount(ownedCount);
        }
    }

    /// <summary>
    /// 获取背包中某道具的拥有数量
    /// </summary>
    int GetOwnedCount(string itemId)
    {
        if (BackpackManager.instance == null)
        {
            Debug.LogWarning("[ItemShopManager.GetOwnedCount] BackpackManager.instance 为空");
            return 0;
        }

        var owned = BackpackManager.instance.ownedItems;
        Debug.Log($"[ItemShopManager.GetOwnedCount] itemId={itemId}, ownedItems.Count={owned.Count}");

        for (int i = 0; i < owned.Count; i++)
        {
            Debug.Log($"  - [{i}] id={owned[i].id}, name={owned[i].itemName}, count={owned[i].count}");
            if (owned[i].id == itemId)
            {
                Debug.Log($"  - 匹配成功，返回 count={owned[i].count}");
                return owned[i].count;
            }
        }
        Debug.Log($"  - 未找到匹配的道具，返回 0");
        return 0;
    }

    /// <summary>
    /// 刷新所有格子
    /// </summary>
    public void RefreshAllSlots()
    {
        Debug.Log($"[ItemShopManager.RefreshAllSlots] 开始刷新, shopSlots = {(shopSlots == null ? "NULL" : shopSlots.Length.ToString())}");

        if (shopSlots == null)
        {
            Debug.LogWarning("[ItemShopManager.RefreshAllSlots] shopSlots 为 NULL!");
            return;
        }

        for (int i = 0; i < shopSlots.Length; i++)
        {
            Debug.Log($"  - 刷新格子[{i}]: {shopSlots[i]?.itemData?.itemName ?? "NULL"}");
            RefreshSlot(shopSlots[i]);
        }
        UpdateGoldDisplay();
    }

    // ==================== 商店交互 ====================

    /// <summary>
    /// 点击商店格子 - 由 ShopSlotUI 调用
    /// </summary>
    public void OnSlotClick(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= shopSlots.Length) return;

        var slot = shopSlots[slotIndex];
        if (slot == null || slot.itemData == null) return;

        pendingItem = slot.itemData;
        pendingCount = 1;

        ShowConfirmDialog();
    }

    /// <summary>
    /// 显示购买确认对话框
    /// </summary>
    void ShowConfirmDialog()
    {
        if (confirmDialog == null) return;

        if (dialogIcon != null)
        {
            dialogIcon.sprite = pendingItem.icon;
        }

        if (dialogNameText != null)
        {
            dialogNameText.text = pendingItem.itemName;
        }

        if (dialogPriceText != null)
        {
            dialogPriceText.text = $"单价: {pendingItem.price} 金币";
        }

        if (dialogCountInput != null)
        {
            dialogCountInput.text = "1";
            pendingCount = 1;
        }

        UpdateTotalPrice();
        HideError();

        confirmDialog.SetActive(true);
    }

    /// <summary>
    /// 隐藏购买确认对话框
    /// </summary>
    public void HideConfirmDialog()
    {
        if (confirmDialog != null)
        {
            confirmDialog.SetActive(false);
        }
        pendingItem = null;
        pendingCount = 1;
    }

    /// <summary>
    /// 更新总价格显示
    /// </summary>
    public void OnCountChanged()
    {
        if (dialogCountInput == null) return;

        if (int.TryParse(dialogCountInput.text, out int count))
        {
            pendingCount = Mathf.Max(1, count);
        }
        else
        {
            pendingCount = 1;
        }

        UpdateTotalPrice();
    }

    /// <summary>
    /// 更新总价格文本
    /// </summary>
    void UpdateTotalPrice()
    {
        if (dialogTotalPriceText != null && pendingItem != null)
        {
            int total = pendingItem.price * pendingCount;
            dialogTotalPriceText.text = $"总价: {total} 金币";

            // 检查金币是否足够
            bool canAfford = AssetManager.instance != null && AssetManager.instance.HasEnoughGold(total);
            dialogTotalPriceText.color = canAfford ? Color.white : Color.red;

            if (confirmButton != null)
            {
                confirmButton.interactable = canAfford;
            }
        }
    }

    /// <summary>
    /// 显示错误信息
    /// </summary>
    void ShowError(string message)
    {
        if (dialogErrorText != null)
        {
            dialogErrorText.text = message;
            dialogErrorText.gameObject.SetActive(true);
        }
    }

    /// <summary>
    /// 隐藏错误信息
    /// </summary>
    void HideError()
    {
        if (dialogErrorText != null)
        {
            dialogErrorText.gameObject.SetActive(false);
        }
    }

    // ==================== 购买逻辑 ====================

    /// <summary>
    /// 点击确认购买按钮
    /// </summary>
    public void OnConfirmPurchase()
    {
        Debug.Log($"[ItemShopManager.OnConfirmPurchase] 开始购买...");
        Debug.Log($"  - pendingItem = {pendingItem?.itemName ?? "NULL"}");
        Debug.Log($"  - pendingCount = {pendingCount}");
        Debug.Log($"  - AssetManager.instance = {AssetManager.instance}");

        if (pendingItem == null)
        {
            Debug.LogWarning("[ItemShopManager.OnConfirmPurchase] pendingItem 为空，直接返回");
            return;
        }

        int totalPrice = pendingItem.price * pendingCount;
        Debug.Log($"  - totalPrice = {totalPrice}");
        Debug.Log($"  - 当前金币 = {AssetManager.instance?.gold ?? -1}");

        // 扣除金币
        if (!AssetManager.instance.SpendGold(totalPrice))
        {
            Debug.LogWarning("[ItemShopManager.OnConfirmPurchase] 金币不足，购买失败");
            ShowError("金币不足！");
            return;
        }

        Debug.Log($"[ItemShopManager.OnConfirmPurchase] 金币扣除成功，开始添加到背包...");
        BackpackManager.instance.AcquireItem(pendingItem, pendingCount);
        Debug.Log($"[ItemShopManager.OnConfirmPurchase] 购买成功: {pendingItem.itemName} x{pendingCount}");

        // 关闭对话框并刷新显示
        HideConfirmDialog();
        Debug.Log("[ItemShopManager.OnConfirmPurchase] 刷新商店格子...");
        RefreshAllSlots();
        Debug.Log("[ItemShopManager.OnConfirmPurchase] 完成");
    }

    /// <summary>
    /// 取消购买
    /// </summary>
    public void OnCancelPurchase()
    {
        HideConfirmDialog();
    }

    /// <summary>
    /// 更新金币显示
    /// </summary>
    void UpdateGoldDisplay()
    {
        if (goldText != null)
        {
            int currentGold = AssetManager.instance != null ? AssetManager.instance.GetGold() : 0;
            goldText.text = $"金币: {currentGold}";
        }
    }

    /// <summary>
    /// 打开商店面板
    /// </summary>
    public void OpenShop()
    {
        OpenShop(ShopType.ItemShop);
    }

    /// <summary>
    /// 根据类型打开商店面板
    /// </summary>
    public void OpenShop(ShopType type)
    {
        // 先关闭所有面板
        if (shopPanel != null) shopPanel.SetActive(false);
        if (equipmentPanel != null) equipmentPanel.SetActive(false);

        // 根据类型打开对应面板
        switch (type)
        {
            case ShopType.ItemShop:
                if (shopPanel != null) shopPanel.SetActive(true);
                RefreshAllSlots();
                break;
            case ShopType.EquipmentShop:
                if (equipmentPanel != null) equipmentPanel.SetActive(true);
                if (ShopManager.instance != null) ShopManager.instance.RefreshAllSlots();
                break;
        }
    }

    /// <summary>
    /// 关闭商店面板
    /// </summary>
    public void CloseShop()
    {
        if (shopPanel != null) shopPanel.SetActive(false);
        if (equipmentPanel != null) equipmentPanel.SetActive(false);
    }
}
