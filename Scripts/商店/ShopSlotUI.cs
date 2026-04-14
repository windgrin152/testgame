using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 商店格子UI组件 - 挂在商店预制体上
/// 由商店管理器生成并绑定数据，点击时通知管理器
/// </summary>
public class ShopSlotUI : MonoBehaviour
{
    [Header("UI组件")]
    public Image iconImage;
    public TMP_Text priceText;
    public TMP_Text nameText;
    public TMP_Text countText;
    public Button slotButton;

    [Header("数据")]
    public ItemData itemData;
    public int slotIndex;          // 格子索引，点击时传递给管理器

    /// <summary>
    /// 设置格子显示
    /// </summary>
    public void Setup(ItemData data, int index)
    {
        itemData = data;
        slotIndex = index;

        if (iconImage != null)
        {
            iconImage.sprite = data.icon;
            iconImage.enabled = data.icon != null;
        }

        if (priceText != null)
        {
            priceText.text = $"{data.price} 金币";
        }

        if (nameText != null)
        {
            nameText.text = data.itemName;
        }

        if (countText != null)
        {
            countText.text = "";
        }

        ClearClickListeners();
        slotButton.onClick.AddListener(OnClick);
    }

    /// <summary>
    /// 更新拥有数量显示
    /// </summary>
    public void UpdateOwnedCount(int count)
    {
        Debug.Log($"[ShopSlotUI.UpdateOwnedCount] slotIndex={slotIndex}, itemName={itemData?.itemName}, id={itemData?.id}, count={count}");
        if (countText != null)
        {
            countText.text = count > 0 ? $"拥有: {count}" : "";
        }
    }

    /// <summary>
    /// 清除点击监听
    /// </summary>
    public void ClearClickListeners()
    {
        if (slotButton != null)
        {
            slotButton.onClick.RemoveAllListeners();
        }
    }

    /// <summary>
    /// 按钮点击事件 - 通知管理器
    /// </summary>
    private void OnClick()
    {
        if (ItemShopManager.instance != null)
        {
            ItemShopManager.instance.OnSlotClick(slotIndex);
        }
    }
}
