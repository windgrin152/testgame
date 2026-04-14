using UnityEngine;

[CreateAssetMenu(fileName = "SuitConfig", menuName = "地宫冒险/套装配置数据")]
public class SuitConfigData : ScriptableObject
{
    [Header("关联的实装数据")]
    [Tooltip("该套装对应的实装ItemData，包含ID、名称、图标、价格、属性加成")]
    public ItemData suitItemData;

    [Header("4种Job形态配置")]
    public JobGearConfig warriorConfig;
    public JobGearConfig archerConfig;
    public JobGearConfig elementalistConfig;
    public JobGearConfig duelistConfig;

    public JobGearConfig GetJobConfig(Jobs job)
    {
        switch (job)
        {
            case Jobs.Warrior: return warriorConfig;
            case Jobs.Archer: return archerConfig;
            case Jobs.Elementalist: return elementalistConfig;
            case Jobs.Duelist: return duelistConfig;
            default: return warriorConfig;
        }
    }

    // 便捷属性 - 代理到 suitItemData
    public string suitId => suitItemData?.id ?? "";
    public string suitName => suitItemData?.itemName ?? "";
    public Sprite icon => suitItemData?.icon;
    public int price => suitItemData?.price ?? 0;
    public int extraHp => suitItemData?.extraHp ?? 0;
    public int extraAtk => suitItemData?.extraAtk ?? 0;
    public int extraMana => suitItemData?.extraMana ?? 0;
    public GameObject previewPrefab => suitItemData?.previewPrefab;
}

/// <summary>
/// Job装备配置结构体 - 可序列化
/// </summary>
[System.Serializable]
public class JobGearConfig
{
    [Header("武器")]
    public int Melee = 0;
    public int Shield = 0;
    public int Bow = 0;
    public int Quiver = 0;
    public int Staff = 0;
    public int DuelistOffhand = 0;

    [Header("防具")]
    public int Armor = 0;
    public int Helmet = 0;
    public int Shoulder = 0;
    public int Arm = 0;
    public int Feet = 0;

    [Header("外观")]
    public int Hair = 0;
    public int Face = 0;

    /// <summary>
    /// 应用配置到GearEquipper
    /// </summary>
    public void ApplyTo(GearEquipper ge, Jobs job)
    {
        if (ge == null) return;
        ge.Job = job;
        ge.Melee = Melee;
        ge.Shield = Shield;
        ge.Bow = Bow;
        ge.Quiver = Quiver;
        ge.Staff = Staff;
        ge.DuelistOffhand = DuelistOffhand;
        ge.Armor = Armor;
        ge.Helmet = Helmet;
        ge.Shoulder = Shoulder;
        ge.Arm = Arm;
        ge.Feet = Feet;
        ge.Hair = Hair;
        ge.Face = Face;
    }

    /// <summary>
    /// 从GearEquipper复制配置
    /// </summary>
    public void CopyFrom(GearEquipper ge)
    {
        if (ge == null) return;
        Melee = ge.Melee;
        Shield = ge.Shield;
        Bow = ge.Bow;
        Quiver = ge.Quiver;
        Staff = ge.Staff;
        DuelistOffhand = ge.DuelistOffhand;
        Armor = ge.Armor;
        Helmet = ge.Helmet;
        Shoulder = ge.Shoulder;
        Arm = ge.Arm;
        Feet = ge.Feet;
        Hair = ge.Hair;
        Face = ge.Face;
    }

    /// <summary>
    /// 随机生成配置
    /// </summary>
    public void Randomize(int[] maxValues)
    {
        // maxValues顺序: Melee, Shield, Bow, Quiver, Staff, DuelistOffhand, Armor, Helmet, Shoulder, Arm, Feet, Hair, Face
        Melee = Random.Range(0, maxValues[0]);
        Shield = Random.Range(0, maxValues[1]);
        Bow = Random.Range(0, maxValues[2]);
        Quiver = Random.Range(0, maxValues[3]);
        Staff = Random.Range(0, maxValues[4]);
        DuelistOffhand = Random.Range(0, maxValues[5]);
        Armor = Random.Range(0, maxValues[6]);
        Helmet = Random.Range(0, maxValues[7]);
        Shoulder = Random.Range(0, maxValues[8]);
        Arm = Random.Range(0, maxValues[9]);
        Feet = Random.Range(0, maxValues[10]);
        Hair = Random.Range(0, maxValues[11]);
        Face = Random.Range(0, maxValues[12]);
    }

    /// <summary>
    /// 检查是否为空
    /// </summary>
    public bool IsEmpty()
    {
        return Melee == 0 && Shield == 0 && Bow == 0 && Quiver == 0 && Staff == 0 &&
               DuelistOffhand == 0 && Armor == 0 && Helmet == 0 && Shoulder == 0 &&
               Arm == 0 && Feet == 0 && Hair == 0 && Face == 0;
    }
}
