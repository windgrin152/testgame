using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

/// <summary>
/// 背包管理器 - 整合背包数据、UI、快捷栏、装备
/// 负责：物品获取、装备、堆叠、UI显示、套装预览、数字键触发
/// </summary>
public class BackpackManager : MonoBehaviour
{
    public static BackpackManager instance;

    // ==================== 数据层 ====================

    [Header("道具数据库")]
    public ItemDatabase itemDatabase;

    [Header("已拥有道具列表")]
    [HideInInspector]
    public List<ItemData> ownedItems = new List<ItemData>();

    [Header("当前装备")]
    public ItemData equippedMelee;

    // ==================== UI层 - 面板 ====================

    [Header("背包面板")]
    public GameObject inventoryPanel;
    public Button closeButton;

    [Header("顶部Tab切换")]
    public Button itemTabButton;
    public Button suitTabButton;
    public Image itemTabHighlight;
    public Image suitTabHighlight;

    [Header("道具界面")]
    public GameObject itemPanel;
    public Transform itemListContent;
    public GameObject itemSlotPrefab;
    public Image detailIcon;
    public TextMeshProUGUI detailName;
    public TextMeshProUGUI detailDesc;

    [Header("套装界面")]
    public GameObject suitPanel;
    public Transform suitListContent;
    public GameObject suitSlotPrefab;
    public TextMeshProUGUI suitAttributeText;
    public Button equipSuitButton;

    [Header("悬浮提示面板")]
    public GameObject suitTooltipPanel;
    public TextMeshProUGUI suitTooltipName;
    public TextMeshProUGUI suitTooltipDesc;

    [Header("套装展示预制体")]
    [Tooltip("默认展示预制体（玩家未拥有任何套装时的兜底显示）")]
    public GameObject defaultPreviewPrefab;

    [Tooltip("展示预制体的生成父节点（运行时会实例化到此处）")]
    public Transform suitPreviewParent;

    // ==================== 运行时状态 ====================

    private bool _isOpen = false;
    private int _currentTab = 0;
    private ItemData _selectedItem;
    private SuitConfigData _selectedSuit;
    private SuitSlot _hoveredSuitSlot;
    private BagSlot[] _itemSlots;
    private GameObject _currentSuitPreview;

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        RegisterButtons();
        RecalcStats();
        CloseInventory();
    }

    void Update()
    {
        // Tab 键开关背包
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            ToggleInventory();
        }

        // 数字键 0-9 快捷触发背包格子（背包打开时）
        if (_isOpen)
        {
            for (int i = 0; i <= 9; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha0 + i) || Input.GetKeyDown(KeyCode.Keypad0 + i))
                {
                    OnSlotKeyPress(i);
                }
            }
        }

        // 数字键 1-9 快捷使用快捷栏道具（任意时候）
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
            QuickSlotManager.instance?.UseItem(0);
        if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
            QuickSlotManager.instance?.UseItem(1);
        if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))
            QuickSlotManager.instance?.UseItem(2);
        if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4))
            QuickSlotManager.instance?.UseItem(3);
        if (Input.GetKeyDown(KeyCode.Alpha5) || Input.GetKeyDown(KeyCode.Keypad5))
            QuickSlotManager.instance?.UseItem(4);
        if (Input.GetKeyDown(KeyCode.Alpha6) || Input.GetKeyDown(KeyCode.Keypad6))
            QuickSlotManager.instance?.UseItem(5);
        if (Input.GetKeyDown(KeyCode.Alpha7) || Input.GetKeyDown(KeyCode.Keypad7))
            QuickSlotManager.instance?.UseItem(6);
        if (Input.GetKeyDown(KeyCode.Alpha8) || Input.GetKeyDown(KeyCode.Keypad8))
            QuickSlotManager.instance?.UseItem(7);
        if (Input.GetKeyDown(KeyCode.Alpha9) || Input.GetKeyDown(KeyCode.Keypad9))
            QuickSlotManager.instance?.UseItem(8);
    }

    // ==================== 按钮注册 ====================

    void RegisterButtons()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(CloseInventory);
        }

        if (itemTabButton != null)
        {
            itemTabButton.onClick.RemoveAllListeners();
            itemTabButton.onClick.AddListener(() => SwitchTab(0));
        }

        if (suitTabButton != null)
        {
            suitTabButton.onClick.RemoveAllListeners();
            suitTabButton.onClick.AddListener(() => SwitchTab(1));
        }

        if (equipSuitButton != null)
        {
            equipSuitButton.onClick.RemoveAllListeners();
            equipSuitButton.onClick.AddListener(OnEquipSuitClick);
        }

        // 注册套装列表区域的悬浮事件
        if (suitListContent != null)
        {
            EventTrigger trigger = suitListContent.GetComponent<EventTrigger>();
            if (trigger == null) trigger = suitListContent.gameObject.AddComponent<EventTrigger>();

            trigger.triggers.Clear();

            EventTrigger.Entry enterEntry = new EventTrigger.Entry();
            enterEntry.eventID = EventTriggerType.PointerEnter;
            enterEntry.callback.AddListener((data) => { });
            trigger.triggers.Add(enterEntry);

            EventTrigger.Entry exitEntry = new EventTrigger.Entry();
            exitEntry.eventID = EventTriggerType.PointerExit;
            exitEntry.callback.AddListener((data) => OnSuitListHoverExit());
            trigger.triggers.Add(exitEntry);
        }
    }

    // ==================== 背包开关 ====================

    public void OpenInventory()
    {
        if (_isOpen) return;
        _isOpen = true;
        inventoryPanel?.SetActive(true);
        RefreshCurrentTab();
    }

    public void CloseInventory()
    {
        if (!_isOpen) return;
        _isOpen = false;
        inventoryPanel?.SetActive(false);
    }

    public void ToggleInventory()
    {
        if (_isOpen)
            CloseInventory();
        else
            OpenInventory();
    }

    // ==================== Tab切换 ====================

    void SwitchTab(int tabIndex)
    {
        _currentTab = tabIndex;
        if (tabIndex == 0)
            ShowItemTab();
        else
            ShowSuitTab();
    }

    void ShowItemTab()
    {
        itemPanel?.SetActive(true);
        suitPanel?.SetActive(false);

        if (itemTabHighlight != null) itemTabHighlight.gameObject.SetActive(true);
        if (suitTabHighlight != null) suitTabHighlight.gameObject.SetActive(false);

        RefreshItemList();
    }

    void ShowSuitTab()
    {
        itemPanel?.SetActive(false);
        suitPanel?.SetActive(true);

        if (itemTabHighlight != null) itemTabHighlight.gameObject.SetActive(false);
        if (suitTabHighlight != null) suitTabHighlight.gameObject.SetActive(true);

        RefreshSuitList();
    }

    void RefreshCurrentTab()
    {
        if (_currentTab == 0)
            ShowItemTab();
        else
            ShowSuitTab();
    }

    // ==================== 道具列表 ====================

    public void RefreshItemList()
    {
        Debug.Log($"[BackpackManager.RefreshItemList] 开始刷新, ownedItems.Count = {ownedItems.Count}, itemListContent = {itemListContent}");

        if (itemListContent == null)
        {
            Debug.LogWarning("[BackpackManager.RefreshItemList] itemListContent 为空，直接返回");
            return;
        }

        Debug.Log("[BackpackManager.RefreshItemList] 清除旧格子...");
        ClearItemSlots();

        Debug.Log($"[BackpackManager.RefreshItemList] 创建新格子，数量 = {ownedItems.Count}");
        _itemSlots = new BagSlot[ownedItems.Count];

        for (int i = 0; i < ownedItems.Count; i++)
        {
            ItemData item = ownedItems[i];
            Debug.Log($"  - 格子[{i}]: {item?.itemName ?? "NULL"}, icon = {item?.icon?.name ?? "NULL"}");
            GameObject go = Instantiate(itemSlotPrefab, itemListContent);
            Debug.Log($"  - 实例化 prefab 完成, go = {go.name}");
            BagSlot slot = go.GetComponent<BagSlot>();
            if (slot != null)
            {
                slot.Setup(item, i);
                _itemSlots[i] = slot;
                Debug.Log($"  - 格子[{i}] Setup 完成");
            }
            else
            {
                Debug.LogWarning($"  - 格子[{i}] 没有 BagSlot 组件!");
            }
        }

        // 默认选中第一个
        if (ownedItems.Count > 0)
        {
            Debug.Log("[BackpackManager.RefreshItemList] 选中第一个物品");
            SelectItem(ownedItems[0]);
        }
        else
        {
            Debug.Log("[BackpackManager.RefreshItemList] 没有物品，清空详情");
            ClearItemDetail();
        }

        Debug.Log("[BackpackManager.RefreshItemList] 完成");
    }

    void ClearItemSlots()
    {
        if (itemListContent == null) return;
        foreach (Transform child in itemListContent)
        {
            Destroy(child.gameObject);
        }
        _itemSlots = null;
    }

    public void SelectItem(ItemData item)
    {
        _selectedItem = item;
        ShowItemDetail(item);
    }

    void ShowItemDetail(ItemData item)
    {
        if (item == null)
        {
            ClearItemDetail();
            return;
        }

        if (detailIcon != null)
        {
            detailIcon.sprite = item.icon;
            detailIcon.enabled = item.icon != null;
        }

        if (detailName != null)
        {
            detailName.text = item.itemName;
        }

        if (detailDesc != null)
        {
            detailDesc.text = GenerateItemDesc(item);
        }
    }

    void ClearItemDetail()
    {
        _selectedItem = null;
        if (detailIcon != null) detailIcon.enabled = false;
        if (detailName != null) detailName.text = "";
        if (detailDesc != null) detailDesc.text = "";
    }

    string GenerateItemDesc(ItemData item)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();

        if (item.type == ItemType.Consumable)
        {
            if (item.healAmount > 0)
                sb.AppendLine($"恢复生命: +{item.healAmount}");
            if (item.manaRestoreAmount > 0)
                sb.AppendLine($"恢复魔法: +{item.manaRestoreAmount}");
        }
        else
        {
            if (item.extraHp != 0)
                sb.AppendLine($"生命加成: {(item.extraHp > 0 ? "+" : "")}{item.extraHp}");
            if (item.extraAtk != 0)
                sb.AppendLine($"攻击加成: {(item.extraAtk > 0 ? "+" : "")}{item.extraAtk}");
            if (item.extraMana != 0)
                sb.AppendLine($"魔法加成: {(item.extraMana > 0 ? "+" : "")}{item.extraMana}");
        }

        if (sb.Length == 0)
        {
            sb.Append("无属性加成");
        }

        return sb.ToString().TrimEnd();
    }

    // ==================== 数字键触发 ====================

    void OnSlotKeyPress(int index)
    {
        if (!_isOpen || _currentTab != 0) return;
        if (_itemSlots == null || index >= _itemSlots.Length) return;
        if (_itemSlots[index] == null) return;

        _itemSlots[index].TriggerRightClick();
    }

    // ==================== 套装界面 ====================

    public void RefreshSuitList()
    {
        if (suitListContent == null || SuitManager.instance == null) return;

        foreach (Transform child in suitListContent)
        {
            Destroy(child.gameObject);
        }

        var configs = SuitManager.instance.suitConfigs;
        if (configs == null) return;

        for (int i = 0; i < configs.Length; i++)
        {
            SuitConfigData suit = configs[i];
            GameObject go = Instantiate(suitSlotPrefab, suitListContent);
            SuitSlot slot = go.GetComponent<SuitSlot>();
            if (slot != null)
            {
                slot.Setup(suit, i);
            }
        }
    }

    public void SelectSuit(SuitConfigData suit)
    {
        _selectedSuit = suit;
        ShowSuitPreview(suit);
        UpdateEquipSuitButton();
    }

    void ShowSuitPreview(SuitConfigData suit)
    {
        if (suit == null) return;

        // 销毁旧的预览体
        if (_currentSuitPreview != null)
        {
            Destroy(_currentSuitPreview);
            _currentSuitPreview = null;
        }

        // 获取套装实装数据
        ItemData suitItemData = suit.suitItemData;
        GameObject prefabToSpawn = null;
        if (suitItemData != null)
        {
            prefabToSpawn = suitItemData.previewPrefab;
        }

        // 优先用套装自带的预制体，否则用默认预制体
        if (prefabToSpawn == null)
        {
            prefabToSpawn = defaultPreviewPrefab;
        }

        if (suitPreviewParent != null && prefabToSpawn != null)
        {
            _currentSuitPreview = Instantiate(prefabToSpawn, suitPreviewParent);
            _currentSuitPreview.SetActive(true);
        }

        UpdateSuitAttribute(suit);
    }

    public void UpdateSuitAttribute(SuitConfigData suit)
    {
        if (suitAttributeText == null || suit == null) return;

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine($"<size=120%>{suit.suitName}</size>");
        sb.AppendLine();

        ItemData suitItem = suit.suitItemData;
        if (suitItem != null)
        {
            int totalHp = suitItem.extraHp;
            int totalAtk = suitItem.extraAtk;
            int totalMana = suitItem.extraMana;

            // 从玩家基础属性获取总数值
            if (PlayerManager.instance != null)
            {
                totalHp = PlayerManager.instance.baseStats.health + suitItem.extraHp;
                totalAtk = PlayerManager.instance.baseStats.attack + suitItem.extraAtk;
                totalMana = PlayerManager.instance.baseStats.mana + suitItem.extraMana;
            }

            sb.AppendLine($"血量: {totalHp}");
            sb.AppendLine($"攻击: {totalAtk}");
            if (totalMana > 0)
                sb.AppendLine($"蓝量: {totalMana}");
        }

        suitAttributeText.text = sb.ToString().TrimEnd();
    }

    public void OnSuitSlotHoverEnter(SuitSlot slot)
    {
        _hoveredSuitSlot = slot;
        if (slot != null && slot.GetSuit() != null)
            UpdateSuitAttribute(slot.GetSuit());
    }

    public void OnSuitListHoverExit()
    {
        _hoveredSuitSlot = null;
        // 恢复显示当前选中套装的属性
        if (_selectedSuit != null)
            UpdateSuitAttribute(_selectedSuit);
    }

    public void ShowSuitTooltip(SuitConfigData suit)
    {
        if (suitTooltipPanel == null || suit == null) return;
        suitTooltipPanel.SetActive(true);

        if (suitTooltipName != null)
            suitTooltipName.text = suit.suitName;

        if (suitTooltipDesc != null)
        {
            var sb = new System.Text.StringBuilder();
            ItemData item = suit.suitItemData;
            if (item != null)
            {
                int totalHp = item.extraHp;
                int totalAtk = item.extraAtk;
                int totalMana = item.extraMana;

                // 从玩家基础属性获取总数值
                if (PlayerManager.instance != null)
                {
                    totalHp = PlayerManager.instance.baseStats.health + item.extraHp;
                    totalAtk = PlayerManager.instance.baseStats.attack + item.extraAtk;
                    totalMana = PlayerManager.instance.baseStats.mana + item.extraMana;
                }

                sb.AppendLine($"血量: {totalHp}");
                sb.AppendLine($"攻击: {totalAtk}");
                if (totalMana > 0)
                    sb.AppendLine($"蓝量: {totalMana}");
            }
            bool owned = SuitManager.instance.IsOwned(suit.suitId);
            bool equipped = SuitManager.instance.IsEquipped(suit.suitId);
            if (equipped)
                sb.AppendLine("<color=yellow>已装备</color>");
            else if (owned)
                sb.AppendLine("<color=green>已拥有</color>");
            else
                sb.AppendLine($"价格: {suit.price}");

            suitTooltipDesc.text = sb.ToString().TrimEnd();
        }
    }

    public void HideSuitTooltip()
    {
        if (suitTooltipPanel != null)
            suitTooltipPanel.SetActive(false);
    }

    void UpdateEquipSuitButton()
    {
        if (equipSuitButton == null) return;

        if (_selectedSuit == null)
        {
            equipSuitButton.gameObject.SetActive(false);
            return;
        }

        bool owned = SuitManager.instance.IsOwned(_selectedSuit.suitId);
        bool equipped = SuitManager.instance.IsEquipped(_selectedSuit.suitId);

        equipSuitButton.gameObject.SetActive(owned);

        var btnText = equipSuitButton.GetComponentInChildren<TextMeshProUGUI>();
        if (btnText != null)
        {
            btnText.text = equipped ? "已装备" : "穿上套装";
        }

        equipSuitButton.interactable = owned && !equipped;
    }

    void OnEquipSuitClick()
    {
        if (_selectedSuit == null) return;

        bool owned = SuitManager.instance.IsOwned(_selectedSuit.suitId);
        if (!owned) return;

        SuitManager.instance.EquipSuitById(_selectedSuit.suitId);
        UpdateEquipSuitButton();
        RefreshSuitList();
    }

    // ==================== 背包数据操作 ====================

    /// <summary>
    /// 获取道具（根据ID）
    /// </summary>
    public ItemData GetItemById(string id)
    {
        if (itemDatabase != null)
        {
            return itemDatabase.GetItemById(id);
        }
        return null;
    }

    /// <summary>
    /// 从已拥有列表中查找道具
    /// </summary>
    public ItemData GetOwnedItem(string id)
    {
        for (int i = 0; i < ownedItems.Count; i++)
        {
            if (ownedItems[i].id == id) return ownedItems[i];
        }
        return null;
    }

    /// <summary>
    /// 获取当前装备的道具
    /// </summary>
    public ItemData GetEquipped()
    {
        return equippedMelee;
    }

    /// <summary>
    /// 设置装备（根据ID自动匹配数据库原始定义）
    /// </summary>
    public void SetEquippedById(string id)
    {
        ItemData original = GetItemById(id);
        if (original == null)
        {
            Debug.LogWarning($"[BackpackManager.SetEquippedById] 未找到道具定义: {id}");
            return;
        }
        SetEquipped(original);
    }

    /// <summary>
    /// 设置装备
    /// </summary>
    public void SetEquipped(ItemData item)
    {
        equippedMelee = item;
        RecalcStats();
        UIManager.instance?.RefreshEquipUI();
    }

    /// <summary>
    /// 重新计算属性加成
    /// </summary>
    public void RecalcStats()
    {
        PlayerManager pm = PlayerManager.instance;
        if (pm != null)
        {
            pm.RefreshPlayerStats();
        }
    }

    /// <summary>
    /// 获取物品（核心方法）
    /// </summary>
    public void AcquireItem(ItemData itemDef)
    {
        AcquireItem(itemDef, 1);
    }

    /// <summary>
    /// 获取物品（指定数量）
    /// </summary>
    public void AcquireItem(ItemData itemDef, int count)
    {
        if (itemDef == null || count <= 0)
        {
            Debug.LogWarning($"[BackpackManager.AcquireItem] 参数无效: itemDef={(itemDef != null ? itemDef.itemName : "NULL")}, count={count}");
            return;
        }

        if (itemDef.type == ItemType.Consumable)
        {
            ItemData existing = GetOwnedItem(itemDef.id);
            if (existing != null)
            {
                existing.count += count;
            }
            else
            {
                ItemData newItem = itemDef.Clone();
                newItem.count = count;
                ownedItems.Add(newItem);
            }
            RefreshItemList();
            return;
        }

        // 装备处理
        ItemData existingEquip = GetOwnedItem(itemDef.id);
        if (existingEquip != null)
        {
            SetEquipped(existingEquip);
        }
        else
        {
            ItemData newItem = itemDef.Clone();
            newItem.count = 1;
            ownedItems.Add(newItem);
            SetEquipped(newItem);
        }

        RefreshItemList();
        UIManager.instance?.RefreshEquipUI();
    }

    /// <summary>
    /// 获取物品（通过ID，指定数量）
    /// </summary>
    public void AcquireItemById(string id, int count = 1)
    {
        ItemData def = GetItemById(id);
        if (def == null)
        {
            Debug.LogWarning("[BackpackManager] 未找到道具：" + id);
            return;
        }
        AcquireItem(def, count);
    }

    // ==================== 辅助方法 ====================

    public ItemData FindFirstHealingPotion()
    {
        for (int i = 0; i < ownedItems.Count; i++)
        {
            ItemData item = ownedItems[i];
            if (item.IsConsumable() && item.HasHeal()) return item;
        }
        return null;
    }

    public ItemData FindFirstManaPotion()
    {
        for (int i = 0; i < ownedItems.Count; i++)
        {
            ItemData item = ownedItems[i];
            if (item.IsConsumable() && item.HasManaRestore()) return item;
        }
        return null;
    }

    public int GetOwnedCount()
    {
        return ownedItems.Count;
    }

}