using UnityEngine;

/// <summary>
/// 商店类型枚举
/// </summary>
public enum ShopType
{
    /// <summary>道具商人 - 普通商店界面</summary>
    ItemShop,
    /// <summary>装备商人 - 套装商店界面</summary>
    EquipmentShop
}

/// <summary>
/// 商店NPC交互触发器
/// 挂在NPC身上的触发区，当玩家进入时显示提示
/// </summary>
public class ShopTrigger : MonoBehaviour
{
    /// <summary>商店类型 - 在Inspector中拖入选择</summary>
    [Header("商店设置")]
    public ShopType shopType = ShopType.ItemShop;

    /// <summary>是否检测到玩家</summary>
    private bool _playerInRange;

    /// <summary>触发器半径</summary>
    [Header("交互设置")]
    public float triggerRadius = 2f;

    void Update()
    {
        if (_playerInRange && Input.GetKeyDown(KeyCode.G))
        {
            OpenShop();
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            _playerInRange = true;
            UIManager.instance.ShowShopPrompt(true);
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            _playerInRange = false;
            UIManager.instance.ShowShopPrompt(false);
        }
    }

    /// <summary>打开商店界面</summary>
    void OpenShop()
    {
        if (ItemShopManager.instance != null)
        {
            ItemShopManager.instance.OpenShop(shopType);
        }
    }
}
