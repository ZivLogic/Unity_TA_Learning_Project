using EventSystemV2;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class TestEntry : EventEntryBase, IEntityStateMachineProvider
{
    private EntityStateMachineBase _stateMachine;

    public void InjectStateMachine(EntityStateMachineBase stateMachine)
    {
        _stateMachine = stateMachine;
        if (stateMachine != null)
        {
            Debug.Log($"[{Entity.UUID}的事件入口]绑定状态机：{stateMachine.GetType().Name}");
            return;
        }
        Debug.Log($"{Entity.UUID}没有绑定状态机");
    }


    [EventListenAttr]
    public void TestEventListen(int value,string msg)
    {
        Debug.Log($"接收方接受到事件，事件值：{value},事件名：{msg},实体ID:{Entity.UUID}");
    }

    [EventPublishAttr]
    public void TestEventPublish(List<string> UUIDS, int value, string msg)
    {
        EventUtil.EmitToTargets(this, nameof(TestEventPublish), UUIDS, value, msg);
        //Debug.Log("事件成功发布");
    }


    [EventListenAttr]
    public void TestInputToListen(int vle, string name)
    {
        Debug.Log($"输入转事件成功，值：{vle}，名字：{name}，实体ID：{Entity.UUID}");
    }

    [EventListenAttr]
    public void Test_Class_Event(string evt)
    {
        if (!string.IsNullOrEmpty(evt))
        {
            var snapshot = JsonUtility.FromJson<Event_Class_Test_001>(evt);

            Debug.Log($"收到自定义类型：{snapshot.TestName}");
        }
    }

    [EventListenAttr]
    public void Test_Class_Event_002(Event_Class_Test_001 evt)
    {
        Debug.Log($"收到自定义类型2：{evt.TestName}");
    }

    [EventListenAttr]
    public void Test_Class_Event_003(string test)
    {
        Debug.Log($"收到测试事件：{test}");
    }


    [EventListenAttr]
    public void Buff_Test_001(EntityStateSnapshot snapshot)
    {
        Debug.Log("接收到伤害事件");
        if (_stateMachine == null)
        {
            Debug.Log($"该物体没有状态机，ID:{Entity.UUID}");
            return;
        }
        foreach (var Buff in snapshot.Tags)
        {
            Debug.Log($"收到状态：{Buff}");
            if (Buff == "Burning")
            {
                Debug.Log($"{Entity.UUID}接收到燃烧攻击事件");
                _stateMachine.AddBuff( Buff );
            }
        }
        Debug.Log($"收到状态快照 => {Entity.UUID}收到{snapshot.UUID}的状态快照，{snapshot.UUID}的位置：{snapshot.Position}");

        // 受击扣血：伤害值先写死 20，后续从攻击力配置/快照读
        Entity.GetScript<HealthScript>()?.TakeDamage(20f);
        Debug.Log($"{Entity.UUID}受到{snapshot.UUID}造成的20点伤害！");
        //Entity.GetScript<HealthScript>()?.ResetHealth();
        //Debug.Log($"{Entity.UUID}快捷复活成功！");
    }


    #region 测试AI攻击玩家
    [EventListenAttr]
    public void OnEnemyAttackListen(float damage)
    {
        Entity.GetScript<HealthScript>()?.TakeDamage(damage);
    }
    #endregion


    public void TEST_001()
    {
        string uuid = "Pawn_0003";
        string uuid2 = "Pawn_0004";
        List<string> list = new List<string>();
        list.Add(uuid);
        list.Add(uuid2);
        int Value = 1;
        string MSG = "test";

        TestEventPublish(list,Value, MSG);
    }

    #region 测试方法4
    [EventListenAttr]
    public void TestEventListen_004(int value, string msg)
    {
        Debug.Log($"接收方接受到事件，事件值：{value},事件名：{msg},实体ID:{Entity.UUID}");
    }
    #endregion
}

public class Event_Class_Test_001
{
    public string TestName;
}
