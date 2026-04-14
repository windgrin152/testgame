using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 游戏UI管理器，负责刷新金币、关卡、背包、装备栏、暂停菜单等UI显示
/// </summary>
public class UIManager : MonoBehaviour
{
    /// <summary>单例实例</summary>
    public static UIManager instance;

    /// <summary>金币数量文本</summary>
    [Header("金币UI - 金币文本")]
    public Text goldText;

    /// <summary>金币图标</summary>
    [Header("金币UI - 金币图标")]
    public Image goldIcon;

    /// <summary>关卡文本</summary>
    [Header("关卡UI - 关卡文本")]
    public Text levelText;

    /// <summary>血瓶数量文本</summary>
    [Header("药水UI - 血瓶数量文本")]
    public Text healthPotionCountText;

    /// <summary>蓝瓶数量文本</summary>
    [Header("药水UI - 蓝瓶数量文本")]
    public Text manaPotionCountText;

    /// <summary>血瓶图标</summary>
    [Header("药水UI - 血瓶图标")]
    public Image healthPotionIcon;

    /// <summary>蓝瓶图标</summary>
    [Header("药水UI - 蓝瓶图标")]
    public Image manaPotionIcon;

    /// <summary>装备栏图标数组（0=近战、1=远程、2=魔法）</summary>
    [Header("装备栏UI - 装备图标")]
    public Image[] equipSlotImages;

    /// <summary>快捷栏管理器引用</summary>
    [Header("快捷栏UI - 快捷栏管理器")]
    public QuickSlotManager quickSlotManager;

    /// <summary>商店提示面板</summary>
    [Header("商店UI - 商店提示")]
    public GameObject shopPrompt;

    /// <summary>背包管理器</summary>
    [Header("背包UI")]
    public BackpackManager backpackManager;

    /// <summary>暂停菜单面板</summary>
    [Header("暂停菜单UI")]
    public GameObject pausePanel;

    /// <summary>胜利面板</summary>
    [Header("胜利UI")]
    public GameObject victoryPanel;

    /// <summary>胜利面板返回主菜单按钮</summary>
    public Button victoryQuitButton;

    /// <summary>继续游戏按钮</summary>
    [Header("暂停菜单按钮")]
    public Button continueButton;

    /// <summary>重新开始按钮</summary>
    public Button restartButton;

    /// <summary>返回主菜单按钮</summary>
    public Button quitButton;

    /// <summary>暂停状态</summary>
    [HideInInspector]
    public bool isPaused;

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        RefreshGoldUI();
        RefreshLevelUI();
        RefreshQuickSlotsUI();

        // 默认隐藏暂停面板
        if (pausePanel != null)
            pausePanel.SetActive(false);

        // 默认隐藏胜利面板
        if (victoryPanel != null)
            victoryPanel.SetActive(false);

        // 注册暂停菜单按钮事件
        RegisterPauseMenuButtons();

        // 注册胜利面板按钮事件
        RegisterVictoryButtons();
    }

    /// <summary>注册暂停菜单按钮的点击事件</summary>
    void RegisterPauseMenuButtons()
    {
        if (continueButton != null)
            continueButton.onClick.AddListener(ResumeGame);

        if (restartButton != null)
            restartButton.onClick.AddListener(RestartLevel);

        if (quitButton != null)
            quitButton.onClick.AddListener(ReturnToMainMenu);
    }

    /// <summary>注册胜利面板按钮的点击事件</summary>
    void RegisterVictoryButtons()
    {
        if (victoryQuitButton != null)
            victoryQuitButton.onClick.AddListener(OnVictoryQuitClicked);
    }

    /// <summary>胜利面板返回按钮点击事件</summary>
    void OnVictoryQuitClicked()
    {
        Debug.Log("[UIManager] 胜利面板点击返回主菜单");
        ReturnToMainMenu();
    }

    void Update()
    {
        // ESC键切换暂停
        if (Input.GetKeyDown(KeyCode.Escape))
            TogglePause();
    }

    // ==================== 暂停菜单功能 ====================

    /// <summary>切换暂停状态</summary>
    public void TogglePause()
    {
        isPaused = !isPaused;

        if (pausePanel != null)
            pausePanel.SetActive(isPaused);

        if (isPaused)
        {
            Time.timeScale = 0f;
            Debug.Log("[UIManager] 游戏暂停");
        }
        else
        {
            Time.timeScale = 1f;
            Debug.Log("[UIManager] 游戏继续");
        }
    }

    /// <summary>继续游戏 - 恢复游戏并关闭暂停界面</summary>
    public void ResumeGame()
    {
        if (!isPaused) return;

        isPaused = false;
        Time.timeScale = 1f;

        if (pausePanel != null)
            pausePanel.SetActive(false);

        Debug.Log("[UIManager] 继续游戏");
    }

    /// <summary>重新开始 - 恢复时间后加载当前场景</summary>
    public void RestartLevel()
    {
        Time.timeScale = 1f;
        Debug.Log("[UIManager] 重新开始");
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>返回主菜单 - 恢复时间后加载主菜单场景</summary>
    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        Debug.Log("[UIManager] 返回主菜单");

        if (GameData.instance != null)
            GameData.instance.ResetRun();

        SceneManager.LoadScene(0);
    }

    /// <summary>刷新金币显示</summary>
    public void RefreshGoldUI()
    {
        if (goldText == null) return;
        if (GameData.instance == null) return;
        goldText.text = GameData.instance.gold.ToString();
    }

    /// <summary>刷新关卡显示</summary>
    public void RefreshLevelUI()
    {
        if (levelText == null) return;
        if (GameData.instance == null) return;
        levelText.text = "关卡 " + GameData.instance.levelCount;
    }

    /// <summary>刷新装备栏图标显示</summary>
    public void RefreshEquipUI()
    {
        if (BackpackManager.instance == null) return;
        if (equipSlotImages == null || equipSlotImages.Length == 0) return;

        ItemData melee = BackpackManager.instance.equippedMelee;
        equipSlotImages[0].sprite = melee != null ? melee.icon : null;
        equipSlotImages[0].enabled = melee != null && melee.icon != null;
    }

    /// <summary>刷新快捷栏显示</summary>
    public void RefreshQuickSlotsUI()
    {
        QuickSlotManager.instance?.Refresh();
    }

    /// <summary>显示或隐藏商店提示面板</summary>
    public void ShowShopPrompt(bool show)
    {
        if (shopPrompt != null)
            shopPrompt.SetActive(show);
    }

    /// <summary>显示胜利界面</summary>
    public void ShowVictoryUI()
    {
        if (victoryPanel != null)
        {
            victoryPanel.SetActive(true);
            Time.timeScale = 0f;
            Debug.Log("[UIManager] 显示胜利界面");
        }
        else
        {
            Debug.LogWarning("[UIManager] 胜利面板未设置！");
        }
    }

    /// <summary>延迟显示胜利界面（协程，延迟1.5秒）</summary>
    public void ShowVictoryUIDelayed()
    {
        StartCoroutine(ShowVictoryUICoroutine());
    }

    private System.Collections.IEnumerator ShowVictoryUICoroutine()
    {
        yield return new WaitForSeconds(1.5f);
        ShowVictoryUI();
    }

    /// <summary>隐藏胜利界面</summary>
    public void HideVictoryUI()
    {
        if (victoryPanel != null)
        {
            victoryPanel.SetActive(false);
            Time.timeScale = 1f;
            Debug.Log("[UIManager] 隐藏胜利界面");
        }
    }

    /// <summary>打开背包界面（Tab键）</summary>
    public void OpenInventory()
    {
        if (backpackManager != null)
        {
            backpackManager.OpenInventory();
        }
    }

    /// <summary>关闭背包界面</summary>
    public void CloseInventory()
    {
        if (backpackManager != null)
        {
            backpackManager.CloseInventory();
        }
    }

    /// <summary>切换背包开关状态</summary>
    public void ToggleInventory()
    {
        if (backpackManager != null)
        {
            backpackManager.ToggleInventory();
        }
    }
}
