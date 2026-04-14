using UnityEngine;

/// <summary>
/// 敌人远程攻击子弹：发射后直线飞行，命中玩家时造成伤害并销毁。
/// </summary>
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Rigidbody2D))]
public class EnemyProjectile : MonoBehaviour
{
    [Header("伤害")]
    public int damage = 1;      // 命中玩家时造成的伤害

    [Header("飞行参数")]
    public float speed = 8f;    // 飞行速度
    public float lifetime = 4f; // 最大存活时间（秒）

    [Header("命中销毁")]
    public LayerMask hitMask;   // 命中哪些图层时销毁（如墙壁）

    Vector2 _dir;  // 飞行方向
    float _timer;  // 存活计时

    /// <summary>
    /// 初始化子弹方向和旋转
    /// </summary>
    public void Init(Vector2 direction)
    {
        _dir = direction.sqrMagnitude > 0.01f ? direction.normalized : Vector2.right;

        // 旋转子弹使其朝向飞行方向
        float angle = Mathf.Atan2(_dir.y, _dir.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.AngleAxis(angle, Vector3.forward);
    }

    void Awake()
    {
        // 设置为触发器，不产生物理碰撞
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;

        // 设置为运动学刚体，不受重力影响
        var rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
        }
    }

    void Update()
    {
        // 沿方向移动
        transform.position += (Vector3)(_dir * speed * Time.deltaTime);

        _timer += Time.deltaTime;
        if (_timer >= lifetime)
            Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        // 忽略敌人自身
        if (other.CompareTag("Enemy")) return;

        // 命中玩家
        if (other.CompareTag("Player"))
        {
            Player player = other.GetComponent<Player>();
            if (player != null)
            {
                player.GetHit(damage);
                Debug.Log("[敌人子弹] 命中玩家，造成 " + damage + " 点伤害");
            }
            Destroy(gameObject);
            return;
        }

        // 命中需销毁的图层（如墙壁）
        if (hitMask.value != 0 && ((1 << other.gameObject.layer) & hitMask.value) != 0)
        {
            Destroy(gameObject);
        }
    }
}
