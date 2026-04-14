using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(SuitConfigData))]
public class SuitConfigDataEditor : Editor
{
    private SuitConfigData data;
    private bool[] expandedJobs = new bool[4] { true, true, true, true };

    // 各装备最大值
    private int maxMelee = 56, maxShield = 36, maxBow = 36, maxQuiver = 36;
    private int maxStaff = 36, maxDuelistOffhand = 56;
    private int maxArmor = 36, maxHelmet = 37, maxShoulder = 36, maxArm = 36;
    private int maxFeet = 36, maxHair = 24, maxFace = 24;

    void OnEnable()
    {
        data = (SuitConfigData)target;
        LoadMaxValues();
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

    public override void OnInspectorGUI()
    {
        Undo.RecordObject(data, "SuitConfig Changes");
        EditorGUI.BeginChangeCheck();

        // 套装基本信息 - 来自关联的实装数据
        EditorGUILayout.LabelField("=== 套装信息（来自实装数据）===", EditorStyles.boldLabel);
        data.suitItemData = (ItemData)EditorGUILayout.ObjectField("实装数据", data.suitItemData, typeof(ItemData), false);

        // 显示实装数据的信息
        if (data.suitItemData != null)
        {
            EditorGUILayout.LabelField($"ID: {data.suitItemData.id}");
            EditorGUILayout.LabelField($"名称: {data.suitItemData.itemName}");
            EditorGUILayout.LabelField($"价格: {data.suitItemData.price} 金币");
            EditorGUILayout.LabelField($"生命加成: +{data.suitItemData.extraHp}");
            EditorGUILayout.LabelField($"攻击加成: +{data.suitItemData.extraAtk}");
            EditorGUILayout.LabelField($"魔法加成: +{data.suitItemData.extraMana}");
        }
        else
        {
            EditorGUILayout.HelpBox("请关联实装数据以获取套装信息", MessageType.Warning);
        }

        EditorGUILayout.Space();

        // 显示实际最大值
        EditorGUILayout.HelpBox(
            $"实际最大值: Melee={maxMelee} Shield={maxShield} Bow={maxBow} Quiver={maxQuiver}\n" +
            $"Staff={maxStaff} Offhand={maxDuelistOffhand} Armor={maxArmor} Helmet={maxHelmet}\n" +
            $"Shoulder={maxShoulder} Arm={maxArm} Feet={maxFeet} Hair={maxHair} Face={maxFace}",
            MessageType.Info);

        EditorGUILayout.Space();

        // 4种Job形态配置
        EditorGUILayout.LabelField("=== 4种Job形态配置 ===", EditorStyles.boldLabel);

        DrawJobConfig("战士(Warrior)", ref data.warriorConfig, Jobs.Warrior, 0);
        DrawJobConfig("弓箭手(Archer)", ref data.archerConfig, Jobs.Archer, 1);
        DrawJobConfig("元素师(Elementalist)", ref data.elementalistConfig, Jobs.Elementalist, 2);
        DrawJobConfig("双巧(Duelist)", ref data.duelistConfig, Jobs.Duelist, 3);

        if (EditorGUI.EndChangeCheck())
        {
            EditorUtility.SetDirty(data);
        }
    }

    void DrawJobConfig(string label, ref JobGearConfig config, Jobs job, int index)
    {
        if (config == null) config = new JobGearConfig();

        EditorGUILayout.BeginVertical("box");
        expandedJobs[index] = EditorGUILayout.Foldout(expandedJobs[index], label, true);

        if (expandedJobs[index])
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("随机", GUILayout.Width(50)))
            {
                int[] maxVals = new int[] { maxMelee, maxShield, maxBow, maxQuiver, maxStaff, maxDuelistOffhand, maxArmor, maxHelmet, maxShoulder, maxArm, maxFeet, maxHair, maxFace };
                config.Randomize(maxVals);
            }
            if (GUILayout.Button("重置", GUILayout.Width(50)))
            {
                config = new JobGearConfig();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();

            // 武器配置
            EditorGUILayout.LabelField("武器:", EditorStyles.boldLabel);
            if (job == Jobs.Warrior || job == Jobs.Duelist)
            {
                config.Melee = EditorGUILayout.IntSlider("  Melee", config.Melee, 0, Mathf.Max(1, maxMelee - 1));
            }
            if (job == Jobs.Warrior)
            {
                config.Shield = EditorGUILayout.IntSlider("  Shield", config.Shield, 0, Mathf.Max(1, maxShield - 1));
            }
            if (job == Jobs.Archer)
            {
                config.Bow = EditorGUILayout.IntSlider("  Bow", config.Bow, 0, Mathf.Max(1, maxBow - 1));
                config.Quiver = EditorGUILayout.IntSlider("  Quiver", config.Quiver, 0, Mathf.Max(1, maxQuiver - 1));
            }
            if (job == Jobs.Elementalist)
            {
                config.Staff = EditorGUILayout.IntSlider("  Staff", config.Staff, 0, Mathf.Max(1, maxStaff - 1));
            }
            if (job == Jobs.Duelist)
            {
                config.DuelistOffhand = EditorGUILayout.IntSlider("  Offhand", config.DuelistOffhand, 0, Mathf.Max(1, maxDuelistOffhand - 1));
            }

            EditorGUILayout.Space();

            // 通用防具
            EditorGUILayout.LabelField("防具:", EditorStyles.boldLabel);
            config.Armor = EditorGUILayout.IntSlider("  Armor", config.Armor, 0, Mathf.Max(1, maxArmor - 1));
            config.Helmet = EditorGUILayout.IntSlider("  Helmet", config.Helmet, 0, Mathf.Max(1, maxHelmet - 1));
            config.Shoulder = EditorGUILayout.IntSlider("  Shoulder", config.Shoulder, 0, Mathf.Max(1, maxShoulder - 1));
            config.Arm = EditorGUILayout.IntSlider("  Arm", config.Arm, 0, Mathf.Max(1, maxArm - 1));
            config.Feet = EditorGUILayout.IntSlider("  Feet", config.Feet, 0, Mathf.Max(1, maxFeet - 1));

            EditorGUILayout.Space();

            // 外观
            EditorGUILayout.LabelField("外观:", EditorStyles.boldLabel);
            config.Hair = EditorGUILayout.IntSlider("  Hair", config.Hair, 0, Mathf.Max(1, maxHair - 1));
            config.Face = EditorGUILayout.IntSlider("  Face", config.Face, 0, Mathf.Max(1, maxFace - 1));
        }

        EditorGUILayout.EndVertical();
    }
}
