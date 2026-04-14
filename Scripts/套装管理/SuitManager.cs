using UnityEngine;

/// <summary>
/// 套装管理器 - 管理套装切换和属性加成
/// </summary>
public class SuitManager : MonoBehaviour
{
    public static SuitManager instance;

    [Header("套装配置列表")]
    public SuitConfigData[] suitConfigs;

    [Header("运行时数据")]
    public int currentSuitIndex = 0;
    public int currentJobIndex = 0;
    public string[] ownedSuitIds = new string[1] { "默认" };

    [Header("当前装备的套装数据（实装）")]
    [Tooltip("当前装备的套装对应的实装ItemData，用于获取属性加成")]
    public ItemData currentSuitItemData;

    [Header("组件引用")]
    public GearEquipper gearEquipper;
    public CharacterAnimator characterAnimator;

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // 确保组件引用存在
        if (gearEquipper == null) gearEquipper = GetComponent<GearEquipper>();
        if (characterAnimator == null) characterAnimator = GetComponent<CharacterAnimator>();
    }

    void Start()
    {
        ApplyCurrentSuit();
    }

    // ==================== 查询方法 ====================

    public bool IsOwned(string suitId)
    {
        foreach (var id in ownedSuitIds)
            if (id == suitId) return true;
        return false;
    }

    public bool IsEquipped(string suitId)
    {
        return suitConfigs[currentSuitIndex].suitId == suitId;
    }

    public (int healthBonus, int attackBonus, float speedBonus, int manaBonus) GetCurrentBonus()
    {
        // 优先使用 PlayerManager 中的当前装备引用（所有装备入口都会设置它）
        if (PlayerManager.instance != null && PlayerManager.instance.currentEquippedSuit != null)
            return (PlayerManager.instance.currentEquippedSuit.extraHp,
                    PlayerManager.instance.currentEquippedSuit.extraAtk,
                    0f,
                    PlayerManager.instance.currentEquippedSuit.extraMana);

        // 兜底：使用自身维护的实装数据副本
        if (currentSuitItemData != null)
            return (currentSuitItemData.extraHp, currentSuitItemData.extraAtk, 0f, currentSuitItemData.extraMana);
        return (0, 0, 0f, 0);
    }

    // ==================== 购买与装备 ====================

    public void AddOwnedSuit(string suitId)
    {
        Debug.Log($"[SuitManager.AddOwnedSuit] suitId = {suitId}");
        Debug.Log($"  - IsOwned({suitId}) = {IsOwned(suitId)}");

        if (IsOwned(suitId))
        {
            Debug.Log("[SuitManager.AddOwnedSuit] 已拥有，直接返回");
            return;
        }

        Debug.Log($"  - ownedSuitIds 当前长度: {ownedSuitIds.Length}");
        string[] newList = new string[ownedSuitIds.Length + 1];
        ownedSuitIds.CopyTo(newList, 0);
        newList[ownedSuitIds.Length] = suitId;
        ownedSuitIds = newList;

        Debug.Log($"  - ownedSuitIds 新长度: {ownedSuitIds.Length}");
        Debug.Log($"  - 通知 BackpackManager.RefreshSuitList...");
        BackpackManager.instance?.RefreshSuitList();
        Debug.Log($"  - 通知 SuitShopUI.RefreshAllSlots...");
        SuitShopUI.instance?.RefreshAllSlots();
        Debug.Log("[SuitManager.AddOwnedSuit] 完成");
    }

    public bool PurchaseSuit(int suitIndex)
    {
        var config = suitConfigs[suitIndex];
        if (IsOwned(config.suitId)) return true;

        int price = config.price > 0 ? config.price : 100;
        if (AssetManager.instance != null && AssetManager.instance.SpendGold(price))
        {
            AddOwnedSuit(config.suitId);

            // 优先从 Prefab 读取职业
            Jobs jobToUse = (Jobs)currentJobIndex;
            if (config.suitItemData?.previewPrefab != null)
            {
                GearEquipper prefabGear = config.suitItemData.previewPrefab.GetComponent<GearEquipper>();
                if (prefabGear != null)
                    jobToUse = prefabGear.Job;
            }

            ApplySuit(suitIndex, (int)jobToUse);

            // 同步到 PlayerManager
            if (PlayerManager.instance != null)
                PlayerManager.instance.currentEquippedSuit = config;

            // 刷新属性并补满血蓝
            if (PlayerManager.instance != null)
                PlayerManager.instance.RefreshPlayerStats(fillFull: true);

            Debug.Log($"购买套装: {config.suitName}, Job={jobToUse}");
            return true;
        }

        Debug.LogWarning($"金币不足，无法购买: {config.suitName}");
        return false;
    }

    public bool PurchaseSuitById(string suitId)
    {
        for (int i = 0; i < suitConfigs.Length; i++)
            if (suitConfigs[i].suitId == suitId)
                return PurchaseSuit(i);
        return false;
    }

    public void EquipSuitById(string suitId)
    {
        for (int i = 0; i < suitConfigs.Length; i++)
        {
            if (suitConfigs[i].suitId == suitId)
            {
                // 同步 PlayerManager 的当前装备引用
                if (PlayerManager.instance != null)
                    PlayerManager.instance.currentEquippedSuit = suitConfigs[i];

                // 优先从 Prefab 读取职业
                Jobs jobToUse = (Jobs)currentJobIndex;
                if (suitConfigs[i].suitItemData?.previewPrefab != null)
                {
                    GearEquipper prefabGear = suitConfigs[i].suitItemData.previewPrefab.GetComponent<GearEquipper>();
                    if (prefabGear != null)
                        jobToUse = prefabGear.Job;
                }

                ApplySuit(i, (int)jobToUse);

                // 刷新属性并补满血蓝
                if (PlayerManager.instance != null)
                    PlayerManager.instance.RefreshPlayerStats(fillFull: true);

                Debug.Log($"装备套装: {suitConfigs[i].suitName}, Job={jobToUse}");
                return;
            }
        }
    }

    // ==================== 应用套装 ====================

    public void ApplyCurrentSuit()
    {
        ApplySuit(currentSuitIndex, currentJobIndex);
    }

    public void ApplySuit(int suitIndex, int jobIndex)
    {
        var config = suitConfigs[suitIndex];

        // 所有权检查：未拥有时仅记录警告，继续执行以保证属性刷新
        if (!IsOwned(config.suitId))
        {
            Debug.LogWarning($"[ApplySuit] 套装 '{config.suitName}' 未被标记为拥有，可能导致属性未生效。");
        }

        currentSuitIndex = suitIndex;
        currentSuitItemData = config.suitItemData; // 同步实装数据（提前设置，确保 GetCurrentBonus 能取到）
        currentJobIndex = Mathf.Clamp(jobIndex, 0, 3);
        Jobs job = (Jobs)currentJobIndex;

        var jobConfig = config.GetJobConfig(job);
        jobConfig.ApplyTo(gearEquipper, job);
        gearEquipper.ApplySkinChanges();
        characterAnimator.MyJob = job;

        Debug.Log($"应用: 套装={config.suitName}, Job={job}");
        // 注：属性刷新和血蓝补满由各调用方自行处理
    }

    public void SwitchJob(int jobIndex)
    {
        ApplySuit(currentSuitIndex, jobIndex);
        if (PlayerManager.instance != null)
            PlayerManager.instance.RefreshPlayerStats(fillFull: false);
    }

    public void SwitchSuit(int suitIndex)
    {
        // 优先从 Prefab 读取职业
        Jobs jobToUse = (Jobs)currentJobIndex;
        if (suitConfigs[suitIndex].suitItemData?.previewPrefab != null)
        {
            GearEquipper prefabGear = suitConfigs[suitIndex].suitItemData.previewPrefab.GetComponent<GearEquipper>();
            if (prefabGear != null)
                jobToUse = prefabGear.Job;
        }

        ApplySuit(suitIndex, (int)jobToUse);
        if (PlayerManager.instance != null)
            PlayerManager.instance.RefreshPlayerStats(fillFull: false);
    }
}
