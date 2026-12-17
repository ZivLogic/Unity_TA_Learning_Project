using System.Collections.Generic;

/// <summary>关卡管理器提供给条件/事件/实体的只读查询窗口</summary>
public class LevelContext
{
    public int CurrentWave { get; internal set; }
    public bool IsRunning { get; internal set; }

    private readonly ModifierTable _modifiers;

    public LevelContext(ModifierTable modifiers)
    {
        _modifiers = modifiers;
    }

    /// <summary>查最终值：基础值 + 修正</summary>
    public float GetFinalValue(string statId, float baseValue)
        => _modifiers.Apply(statId, baseValue);
}

/// <summary>关卡结算结果（交接给局外）</summary>
public class LevelResult
{
    public bool Victory;
    public Dictionary<string, float> Rewards = new Dictionary<string, float>();
}
