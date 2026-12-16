using System;
using UnityEngine;

public class PawnAttackRange : LogicScriptBase
{
    public override string ContainerId => "logic_state_pawn_attack_range";

    //具体属性
    public Vector2Int attackRange;
    public Vector2Int attackRange2;
    public int level;
    public float experience;

    //从子容器加载数据
    public override void LoadFromEntry(ILogicStateEntry entry)
    {
        if (entry is not PawnAttackRangeStateContainer.PawnAttackRangeEntry data)
        {
            Debug.LogError($"[PawnAttackRange]子容器类型错误：{entry.GetType().Name}");
            return;
        }

        attackRange = data.attackRange.ToVector2Int();
        attackRange2 = data.attackRange2.ToVector2Int();
        level = data.level;
        experience = data.experience;
    }

    public override ILogicStateEntry SaveToEntry()
    {
        return new PawnAttackRangeStateContainer.PawnAttackRangeEntry
        {
            uuid = Entity.UUID,
            tag = Entity.Tag,
            attackRange = SerializableVector2Int.FromVector2Int(attackRange),
            attackRange2 = SerializableVector2Int.FromVector2Int(attackRange2),
            level = level,
            experience = experience
        };
    }

}