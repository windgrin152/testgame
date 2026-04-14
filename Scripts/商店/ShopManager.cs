using UnityEngine;
using UnityEngine.UI;
using System;
using TMPro;

/// <summary>
/// 单个套装商店条目 - 包含配置和UI绑定
/// </summary>
[Serializable]
public class SuitShopItem
{
    [Header("套装配置")]
    public SuitConfigData suitConfig;

    [Header("UI绑定")]
    public Button purchaseButton;     // 购买/装备按钮
    public TMP_Text priceText;           // 价格文本
    public TMP_Text statusText;          // 状态文本（属性显示）
    public TMP_Text ownedText;           // 已购买文本（单独显示"已购买"）
    public Image iconImage;          // 图标
    public TMP_Text nameText;            // 名称文本（可选）

    /// <summary>
    /// 获取按钮状态文本
    /// </summary>
    public string GetButtonText()
    {
        if (PlayerManager.instance != null)
        {
            bool isEquipped = PlayerManager.instance.currentEquippedSuit == suitConfig;
            bool isOwned = PlayerManager.instance.IsSuitOwned(suitConfig.suitId);

            if (isEquipped) return "已装备";
            if (isOwned) return "装备";
        }
        return "购买";
    }
}

/// <summary>
/// 套装商店管理器 - 简化版
/// </summary>
public class ShopManager : MonoBehaviour
{
    public static ShopManager instance;

    [Header("套装列表")]
    public SuitShopItem[] suitItems; // 套装列表（可直接在Inspector配置）

    [Header("金币显示")]
    public TMP_Text goldText;

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        Debug.Log("[ShopManager.Start] 开始初始化...");
        Debug.Log($"  - suitItems 数量: {suitItems?.Length ?? -1}");

        // 订阅所有购买按钮的点击事件
        if (suitItems != null)
        {
            for (int i = 0; i < suitItems.Length; i++)
            {
                Debug.Log($"  - 订阅按钮[{i}]: {suitItems[i]?.purchaseButton?.name ?? "NULL"}");
                if (suitItems[i]?.purchaseButton != null)
                {
                    int index = i; // 重要：创建临时变量，避免闭包捕获问题
                    suitItems[i].purchaseButton.onClick.RemoveAllListeners();
                    suitItems[i].purchaseButton.onClick.AddListener(() => OnPurchaseClick(index));
                    Debug.Log($"    订阅成功!");
                }
            }
        }

        Debug.Log("[ShopManager.Start] 刷新所有格子...");
        RefreshAllSlots();
        Debug.Log("[ShopManager.Start] 完成");
    }

    /// <summary>
    /// 刷新所有套装槽位
    /// </summary>
    public void RefreshAllSlots()
    {
        foreach (var item in suitItems)
        {
            RefreshSingleSlot(item);
        }
        UpdateGoldDisplay();
    }

    void RefreshSingleSlot(SuitShopItem item)
    {
        if (item.suitConfig == null) return;

        // 获取PlayerManager状态
        bool isEquipped = PlayerManager.instance != null && PlayerManager.instance.currentEquippedSuit == item.suitConfig;
        bool isOwned = PlayerManager.instance != null && PlayerManager.instance.IsSuitOwned(item.suitConfig.suitId);

        // 更新图标
        if (item.iconImage != null)
        {
            item.iconImage.sprite = item.suitConfig.icon;
        }

        // 更新名称
        if (item.nameText != null)
        {
            item.nameText.text = item.suitConfig.suitName;
        }

        // 更新状态
        if (isEquipped)
        {


            if (item.ownedText != null) item.ownedText.text = "已装备";
            if (item.purchaseButton != null)
            {
                item.purchaseButton.interactable = false;
                var btnText = item.purchaseButton.GetComponentInChildren<Text>();
                if (btnText != null) btnText.text = "";
            }
        }
        else if (isOwned)
        {
            if (item.ownedText != null) item.ownedText.text = "已购买";
            if (item.statusText != null)
            {
                int totalHp = PlayerManager.instance != null ? PlayerManager.instance.baseStats.health + item.suitConfig.extraHp : item.suitConfig.extraHp;
                int totalAtk = PlayerManager.instance != null ? PlayerManager.instance.baseStats.attack + item.suitConfig.extraAtk : item.suitConfig.extraAtk;
                int totalMana = PlayerManager.instance != null ? PlayerManager.instance.baseStats.mana + item.suitConfig.extraMana : item.suitConfig.extraMana;
                string manaStr = totalMana > 0 ? $" 蓝量:{totalMana}" : "";
                item.statusText.text = $"血量:{totalHp} 攻击:{totalAtk}{manaStr}";
            }
            if (item.purchaseButton != null)
            {
                item.purchaseButton.interactable = true;
                var btnText = item.purchaseButton.GetComponentInChildren<Text>();
                if (btnText != null) btnText.text = "装备";
            }
        }
        else
        {
            if (item.priceText != null) item.priceText.text = $"{item.suitConfig.price} 金币";
            if (item.ownedText != null) item.ownedText.text = "";
            if (item.statusText != null)
            {
                int totalHp = PlayerManager.instance != null ? PlayerManager.instance.baseStats.health + item.suitConfig.extraHp : item.suitConfig.extraHp;
                int totalAtk = PlayerManager.instance != null ? PlayerManager.instance.baseStats.attack + item.suitConfig.extraAtk : item.suitConfig.extraAtk;
                int totalMana = PlayerManager.instance != null ? PlayerManager.instance.baseStats.mana + item.suitConfig.extraMana : item.suitConfig.extraMana;
                string manaStr = totalMana > 0 ? $" 蓝量:{totalMana}" : "";
                item.statusText.text = $"血量:{totalHp} 攻击:{totalAtk}{manaStr}";
            }
            if (item.purchaseButton != null)
            {
                item.purchaseButton.interactable = true;
                var btnText = item.purchaseButton.GetComponentInChildren<Text>();
                if (btnText != null) btnText.text = "购买";
            }
        }
    }

    /// <summary>
    /// 点击购买/装备按钮
    /// </summary>
    public void OnPurchaseClick(int index)
    {
        Debug.Log($"[ShopManager.OnPurchaseClick] index = {index}");
        Debug.Log($"  - suitItems = {(suitItems != null ? "NOT NULL" : "NULL")}");
        Debug.Log($"  - suitItems.Length = {(suitItems != null ? suitItems.Length.ToString() : "N/A")}");

        if (index < 0 || index >= suitItems.Length)
        {
            Debug.LogWarning($"[ShopManager.OnPurchaseClick] index 越界: {index} >= {suitItems.Length}");
            return;
        }

        var item = suitItems[index];
        Debug.Log($"  - item = {(item != null ? "NOT NULL" : "NULL")}");
        Debug.Log($"  - suitConfig = {(item?.suitConfig != null ? item.suitConfig.suitName : "NULL")}");
        Debug.Log($"  - price = {item?.suitConfig?.price ?? -1}");
        Debug.Log($"  - AssetManager.instance = {AssetManager.instance}");
        Debug.Log($"  - AssetManager.gold = {AssetManager.instance?.gold ?? -1}");

        if (item == null)
        {
            Debug.LogError("[ShopManager.OnPurchaseClick] item 为 NULL!");
            return;
        }

        if (item.suitConfig == null)
        {
            Debug.LogError("[ShopManager.OnPurchaseClick] suitConfig 为 NULL!");
            return;
        }

        Debug.Log($"  - item.suitConfig.suitId = {item.suitConfig.suitId}");
        Debug.Log($"  - PlayerManager.instance = {PlayerManager.instance}");

        if (PlayerManager.instance == null)
        {
            Debug.LogError("[ShopManager.OnPurchaseClick] PlayerManager.instance 为 NULL!");
            return;
        }

        Debug.Log("[ShopManager.OnPurchaseClick] 调用 IsSuitOwned...");
        bool isOwned = PlayerManager.instance.IsSuitOwned(item.suitConfig.suitId);
        Debug.Log($"  - isOwned = {isOwned}");

        if (isOwned)
        {
            Debug.Log("[ShopManager.OnPurchaseClick] 已拥有，执行装备...");
            PlayerManager.instance.EquipSuit(item.suitConfig);
        }
        else
        {
            Debug.Log("[ShopManager.OnPurchaseClick] 未拥有，执行购买...");
            if (AssetManager.instance == null || !AssetManager.instance.SpendGold(item.suitConfig.price))
            {
                Debug.LogWarning("[ShopManager.OnPurchaseClick] 金币不足！");
                Debug.Log($"  - required = {item.suitConfig.price}, current = {AssetManager.instance?.gold ?? -1}");
                return;
            }

            Debug.Log("[ShopManager.OnPurchaseClick] AddOwnedSuit...");
            PlayerManager.instance.AddOwnedSuit(item.suitConfig.suitId);
            Debug.Log("[ShopManager.OnPurchaseClick] EquipSuit...");
            PlayerManager.instance.EquipSuit(item.suitConfig);
        }

        Debug.Log("[ShopManager.OnPurchaseClick] 刷新所有格子...");
        RefreshAllSlots();
        Debug.Log("[ShopManager.OnPurchaseClick] 完成");
    }

    /// <summary>
    /// 获取当前套装的属性加成
    /// </summary>
    public (int hpBonus, int atkBonus, float speedBonus) GetCurrentSuitBonus()
    {
        return PlayerManager.instance.GetSuitBonus();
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

    ///// <summary>
    ///// 动态添加新套装
    ///// </summary>
    //public void AddSuit(SuitConfigData newSuit, Button btn, Text price, Text status, Image icon)
    //{
    //    var oldItems = suitItems;
    //    suitItems = new SuitShopItem[oldItems.Length + 1];
    //    Array.Copy(oldItems, suitItems, oldItems.Length);

    //    int newIndex = oldItems.Length;
    //    suitItems[newIndex] = new SuitShopItem
    //    {
    //        suitConfig = newSuit,
    //        purchaseButton = btn,
    //        priceText = price,
    //        statusText = status,
    //        iconImage = icon
    //    };

    //    RefreshAllSlots();
    //    Debug.Log($"添加新套装: {newSuit.suitName}");
    //}
}