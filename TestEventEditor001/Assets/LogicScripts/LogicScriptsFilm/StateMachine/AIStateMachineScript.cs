using System;
using System.Collections.Generic;
using System.Data;
using UnityEngine;

public class AIStateMachineScript : EntityStateMachineBase
{
    public override string ContainerId => "ai_state_storage";

    public override void OnAllStateInjected()
    {
        base.OnAllStateInjected();
        RegisterAIBuffHandlers();
    }

    private void RegisterAIBuffHandlers()
    {
        // AI 被燃烧时，不扣血，而是进入狂暴状态
        RegisterBuffTickHandler("Burning", () =>
        {
            Debug.Log("[AI] 被火烧了，进入狂暴状态，攻击力提升！");
            //TryChangeAction(EntityActionState.Attacking);
        });
    }

    protected override void LoadMetaConfigs()
    {
        var config = ConfigAPI.Get<AIRuleConfig>("ai_rule_config");
        _lifecycleRules.Clear();
        _actionRules.Clear();

        if (config == null) return;

        if (config.LifecycleRules != null)
        {
            foreach (var rule in config.LifecycleRules)
            {
                if (!Enum.TryParse<EntityLifecycleState>(rule.SourceState, out var source)) continue;
                _lifecycleRules[source] = ParseActions(rule.BlockedActions);
            }
        }

        if (config.ActionRules != null)
        {
            foreach (var rule in config.ActionRules)
            {
                if (!Enum.TryParse<EntityActionState>(rule.SourceState, out var source)) continue;
                _actionRules[source] = ParseActions(rule.BlockedActions);
            }
        }
        Debug.Log("[AI] 状态拦截规则表加载完毕");
    }

    protected override void RegisterAllLoaders()
    {
        RegisterStateLoader(typeof(AIStateContainer.AIStateEntry), LoadAIState);  // 原 LoadPlayerState
    }

    protected override ILogicStateEntry CreateStateEntry(
    string uuid, string tag,
    string lifecycle, string action,
    string prePauseLifecycle, string prePauseAction,
    List<string> buffs,
    SerializableVector3 position)
    {
        return new AIStateContainer.AIStateEntry
        {
            uuid = uuid,
            tag = tag,
            Lifecycle = lifecycle,
            Action = action,
            PrePausedLifecycle = prePauseLifecycle,
            PrePausedAction = prePauseAction,
            Buffs = buffs,
            Position = position   // 新增
        };
    }


    private void LoadAIState(ILogicStateEntry entry)
    {
        var data = (AIStateContainer.AIStateEntry)entry;
        RestoreCoreState(data.Lifecycle, data.Action, data.PrePausedLifecycle, data.PrePausedAction, data.Buffs, data.Position);
    }

}