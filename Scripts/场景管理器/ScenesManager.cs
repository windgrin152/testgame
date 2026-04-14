using UnityEngine;
using UnityEngine.SceneManagement;

public class ScenesManager : MonoBehaviour
{
    // 退出游戏
    public void Exit()
    {
        Application.Quit();
    }

    // 重新加载当前场景（通过场景名称）
    public void ReloadCurrentLevelName()
    {
        Time.timeScale = 1f;
        string currentSceneName = SceneManager.GetActiveScene().name;
        SceneManager.LoadScene(currentSceneName);
    }

    // 重新加载当前场景（通过场景构建索引）
    public void ReloadCurrentLevelbuildIndex()
    {
        Time.timeScale = 1f;
        int currentSceneIndex = SceneManager.GetActiveScene().buildIndex;
        SceneManager.LoadScene(currentSceneIndex);
    }

    // 加载下一个场景（当前场景索引+1）
    public void ReloadCurrentLevelbuildIndexAdd()
    {
        Time.timeScale = 1f;
        int currentSceneIndex = SceneManager.GetActiveScene().buildIndex;
    }

    // 加载下一个场景（当前场景索引+1）
    public void ReloadCurrentLevelbuildIndereRuce()
    {
        Time.timeScale = 1f;
        int currentSceneIndex = SceneManager.GetActiveScene().buildIndex;
        SceneManager.LoadScene(currentSceneIndex - 1);
    }

    // 加载指定索引的场景
    public void ReloadCurrentLevelbuildIndexNumber(int index)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(index);
    }

    // 加载指定名称的场景
    public void ReloadCurrentLevelNames(string scenesName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(scenesName);
    }

    // 加载指定名称的场景
    public void ReloadCurrentLevelNamesKey()
    {
        Time.timeScale = 1f;
    }
}