using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 快捷栏管理器 - 9个固定格子
/// </summary>
public class QuickSlotManager : MonoBehaviour
{
    public static QuickSlotManager instance;

    public List<QuickSlotItem> slots = new List<QuickSlotItem>();

    void Awake()
    {
        instance = this;
    }


    /// <summary>使用指定索引的道具</summary>
    public void UseItem(int index)
    {
        if (index < 0 || index >= slots.Count) return;
        slots[index]?.UseItem();
    }

    /// <summary>添加道具到第一个空格子</summary>
    public bool AddToFirstEmpty(string itemId, int count, Sprite icon)
    {
        foreach (var slot in slots)
        {
            if (slot.IsEmpty())
            {
                slot.SetItem(itemId, count, icon);
                return true;
            }
        }
        Debug.Log("[QuickSlotManager] 快捷栏已满");
        return false;
    }

    /// <summary>获取槽位列表</summary>
    public List<QuickSlotItem> GetSlots()
    {
        return slots;
    }

    /// <summary>刷新所有格子显示</summary>
    public void Refresh()
    {
        foreach (var slot in slots)
        {
            if (slot != null)
            {
                slot.RefreshDisplay();
            }
        }
    }
}
