using UnityEngine;
using EventSystemV2;
using System.Collections.Generic;

public class CharacterInputEntry : EntityInputEntry, INeedEventEntry, IEntityStateMachineProvider
{
    public EventEntryBase EventEntry { get; set; }

    private EntityStateMachineBase _stateMachine;

    public void InjectStateMachine(EntityStateMachineBase stateMachine)
    {
        _stateMachine = stateMachine;
        Debug.Log($"[输入入口]绑定状态机：{stateMachine.GetType().Name}");
    }

    [Header("移动")]
    public float MoveSpeed = 5f;
    public float RotateSpeed = 15f;

    private Vector3 _finalMoveDir = Vector3.zero;

    // 移动意图状态（由输入事件维护，实体自己管理）
    private bool _up, _down, _left, _right;

    protected override void RegisterInputs()
    {
        RegisterInput("MoveUp", HandleMoveUp);
        RegisterInput("MoveDown", HandleMoveDown);
        RegisterInput("MoveLeft", HandleMoveLeft);
        RegisterInput("MoveRight", HandleMoveRight);

        RegisterInput("Attack", HandleAttackResult);
        RegisterInput("Interact", HandleInteractResult);
        RegisterInput("Inpt_Test_01", HandleTestClass);
        RegisterInput("Inpt_Test_02", HandleTestClass_002);
    }

    private void HandleMoveUp(EntityInputEvent e)
    {
        if (e.KeyState == InputKeyState.Down) _up = true;
        else if (e.KeyState == InputKeyState.Up) _up = false;
    }
    private void HandleMoveDown(EntityInputEvent e)
    {
        if (e.KeyState == InputKeyState.Down) _down = true;
        else if (e.KeyState == InputKeyState.Up) _down = false;
    }
    private void HandleMoveLeft(EntityInputEvent e)
    {
        if (e.KeyState == InputKeyState.Down) _left = true;
        else if (e.KeyState == InputKeyState.Up) _left = false;
    }
    private void HandleMoveRight(EntityInputEvent e)
    {
        if (e.KeyState == InputKeyState.Down) _right = true;
        else if (e.KeyState == InputKeyState.Up) _right = false;
    }


    private void Update()
    {
        float h = (_right ? 1 : 0) - (_left ? 1 : 0);
        float v = (_up ? 1 : 0) - (_down ? 1 : 0);

        Vector3 localInput = new Vector3(h, 0, v);
        if (localInput.sqrMagnitude < 0.01f)
        {
            _finalMoveDir = Vector3.zero;
            return;
        }

        // 3. 相机相对移动
        var cam = CameraRigScript.ActiveCamera;
        if (cam != null)
        {
            Vector3 camForward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
            Vector3 camRight = Vector3.ProjectOnPlane(cam.transform.right, Vector3.up).normalized;
            _finalMoveDir = (camForward * v + camRight * h).normalized;
        }
        else
        {
            _finalMoveDir = localInput.normalized;
        }

        // 4. 执行移动
        Entity.Root.transform.position += _finalMoveDir * MoveSpeed * Time.deltaTime;

        // 5. 角色平滑转身
        Quaternion targetRot = Quaternion.LookRotation(_finalMoveDir);
        Entity.Root.transform.rotation = Quaternion.Slerp(Entity.Root.transform.rotation, targetRot, RotateSpeed * Time.deltaTime);
    }


    [EventPublishAttr]
    public void InputMoveToEvent(List<string> UUIDS, int vle, string name) { }





    private void HandleTestClass(EntityInputEvent e)
    {
        if (e.KeyState != InputKeyState.Down) return;

        _stateMachine.TryChangeLifecycle(EntityLifecycleState.Alive);
        _stateMachine.TryChangeAction(EntityActionState.Idle);
        Entity.GetScript<HealthScript>()?.ResetHealth();
        Debug.Log($"{Entity.UUID}快捷复活成功！");
        
        var snapshot = new Event_Class_Test_001 { TestName = "TestEventClass" };

        string snapshotJson = JsonUtility.ToJson(snapshot);

        if (EventEntry != null)
        {
            EventEntry.EmitFromExternal(this, nameof(Test_Class_Event), new List<string> { "Pawn_0005" }, snapshotJson);
        }
    }

    [EventPublishAttr]
    public void Test_Class_Event(List<string> UUIDS, string evt) { }





    private void HandleTestClass_002(EntityInputEvent e)
    {
        _stateMachine.TryChangeAction(EntityActionState.Attacking);
        if (e.KeyState != InputKeyState.Down) return;

        var snapshot = new Event_Class_Test_001 { TestName = "TestEventClass" };

        string snapshotJson = JsonUtility.ToJson(snapshot);

        if (EventEntry != null)
        {
            EventEntry.EmitFromExternal(this, nameof(Test_Class_Event_002), new List<string> { "Pawn_0005" }, snapshot);
        }
    }

    [EventPublishAttr]
    public void Test_Class_Event_002(List<string> UUIDS, Event_Class_Test_001 evt) { }


    private void HandleTestClass_003(EntityInputEvent e)
    {
        if (e.KeyState != InputKeyState.Down) return;

        if (EventEntry != null)
        {
            EventEntry.EmitFromExternal(this, nameof(Test_Class_Event_003), new List<string> { "Pawn_0005" }, "测试成功！");
        }
    }

    [EventPublishAttr]
    public void Test_Class_Event_003(List<string> UUIDS, string TEST) { }

    #region 测试方法4
    private void Test_Event_004(EntityInputEvent e)
    {
        if (e.KeyState != InputKeyState.Down)return;
        if (EventEntry != null)
        {
            EventEntry.EmitFromExternal(this, nameof(TestEventPublish_004), new List<string> { "Pawn_0005" }, 1, "测试事件4");
        }
    }

    [EventPublishAttr]
    public void TestEventPublish_004(List<string> UUIDS, int value, string msg)
    {
        EventUtil.EmitToTargets(this, nameof(TestEventPublish_004), UUIDS, value, msg);
    }
    #endregion

    private void HandleAttackResult(EntityInputEvent e)
    {
        ////测试更改状态
        var attacking = _stateMachine.TryChangeAction(EntityActionState.Attacking);
        if (!attacking)
        {
            Debug.LogWarning("攻击状态被拦截！");
            return;
        }
        //测试添加Buff
        _stateMachine.AddBuff("Burning");

        if (e.KeyState != InputKeyState.Down) return;
        Debug.Log("检测到攻击");

        // 如果 TargetUuids 为空，说明摄像机判定打空了
        if (e.TargetUuids == null || e.TargetUuids.Count == 0)
        {
            Debug.Log("枪打空了！");
            // 这里可以放一个空枪音效或特效
            return;
        }

        Debug.Log($"打中了！目标：{e.TargetUuids[0]}");

        //测试状态发送
        var state = _stateMachine.GetSnapshot();
        //Debug.Log($"ID:{state.UUID}, 生命状态:{state.Lifecycle}, 活动状态:{state.Action}");
        //foreach (var Buff in state.Tags)
        //    Debug.Log($"Buff状态:{Buff}");

        //var state_002 = new EntityStateSnapshot {Tags = new string[] { "Burning" } };

        // 发包给受害者
        if (EventEntry != null)
        {
            EventEntry.EmitFromExternal(this, nameof(OnShootPublish), e.TargetUuids, state);
        }
    }

    [EventPublishAttr]
    public void OnShootPublish(List<string> UUIDS, EntityStateSnapshot snapshot) { }


    // 主角交互脚本里
    private void HandleInteractResult(EntityInputEvent e)
    {
        if (e.KeyState != InputKeyState.Down) return;

        if (e.TargetUuids == null || e.TargetUuids.Count == 0)
        {
            Debug.Log("没选到交互物");
            return;
        }

        string targetUuid = e.TargetUuids[0];
        Debug.Log($"检测到 {e.TargetUuids.Count} 个可交互实体，准备与 {targetUuid} 等交互");

        // 发包给目标实体（使用你的事件系统）
        if (EventEntry != null)
        {
            EventEntry.EmitFromExternal(this, nameof(OnInteractPublish), new List<string> { targetUuid });
        }
    }

    [EventPublishAttr]
    public void OnInteractPublish(List<string> Uuids) { }

    public override void LoadFromEntry(ILogicStateEntry entry) { }
    public override ILogicStateEntry SaveToEntry() => null;
}