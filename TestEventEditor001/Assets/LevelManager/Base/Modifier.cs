using System;
using System.Collections.Generic;

/// <summary>修正类型（运算方式）</summary>
public enum ModifierType
{
    Add,        // 加法：final = base + value
    Multiply,   // 乘法：final = base * value
    Override,   // 覆盖：final = value
}

/// <summary>修正来源（优先级，数字越小越高）</summary>
public enum ModifierSource
{
    Core = 0,     // 关卡核心（最高）
    Event = 1,    // 事件
    Talent = 2,   // 天赋
    Default = 3,  // 默认（最低）
}

/// <summary>单个修正项</summary>
[Serializable]
public class Modifier
{
    public string Id;                  // 修正唯一 ID
    public string Target;              // statId，如 "Player.MaxHealth"
    public ModifierType Type;
    public float Value;
    public ModifierSource Source;
    public bool Revocable = true;
    public string RemoveCondition;     // 撤销条件（可留空）
}

/// <summary>修正表：关卡维护，算最终值</summary>
public class ModifierTable
{
    private readonly Dictionary<string, List<Modifier>> _modifiers = new();

    public void Add(Modifier m)
    {
        if (m == null || string.IsNullOrEmpty(m.Target)) return;
        if (!_modifiers.TryGetValue(m.Target, out var list))
        {
            list = new List<Modifier>();
            _modifiers[m.Target] = list;
        }
        list.Add(m);
    }

    public void Remove(string id)
    {
        foreach (var list in _modifiers.Values)
            list.RemoveAll(x => x.Id == id);
    }

    /// <summary>算最终值：(base + ΣAdd) × ΠMultiply，最后被 Override 覆盖</summary>
    public float Apply(string statId, float baseValue)
    {
        if (!_modifiers.TryGetValue(statId, out var list)) return baseValue;

        float addSum = 0f;
        float multiplyProd = 1f;
        Modifier overrideMod = null;

        foreach (var m in list)
        {
            switch (m.Type)
            {
                case ModifierType.Add:
                    addSum += m.Value;
                    break;
                case ModifierType.Multiply:
                    multiplyProd *= m.Value;
                    break;
                case ModifierType.Override:
                    if (overrideMod == null || m.Source < overrideMod.Source)
                        overrideMod = m;   // 来源优先级高的覆盖
                    break;
            }
        }

        if (overrideMod != null) return overrideMod.Value;
        return (baseValue + addSum) * multiplyProd;
    }
}
