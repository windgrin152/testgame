#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 编辑器菜单：一键创建缺失 UI（中文命名）并执行 GameSceneSetup 绑定。
/// </summary>
public static class GameSceneSetupEditor
{
    const string MenuPath = "地宫冒险/一键配置场景（创建缺失UI并绑定）";

    [MenuItem(MenuPath)]
    static void RunSetup()
    {
        var canvas = Object.FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("提示", "场景中请先有一个 Canvas。", "确定");
            return;
        }

        EnsureEventSystem();

        Transform root = canvas.transform;
        Transform ext = FindOrCreate(root, "游戏扩展UI");

        // 金币、关卡
        CreateTextIfMissing(ext, "金币数字", "0", new Vector2(-80, -40), TextAnchor.MiddleLeft);
        CreateTextIfMissing(ext, "关卡文本", "关卡 1", new Vector2(80, -40), TextAnchor.MiddleRight);

        // 装备三槽（仅占位 Image，无图时透明）
        Transform equipBar = FindOrCreate(ext, "装备栏三槽");
        SetStretch(equipBar as RectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 120), new Vector2(200, 40));
        CreateImageSlotIfMissing(equipBar, "装备槽_近战", -70);
        CreateImageSlotIfMissing(equipBar, "装备槽_远程", 0);
        CreateImageSlotIfMissing(equipBar, "装备槽_法术", 70);

        // 暂停菜单（全屏半透明）
        Transform pauseRoot = FindOrCreate(ext, "暂停菜单");
        var pauseRt = pauseRoot.GetComponent<RectTransform>();
        if (pauseRt != null)
        {
            SetStretchFull(pauseRt);
            pauseRoot.SetAsLastSibling(); // UI 最上层
        }
        var pauseImg = pauseRoot.GetComponent<Image>();
        if (pauseImg == null) pauseImg = pauseRoot.gameObject.AddComponent<Image>();
        pauseImg.color = new Color(0, 0, 0, 0.65f);
        pauseRoot.gameObject.SetActive(false);

        CreateButtonIfMissing(pauseRoot, "继续游戏", new Vector2(0, 40), () => { });
        CreateButtonIfMissing(pauseRoot, "重新开始", new Vector2(0, -20), () => { });
        CreateButtonIfMissing(pauseRoot, "返回主菜单", new Vector2(0, -80), () => { });

        CreateTextIfMissing(pauseRoot, "暂停标题", "游戏已暂停", new Vector2(0, 120), TextAnchor.MiddleCenter, 28);

        // 编辑器里绑定按钮持久化监听（保存到场景）
        var ui = Object.FindObjectOfType<UIManager>();
        if (ui != null)
        {
            WirePersistentButton(FindDeep(root, "继续游戏"), ui, nameof(UIManager.ResumeGame));
            WirePersistentButton(FindDeep(root, "重新开始"), ui, nameof(UIManager.RestartLevel));
            WirePersistentButton(FindDeep(root, "返回主菜单"), ui, nameof(UIManager.ReturnToMainMenu));
        }

        EditorUtility.SetDirty(canvas.gameObject);
        if (!Application.isPlaying)
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());

        Debug.Log("[地宫冒险] 一键配置完成。HealthBar（HpGauge 等 Image 填充条）与 Shortcuts（Slot1～8）无需改名，运行 GameSceneSetup 执行一键绑定即可。");
    }

    static void EnsureEventSystem()
    {
        if (Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() != null) return;
        var es = new GameObject("EventSystem");
        es.AddComponent<UnityEngine.EventSystems.EventSystem>();
        es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
    }

    static Transform FindOrCreate(Transform parent, string name)
    {
        var t = FindDeep(parent, name);
        if (t != null) return t;
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.localScale = Vector3.one;
        return go.transform;
    }

    static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            var f = FindDeep(root.GetChild(i), name);
            if (f != null) return f;
        }
        return null;
    }

    static void SetStretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static void SetStretch(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size)
    {
        if (rt == null) return;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
    }

    static void CreateTextIfMissing(Transform parent, string name, string content, Vector2 pos, TextAnchor align, int fontSize = 22)
    {
        if (FindDeep(parent, name) != null) return;
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(200, 36);

        var text = go.AddComponent<Text>();
        text.text = content;
        text.alignment = align;
        text.fontSize = fontSize;
        text.color = Color.white;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (text.font == null)
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
    }

    static void CreateImageSlotIfMissing(Transform parent, string name, float xOffset)
    {
        if (FindDeep(parent, name) != null) return;
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(48, 48);
        rt.anchoredPosition = new Vector2(xOffset, 0);

        var img = go.AddComponent<Image>();
        img.color = new Color(1, 1, 1, 0.25f);
    }

    static void CreateButtonIfMissing(Transform parent, string name, Vector2 pos, UnityEngine.Events.UnityAction placeholder)
    {
        if (FindDeep(parent, name) != null) return;
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(160, 40);
        rt.anchoredPosition = pos;

        var img = go.AddComponent<Image>();
        img.color = new Color(0.25f, 0.45f, 0.75f, 1f);

        var btn = go.AddComponent<Button>();

        var textGo = new GameObject("Text", typeof(RectTransform));
        textGo.transform.SetParent(go.transform, false);
        var trt = textGo.GetComponent<RectTransform>();
        SetStretchFull(trt);
        var text = textGo.AddComponent<Text>();
        text.text = name;
        text.alignment = TextAnchor.MiddleCenter;
        text.fontSize = 18;
        text.color = Color.white;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (text.font == null)
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
    }

    /// <summary>把按钮 OnClick 持久化绑定到 UIManager。</summary>
    static void WirePersistentButton(Transform t, UIManager ui, string methodName)
    {
        if (t == null || ui == null) return;
        var btn = t.GetComponent<Button>();
        if (btn == null) return;

        for (int i = btn.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(btn.onClick, i);

        switch (methodName)
        {
            case nameof(UIManager.ResumeGame):
                UnityEventTools.AddPersistentListener(btn.onClick, ui.ResumeGame);
                break;
            case nameof(UIManager.RestartLevel):
                UnityEventTools.AddPersistentListener(btn.onClick, ui.RestartLevel);
                break;
            case nameof(UIManager.ReturnToMainMenu):
                UnityEventTools.AddPersistentListener(btn.onClick, ui.ReturnToMainMenu);
                break;
        }
        EditorUtility.SetDirty(btn);
    }
}
#endif
