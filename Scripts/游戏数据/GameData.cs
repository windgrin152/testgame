using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 游戏全局数据 - 管理金币、关卡、难度
/// </summary>
[System.Obsolete("请使用 AssetManager (金币) 和 GameManager (游戏进程) 代替")]
public class GameData : MonoBehaviour
{
    public static GameData instance;

    /// <summary>金币（请使用 AssetManager 代替）</summary>
    public int gold;
    public int levelCount = 1;
    public bool hasAliveEnemy;
    public float difficultyMultiplier = 1f;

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

    public void AddGold(int amount)
    {
        gold += amount;
        UIManager.instance.RefreshGoldUI();
    }

    public bool SpendGold(int amount)
    {
        if (gold < amount) return false;
        gold -= amount;
        UIManager.instance.RefreshGoldUI();
        return true;
    }

    public void EnterNextRoom()
    {
        levelCount++;
        difficultyMultiplier = 1f + (levelCount - 1) * 0.15f;
        UIManager.instance.RefreshLevelUI();
    }

    public void ResetRun()
    {
        gold = 0;
        levelCount = 1;
        hasAliveEnemy = false;
        difficultyMultiplier = 1f;
    }
}
