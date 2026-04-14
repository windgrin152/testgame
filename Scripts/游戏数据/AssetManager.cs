using UnityEngine;
using UnityEngine.UI;
using TMPro;
/// <summary>
/// 资产管理器 - 专门管理金币等游戏资产
/// 所有金币操作都通过此管理器进行
/// </summary>
public class AssetManager : MonoBehaviour
{
    public static AssetManager instance;

    private const string GOLD_KEY = "PlayerGold";

    [Header("资产数据")]
    public int gold;

    [Header("UI显示")]
    public TMP_Text goldText;              // 金币显示文本
    public Image goldIcon;             // 金币图标（可选）

    public delegate void OnGoldChanged(int newAmount);
    public static event OnGoldChanged onGoldChanged;

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        LoadGoldFromLocal();
        UpdateGoldDisplay();
    }

    // ==================== 本地存储 ====================

    /// <summary>
    /// 从本地存储读取金币
    /// </summary>
    void LoadGoldFromLocal()
    {
        gold = PlayerPrefs.GetInt(GOLD_KEY, 0);
        Debug.Log($"[AssetManager] 从本地读取金币: {gold}");
    }

    /// <summary>
    /// 保存金币到本地存储
    /// </summary>
    void SaveGoldToLocal()
    {
        PlayerPrefs.SetInt(GOLD_KEY, gold);
        PlayerPrefs.Save();
        Debug.Log($"[AssetManager] 金币已保存到本地: {gold}");
    }

    // ==================== 金币操作 ====================

    /// <summary>
    /// 获取当前金币
    /// </summary>
    public int GetGold()
    {
        return gold;
    }

    /// <summary>
    /// 是否拥有足够金币
    /// </summary>
    public bool HasEnoughGold(int amount)
    {
        return gold >= amount;
    }

    /// <summary>
    /// 增加金币
    /// </summary>
    public void AddGold(int amount)
    {
        if (amount <= 0) return;
        gold += amount;
        UpdateGoldDisplay();
        onGoldChanged?.Invoke(gold);
        SaveGoldToLocal();
        Debug.Log($"[AssetManager] 金币 +{amount} = {gold}");
    }

    /// <summary>
    /// 消耗金币（返回是否成功）
    /// </summary>
    public bool SpendGold(int amount)
    {
        if (gold < amount)
        {
            Debug.LogWarning($"[AssetManager] 金币不足: 需要{amount}, 当前{gold}");
            return false;
        }
        gold -= amount;
        UpdateGoldDisplay();
        onGoldChanged?.Invoke(gold);
        SaveGoldToLocal();
        Debug.Log($"[AssetManager] 金币 -{amount} = {gold}");
        return true;
    }

    /// <summary>
    /// 强制扣除金币（不检查余额）
    /// </summary>
    public void ForceSpendGold(int amount)
    {
        if (amount <= 0) return;
        gold = Mathf.Max(0, gold - amount);
        UpdateGoldDisplay();
        onGoldChanged?.Invoke(gold);
        SaveGoldToLocal();
    }

    /// <summary>
    /// 设置金币数量
    /// </summary>
    public void SetGold(int amount)
    {
        gold = Mathf.Max(0, amount);
        UpdateGoldDisplay();
        onGoldChanged?.Invoke(gold);
        SaveGoldToLocal();
    }

    /// <summary>
    /// 重置金币（仅重置内存，不清除本地存储）
    /// </summary>
    public void ResetGold()
    {
        gold = 0;
        UpdateGoldDisplay();
        onGoldChanged?.Invoke(gold);
    }

    /// <summary>
    /// 完全清除所有存档数据
    /// </summary>
    public void ClearAllData()
    {
        gold = 0;
        PlayerPrefs.DeleteKey(GOLD_KEY);
        PlayerPrefs.Save();
        UpdateGoldDisplay();
        onGoldChanged?.Invoke(gold);
        Debug.Log("[AssetManager] 已清除所有存档数据");
    }

    // ==================== UI更新 ====================

    /// <summary>
    /// 更新金币显示
    /// </summary>
    public void UpdateGoldDisplay()
    {
        if (goldText != null)
        {
            goldText.text = $"金币: {gold}";
        }
    }


    // ==================== 数据保存 ====================

    /// <summary>
    /// 保存资产数据（用于存档）
    /// </summary>
    public AssetSaveData GetSaveData()
    {
        return new AssetSaveData { gold = gold };
    }

    /// <summary>
    /// 加载资产数据
    /// </summary>
    public void LoadFromSaveData(AssetSaveData data)
    {
        gold = data.gold;
        UpdateGoldDisplay();
    }
}

/// <summary>
/// 资产保存数据结构
/// </summary>
[System.Serializable]
public class AssetSaveData
{
    public int gold;
}
