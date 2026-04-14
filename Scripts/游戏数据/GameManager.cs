using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 游戏管理器 - 管理游戏进程、通关判定、关卡难度等
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    [Header("关卡数据")]
    public int levelCount = 1;
    public int totalLevels = 10;          // 总关卡数（可根据需求调整）
    public float difficultyMultiplier = 1f;
    public bool hasAliveEnemy;
    public bool isGameOver;
    public bool isLevelComplete;

    [Header("游戏状态")]
    public bool isPaused;
    public bool isPlaying;

    [Header("金币掉落")]
    [Tooltip("怪物死亡时金币掉落的倍数（整体倍率）")]
    public float goldDropMultiplier = 1f;
    [Tooltip("金币掉落随机倍数最小值")]
    public float goldRandomMin = 0.05f;
    [Tooltip("金币掉落随机倍数最大值")]
    public float goldRandomMax = 0.7f;

    [Header("玩家出生点")]
    [Tooltip("玩家出生点位列表（游戏开始时随机传送到其中一个位置）")]
    public Transform[] playerSpawnPoints;

    public delegate void OnLevelChanged(int level);
    public static event OnLevelChanged onLevelChanged;

    public delegate void OnGameStateChanged(bool isPlaying, bool isPaused);
    public static event OnGameStateChanged onGameStateChanged;

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        StartGame();
    }

    // ==================== 游戏流程控制 ====================

    /// <summary>
    /// 开始游戏
    /// </summary>
    public void StartGame()
    {
        isPlaying = true;
        isPaused = false;
        isGameOver = false;
        isLevelComplete = false;
        onGameStateChanged?.Invoke(true, false);
        Debug.Log("[GameManager] 游戏开始");
        TeleportPlayerToRandomSpawnPoint();
    }

    /// <summary>
    /// 暂停游戏
    /// </summary>
    public void PauseGame()
    {
        if (!isPlaying) return;
        isPaused = true;
        Time.timeScale = 0f;
        onGameStateChanged?.Invoke(isPlaying, true);
        Debug.Log("[GameManager] 游戏暂停");
    }

    /// <summary>
    /// 恢复游戏
    /// </summary>
    public void ResumeGame()
    {
        if (!isPlaying) return;
        isPaused = false;
        Time.timeScale = 1f;
        onGameStateChanged?.Invoke(true, false);
        Debug.Log("[GameManager] 游戏恢复");
    }

    /// <summary>
    /// 切换暂停状态
    /// </summary>
    public void TogglePause()
    {
        if (isPaused) ResumeGame();
        else PauseGame();
    }

    /// <summary>
    /// 结束游戏（死亡或主动退出）
    /// </summary>
    public void EndGame()
    {
        isPlaying = false;
        isGameOver = true;
        isPaused = false;
        Time.timeScale = 1f;
        onGameStateChanged?.Invoke(false, false);
        Debug.Log("[GameManager] 游戏结束");
    }

    /// <summary>
    /// 重置游戏
    /// </summary>
    public void ResetGame()
    {
        levelCount = 1;
        difficultyMultiplier = 1f;
        hasAliveEnemy = false;
        isGameOver = false;
        isLevelComplete = false;
        isPaused = false;
        Time.timeScale = 1f;

        // 重置金币
        if (AssetManager.instance != null)
        {
            AssetManager.instance.ResetGold();
        }

        StartGame();
        Debug.Log("[GameManager] 游戏重置");
    }

    // ==================== 关卡管理 ====================

    /// <summary>
    /// 进入下一房间/关卡
    /// </summary>
    public void EnterNextRoom()
    {
        levelCount++;
        difficultyMultiplier = 1f + (levelCount - 1) * 0.15f;
        onLevelChanged?.Invoke(levelCount);
        Debug.Log($"[GameManager] 进入第 {levelCount} 关，难度: {difficultyMultiplier:F2}");
    }

    /// <summary>
    /// 进入指定关卡
    /// </summary>
    public void EnterLevel(int level)
    {
        levelCount = Mathf.Max(1, level);
        difficultyMultiplier = 1f + (levelCount - 1) * 0.15f;
        onLevelChanged?.Invoke(levelCount);
    }

    /// <summary>
    /// 获取当前关卡
    /// </summary>
    public int GetCurrentLevel()
    {
        return levelCount;
    }

    /// <summary>
    /// 获取难度倍数
    /// </summary>
    public float GetDifficultyMultiplier()
    {
        return difficultyMultiplier;
    }

    /// <summary>
    /// 检查是否通关
    /// </summary>
    public bool IsLevelComplete()
    {
        return levelCount >= totalLevels;
    }

    /// <summary>
    /// 完成当前关卡判定
    /// </summary>
    public void CompleteCurrentLevel()
    {
        isLevelComplete = true;

        // BOSS死亡时直接显示胜利界面
        Debug.Log("[GameManager] === 通关！ ===");
        ShowVictory();
    }

    /// <summary>
    /// 显示胜利界面
    /// </summary>
    void ShowVictory()
    {
        if (UIManager.instance != null)
        {
            UIManager.instance.ShowVictoryUIDelayed();
        }
    }

    // ==================== 敌人生存状态 ====================

    /// <summary>
    /// 设置是否有存活敌人
    /// </summary>
    public void SetHasAliveEnemy(bool alive)
    {
        hasAliveEnemy = alive;
    }

    /// <summary>
    /// 检查是否所有敌人都死亡
    /// </summary>
    public bool CheckAllEnemiesDefeated()
    {
        return !hasAliveEnemy;
    }

    /// <summary>
    /// 当敌人死亡时调用
    /// </summary>
    public void OnEnemyDefeated()
    {
        // 这里可以添加敌人死亡后的逻辑，比如检查是否全部死亡
        if (CheckAllEnemiesDefeated())
        {
            CompleteCurrentLevel();
        }
    }

    // ==================== UI更新 ====================

    /// <summary>
    /// 更新关卡显示
    /// </summary>
    public void UpdateLevelDisplay()
    {
        if (UIManager.instance != null)
        {
            UIManager.instance.RefreshLevelUI();
        }
    }

    // ==================== 数据保存 ====================

    /// <summary>
    /// 将玩家随机传送到一个出生点位
    /// </summary>
    public void TeleportPlayerToRandomSpawnPoint()
    {
        int randomIndex = Random.Range(0, playerSpawnPoints.Length);
        Transform spawnPoint = playerSpawnPoints[randomIndex];

        PlayerManager.instance.player.position = spawnPoint.position;
    }

    /// <summary>
    /// 获取存档数据
    /// </summary>
    public GameSaveData GetSaveData()
    {
        return new GameSaveData
        {
            levelCount = levelCount,
            totalLevels = totalLevels,
            difficultyMultiplier = difficultyMultiplier
        };
    }

    /// <summary>
    /// 加载存档数据
    /// </summary>
    public void LoadFromSaveData(GameSaveData data)
    {
        levelCount = data.levelCount;
        totalLevels = data.totalLevels;
        difficultyMultiplier = data.difficultyMultiplier;
    }
}

/// <summary>
/// 游戏存档数据结构
/// </summary>
[System.Serializable]
public class GameSaveData
{
    public int levelCount;
    public int totalLevels;
    public float difficultyMultiplier;
}
