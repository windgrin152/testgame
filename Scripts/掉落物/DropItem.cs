using UnityEngine;

/// <summary>
/// 掉落物类型：决定拾取逻辑和视觉表现。
/// </summary>
public enum DropType
{
    Gold,      // 金币
    ExpOrb,    // 经验球
    Item       // 装备/道具
}

/// <summary>
/// 地面上生成的掉落物：金币球、经验球、装备道具。
/// 死亡时实例化到敌人位置，由 PickupItem 负责拾取检测。
/// </summary>
public class DropItem : MonoBehaviour
{
    public DropType dropType;
    public int amount = 1;        // 金币数量 / 经验值
    public ItemData itemData;     // 若为 Item 类型，填充此字段

    [Header("视觉（可拖入 Prefab）")]
    public SpriteRenderer sr;
    public float bobSpeed = 2f;  // 上下浮动速度
    public float bobHeight = 0.1f;// 浮动幅度

    float _time;
    Vector3 _basePos;

    void Start()
    {
        _basePos = transform.position;
        // 根据类型设置颜色（可在 Inspector 覆盖）
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            switch (dropType)
            {
                case DropType.Gold:    sr.color = new Color(1f, 0.85f, 0f); break;
                case DropType.ExpOrb:  sr.color = new Color(0.3f, 0.8f, 1f); break;
                case DropType.Item:    sr.color = new Color(1f, 1f, 1f); break;
            }
        }

        // 金币和经验球默认自动销毁时间
        if (dropType != DropType.Item)
            Destroy(gameObject, 8f);
        else
            Destroy(gameObject, 15f);
    }

    void Update()
    {
        // 上下浮动效果
        _time += Time.deltaTime * bobSpeed;
        transform.position = _basePos + Vector3.up * Mathf.Sin(_time) * bobHeight;
    }

    /// <summary>静态方法：从世界坐标生成掉落物。</summary>
    public static void SpawnAt(Vector3 position, DropType type, int amount = 1, ItemData data = null)
    {
        var go = new GameObject($"Drop_{type}");
        go.transform.position = position + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.3f, 0.3f), 0f);
        var drop = go.AddComponent<DropItem>();
        drop.dropType = type;
        drop.amount = amount;
        drop.itemData = data;
    }

    /// <summary>静态方法：批量生成多种掉落。</summary>
    public static void SpawnLoot(Vector3 position, int gold, int exp, float itemChance, ItemData randomItem = null)
    {
        if (gold > 0)    SpawnAt(position, DropType.Gold, gold);
        if (exp > 0)     SpawnAt(position, DropType.ExpOrb, exp);
        if (randomItem != null && Random.value < itemChance)
            SpawnAt(position, DropType.Item, 1, randomItem);
    }
}
