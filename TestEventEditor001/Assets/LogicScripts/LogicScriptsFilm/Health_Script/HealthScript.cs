using UnityEngine;

public class HealthScript : LogicScriptBase, IEntityStateMachineProvider
{
    public override string ContainerId => "health_storage";

    [Header("血量")]
    public float MaxHealth = 100f;
    public float CurrentHealth;

    private EntityStateMachineBase _stateMachine;
    private bool _restored;   // 是否已从存档恢复（防止 OnAllStateInjected 覆盖存档值）

    public void InjectStateMachine(EntityStateMachineBase stateMachine)
    {
        _stateMachine = stateMachine;
    }

    public override void OnAllStateInjected()
    {
        // 首次生成（无存档）：初始化为满血
        if (!_restored)
            CurrentHealth = MaxHealth;
    }

    /// <summary>扣血，返回是否死亡</summary>
    public bool TakeDamage(float amount)
    {
        if (CurrentHealth <= 0)
        {
            Debug.Log($"{Entity.UUID}已死亡，无法再造成伤害");
            return true;
        }
        CurrentHealth -= amount;
        if (CurrentHealth <= 0)
        {
            CurrentHealth = 0;
            OnDeath();
            Debug.Log($"{Entity.UUID}已死亡！");
            return true;
        }
        return false;
    }

    /// <summary>快速重置血量（测试/关卡循环用）</summary>
    public void ResetHealth()
    {
        CurrentHealth = MaxHealth;
        _stateMachine?.TryChangeLifecycle(EntityLifecycleState.Alive);
    }

    /// <summary>死亡钩子：未来在这里发死亡事件、掉落事件、低血量 Debuff 等</summary>
    protected virtual void OnDeath()
    {
        _stateMachine?.TryChangeLifecycle(EntityLifecycleState.Dead);
    }

    public override ILogicStateEntry SaveToEntry()
    {
        return new HealthContainer.HealthEntry
        {
            uuid = Entity.UUID,
            tag = Entity.Tag,
            CurrentHealth = CurrentHealth,
            MaxHealth = MaxHealth
        };
    }

    public override void LoadFromEntry(ILogicStateEntry entry)
    {
        if (entry is not HealthContainer.HealthEntry data)
        {
            Debug.LogError($"[HealthScript] 子容器类型错误：{entry.GetType().Name}");
            return;
        }
        CurrentHealth = data.CurrentHealth;
        MaxHealth = data.MaxHealth;
        _restored = true;
    }


    public override void OnPooled()
    {
        _restored = false;   // 重置恢复标记
    }

    public override void OnUnpooled()
    {
        CurrentHealth = MaxHealth;   // 出池满血
        _restored = false;
    }

}

