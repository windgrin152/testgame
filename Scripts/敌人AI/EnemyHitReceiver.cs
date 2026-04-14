using UnityEngine;

/// <summary>
/// 敌人碰撞处理中心 - 解决玩家攻击不到敌人的问题
/// 挂载到所有敌人 Prefab 上，放在 EnemyFSM 之前执行
/// </summary>
[DefaultExecutionOrder(-100)]
public class EnemyHitReceiver : MonoBehaviour
{
    [Header("伤害配置")]
    [Tooltip("每次被攻击受到的伤害（可由外部配置）")]
    public int baseDamage = 1;

    [Header("调试")]
    public bool logDamage = true;

    private EnemyFSM _fsm;

    void Awake()
    {
        _fsm = GetComponent<EnemyFSM>();
    }

    /// <summary>
    /// 被玩家攻击命中（由 Player.SendMessage 调用）
    /// </summary>
    public void GetHit(int damage = 1)
    {
        if (_fsm != null)
        {
            _fsm.TakeDamage(damage);
            if (logDamage)
                Debug.Log($"[EnemyHitReceiver] {gameObject.name} 受到 {damage} 点伤害，剩余生命: {_fsm.life}");
        }
        else
        {
            Debug.LogWarning($"[EnemyHitReceiver] {gameObject.name} 没有找到 EnemyFSM，无法处理伤害");
        }
    }
}
