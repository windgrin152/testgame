using UnityEngine;

/// <summary>
/// 道具数据定义，创建一个此类型的资产文件来配置每个道具
/// </summary>
[CreateAssetMenu(fileName = "新道具", menuName = "游戏道具/道具数据")]
public class ItemData : ScriptableObject
{
    /// <summary>道具唯一标识符</summary>
    [Header("道具ID")]
    public string id;

    /// <summary>道具显示名称</summary>
    [Header("道具名称")]
    public string itemName;

    /// <summary>道具类型（装备/消耗品）</summary>
    [Header("道具类型")]
    public ItemType type;

    /// <summary>道具图标（显示在UI上）</summary>
    [Header("道具图标")]
    public Sprite icon;

    /// <summary>商店售价</summary>
    [Header("商店售价")]
    public int price;

    /// <summary>套装展示预制体（仅套装类道具需要）</summary>
    [Header("套装展示")]
    [Tooltip("背包套装预览界面中点击该套装时实例化的角色展示预制体")]
    public GameObject previewPrefab;

    /// <summary>装备时额外增加的生命值</summary>
    [Header("装备属性 - 生命加成")]
    public int extraHp;

    /// <summary>装备时额外增加的攻击力</summary>
    [Header("装备属性 - 攻击加成")]
    public int extraAtk;

    /// <summary>装备时额外增加的魔法值</summary>
    [Header("装备属性 - 魔法加成")]
    public int extraMana;

    /// <summary>消耗品使用后恢复的生命值（0表示无此效果）</summary>
    [Header("消耗品效果 - 恢复生命")]
    public int healAmount;

    /// <summary>消耗品使用后恢复的魔法值（0表示无此效果）</summary>
    [Header("消耗品效果 - 恢复魔法")]
    public int manaRestoreAmount;

    /// <summary>堆叠数量，运行时会变化</summary>
    [HideInInspector]
    public int count = 1;

    /// <summary>当前是否在快捷栏中（-1表示不在快捷栏）</summary>
    [HideInInspector]
    public int quickSlotIndex = -1;

    /// <summary>判断当前道具是否是消耗品</summary>
    public bool IsConsumable()
    {
        return type == ItemType.Consumable;
    }

    /// <summary>判断当前道具是否有治疗效果</summary>
    public bool HasHeal()
    {
        return healAmount > 0;
    }

    /// <summary>判断当前道具是否有回蓝效果</summary>
    public bool HasManaRestore()
    {
        return manaRestoreAmount > 0;
    }

    /// <summary>克隆一份完全独立的道具数据</summary>
    public ItemData Clone()
    {
        ItemData clone = CreateInstance<ItemData>();
        clone.id = id;
        clone.itemName = itemName;
        clone.type = type;
        clone.icon = icon;
        clone.price = price;
        clone.extraHp = extraHp;
        clone.extraAtk = extraAtk;
        clone.extraMana = extraMana;
        clone.healAmount = healAmount;
        clone.manaRestoreAmount = manaRestoreAmount;
        clone.previewPrefab = previewPrefab;
        clone.count = count;
        clone.quickSlotIndex = quickSlotIndex;
        return clone;
    }
}

/// <summary>
/// 道具类型枚举
/// </summary>
public enum ItemType
{
    /// <summary>近战武器</summary>
    MeleeWeapon,

    /// <summary>远程武器</summary>
    RangedWeapon,

    /// <summary>魔法武器</summary>
    MagicWeapon,

    /// <summary>消耗品</summary>
    Consumable,
}
