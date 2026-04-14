using UnityEngine;

/// <summary>
/// 挂在玩家身上的拾取器：自动检测并拾取附近的 DropItem。
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class PickupItem : MonoBehaviour
{
    /// <summary>拾取范围半径。</summary>
    public float pickupRadius = 1.5f;

    /// <summary>每帧最多拾取数量（防止一次性掉落过多导致卡顿）。</summary>
    public int maxPickupPerFrame = 5;

    Collider2D _col;

    void Awake()
    {
        _col = GetComponent<Collider2D>();
        _col.isTrigger = true;
        if (_col is CircleCollider2D cc)
            cc.radius = pickupRadius;
        else if (_col is BoxCollider2D bc)
            bc.size = Vector2.one * (pickupRadius * 2f);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        var drop = other.GetComponent<DropItem>();
        if (drop == null) return;

        Pickup(drop);
    }

    /// <summary>执行拾取逻辑。</summary>
    void Pickup(DropItem drop)
    {
        switch (drop.dropType)
        {
            case DropType.Gold:
                GameData.instance?.AddGold(drop.amount);
                Debug.Log($"拾取 {drop.amount} 金币");
                break;

            case DropType.ExpOrb:
                GetComponent<Player>().AddExp(drop.amount);
                Debug.Log($"获得 {drop.amount} 经验");
                break;

            case DropType.Item:
                if (drop.itemData != null)
                {
                    BackpackManager.instance?.AcquireItem(drop.itemData);
                    // 获得装备后刷新装备栏 UI
                    UIManager.instance?.RefreshEquipUI();
                }
                break;
        }

        Destroy(drop.gameObject);
    }
}
