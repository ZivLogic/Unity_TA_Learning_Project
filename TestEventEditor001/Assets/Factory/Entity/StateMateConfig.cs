using System;
using System.Collections.Generic;

// 1. 生命周期维度拦截配置
// 【关键】字段不能用枚举类型：JsonUtility 反序列化字符串枚举名会失败并静默变默认值(0)。
// 所以用 string 存储（如 "Dead"），加载时再 Enum.TryParse 手动转。
[Serializable]
public class LifecycleInterceptRule
{
    public string SourceState;
    public List<string> BlockedActions;
}

// 2. 动作维度拦截配置
[Serializable]
public class ActionInterceptRule
{
    public string SourceState;
    public List<string> BlockedActions;
}


// 3. 统一的状态拦截配置容器
[Serializable]
[Config(configId: "player_rule_config", priority: 50)]
public class PlayerRuleConfig : ConfigDefinition
{
    public List<LifecycleInterceptRule> LifecycleRules;
    public List<ActionInterceptRule> ActionRules;
}

// 4. AI 配置（和玩家同类结构，独立表）
[Serializable]
[Config(configId: "ai_rule_config", priority: 50)]
public class AIRuleConfig : ConfigDefinition
{
    public List<LifecycleInterceptRule> LifecycleRules;
    public List<ActionInterceptRule> ActionRules;
}