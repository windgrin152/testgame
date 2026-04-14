#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

/// <summary>
/// 碰撞检测配置辅助工具 - 在 Unity Editor 中帮助配置正确的 Layer 和碰撞矩阵
/// </summary>
public static class CollisionSetupHelper
{
    [MenuItem("地宫冒险/碰撞配置/检查碰撞设置")]
    public static void CheckCollisionSetup()
    {
        Debug.Log("=== 碰撞检测配置检查 ===");

        // 检查 Layer 定义
        SerializedObject tagManager = new SerializedObject(
            AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);

        SerializedProperty layers = tagManager.FindProperty("layers");

        Debug.Log("\n当前 Layer 配置：");
        for (int i = 0; i < 32; i++)
        {
            SerializedProperty layerProp = layers.GetArrayElementAtIndex(i);
            string layerName = layerProp.stringValue;
            if (!string.IsNullOrEmpty(layerName))
            {
                Debug.Log($"  Layer {i}: {layerName}");
            }
        }

        // 常见问题检查
        bool foundIssues = false;

        // 检查是否有 Player Layer
        bool hasPlayerLayer = false;
        bool hasEnemyLayer = false;

        for (int i = 0; i < 32; i++)
        {
            SerializedProperty layerProp = layers.GetArrayElementAtIndex(i);
            string layerName = layerProp.stringValue;
            if (layerName == "Player") hasPlayerLayer = true;
            if (layerName == "Enemy") hasEnemyLayer = true;
        }

        if (!hasPlayerLayer)
        {
            Debug.LogWarning("[问题] 没有找到 'Player' Layer！建议在 Project Settings > Tags and Layers 中添加");
            foundIssues = true;
        }

        if (!hasEnemyLayer)
        {
            Debug.LogWarning("[问题] 没有找到 'Enemy' Layer！建议在 Project Settings > Tags and Layers 中添加");
            foundIssues = true;
        }

        if (foundIssues)
        {
            Debug.Log("\n请按照以下步骤配置：");
            Debug.Log("1. 打开 Edit > Project Settings > Tags and Layers");
            Debug.Log("2. 在 Layers 中添加：Player (如 Layer 8) 和 Enemy (如 Layer 9)");
            Debug.Log("3. 将玩家 Prefab 设置到 Player Layer");
            Debug.Log("4. 将敌人 Prefab 设置到 Enemy Layer");
            Debug.Log("5. 在 Physics2D Settings 中确保 Player 和 Enemy 层之间启用了碰撞");
        }
        else
        {
            Debug.Log("\n✓ Layer 配置正确！");
        }

        // 检查敌人 Prefab
        string[] guids = AssetDatabase.FindAssets("t:Prefab");
        Debug.Log("\n检查敌人 Prefab：");
        int enemyCount = 0;
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.Contains("怪物") || path.Contains("Enemy"))
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null)
                {
                    EnemyFSM fsm = prefab.GetComponent<EnemyFSM>();
                    if (fsm != null)
                    {
                        enemyCount++;
                        string layerName = LayerMask.LayerToName(prefab.layer);
                        Debug.Log($"  [{enemyCount}] {prefab.name}: Layer={layerName}");

                        Collider2D col = prefab.GetComponent<Collider2D>();
                        if (col == null)
                        {
                            Debug.LogError($"    问题：没有 Collider2D！敌人需要 Collider2D 来检测碰撞");
                        }
                        else
                        {
                            Debug.Log($"    Collider: {col.GetType().Name}, IsTrigger: {col.isTrigger}");
                        }
                    }
                }
            }
        }

        if (enemyCount == 0)
        {
            Debug.Log("  没有找到敌人 Prefab");
        }

        Debug.Log("\n=== 检查完成 ===");
    }

    [MenuItem("地宫冒险/碰撞配置/自动配置玩家 Layer")]
    public static void AutoSetupPlayerLayer()
    {
        SetupLayer("Player", 8);
    }

    [MenuItem("地宫冒险/碰撞配置/自动配置敌人 Layer")]
    public static void AutoSetupEnemyLayer()
    {
        SetupLayer("Enemy", 9);
    }

    [MenuItem("地宫冒险/碰撞配置/设置敌人为 Trigger 模式")]
    public static void SetupEnemyAsTrigger()
    {
        string[] guids = AssetDatabase.FindAssets("t:Prefab");
        int count = 0;

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.Contains("怪物") || path.Contains("Enemy"))
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null)
                {
                    EnemyFSM fsm = prefab.GetComponent<EnemyFSM>();
                    if (fsm != null)
                    {
                        Collider2D col = prefab.GetComponent<Collider2D>();
                        if (col != null)
                        {
                            if (!col.isTrigger)
                            {
                                col.isTrigger = true;
                                EditorUtility.SetDirty(prefab);
                                count++;
                                Debug.Log($"已设置 {prefab.name} 的 Collider2D 为 Trigger 模式");
                            }
                        }
                        else
                        {
                            // 添加碰撞体
                            BoxCollider2D newCol = prefab.AddComponent<BoxCollider2D>();
                            newCol.isTrigger = true;
                            EditorUtility.SetDirty(prefab);
                            count++;
                            Debug.Log($"已为 {prefab.name} 添加 Trigger Collider2D");
                        }
                    }
                }
            }
        }

        if (count > 0)
        {
            AssetDatabase.SaveAssets();
            Debug.Log($"完成！已修改 {count} 个敌人 Prefab");
        }
        else
        {
            Debug.Log("没有需要修改的敌人 Prefab");
        }
    }

    static void SetupLayer(string layerName, int layerIndex)
    {
        SerializedObject tagManager = new SerializedObject(
            AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);

        SerializedProperty layers = tagManager.FindProperty("layers");

        if (layerIndex >= 0 && layerIndex < 32)
        {
            SerializedProperty layerProp = layers.GetArrayElementAtIndex(layerIndex);
            if (string.IsNullOrEmpty(layerProp.stringValue))
            {
                layerProp.stringValue = layerName;
                tagManager.ApplyModifiedProperties();
                Debug.Log($"✓ 已创建 Layer '{layerName}' 在 Layer {layerIndex}");
            }
            else
            {
                Debug.Log($"Layer {layerIndex} 已被占用为 '{layerProp.stringValue}'");
            }
        }
        else
        {
            Debug.LogError($"Layer 索引 {layerIndex} 无效（必须是 0-31）");
        }
    }

    [MenuItem("地宫冒险/碰撞配置/查看快速修复指南")]
    public static void ShowQuickFixGuide()
    {
        string guide = @"
=== 碰撞检测问题快速修复指南 ===

【问题1：玩家攻击不到敌人】
原因：敌人没有 GetHit 方法
解决：✓ 已自动修复（添加了 EnemyHitReceiver.cs）

【问题2：敌人攻击不到玩家】
请按以下步骤检查：

1. 检查玩家是否有 Collider2D
   - 选中场景中的玩家
   - 确保有 BoxCollider2D 或 CircleCollider2D
   - 如果没有，添加一个

2. 检查敌人的碰撞体设置
   - 选中敌人 Prefab
   - 确保有 Collider2D 且 IsTrigger = true
   - 或者使用菜单：地宫冒险 > 碰撞配置 > 设置敌人为 Trigger 模式

3. 检查 Layer 配置
   - 玩家应该在 'Player' Layer
   - 敌人在 'Enemy' Layer
   - 在 Project Settings > Physics2D 中启用碰撞

4. 检查敌人的 EnemyFSM 配置
   - Target Layer 必须是 'Player'
   - Attack Area 必须 > 0
   - Chase Range 必须 > 0

【问题3：敌人发现不了玩家】
- 确保敌人 Prefab 有 Trigger Collider2D
- 确保玩家有 'Player' Tag
- 检查 chaseRange 是否太大或太小
";

        Debug.Log(guide);
        EditorUtility.DisplayDialog("碰撞检测修复指南", "请查看 Console 窗口查看详细指南", "确定");
    }
}
#endif
