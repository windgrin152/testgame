using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 宝箱：玩家触碰后播放开启动画，销毁自身，并给予随机物品奖励。
/// 掉落：10-30金币 或 随机药水（血瓶/蓝瓶/元气丹）
/// </summary>
public class Box : MonoBehaviour
{
    /// <summary>宝箱Animator，用于播放开箱动画</summary>
    [Header("动画组件")]
    public Animator anim;

    /// <summary>金币掉落最小值（默认10）</summary>
    [Header("金币掉落")]
    [Range(1, 100)]
    public int minGold = 10;

    /// <summary>金币掉落最大值（默认30）</summary>
    [Range(1, 100)]
    public int maxGold = 30;

    /// <summary>药水掉落概率（0~1），0.7表示70%概率掉落药水</summary>
    [Header("掉落概率")]
    [Range(0f, 1f)]
    public float potionDropChance = 0.7f;

    void Awake()
    {
        if (anim == null) anim = GetComponent<Animator>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        anim.SetBool("isOpen", true);
        Destroy(gameObject, 0.4f);

        if (BackpackManager.instance == null) return;

        // 随机掉落逻辑
        DropRandomReward();
    }

    /// <summary>
    /// 随机掉落奖励：金币 或 药水
    /// </summary>
    void DropRandomReward()
    {
        // 随机决定掉落类型：false=金币, true=药水
        bool dropPotion = Random.value < potionDropChance;

        if (dropPotion)
        {
            DropRandomPotion();
        }
        else
        {
            DropRandomGold();
        }
    }

    /// <summary>
    /// 掉落随机数量金币
    /// </summary>
    void DropRandomGold()
    {
        int goldAmount = Random.Range(minGold, maxGold + 1);

        if (AssetManager.instance != null)
        {
            AssetManager.instance.AddGold(goldAmount);
            Debug.Log($"[宝箱] 获得金币: {goldAmount}");
        }
        else
        {
            Debug.LogWarning("[宝箱] AssetManager 未找到，无法添加金币");
        }
    }

    /// <summary>
    /// 从道具数据库中随机掉落一个药水（血瓶/蓝瓶/元气丹）
    /// </summary>
    void DropRandomPotion()
    {
        ItemDatabase db = BackpackManager.instance.itemDatabase;
        if (db == null || db.allItems == null)
        {
            Debug.LogWarning("[宝箱] 道具数据库未配置");
            return;
        }

        // 收集所有药水类道具
        List<ItemData> potions = new List<ItemData>();
        foreach (ItemData item in db.allItems)
        {
            if (item != null && item.IsConsumable())
            {
                potions.Add(item);
            }
        }

        if (potions.Count == 0)
        {
            Debug.LogWarning("[宝箱] 道具数据库中没有药水");
            return;
        }

        // 随机选择一个药水
        int randomIndex = Random.Range(0, potions.Count);
        ItemData selectedPotion = potions[randomIndex];

        // 添加到背包
        BackpackManager.instance.AcquireItem(selectedPotion);
        Debug.Log($"[宝箱] 获得药水: {selectedPotion.itemName}");
    }
}
