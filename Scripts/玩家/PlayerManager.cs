using UnityEngine;
using UnityEngine.UI;
using System;

/// <summary>
/// 玩家属性配置 - 基础值
/// </summary>
[Serializable]
public class PlayerBaseStats
{
    public int health = 100;
    public int mana = 100;
    public int attack = 35;
    public float walkSpeed = 5f;
    public float runSpeed = 8f;
}

/// <summary>
/// 升级属性提升配置
/// </summary>
[Serializable]
public class LevelUpBonus
{
    [Header("经验曲线")]
    public int expBase = 100;          // 基础经验
    [Range(1.0f, 3.0f)]
    public float expGrowthRate = 1.5f;  // 经验增长指数（越大后期越难）

    [Header("属性提升（每级）")]
    public int healthBonus = 8;         // 血量提升
    [Range(1.0f, 3.0f)]
    public float healthGrowthRate = 1.1f; // 血量增长指数（后期提升更多）
    public int manaBonus = 5;
    public int attackBonus = 2;
    [Range(1.0f, 3.0f)]
    public float attackGrowthRate = 1.1f;
}

/// <summary>
/// 玩家属性运行时数据
/// </summary>
[Serializable]
public class PlayerRuntimeStats
{
    public int currentHealth;
    public int currentMana;
    public int currentAttack;
    public int level = 1;
    public int currentExp = 0;
    public int expToNextLevel = 100;
    public int skillManaCost = 15;  // 技能消耗魔法值
}

/// <summary>
/// 简化版玩家管理器 - 统一管理玩家属性和套装
/// </summary>
public class PlayerManager : MonoBehaviour
{
    public static PlayerManager instance;

    [Header("基础属性")]
    public PlayerBaseStats baseStats = new PlayerBaseStats();

    [Header("升级属性提升")]
    public LevelUpBonus levelUpBonus = new LevelUpBonus();

    [Header("运行时属性")]
    public PlayerRuntimeStats runtime = new PlayerRuntimeStats();

    [Header("组件引用")]
    public GearEquipper gearEquipper;
    public CharacterAnimator characterAnimator;

    [Header("玩家对象引用")]
    public Transform player;

    [Header("UI绑定 - 填充条")]
    public Image hpFillImage;        // 血条填充图
    public Image mpFillImage;        // 蓝条填充图
    public Image xpFillImage;        // 经验条填充图

    [Header("UI绑定 - 文本")]
    public Text hpText;              // 血量文本
    public Text mpText;              // 蓝量文本
    public Text xpText;              // 经验文本
    public Text levelText;           // 等级文本

    [Header("职业设置")]
    public Jobs currentJob = Jobs.Warrior;

    [Header("套装管理")]
    public SuitConfigData currentEquippedSuit;  // 当前装备的套装引用

    [Header("已拥有套装列表（本地缓存）")]
    [Tooltip("本地缓存已购买的套装ID，避免依赖SuitManager")]
    public string[] ownedSuitIds = new string[0];

    // 私有属性
    private int equippedBonusHp => (BackpackManager.instance?.equippedMelee?.extraHp ?? 0);
    private int equippedBonusMana => (BackpackManager.instance?.equippedMelee?.extraMana ?? 0);
    private int maxHealth => baseStats.health + suitBonusHp + equippedBonusHp;
    private int maxMana => baseStats.mana + suitBonusMana + equippedBonusMana;
    private int suitBonusHp;
    private int suitBonusAtk;
    private int suitBonusMana;
    private float suitBonusSpeed;

    // ==================== 公共属性（供Player.cs使用） ====================

    /// <summary>行走速度（基础+套装+装备）</summary>
    public float WalkSpeed => baseStats.walkSpeed + suitBonusSpeed;
    /// <summary>奔跑速度（基础+套装+装备）</summary>
    public float RunSpeed => baseStats.runSpeed + suitBonusSpeed;

    /// <summary>玩家是否死亡</summary>
    public bool IsDead => runtime.currentHealth <= 0;

    /// <summary>血量是否已满</summary>
    public bool IsFullHealth => runtime.currentHealth >= maxHealth;

    /// <summary>魔法值是否已满</summary>
    public bool IsFullMana => runtime.currentMana >= maxMana;

    /// <summary>最大血量（基础+套装+装备）</summary>
    public int MaxHealth => maxHealth;

    /// <summary>最大魔法值</summary>
    public int MaxMana => maxMana;

    // ==================== 公共方法 ====================

    /// <summary>能否使用技能</summary>
    public bool CanUseSkill()
    {
        return runtime.currentMana >= runtime.skillManaCost;
    }

    /// <summary>
    /// 刷新UI（公开方法，供Player.cs调用）
    /// </summary>
    public void RefreshUI()
    {
        UpdateUI();
    }

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        LoadOwnedSuits(); // 从本地读取已购买的套装
        InitializeStats();
    }

    // ==================== 本地存储 ====================

    /// <summary>
    /// 从PlayerPrefs加载已购买的套装
    /// </summary>
    void LoadOwnedSuits()
    {
        string saved = PlayerPrefs.GetString("OwnedSuits", "");
        if (!string.IsNullOrEmpty(saved))
        {
            ownedSuitIds = saved.Split('|');
            Debug.Log($"[LoadOwnedSuits] 加载了 {ownedSuitIds.Length} 个已购买套装");
        }
    }

    /// <summary>
    /// 保存已购买套装到PlayerPrefs
    /// </summary>
    void SaveOwnedSuits()
    {
        PlayerPrefs.SetString("OwnedSuits", string.Join("|", ownedSuitIds));
        PlayerPrefs.Save();
    }

    /// <summary>
    /// 初始化玩家属性
    /// </summary>
    void InitializeStats()
    {
        runtime.currentHealth = baseStats.health;
        runtime.currentMana = baseStats.mana;
        runtime.currentAttack = baseStats.attack;
        RefreshPlayerStats();
    }

    /// <summary>
    /// 刷新玩家属性（从套装等来源重新计算）
    /// </summary>
    /// <param name="fillFull">是否将血量和蓝量补满（装备切换时为 true，日常刷新为 false）</param>
    public void RefreshPlayerStats(bool fillFull = false)
    {
        Debug.Log($"[RefreshPlayerStats] 开始, fillFull={fillFull}");
        Debug.Log($"  - 当前 health={runtime.currentHealth}, mana={runtime.currentMana}");
        Debug.Log($"  - 当前 maxHealth={maxHealth}, maxMana={maxMana}");

        // 获取套装加成
        if (SuitManager.instance != null)
        {
            var bonus = SuitManager.instance.GetCurrentBonus();
            suitBonusHp = bonus.healthBonus;
            suitBonusAtk = bonus.attackBonus;
            suitBonusSpeed = bonus.speedBonus;
            suitBonusMana = bonus.manaBonus;
        }
        else
        {
            Debug.Log($"  - SuitManager.instance 为 NULL，使用默认加成");
        }

        Debug.Log($"  - 计算后 maxHealth={maxHealth}, maxMana={maxMana}");

        // 装备加成已在 maxHealth/maxMana 计算属性中包含（通过 equippedBonusHp/Mana）
        // 攻击力 = 基础 + 套装加成 + 装备加成
        runtime.currentAttack = baseStats.attack + suitBonusAtk +
            (BackpackManager.instance?.equippedMelee?.extraAtk ?? 0);

        if (fillFull)
        {
            runtime.currentHealth = maxHealth;
            runtime.currentMana = maxMana;
            Debug.Log($"  - 装备补满 health={runtime.currentHealth}, mana={runtime.currentMana}");
        }
        else
        {
            runtime.currentHealth = Mathf.Min(runtime.currentHealth, maxHealth);
            runtime.currentMana = Mathf.Min(runtime.currentMana, maxMana);
            Debug.Log($"  - 刷新后 health={runtime.currentHealth}, mana={runtime.currentMana}");
        }

        UpdateUI();
        QuickSlotManager.instance?.Refresh();
        Debug.Log($"[RefreshPlayerStats] 完成");
    }

    /// <summary>
    /// 受伤
    /// </summary>
    public void TakeDamage(int damage)
    {
        if (runtime.currentHealth <= 0) return;

        runtime.currentHealth -= damage;
        if (runtime.currentHealth <= 0)
        {
            runtime.currentHealth = 0;
            OnDeath();
        }

        UpdateUI();
    }

    /// <summary>
    /// 治疗
    /// </summary>
    public void Heal(int amount)
    {
        runtime.currentHealth = Mathf.Min(runtime.currentHealth + amount, maxHealth);
        UpdateUI();
    }

    /// <summary>
    /// 使用魔法值
    /// </summary>
    public bool UseMana(int amount)
    {
        if (runtime.currentMana < amount) return false;
        runtime.currentMana -= amount;
        UpdateUI();
        return true;
    }

    /// <summary>
    /// 恢复魔法值
    /// </summary>
    public void RestoreMana(int amount)
    {
        runtime.currentMana = Mathf.Min(runtime.currentMana + amount, maxMana);
        UpdateUI();
    }

    /// <summary>
    /// 获取攻击力
    /// </summary>
    public int GetAttack()
    {
        return runtime.currentAttack;
    }

    /// <summary>
    /// 添加经验
    /// </summary>
    public void AddExp(int amount)
    {
        if (amount <= 0) return;
        runtime.currentExp += amount;

        while (runtime.currentExp >= runtime.expToNextLevel)
        {
            runtime.currentExp -= runtime.expToNextLevel;
            LevelUp();
        }

        UpdateUI();
    }

    /// <summary>
    /// 升级
    /// </summary>
    void LevelUp()
    {
        runtime.level++;
        // 经验曲线公式: base * (growthRate ^ level)
        runtime.expToNextLevel = Mathf.FloorToInt(levelUpBonus.expBase * Mathf.Pow(levelUpBonus.expGrowthRate, runtime.level));

        // 属性成长公式: bonus * (growthRate ^ level)
        int hpGain = Mathf.FloorToInt(levelUpBonus.healthBonus * Mathf.Pow(levelUpBonus.healthGrowthRate, runtime.level - 1));
        int manaGain = levelUpBonus.manaBonus; // 蓝量固定增长
        int atkGain = Mathf.FloorToInt(levelUpBonus.attackBonus * Mathf.Pow(levelUpBonus.attackGrowthRate, runtime.level - 1));

        baseStats.health += hpGain;
        baseStats.mana += manaGain;
        baseStats.attack += atkGain;

        runtime.currentHealth = maxHealth; // 升级回满血
        Debug.Log($"升级！当前等级: {runtime.level}，血量+{hpGain}，攻击+{atkGain}");
    }

    /// <summary>
    /// 获取指定等级所需经验
    /// </summary>
    public int GetExpForLevel(int level)
    {
        return Mathf.FloorToInt(levelUpBonus.expBase * Mathf.Pow(levelUpBonus.expGrowthRate, level));
    }

    /// <summary>
    /// 获取升级后的属性提升预览
    /// </summary>
    public (int hp, int mana, int atk) GetLevelUpPreview()
    {
        int hpGain = Mathf.FloorToInt(levelUpBonus.healthBonus * Mathf.Pow(levelUpBonus.healthGrowthRate, runtime.level));
        int atkGain = Mathf.FloorToInt(levelUpBonus.attackBonus * Mathf.Pow(levelUpBonus.attackGrowthRate, runtime.level));
        return (hpGain, levelUpBonus.manaBonus, atkGain);
    }

    // ==================== 套装管理 ====================

    /// <summary>
    /// 检查套装是否已拥有（优先使用本地缓存，SuitManager不可用时使用）
    /// </summary>
    public bool IsSuitOwned(string suitId)
    {
        // 首先检查本地缓存
        foreach (var id in ownedSuitIds)
            if (id == suitId) return true;

        // 如果本地缓存没有，尝试使用 SuitManager
        if (SuitManager.instance != null)
            return SuitManager.instance.IsOwned(suitId);

        return false;
    }

    /// <summary>
    /// 添加已拥有套装
    /// </summary>
    public void AddOwnedSuit(string suitId)
    {
        // 如果已经拥有，跳过
        if (IsSuitOwned(suitId)) return;

        // 添加到本地缓存
        string[] newList = new string[ownedSuitIds.Length + 1];
        ownedSuitIds.CopyTo(newList, 0);
        newList[ownedSuitIds.Length] = suitId;
        ownedSuitIds = newList;

        SaveOwnedSuits(); // 保存到本地

        // 同时添加到 SuitManager（如果可用）
        if (SuitManager.instance != null)
            SuitManager.instance.AddOwnedSuit(suitId);
    }

    /// <summary>
    /// 装备套装（从商店调用）
    /// </summary>
    public void EquipSuit(SuitConfigData suit)
    {
        if (suit == null) return;

        // 穿上新装备
        currentEquippedSuit = suit;

        // 同步到 SuitManager
        if (SuitManager.instance != null)
        {
            SuitManager.instance.currentSuitIndex = FindSuitIndex(suit.suitId);

            // 优先从 Prefab 的 GearEquipper 读取职业，否则使用当前职业
            Jobs jobToUse = currentJob;
            if (suit.suitItemData?.previewPrefab != null)
            {
                GearEquipper prefabGear = suit.suitItemData.previewPrefab.GetComponent<GearEquipper>();
                if (prefabGear != null)
                {
                    jobToUse = prefabGear.Job;
                    Debug.Log($"[EquipSuit] 从Prefab读取职业: {jobToUse}");
                }
            }

            SuitManager.instance.ApplySuit(SuitManager.instance.currentSuitIndex, (int)jobToUse);
        }
        else
        {
            // 没有 SuitManager 时直接应用外观
            if (gearEquipper != null)
            {
                var jobConfig = suit.GetJobConfig(currentJob);
                jobConfig.ApplyTo(gearEquipper, currentJob);
                gearEquipper.ApplySkinChanges();
            }
        }

        RefreshPlayerStats(fillFull: true);
        Debug.Log($"装备套装: {suit.suitName}, Job={currentJob}");
    }

    /// <summary>
    /// 根据 suitId 查找套装索引
    /// </summary>
    int FindSuitIndex(string suitId)
    {
        if (SuitManager.instance == null) return 0;
        for (int i = 0; i < SuitManager.instance.suitConfigs.Length; i++)
        {
            if (SuitManager.instance.suitConfigs[i].suitId == suitId)
                return i;
        }
        return 0;
    }

    /// <summary>
    /// 获取当前套装加成
    /// </summary>
    public (int hp, int atk, float speed) GetSuitBonus()
    {
        if (currentEquippedSuit != null && currentEquippedSuit.suitItemData != null)
            return (currentEquippedSuit.suitItemData.extraHp, currentEquippedSuit.suitItemData.extraAtk, 0f);
        return (0, 0, 0f);
    }

    /// <summary>
    /// 死亡处理
    /// </summary>
    void OnDeath()
    {
        Debug.Log("玩家死亡！");
    }

    /// <summary>
    /// 切换职业
    /// </summary>
    public void SwitchJob(Jobs newJob)
    {
        currentJob = newJob;

        if (SuitManager.instance != null && currentEquippedSuit != null)
        {
            // 找到当前套装索引并应用
            for (int i = 0; i < SuitManager.instance.suitConfigs.Length; i++)
            {
                if (SuitManager.instance.suitConfigs[i].suitId == currentEquippedSuit.suitId)
                {
                    SuitManager.instance.ApplySuit(i, (int)newJob);
                    return;
                }
            }
        }

        if (gearEquipper != null)
        {
            gearEquipper.Job = newJob;
            gearEquipper.ApplySkinChanges();
        }

        if (characterAnimator != null)
        {
            characterAnimator.MyJob = newJob;
        }

        RefreshPlayerStats();
    }

    /// <summary>
    /// 使用快捷栏物品
    /// </summary>
    public void UseQuickSlot(int slotIndex)
    {
        QuickSlotManager.instance?.UseItem(slotIndex);
    }

    /// <summary>
    /// 刷新快捷栏显示
    /// </summary>
    public void RefreshQuickSlots()
    {
        QuickSlotManager.instance?.Refresh();
    }

    /// <summary>
    /// 更新UI显示
    /// </summary>
    void UpdateUI()
    {
        // 生命条 - 使用Image.fillAmount
        if (hpFillImage != null)
            hpFillImage.fillAmount = (float)runtime.currentHealth / maxHealth;
        if (hpText != null)
            hpText.text = $"{runtime.currentHealth}/{maxHealth}";

        // 魔法条 - 使用Image.fillAmount
        if (mpFillImage != null)
            mpFillImage.fillAmount = (float)runtime.currentMana / maxMana;
        if (mpText != null)
            mpText.text = $"{runtime.currentMana}/{maxMana}";

        // 经验条 - 使用Image.fillAmount
        if (xpFillImage != null)
            xpFillImage.fillAmount = (float)runtime.currentExp / runtime.expToNextLevel;
        if (xpText != null)
            xpText.text = $"{runtime.currentExp}/{runtime.expToNextLevel}";
        if (levelText != null)
            levelText.text = runtime.level.ToString();
    }
}
