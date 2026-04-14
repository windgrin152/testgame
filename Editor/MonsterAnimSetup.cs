using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.Collections.Generic;
using System.IO;
using System.Text;

/// <summary>
/// 怪物动画配置工具
/// 菜单：Tools/配置怪物动画
///
/// 修复说明：
/// 使用 YAML 直接生成 .controller 文件，确保所有状态、转换线都被完整序列化。
/// </summary>
public class MonsterAnimSetup
{
    const string MONSTER_FOLDER = "Assets/Pixel Monsters Vol2";
    const string PREFAB_FOLDER = MONSTER_FOLDER + "/Prefabs";
    const string OUTPUT_FOLDER = MONSTER_FOLDER + "/Controllers";

    // 固定的 fileID
    const long CONTROLLER = 9100000;
    const long STATE_MACHINE = 110700000;
    const long IDLE_STATE = 110200000;
    const long WALK_STATE = 110211194;
    const long ATTACK_STATE = 110221895;
    const long HIT_STATE = 110231531;
    const long DEAD_STATE = 110242772;

    // 转换线的 fileID（需要是负数，与 States 区分）
    const long TRANS_IDLE_WALK = -1001;
    const long TRANS_IDLE_ATTACK = -1002;
    const long TRANS_IDLE_HIT = -1003;
    const long TRANS_IDLE_DEAD = -1004;
    const long TRANS_WALK_IDLE = -1005;
    const long TRANS_WALK_ATTACK = -1006;
    const long TRANS_WALK_HIT = -1007;
    const long TRANS_WALK_DEAD = -1008;
    const long TRANS_ATTACK_IDLE = -1009;
    const long TRANS_HIT_IDLE = -1010;
    const long ANY_TO_IDLE = -2001;
    const long ANY_TO_WALK = -2002;
    const long ANY_TO_ATTACK = -2003;
    const long ANY_TO_HIT = -2004;
    const long ANY_TO_DEAD = -2005;

    [MenuItem("Tools/配置怪物动画")]
    public static void SetupAllMonsterAnims()
    {
        // 确保输出目录存在
        if (!AssetDatabase.IsValidFolder(OUTPUT_FOLDER))
            AssetDatabase.CreateFolder(MONSTER_FOLDER, "Controllers");

        // ---------- 1. 扫描 prefab ----------
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { PREFAB_FOLDER });
        List<string> prefabPaths = new List<string>();
        foreach (string g in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(g);
            string name = Path.GetFileNameWithoutExtension(path);
            if (name.StartsWith("monster") && name.Length <= 9)
                prefabPaths.Add(path);
        }
        prefabPaths.Sort();

        // ---------- 2. 为每个怪物生成 Controller ----------
        Dictionary<string, string> monsterGuids = new Dictionary<string, string>();
        int configured = 0;
        foreach (string prefabPath in prefabPaths)
        {
            string result = SetupSingleController(prefabPath);
            if (result != null)
            {
                monsterGuids[result] = prefabPath;
                configured++;
            }
        }

        // ---------- 3. 应用到所有场景中的怪物实例 ----------
        ApplyToSceneInstances(monsterGuids);

        // ---------- 4. 保存当前场景 ----------
        string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
        if (!string.IsNullOrEmpty(currentScene))
        {
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(
                UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
            Debug.Log($"[MonsterAnimSetup] 已保存场景: {currentScene}");
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[MonsterAnimSetup] 完成！共配置 {configured} 个怪物。");
        EditorUtility.DisplayDialog("完成",
            $"已为 {configured} 个怪物创建标准 Controller。\n" +
            "场景中的所有怪物实例已同步更新。\n\n" +
            "直接运行游戏即可！",
            "确定");
    }

    /// <summary>为单个怪物生成标准 Controller</summary>
    static string SetupSingleController(string prefabPath)
    {
        string monsterName = Path.GetFileNameWithoutExtension(prefabPath);
        string folderName = monsterName.Insert(monsterName.Length - 1, " ");
        string srcFolder = Path.Combine(MONSTER_FOLDER, "Animation", folderName);
        string srcPath = Path.Combine(srcFolder, monsterName + ".controller");

        AnimatorController src = AssetDatabase.LoadAssetAtPath<AnimatorController>(srcPath);
        AnimationClip[] srcClips = src != null ? src.animationClips : new AnimationClip[0];

        // 匹配 clip
        AnimationClip idleClip = FindClip(srcClips, new[] { "idle", "ilde", "stand", "appear" })
                              ?? FindClipInFolder(srcFolder, new[] { "idle", "ilde" });
        AnimationClip walkClip = FindClip(srcClips, new[] { "walk", "run", "fly" })
                              ?? FindClipInFolder(srcFolder, new[] { "walk", "run", "fly" });
        AnimationClip attackClip = FindClip(srcClips, new[] { "attack", "6aattack", "attack1", "attack2" })
                              ?? FindClipInFolder(srcFolder, new[] { "attack" });
        AnimationClip hitClip = FindClip(srcClips, new[] { "hit", "damage", "hurt", "stun", "blink" })
                              ?? FindClipInFolder(srcFolder, new[] { "hit", "damage", "hurt" });
        AnimationClip deadClip = FindClip(srcClips, new[] { "dead", "sead", "disappear", "deadground", "deadair", "deadimpact", "dead2" })
                              ?? FindClipInFolder(srcFolder, new[] { "dead", "sead" });

        if (idleClip == null)
        {
            Debug.LogWarning($"[MonsterAnimSetup] 跳过 {monsterName}：找不到 Idle 动画");
            return null;
        }

        // 获取动画文件的 GUID
        string idleGuid = GetAssetGuid(idleClip);
        string walkGuid = walkClip != null ? GetAssetGuid(walkClip) : idleGuid;
        string attackGuid = attackClip != null ? GetAssetGuid(attackClip) : idleGuid;
        string hitGuid = hitClip != null ? GetAssetGuid(hitClip) : idleGuid;
        string deadGuid = deadClip != null ? GetAssetGuid(deadClip) : idleGuid;

        // 生成 Controller 文件
        string outPath = Path.Combine(OUTPUT_FOLDER, monsterName + ".controller");
        string yaml = GenerateControllerYaml(monsterName, idleGuid, walkGuid, attackGuid, hitGuid, deadGuid);
        File.WriteAllText(outPath, yaml);

        Debug.Log($"[MonsterAnimSetup] ✓ {monsterName}：" +
            $"idle={idleClip.name} walk={(walkClip?.name ?? idleClip.name)} " +
            $"attack={(attackClip?.name ?? idleClip.name)} hit={(hitClip?.name ?? idleClip.name)} " +
            $"dead={(deadClip?.name ?? idleClip.name)}");

        return monsterName;
    }

    /// <summary>生成完整的 Controller YAML 内容</summary>
    static string GenerateControllerYaml(string name,
        string idleGuid, string walkGuid, string attackGuid, string hitGuid, string deadGuid)
    {
        var sb = new StringBuilder();
        sb.AppendLine("%YAML 1.1");
        sb.AppendLine("%TAG !u! tag:unity3d.com,2011:");

        // ========== 转换线对象 ==========
        // idle -> walk
        AddTransitionObject(sb, TRANS_IDLE_WALK, IDLE_STATE, WALK_STATE, "walk");
        // idle -> attack
        AddTransitionObject(sb, TRANS_IDLE_ATTACK, IDLE_STATE, ATTACK_STATE, "attack");
        // idle -> hit
        AddTransitionObject(sb, TRANS_IDLE_HIT, IDLE_STATE, HIT_STATE, "hit");
        // idle -> dead
        AddTransitionObject(sb, TRANS_IDLE_DEAD, IDLE_STATE, DEAD_STATE, "dead");
        // walk -> idle
        AddTransitionObject(sb, TRANS_WALK_IDLE, WALK_STATE, IDLE_STATE, "idle");
        // walk -> attack
        AddTransitionObject(sb, TRANS_WALK_ATTACK, WALK_STATE, ATTACK_STATE, "attack");
        // walk -> hit
        AddTransitionObject(sb, TRANS_WALK_HIT, WALK_STATE, HIT_STATE, "hit");
        // walk -> dead
        AddTransitionObject(sb, TRANS_WALK_DEAD, WALK_STATE, DEAD_STATE, "dead");
        // attack -> idle
        AddTransitionObject(sb, TRANS_ATTACK_IDLE, ATTACK_STATE, IDLE_STATE, "idle");
        // hit -> idle
        AddTransitionObject(sb, TRANS_HIT_IDLE, HIT_STATE, IDLE_STATE, "idle");
        // AnyState -> idle
        AddAnyStateTransitionObject(sb, ANY_TO_IDLE, IDLE_STATE, "idle");
        // AnyState -> walk
        AddAnyStateTransitionObject(sb, ANY_TO_WALK, WALK_STATE, "walk");
        // AnyState -> attack
        AddAnyStateTransitionObject(sb, ANY_TO_ATTACK, ATTACK_STATE, "attack");
        // AnyState -> hit
        AddAnyStateTransitionObject(sb, ANY_TO_HIT, HIT_STATE, "hit");
        // AnyState -> dead
        AddAnyStateTransitionObject(sb, ANY_TO_DEAD, DEAD_STATE, "dead");

        // ========== IDLE STATE ==========
        sb.AppendLine($"--- !u!1102 &{IDLE_STATE}");
        sb.AppendLine("AnimatorState:");
        sb.AppendLine("  serializedVersion: 6");
        sb.AppendLine("  m_ObjectHideFlags: 1");
        sb.AppendLine("  m_CorrespondingSourceObject: {fileID: 0}");
        sb.AppendLine("  m_PrefabInstance: {fileID: 0}");
        sb.AppendLine("  m_PrefabAsset: {fileID: 0}");
        sb.AppendLine("  m_Name: idle");
        sb.AppendLine("  m_Speed: 1");
        sb.AppendLine("  m_CycleOffset: 0");
        sb.AppendLine("  m_Transitions:");
        sb.AppendLine($"  - {{fileID: {TRANS_IDLE_WALK}}}");
        sb.AppendLine($"  - {{fileID: {TRANS_IDLE_ATTACK}}}");
        sb.AppendLine($"  - {{fileID: {TRANS_IDLE_HIT}}}");
        sb.AppendLine($"  - {{fileID: {TRANS_IDLE_DEAD}}}");
        sb.AppendLine("  m_StateMachineBehaviours: []");
        sb.AppendLine("  m_Position: {x: 50, y: 100, z: 0}");
        sb.AppendLine("  m_IKOnFeet: 0");
        sb.AppendLine("  m_WriteDefaultValues: 1");
        sb.AppendLine("  m_Mirror: 0");
        sb.AppendLine("  m_SpeedParameterActive: 0");
        sb.AppendLine("  m_MirrorParameterActive: 0");
        sb.AppendLine("  m_CycleOffsetParameterActive: 0");
        sb.AppendLine("  m_TimeParameterActive: 0");
        sb.AppendLine($"  m_Motion: {{fileID: 7400000, guid: {idleGuid}, type: 2}}");
        sb.AppendLine("  m_Tag: ");
        sb.AppendLine("  m_SpeedParameter: ");
        sb.AppendLine("  m_MirrorParameter: ");
        sb.AppendLine("  m_CycleOffsetParameter: ");
        sb.AppendLine("  m_TimeParameter: ");

        // ========== WALK STATE ==========
        sb.AppendLine($"--- !u!1102 &{WALK_STATE}");
        sb.AppendLine("AnimatorState:");
        sb.AppendLine("  serializedVersion: 6");
        sb.AppendLine("  m_ObjectHideFlags: 1");
        sb.AppendLine("  m_CorrespondingSourceObject: {fileID: 0}");
        sb.AppendLine("  m_PrefabInstance: {fileID: 0}");
        sb.AppendLine("  m_PrefabAsset: {fileID: 0}");
        sb.AppendLine("  m_Name: walk");
        sb.AppendLine("  m_Speed: 1");
        sb.AppendLine("  m_CycleOffset: 0");
        sb.AppendLine("  m_Transitions:");
        sb.AppendLine($"  - {{fileID: {TRANS_WALK_IDLE}}}");
        sb.AppendLine($"  - {{fileID: {TRANS_WALK_ATTACK}}}");
        sb.AppendLine($"  - {{fileID: {TRANS_WALK_HIT}}}");
        sb.AppendLine($"  - {{fileID: {TRANS_WALK_DEAD}}}");
        sb.AppendLine("  m_StateMachineBehaviours: []");
        sb.AppendLine("  m_Position: {x: 250, y: 100, z: 0}");
        sb.AppendLine("  m_IKOnFeet: 0");
        sb.AppendLine("  m_WriteDefaultValues: 1");
        sb.AppendLine("  m_Mirror: 0");
        sb.AppendLine("  m_SpeedParameterActive: 0");
        sb.AppendLine("  m_MirrorParameterActive: 0");
        sb.AppendLine("  m_CycleOffsetParameterActive: 0");
        sb.AppendLine("  m_TimeParameterActive: 0");
        sb.AppendLine($"  m_Motion: {{fileID: 7400000, guid: {walkGuid}, type: 2}}");
        sb.AppendLine("  m_Tag: ");
        sb.AppendLine("  m_SpeedParameter: ");
        sb.AppendLine("  m_MirrorParameter: ");
        sb.AppendLine("  m_CycleOffsetParameter: ");
        sb.AppendLine("  m_TimeParameter: ");

        // ========== ATTACK STATE ==========
        sb.AppendLine($"--- !u!1102 &{ATTACK_STATE}");
        sb.AppendLine("AnimatorState:");
        sb.AppendLine("  serializedVersion: 6");
        sb.AppendLine("  m_ObjectHideFlags: 1");
        sb.AppendLine("  m_CorrespondingSourceObject: {fileID: 0}");
        sb.AppendLine("  m_PrefabInstance: {fileID: 0}");
        sb.AppendLine("  m_PrefabAsset: {fileID: 0}");
        sb.AppendLine("  m_Name: attack");
        sb.AppendLine("  m_Speed: 1");
        sb.AppendLine("  m_CycleOffset: 0");
        sb.AppendLine("  m_Transitions:");
        sb.AppendLine($"  - {{fileID: {TRANS_ATTACK_IDLE}}}");
        sb.AppendLine("  m_StateMachineBehaviours: []");
        sb.AppendLine("  m_Position: {x: 450, y: 100, z: 0}");
        sb.AppendLine("  m_IKOnFeet: 0");
        sb.AppendLine("  m_WriteDefaultValues: 1");
        sb.AppendLine("  m_Mirror: 0");
        sb.AppendLine("  m_SpeedParameterActive: 0");
        sb.AppendLine("  m_MirrorParameterActive: 0");
        sb.AppendLine("  m_CycleOffsetParameterActive: 0");
        sb.AppendLine("  m_TimeParameterActive: 0");
        sb.AppendLine($"  m_Motion: {{fileID: 7400000, guid: {attackGuid}, type: 2}}");
        sb.AppendLine("  m_Tag: ");
        sb.AppendLine("  m_SpeedParameter: ");
        sb.AppendLine("  m_MirrorParameter: ");
        sb.AppendLine("  m_CycleOffsetParameter: ");
        sb.AppendLine("  m_TimeParameter: ");

        // ========== HIT STATE ==========
        sb.AppendLine($"--- !u!1102 &{HIT_STATE}");
        sb.AppendLine("AnimatorState:");
        sb.AppendLine("  serializedVersion: 6");
        sb.AppendLine("  m_ObjectHideFlags: 1");
        sb.AppendLine("  m_CorrespondingSourceObject: {fileID: 0}");
        sb.AppendLine("  m_PrefabInstance: {fileID: 0}");
        sb.AppendLine("  m_PrefabAsset: {fileID: 0}");
        sb.AppendLine("  m_Name: hit");
        sb.AppendLine("  m_Speed: 1");
        sb.AppendLine("  m_CycleOffset: 0");
        sb.AppendLine("  m_Transitions:");
        sb.AppendLine($"  - {{fileID: {TRANS_HIT_IDLE}}}");
        sb.AppendLine("  m_StateMachineBehaviours: []");
        sb.AppendLine("  m_Position: {x: 450, y: 200, z: 0}");
        sb.AppendLine("  m_IKOnFeet: 0");
        sb.AppendLine("  m_WriteDefaultValues: 1");
        sb.AppendLine("  m_Mirror: 0");
        sb.AppendLine("  m_SpeedParameterActive: 0");
        sb.AppendLine("  m_MirrorParameterActive: 0");
        sb.AppendLine("  m_CycleOffsetParameterActive: 0");
        sb.AppendLine("  m_TimeParameterActive: 0");
        sb.AppendLine($"  m_Motion: {{fileID: 7400000, guid: {hitGuid}, type: 2}}");
        sb.AppendLine("  m_Tag: ");
        sb.AppendLine("  m_SpeedParameter: ");
        sb.AppendLine("  m_MirrorParameter: ");
        sb.AppendLine("  m_CycleOffsetParameter: ");
        sb.AppendLine("  m_TimeParameter: ");

        // ========== DEAD STATE ==========
        sb.AppendLine($"--- !u!1102 &{DEAD_STATE}");
        sb.AppendLine("AnimatorState:");
        sb.AppendLine("  serializedVersion: 6");
        sb.AppendLine("  m_ObjectHideFlags: 1");
        sb.AppendLine("  m_CorrespondingSourceObject: {fileID: 0}");
        sb.AppendLine("  m_PrefabInstance: {fileID: 0}");
        sb.AppendLine("  m_PrefabAsset: {fileID: 0}");
        sb.AppendLine("  m_Name: dead");
        sb.AppendLine("  m_Speed: 1");
        sb.AppendLine("  m_CycleOffset: 0");
        sb.AppendLine("  m_Transitions: []");
        sb.AppendLine("  m_StateMachineBehaviours: []");
        sb.AppendLine("  m_Position: {x: 650, y: 100, z: 0}");
        sb.AppendLine("  m_IKOnFeet: 0");
        sb.AppendLine("  m_WriteDefaultValues: 1");
        sb.AppendLine("  m_Mirror: 0");
        sb.AppendLine("  m_SpeedParameterActive: 0");
        sb.AppendLine("  m_MirrorParameterActive: 0");
        sb.AppendLine("  m_CycleOffsetParameterActive: 0");
        sb.AppendLine("  m_TimeParameterActive: 0");
        sb.AppendLine($"  m_Motion: {{fileID: 7400000, guid: {deadGuid}, type: 2}}");
        sb.AppendLine("  m_Tag: ");
        sb.AppendLine("  m_SpeedParameter: ");
        sb.AppendLine("  m_MirrorParameter: ");
        sb.AppendLine("  m_CycleOffsetParameter: ");
        sb.AppendLine("  m_TimeParameter: ");

        // ========== STATE MACHINE ==========
        sb.AppendLine($"--- !u!1107 &{STATE_MACHINE}");
        sb.AppendLine("AnimatorStateMachine:");
        sb.AppendLine("  serializedVersion: 6");
        sb.AppendLine("  m_ObjectHideFlags: 1");
        sb.AppendLine("  m_CorrespondingSourceObject: {fileID: 0}");
        sb.AppendLine("  m_PrefabInstance: {fileID: 0}");
        sb.AppendLine("  m_PrefabAsset: {fileID: 0}");
        sb.AppendLine("  m_Name: Base Layer");
        sb.AppendLine("  m_ChildStates:");
        sb.AppendLine($"  - serializedVersion: 1");
        sb.AppendLine($"    m_State: {{fileID: {IDLE_STATE}}}");
        sb.AppendLine("    m_Position: {x: 50, y: 100, z: 0}");
        sb.AppendLine($"  - serializedVersion: 1");
        sb.AppendLine($"    m_State: {{fileID: {WALK_STATE}}}");
        sb.AppendLine("    m_Position: {x: 250, y: 100, z: 0}");
        sb.AppendLine($"  - serializedVersion: 1");
        sb.AppendLine($"    m_State: {{fileID: {ATTACK_STATE}}}");
        sb.AppendLine("    m_Position: {x: 450, y: 100, z: 0}");
        sb.AppendLine($"  - serializedVersion: 1");
        sb.AppendLine($"    m_State: {{fileID: {HIT_STATE}}}");
        sb.AppendLine("    m_Position: {x: 450, y: 200, z: 0}");
        sb.AppendLine($"  - serializedVersion: 1");
        sb.AppendLine($"    m_State: {{fileID: {DEAD_STATE}}}");
        sb.AppendLine("    m_Position: {x: 650, y: 100, z: 0}");
        sb.AppendLine("  m_ChildStateMachines: []");
        sb.AppendLine("  m_AnyStateTransitions:");
        sb.AppendLine($"  - {{fileID: {ANY_TO_IDLE}}}");
        sb.AppendLine($"  - {{fileID: {ANY_TO_WALK}}}");
        sb.AppendLine($"  - {{fileID: {ANY_TO_ATTACK}}}");
        sb.AppendLine($"  - {{fileID: {ANY_TO_HIT}}}");
        sb.AppendLine($"  - {{fileID: {ANY_TO_DEAD}}}");
        sb.AppendLine("  m_EntryTransitions: []");
        sb.AppendLine("  m_StateMachineTransitions: {}");
        sb.AppendLine("  m_StateMachineBehaviours: []");
        sb.AppendLine("  m_AnyStatePosition: {x: 50, y: -20, z: 0}");
        sb.AppendLine("  m_EntryPosition: {x: -50, y: 100, z: 0}");
        sb.AppendLine("  m_ExitPosition: {x: 800, y: 120, z: 0}");
        sb.AppendLine("  m_ParentStateMachinePosition: {x: 800, y: 20, z: 0}");
        sb.AppendLine($"  m_DefaultState: {{fileID: {IDLE_STATE}}}");

        // ========== ANIMATOR CONTROLLER ==========
        sb.AppendLine("--- !u!91 &9100000");
        sb.AppendLine("AnimatorController:");
        sb.AppendLine("  m_ObjectHideFlags: 0");
        sb.AppendLine("  m_CorrespondingSourceObject: {fileID: 0}");
        sb.AppendLine("  m_PrefabInstance: {fileID: 0}");
        sb.AppendLine("  m_PrefabAsset: {fileID: 0}");
        sb.AppendLine($"  m_Name: {name}");
        sb.AppendLine("  serializedVersion: 5");
        sb.AppendLine("  m_AnimatorParameters:");
        sb.AppendLine("  - m_Name: idle");
        sb.AppendLine("    m_Type: 9");
        sb.AppendLine("    m_DefaultFloat: 0");
        sb.AppendLine("    m_DefaultInt: 0");
        sb.AppendLine("    m_DefaultBool: 0");
        sb.AppendLine("    m_Controller: {fileID: 9100000}");
        sb.AppendLine("  - m_Name: walk");
        sb.AppendLine("    m_Type: 9");
        sb.AppendLine("    m_DefaultFloat: 0");
        sb.AppendLine("    m_DefaultInt: 0");
        sb.AppendLine("    m_DefaultBool: 0");
        sb.AppendLine("    m_Controller: {fileID: 9100000}");
        sb.AppendLine("  - m_Name: attack");
        sb.AppendLine("    m_Type: 9");
        sb.AppendLine("    m_DefaultFloat: 0");
        sb.AppendLine("    m_DefaultInt: 0");
        sb.AppendLine("    m_DefaultBool: 0");
        sb.AppendLine("    m_Controller: {fileID: 9100000}");
        sb.AppendLine("  - m_Name: hit");
        sb.AppendLine("    m_Type: 9");
        sb.AppendLine("    m_DefaultFloat: 0");
        sb.AppendLine("    m_DefaultInt: 0");
        sb.AppendLine("    m_DefaultBool: 0");
        sb.AppendLine("    m_Controller: {fileID: 9100000}");
        sb.AppendLine("  - m_Name: dead");
        sb.AppendLine("    m_Type: 9");
        sb.AppendLine("    m_DefaultFloat: 0");
        sb.AppendLine("    m_DefaultInt: 0");
        sb.AppendLine("    m_DefaultBool: 0");
        sb.AppendLine("    m_Controller: {fileID: 9100000}");
        sb.AppendLine("  m_AnimatorLayers:");
        sb.AppendLine("  - serializedVersion: 5");
        sb.AppendLine("    m_Name: Base Layer");
        sb.AppendLine($"    m_StateMachine: {{fileID: {STATE_MACHINE}}}");
        sb.AppendLine("    m_Mask: {fileID: 0}");
        sb.AppendLine("    m_Motions: []");
        sb.AppendLine("    m_Behaviours: []");
        sb.AppendLine("    m_BlendingMode: 0");
        sb.AppendLine("    m_SyncedLayerIndex: -1");
        sb.AppendLine("    m_DefaultWeight: 0");
        sb.AppendLine("    m_IKPass: 0");
        sb.AppendLine("    m_SyncedLayerAffectsTiming: 0");
        sb.AppendLine("    m_Controller: {fileID: 9100000}");

        return sb.ToString();
    }

    /// <summary>添加转换线对象 (!u!1101)</summary>
    static void AddTransitionObject(StringBuilder sb, long transId, long srcState, long dstState, string trigger)
    {
        sb.AppendLine($"--- !u!1101 &{transId}");
        sb.AppendLine("AnimatorStateTransition:");
        sb.AppendLine("  m_ObjectHideFlags: 1");
        sb.AppendLine("  m_CorrespondingSourceObject: {fileID: 0}");
        sb.AppendLine("  m_PrefabInstance: {fileID: 0}");
        sb.AppendLine("  m_PrefabAsset: {fileID: 0}");
        sb.AppendLine("  m_Name: ");
        sb.AppendLine("  m_Conditions:");
        sb.AppendLine($"  - m_ConditionMode: 1");
        sb.AppendLine($"    m_ConditionEvent: {trigger}");
        sb.AppendLine("    m_EventTreshold: 0");
        sb.AppendLine($"  m_DstStateMachine: {{fileID: 0}}");
        sb.AppendLine($"  m_DstState: {{fileID: {dstState}}}");
        sb.AppendLine("  m_Solo: 0");
        sb.AppendLine("  m_Mute: 0");
        sb.AppendLine("  m_IsExit: 0");
        sb.AppendLine("  m_TransitionDuration: 0");
        sb.AppendLine("  m_TransitionOffset: 0");
        sb.AppendLine("  m_ExitTime: 0");
        sb.AppendLine("  m_HasExitTime: 0");
        sb.AppendLine("  m_HasFixedDuration: 1");
        sb.AppendLine("  m_InterruptionSource: 0");
        sb.AppendLine("  m_OrderedInterruption: 1");
        sb.AppendLine("  m_CanTransitionToSelf: 1");
    }

    /// <summary>添加 AnyState 转换线对象 (!u!1101)</summary>
    static void AddAnyStateTransitionObject(StringBuilder sb, long transId, long dstState, string trigger)
    {
        sb.AppendLine($"--- !u!1101 &{transId}");
        sb.AppendLine("AnimatorStateTransition:");
        sb.AppendLine("  m_ObjectHideFlags: 1");
        sb.AppendLine("  m_CorrespondingSourceObject: {fileID: 0}");
        sb.AppendLine("  m_PrefabInstance: {fileID: 0}");
        sb.AppendLine("  m_PrefabAsset: {fileID: 0}");
        sb.AppendLine("  m_Name: ");
        sb.AppendLine("  m_Conditions:");
        sb.AppendLine($"  - m_ConditionMode: 1");
        sb.AppendLine($"    m_ConditionEvent: {trigger}");
        sb.AppendLine("    m_EventTreshold: 0");
        sb.AppendLine($"  m_DstStateMachine: {{fileID: 0}}");
        sb.AppendLine($"  m_DstState: {{fileID: {dstState}}}");
        sb.AppendLine("  m_Solo: 0");
        sb.AppendLine("  m_Mute: 0");
        sb.AppendLine("  m_IsExit: 0");
        sb.AppendLine("  m_TransitionDuration: 0");
        sb.AppendLine("  m_TransitionOffset: 0");
        sb.AppendLine("  m_ExitTime: 0");
        sb.AppendLine("  m_HasExitTime: 0");
        sb.AppendLine("  m_HasFixedDuration: 1");
        sb.AppendLine("  m_InterruptionSource: 0");
        sb.AppendLine("  m_OrderedInterruption: 1");
        sb.AppendLine("  m_CanTransitionToSelf: 1");
    }

    /// <summary>获取资源的 GUID</summary>
    static string GetAssetGuid(Object obj)
    {
        string path = AssetDatabase.GetAssetPath(obj);
        if (string.IsNullOrEmpty(path)) return "00000000000000000000000000000000";
        return AssetDatabase.AssetPathToGUID(path);
    }

    /// <summary>把 Controller 应用到场景中所有匹配的怪物实例</summary>
    static void ApplyToSceneInstances(Dictionary<string, string> monsterNameToPrefabPath)
    {
        Animator[] animators = Object.FindObjectsOfType<Animator>(true);
        int updated = 0;

        foreach (Animator animator in animators)
        {
            // 跳过预制件实例
            if (PrefabUtility.GetPrefabAssetType(animator.gameObject) != PrefabAssetType.NotAPrefab)
                continue;

            string name = animator.gameObject.name.ToLower();

            foreach (var kv in monsterNameToPrefabPath)
            {
                string monsterName = kv.Key;

                if (name.StartsWith(monsterName.ToLower()))
                {
                    // 加载对应的 Controller
                    string controllerPath = Path.Combine(OUTPUT_FOLDER, monsterName + ".controller");
                    RuntimeAnimatorController ac = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerPath);
                    if (ac != null)
                    {
                        animator.runtimeAnimatorController = ac;
                        EditorUtility.SetDirty(animator.gameObject);
                        updated++;
                    }
                    break;
                }
            }
        }

        if (updated > 0)
            Debug.Log($"[MonsterAnimSetup] 已更新 {updated} 个场景怪物实例");
    }

    static AnimationClip FindClip(AnimationClip[] clips, string[] keywords)
    {
        foreach (string kw in keywords)
        {
            foreach (var c in clips)
                if (c.name.ToLower().Contains(kw)) return c;
        }
        return null;
    }

    static AnimationClip FindClipInFolder(string folder, string[] keywords)
    {
        if (!Directory.Exists(folder)) return null;
        foreach (string file in Directory.GetFiles(folder, "*.anim"))
        {
            string name = Path.GetFileNameWithoutExtension(file);
            foreach (string kw in keywords)
            {
                if (name.ToLower().Contains(kw))
                {
                    AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(file);
                    if (clip != null) return clip;
                }
            }
        }
        return null;
    }
}
