using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using Spine;
using Spine.Unity;
using System.Linq;

[CustomEditor(typeof(GearEquipper))]
public class GearEquipperEditor : Editor
{
    GearEquipper GE;

    // 动态获取的最大值（实际文件数量）
    private int maxMelee = 56, maxShield = 36, maxBow = 36, maxQuiver = 36;
    private int maxStaff = 36, maxDuelistOffhand = 56;
    private int maxArmor = 36, maxHelmet = 37, maxShoulder = 36, maxArm = 36;
    private int maxFeet = 36, maxHair = 24, maxFace = 24;

    public void OnEnable()
    {
        GE = (GearEquipper)target;
        LoadMaxValuesFromFiles();
        GE.ApplySkinChanges();
    }

    void LoadMaxValuesFromFiles()
    {
        // 使用AssetDatabase获取实际文件数量
        string basePath = "Assets/FantaziaCharacterEditor/Resources/GearsIcons/";

        maxMelee = CountFiles(basePath + "Melee");
        maxShield = CountFiles(basePath + "Shield");
        maxBow = CountFiles(basePath + "Bow");
        maxQuiver = CountFiles(basePath + "Quiver");
        maxStaff = CountFiles(basePath + "Staff");
        maxDuelistOffhand = maxMelee; // DuelistOffhand复用Melee的资源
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
        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            Debug.LogWarning($"[GearEquipperEditor] 文件夹不存在: {folderPath}");
            return 1;
        }

        string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { folderPath });
        int count = guids.Length;
        return count > 0 ? count : 1;
    }

    public override void OnInspectorGUI()
    {
        Undo.RecordObject(GE, "Character Changes");
        EditorGUI.BeginChangeCheck();

        // 顶部显示实际最大值参考
        EditorGUILayout.HelpBox(
            $"实际最大值: Melee={maxMelee} Shield={maxShield} Bow={maxBow} Quiver={maxQuiver}\n" +
            $"Staff={maxStaff} Offhand={maxDuelistOffhand} Armor={maxArmor} Helmet={maxHelmet}\n" +
            $"Shoulder={maxShoulder} Arm={maxArm} Feet={maxFeet} Hair={maxHair} Face={maxFace}",
            MessageType.Info);

        if (GUILayout.Button("刷新最大值", GUILayout.Height(25)))
        {
            LoadMaxValuesFromFiles();
        }

        EditorGUILayout.Space();

        GE.Job = (Jobs)EditorGUILayout.EnumPopup("Job", GE.Job);

        if (GE.Job == Jobs.Warrior)
        {
            GE.Melee = EditorGUILayout.IntSlider("Melee", GE.Melee, 0, Mathf.Max(1, maxMelee - 1));
            GE.Shield = EditorGUILayout.IntSlider("Shield", GE.Shield, 0, Mathf.Max(1, maxShield - 1));
        }
        else if (GE.Job == Jobs.Archer)
        {
            GE.Bow = EditorGUILayout.IntSlider("Bow", GE.Bow, 0, Mathf.Max(1, maxBow - 1));
            GE.Quiver = EditorGUILayout.IntSlider("Quiver", GE.Quiver, 0, Mathf.Max(1, maxQuiver - 1));
        }
        else if (GE.Job == Jobs.Elementalist)
        {
            GE.Staff = EditorGUILayout.IntSlider("Staff", GE.Staff, 0, Mathf.Max(1, maxStaff - 1));
        }
        else if (GE.Job == Jobs.Duelist)
        {
            GE.Melee = EditorGUILayout.IntSlider("Melee", GE.Melee, 0, Mathf.Max(1, maxMelee - 1));
            GE.DuelistOffhand = EditorGUILayout.IntSlider("Offhand", GE.DuelistOffhand, 0, Mathf.Max(1, maxDuelistOffhand - 1));
        }

        // 通用装备（所有Job都有）
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("=== 通用装备 ===", EditorStyles.boldLabel);
        GE.Armor = EditorGUILayout.IntSlider("Armor", GE.Armor, 0, Mathf.Max(1, maxArmor - 1));
        GE.Helmet = EditorGUILayout.IntSlider("Helmet", GE.Helmet, 0, Mathf.Max(1, maxHelmet - 1));
        GE.Shoulder = EditorGUILayout.IntSlider("Shoulder", GE.Shoulder, 0, Mathf.Max(1, maxShoulder - 1));
        GE.Arm = EditorGUILayout.IntSlider("Arm", GE.Arm, 0, Mathf.Max(1, maxArm - 1));
        GE.Feet = EditorGUILayout.IntSlider("Feet", GE.Feet, 0, Mathf.Max(1, maxFeet - 1));
        GE.Hair = EditorGUILayout.IntSlider("Hair", GE.Hair, 0, Mathf.Max(1, maxHair - 1));
        GE.Face = EditorGUILayout.IntSlider("Face", GE.Face, 0, Mathf.Max(1, maxFace - 1));

        GUILayout.Space(10);

        GE.IsAutoUpdate = EditorGUILayout.Toggle("Auto Apply Gear", GE.IsAutoUpdate);

        if (GE.IsAutoUpdate == false)
        {
            GUILayout.BeginHorizontal();
            GUI.backgroundColor = new Color(0.9f, 1, 0.9f);
            if (GUILayout.Button("Apply Gear on Character", GUILayout.Height(30)))
            {
                GE.ApplySkinChanges();
            }
            GUILayout.EndHorizontal();
        }
        else
        {
            if (GUI.changed && GE != null)
            {
                GE.ApplySkinChanges();
            }
        }

        if (GUI.changed && GE != null)
        {
            EditorUtility.SetDirty(GE);
        }

        if (EditorGUI.EndChangeCheck())
        {
            Undo.FlushUndoRecordObjects();
        }
    }
}
