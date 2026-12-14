using UnityEngine;
using System;
using System.Collections.Generic;

public class PlayerStateMachineScript : EntityStateMachineBase
{
    public override string ContainerId => "player_state_storage";

    // 用来测试的假血量
    private float _hp = 100f;

    public override void OnAllStateInjected()
    {
        // 1. 先让基类加载配置、注入接口
        base.OnAllStateInjected();

        // 2. 注册 Buff 的节流触发逻辑
        RegisterPlayerBuffHandlers();
    }

    private void RegisterPlayerBuffHandlers()
    {
        // 注册燃烧：每次触发扣 5 点血
        RegisterBuffTickHandler("Burning", () =>
        {
            //_hp -= 5f;
            //Debug.Log($"[玩家] 受到燃烧伤害，HP -5，剩余 HP: {_hp}");
            //if (_hp <= 0)
            //{
            //    Debug.Log("[玩家] 死亡了！");
            //    //不再更改状态，测试逻辑简化
            //    //TryChangeLifecycle(EntityLifecycleState.Dead);
            //}
        });

        // 注册中毒：每次触发扣 2 点血
        RegisterBuffTickHandler("Poison", () =>
        {
            _hp -= 2f;
            Debug.Log($"[玩家] 受到中毒伤害，HP -2，剩余 HP: {_hp}");
        });

        // 注册回血：每次触发回 10 点血
        RegisterBuffTickHandler("Regen", () =>
        {
            _hp += 10f;
            Debug.Log($"[玩家] 受到恢复效果，HP +10，剩余 HP: {_hp}");
        });
    }

    protected override void LoadMetaConfigs()
    {
        var config = ConfigAPI.Get<PlayerRuleConfig>("player_rule_config");
        _lifecycleRules.Clear();
        _actionRules.Clear();

        if (config == null) return;

        if (config.LifecycleRules != null)
        {
            foreach (var rule in config.LifecycleRules)
            {
                if (!Enum.TryParse<EntityLifecycleState>(rule.SourceState, out var source)) continue;
                _lifecycleRules[source] = ParseActions(rule.BlockedActions);

                //foreach (var action in _lifecycleRules[source])
                //    Debug.Log($"录入玩家生命周期状态{source}禁用的状态有{action}");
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

        Debug.Log("[玩家] 状态拦截规则表加载完毕");
    }


    protected override void RegisterAllLoaders()
    {
        RegisterStateLoader(typeof(PlayerStateContainer.PlayerStateEntry), LoadPlayerState);
    }

    protected override ILogicStateEntry CreateStateEntry(
    string uuid, string tag,
    string lifecycle, string action,
    string prePauseLifecycle, string prePauseAction,
    List<string> buffs,
    SerializableVector3 position)
    {
        return new PlayerStateContainer.PlayerStateEntry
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



    private void LoadPlayerState(ILogicStateEntry entry)
    {
        var data = (PlayerStateContainer.PlayerStateEntry)entry;
        RestoreCoreState(data.Lifecycle, data.Action, data.PrePausedLifecycle, data.PrePausedAction, data.Buffs, data.Position);
    }

}