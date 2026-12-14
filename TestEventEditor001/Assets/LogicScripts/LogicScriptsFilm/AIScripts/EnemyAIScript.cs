using System.Collections.Generic;
using UnityEngine;
using EventSystemV2;

public class EnemyAIScript : LogicScriptBase, IEntityStateMachineProvider, INeedEventEntry
{
    public override string ContainerId => "";

    public EventEntryBase EventEntry { get; set; }   // INeedEventEntry，由 LogicFactory 注入

    private EntityStateMachineBase _stateMachine;

    [Header("AI 参数")]
    public float MoveSpeed = 2f;
    public float AttackRange = 2.5f;
    public float AttackInterval = 1.5f;   // 攻击间隔（秒）
    public float AttackDamage = 10f;      // 攻击伤害（后续从配置读）

    private float _attackTimer;

    public void InjectStateMachine(EntityStateMachineBase stateMachine)
    {
        _stateMachine = stateMachine;
    }

    private void Update()
    {
        if (_stateMachine == null || Entity == null) return;
        if (Entity.Lifecycle == EntityLifecycleState.Dead) return;

        var player = InputMediator.Instance?.MainCharacterEntity;
        if (player == null || player.Root == null) return;

        Vector3 toPlayer = player.Root.transform.position - Entity.Root.transform.position;
        toPlayer.y = 0f;
        float dist = toPlayer.magnitude;

        EntityActionState want = dist > AttackRange ? EntityActionState.Moving : EntityActionState.Attacking;

        if (Entity.Action != want)
            _stateMachine.TryChangeAction(want);

        if (Entity.Action == EntityActionState.Moving)
        {
            Vector3 dir = dist > 0.01f ? toPlayer / dist : Vector3.zero;
            Entity.Root.transform.position += dir * MoveSpeed * Time.deltaTime;
            Entity.Root.transform.rotation = Quaternion.LookRotation(dir);
        }
        else if (Entity.Action == EntityActionState.Attacking)
        {
            // 攻击冷却
            _attackTimer -= Time.deltaTime;
            if (_attackTimer <= 0f)
            {
                _attackTimer = AttackInterval;
                AttackPlayer(player);
            }
        }
    }

    private void AttackPlayer(Entity player)
    {
        if (EventEntry == null)
        {
            Debug.LogWarning($"[EnemyAI] {Entity.UUID} 没有事件入口，无法攻击");
            return;
        }
        // 发攻击事件给玩家，玩家监听后自己掉血
        EventEntry.EmitFromExternal(this, nameof(OnEnemyAttackPublish), new List<string> { player.UUID }, AttackDamage);
        Debug.Log($"{Entity.UUID}攻击{player.UUID}，攻击了{AttackDamage}点伤害");
    }

    [EventPublishAttr]
    public void OnEnemyAttackPublish(List<string> UUIDS, float damage) { }

    public override void LoadFromEntry(ILogicStateEntry entry) { }
    public override ILogicStateEntry SaveToEntry() => null;


    public override void OnPooled()
    {
        _attackTimer = 0f;
    }

    public override void OnUnpooled()
    {
        _attackTimer = 0f;
    }

}
