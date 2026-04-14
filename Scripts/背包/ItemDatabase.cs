using UnityEngine;

/// <summary>
/// 道具数据库，所有道具资产的集合
/// 创建一个此类型的资产文件，把所有道具拖入列表中
/// </summary>
[CreateAssetMenu(fileName = "道具数据库", menuName = "游戏道具/道具数据库")]
public class ItemDatabase : ScriptableObject
{
    /// <summary>所有道具配置（拖入对应的资产文件）</summary>
    [Header("所有道具列表")]
    public ItemData[] allItems;

    /// <summary>根据道具ID查找道具定义</summary>
    public ItemData GetItemById(string id)
    {
        for (int i = 0; i < allItems.Length; i++)
        {
            if (allItems[i] != null && allItems[i].id == id) return allItems[i];
        }
        return null;
    }
}
