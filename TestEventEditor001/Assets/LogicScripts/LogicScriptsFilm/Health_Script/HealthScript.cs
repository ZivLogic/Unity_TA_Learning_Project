using UnityEngine;

public class HealthScript : LogicScriptBase, IEntityStateMachineProvider
{
    public override string ContainerId => "health_storage";

    [Header("血量")]
    public float MaxHealth = 100f;
    public float CurrentHealth;

    private EntityStateMachineBase _stateMachine;
    private bool _restored;   // 是否已从存档恢复（防止 OnAllStateInjected 覆盖存档值）

    private Renderer _cachedRenderer;
    private Material _cachedMaterial;
    private Coroutine _flashCoroutine;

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
        if (CurrentHealth <= 0) return true;
        CurrentHealth -= amount;
        FlashRed();
        if (CurrentHealth <= 0) { OnDeath(); return true; }
        return false;
    }

    private void FlashRed()
    {
        if (_flashCoroutine != null) StopCoroutine(_flashCoroutine);
        _flashCoroutine = StartCoroutine(FlashRedCoroutine());
    }

    private System.Collections.IEnumerator FlashRedCoroutine()
    {
        var mat = GetMaterial();
        if (mat == null) yield break;
        mat.color = Color.red;                  // URP 映射 _BaseColor，Built-in 映射 _Color
        yield return new WaitForSeconds(0.15f);
        mat.color = Color.white;
        _flashCoroutine = null;
    }

    private Material GetMaterial()
    {
        if (_cachedMaterial == null)
        {
            if (_cachedRenderer == null)
                _cachedRenderer = Entity?.ViewObject?.GetComponentInChildren<Renderer>();
            if (_cachedRenderer != null)
                _cachedMaterial = _cachedRenderer.material;   // 只实例化一次，之后缓存
        }
        return _cachedMaterial;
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
        _restored = false;
        ResetFlash();   // 入池前：停闪红协程 + 恢复白色
    }

    public override void OnUnpooled()
    {
        CurrentHealth = MaxHealth;
        _restored = false;
        ResetFlash();   // 出池后：确保是白色
    }

    private void ResetFlash()
    {
        if (_flashCoroutine != null)
        {
            StopCoroutine(_flashCoroutine);
            _flashCoroutine = null;
        }
        if (_cachedMaterial != null)
            _cachedMaterial.color = Color.white;
    }


}

