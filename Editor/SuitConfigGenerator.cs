using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public class SuitConfigGenerator : EditorWindow
{
    private Vector2 scrollPos;

    [Header("Prefab引用")]
    public GameObject[] suitPrefabs = new GameObject[4];

    [Header("对应的实装数据（必须与Prefab顺序对应）")]
    public ItemData[] suitItemDatas = new ItemData[4];

    [Header("4种Job配置")]
    private JobGearConfig[] configs = new JobGearConfig[4];

    // 当前正在编辑的Job类型（用于从Prefab读取）
    private Jobs readingJob = Jobs.Warrior;
    private int readingPrefabIndex = 0;

    // 各装备最大值
    private int maxMelee = 56, maxShield = 36, maxBow = 36, maxQuiver = 36;
    private int maxStaff = 36, maxDuelistOffhand = 56;
    private int maxArmor = 36, maxHelmet = 37, maxShoulder = 36, maxArm = 36;
    private int maxFeet = 36, maxHair = 24, maxFace = 24;

    private bool[] expandedJobs = new bool[4] { true, true, true, true };
    private int[] maxValues;

    [MenuItem("Tools/套装工具/一键生成套装配置")]
    public static void ShowWindow()
    {
        GetWindow<SuitConfigGenerator>("套装配置工具");
    }

    void OnEnable()
    {
        LoadMaxValues();
        maxValues = new int[] { maxMelee, maxShield, maxBow, maxQuiver, maxStaff, maxDuelistOffhand, maxArmor, maxHelmet, maxShoulder, maxArm, maxFeet, maxHair, maxFace };

        for (int i = 0; i < 4; i++)
        {
            if (configs[i] == null) configs[i] = new JobGearConfig();
        }
    }

    void LoadMaxValues()
    {
        string basePath = "Assets/FantaziaCharacterEditor/Resources/GearsIcons/";
        maxMelee = CountFiles(basePath + "Melee");
        maxShield = CountFiles(basePath + "Shield");
        maxBow = CountFiles(basePath + "Bow");
        maxQuiver = CountFiles(basePath + "Quiver");
        maxStaff = CountFiles(basePath + "Staff");
        maxDuelistOffhand = maxMelee;
        maxArmor = CountFiles(basePath + "Armor");
        maxHelmet = CountFiles(basePath + "Helmet");
        maxShoulder = CountFiles(basePath + "Shoulder");
        maxArm = CountFiles(basePath + "Arm");
        maxFeet = CountFiles(basePath + "Feet");
        maxHair = CountFiles(basePath + "Hair");
        maxFace = CountFiles(basePath + "Face");
    }

    int CountFiles(string folderPath)
    {
        if (!AssetDatabase.IsValidFolder(folderPath)) return 1;
        string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { folderPath });
        return guids.Length > 0 ? guids.Length : 1;
    }

    void OnGUI()
    {
        GUILayout.Label("=== 一键生成套装配置 ===", EditorStyles.boldLabel);

        EditorGUILayout.HelpBox(
            "一键自动读取：\n" +
            "1. 添加套装Prefab到列表\n" +
            "2. 点击'一键读取+生成'按钮\n" +
            "3. 自动读取4种Job配置并保存",
            MessageType.Info);

        EditorGUILayout.Space();

        // 显示实际最大值
        EditorGUILayout.HelpBox(
            $"实际最大值: Melee={maxMelee} Shield={maxShield} Bow={maxBow} Quiver={maxQuiver}\n" +
            $"Staff={maxStaff} Offhand={maxDuelistOffhand} Armor={maxArmor} Helmet={maxHelmet}\n" +
            $"Shoulder={maxShoulder} Arm={maxArm} Feet={maxFeet} Hair={maxHair} Face={maxFace}",
            MessageType.Info);

        EditorGUILayout.Space();

        // 添加刷新按钮
        if (GUILayout.Button("刷新最大值", GUILayout.Height(25)))
        {
            LoadMaxValues();
            maxValues = new int[] { maxMelee, maxShield, maxBow, maxQuiver, maxStaff, maxDuelistOffhand, maxArmor, maxHelmet, maxShoulder, maxArm, maxFeet, maxHair, maxFace };
        }

        EditorGUILayout.Space();

        // Prefab引用和对应的实装数据
        GUILayout.Label("=== 套装Prefab与实装数据 ===", EditorStyles.boldLabel);
        for (int i = 0; i < 4; i++)
        {
            EditorGUILayout.BeginHorizontal();
            suitPrefabs[i] = (GameObject)EditorGUILayout.ObjectField($"套装{i + 1}:", suitPrefabs[i], typeof(GameObject), false);
            suitItemDatas[i] = (ItemData)EditorGUILayout.ObjectField($"实装:", suitItemDatas[i], typeof(ItemData), false);
            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.Space();

        // 一键读取所有Job配置
        GUI.backgroundColor = new Color(1f, 0.8f, 0.8f);
        if (GUILayout.Button("=== 一键读取+生成所有 ===", GUILayout.Height(50)))
        {
            ReadAndGenerateAll();
        }
        GUI.backgroundColor = Color.white;

        EditorGUILayout.Space();

        // 预览区域
        GUILayout.Label("=== 配置预览 ===", EditorStyles.boldLabel);
        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

        // 显示每个Prefab的预览
        for (int prefabIdx = 0; prefabIdx < suitPrefabs.Length; prefabIdx++)
        {
            if (suitPrefabs[prefabIdx] == null) continue;

            string configPath = $"Assets/ScriptableObjects/套装配置/{suitPrefabs[prefabIdx].name}.asset";
            SuitConfigData savedConfig = AssetDatabase.LoadAssetAtPath<SuitConfigData>(configPath);

            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField($"【{suitPrefabs[prefabIdx].name}】", EditorStyles.boldLabel);

            if (savedConfig != null && savedConfig.warriorConfig != null)
            {
                // Warrior
                EditorGUILayout.LabelField($"  Warrior: Melee={savedConfig.warriorConfig.Melee}, Shield={savedConfig.warriorConfig.Shield}");
                // Archer
                EditorGUILayout.LabelField($"  Archer: Bow={savedConfig.archerConfig.Bow}, Quiver={savedConfig.archerConfig.Quiver}");
                // Elementalist
                EditorGUILayout.LabelField($"  Elementalist: Staff={savedConfig.elementalistConfig.Staff}");
                // Duelist
                EditorGUILayout.LabelField($"  Duelist: Melee={savedConfig.duelistConfig.Melee}, Offhand={savedConfig.duelistConfig.DuelistOffhand}");
                // 通用装备
                EditorGUILayout.LabelField($"  通用: Armor={savedConfig.warriorConfig.Armor}, Helmet={savedConfig.warriorConfig.Helmet}");
            }
            else
            {
                EditorGUILayout.LabelField("  (未读取)");
            }

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space();
        }

        EditorGUILayout.EndScrollView();
    }

    void ReadAndGenerateAll()
    {
        int validCount = 0;
        for (int i = 0; i < suitPrefabs.Length; i++)
        {
            if (suitPrefabs[i] == null) continue;
            validCount++;
        }

        if (validCount == 0)
        {
            EditorUtility.DisplayDialog("提示", "请先添加套装Prefab", "确定");
            return;
        }

        EnsureDirectoryExists();

        for (int prefabIdx = 0; prefabIdx < suitPrefabs.Length; prefabIdx++)
        {
            if (suitPrefabs[prefabIdx] == null) continue;

            // 每个Prefab独立的配置数组
            JobGearConfig[] prefabConfigs = new JobGearConfig[4];
            for (int i = 0; i < 4; i++) prefabConfigs[i] = new JobGearConfig();

            // 临时加载Prefab
            string prefabPath = AssetDatabase.GetAssetPath(suitPrefabs[prefabIdx]);
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
            if (prefabRoot == null)
            {
                Debug.LogError($"无法加载Prefab: {suitPrefabs[prefabIdx].name}");
                continue;
            }

            // GearEquipper 上所有4种Job的配置都保存在一起，直接读取即可
            var ge = prefabRoot.GetComponent<GearEquipper>();
            if (ge == null)
            {
                Debug.LogError($"Prefab没有GearEquipper: {suitPrefabs[prefabIdx].name}");
                PrefabUtility.UnloadPrefabContents(prefabRoot);
                continue;
            }

            // Warrior: Melee + Shield + 通用装备
            prefabConfigs[0].Melee = ge.Melee;
            prefabConfigs[0].Shield = ge.Shield;
            prefabConfigs[0].Armor = ge.Armor;
            prefabConfigs[0].Helmet = ge.Helmet;
            prefabConfigs[0].Shoulder = ge.Shoulder;
            prefabConfigs[0].Arm = ge.Arm;
            prefabConfigs[0].Feet = ge.Feet;
            prefabConfigs[0].Hair = ge.Hair;
            prefabConfigs[0].Face = ge.Face;

            // Archer: Bow + Quiver + 通用装备
            prefabConfigs[1].Bow = ge.Bow;
            prefabConfigs[1].Quiver = ge.Quiver;
            prefabConfigs[1].Armor = ge.Armor;
            prefabConfigs[1].Helmet = ge.Helmet;
            prefabConfigs[1].Shoulder = ge.Shoulder;
            prefabConfigs[1].Arm = ge.Arm;
            prefabConfigs[1].Feet = ge.Feet;
            prefabConfigs[1].Hair = ge.Hair;
            prefabConfigs[1].Face = ge.Face;

            // Elementalist: Staff + 通用装备
            prefabConfigs[2].Staff = ge.Staff;
            prefabConfigs[2].Armor = ge.Armor;
            prefabConfigs[2].Helmet = ge.Helmet;
            prefabConfigs[2].Shoulder = ge.Shoulder;
            prefabConfigs[2].Arm = ge.Arm;
            prefabConfigs[2].Feet = ge.Feet;
            prefabConfigs[2].Hair = ge.Hair;
            prefabConfigs[2].Face = ge.Face;

            // Duelist: Melee + DuelistOffhand + 通用装备
            prefabConfigs[3].Melee = ge.Melee;
            prefabConfigs[3].DuelistOffhand = ge.DuelistOffhand;
            prefabConfigs[3].Armor = ge.Armor;
            prefabConfigs[3].Helmet = ge.Helmet;
            prefabConfigs[3].Shoulder = ge.Shoulder;
            prefabConfigs[3].Arm = ge.Arm;
            prefabConfigs[3].Feet = ge.Feet;
            prefabConfigs[3].Hair = ge.Hair;
            prefabConfigs[3].Face = ge.Face;

            PrefabUtility.UnloadPrefabContents(prefabRoot);

            // 打印读取的数据（调试用）
            Debug.Log($"[读取] {suitPrefabs[prefabIdx].name}: Warrior(Melee={prefabConfigs[0].Melee}, Shield={prefabConfigs[0].Shield}) " +
                       $"Archer(Bow={prefabConfigs[1].Bow}, Quiver={prefabConfigs[1].Quiver}) " +
                       $"Elementalist(Staff={prefabConfigs[2].Staff}) Duelist(Melee={prefabConfigs[3].Melee}, Offhand={prefabConfigs[3].DuelistOffhand})");

            // 保存到ScriptableObject
            string configPath = $"Assets/ScriptableObjects/套装配置/{suitPrefabs[prefabIdx].name}.asset";
            SuitConfigData config = AssetDatabase.LoadAssetAtPath<SuitConfigData>(configPath);

            if (config == null)
            {
                config = CreateInstance<SuitConfigData>();
                AssetDatabase.CreateAsset(config, configPath);
            }

            config.warriorConfig = prefabConfigs[0];
            config.archerConfig = prefabConfigs[1];
            config.elementalistConfig = prefabConfigs[2];
            config.duelistConfig = prefabConfigs[3];
            config.suitItemData = prefabIdx < suitItemDatas.Length ? suitItemDatas[prefabIdx] : null;

            EditorUtility.SetDirty(config);
            Debug.Log($"[生成] {suitPrefabs[prefabIdx].name} - 4种Job配置已保存, 实装数据: {config.suitItemData?.itemName ?? "无"}");
        }

        AssetDatabase.SaveAssets();

        EditorUtility.DisplayDialog("完成", $"已一键读取并生成 {validCount} 个套装的4种Job配置\n" +
            "保存位置: Assets/ScriptableObjects/套装配置/", "确定");
    }

    void DrawJobPreview(int index, string label)
    {
        if (configs[index] == null || configs[index].IsEmpty())
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField($"{label}: 未读取");
            EditorGUILayout.EndVertical();
            return;
        }

        EditorGUILayout.BeginVertical("box");
        EditorGUILayout.LabelField($"{label}:", EditorStyles.boldLabel);

        var cfg = configs[index];
        string[] weapons = GetWeaponNames(index, cfg);
        string[] armors = GetArmorNames(cfg);

        EditorGUILayout.LabelField($"  武器: {string.Join(", ", weapons)}");
        EditorGUILayout.LabelField($"  防具: {string.Join(", ", armors)}");
        EditorGUILayout.LabelField($"  外观: Hair={cfg.Hair}, Face={cfg.Face}");

        EditorGUILayout.EndVertical();
    }

    string[] GetWeaponNames(int jobIndex, JobGearConfig cfg)
    {
        var names = new System.Collections.Generic.List<string>();
        switch (jobIndex)
        {
            case 0: // Warrior
                if (cfg.Melee > 0) names.Add($"Melee={cfg.Melee}");
                if (cfg.Shield > 0) names.Add($"Shield={cfg.Shield}");
                break;
            case 1: // Archer
                if (cfg.Bow > 0) names.Add($"Bow={cfg.Bow}");
                if (cfg.Quiver > 0) names.Add($"Quiver={cfg.Quiver}");
                break;
            case 2: // Elementalist
                if (cfg.Staff > 0) names.Add($"Staff={cfg.Staff}");
                break;
            case 3: // Duelist
                if (cfg.Melee > 0) names.Add($"Melee={cfg.Melee}");
                if (cfg.DuelistOffhand > 0) names.Add($"Offhand={cfg.DuelistOffhand}");
                break;
        }
        return names.ToArray();
    }

    string[] GetArmorNames(JobGearConfig cfg)
    {
        return new string[] {
            $"Armor={cfg.Armor}", $"Helmet={cfg.Helmet}",
            $"Shoulder={cfg.Shoulder}", $"Arm={cfg.Arm}", $"Feet={cfg.Feet}"
        };
    }

    void EnsureDirectoryExists()
    {
        string dir = "Assets/ScriptableObjects/套装配置";
        if (!AssetDatabase.IsValidFolder(dir))
        {
            string parent = "Assets/ScriptableObjects";
            if (!AssetDatabase.IsValidFolder(parent))
            {
                AssetDatabase.CreateFolder("Assets", "ScriptableObjects");
            }
            AssetDatabase.CreateFolder(parent, "套装配置");
        }
    }
}
