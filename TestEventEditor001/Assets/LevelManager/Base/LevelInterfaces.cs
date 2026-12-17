/// <summary>实体/地图/资源实现：提供基础值（真数据），内部做 statId → 属性映射</summary>
public interface ILevelModifiable
{
    float GetBaseValue(string statId);
}

/// <summary>实体实现：关卡能识别它"参与关卡"</summary>
public interface ILevelParticipant
{
    string ParticipantId { get; }
    void OnLevelStart(LevelContext context);
    void OnLevelEnd(LevelResult result);
}

/// <summary>胜利条件：策略模式，一个实现 = 一种胜利规则</summary>
public interface IVictoryCondition
{
    bool CheckVictory(LevelContext context);
}

/// <summary>关卡事件：条件触发器</summary>
public interface ILevelEventTrigger
{
    bool CheckTrigger(LevelContext context);
    void OnTrigger(LevelContext context);
}
