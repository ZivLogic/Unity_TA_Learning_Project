using System;
using System.Collections.Generic;

[Serializable]
public class PlayerStateContainer
{
    public PlayerStateEntry[] entries;

    [Serializable]
    public class PlayerStateEntry : ILogicStateEntry
    {
        public string uuid;
        public string tag;
        public string Lifecycle;              //当前生命状态
        public string Action;                 //当前活动状态
        public string PrePausedLifecycle;     //暂停前生命状态
        public string PrePausedAction;        //暂停前活动状态
        // 存储格式："BuffName|RemainingTime"
        public List<string> Buffs;
        public SerializableVector3 Position;   // 实体位置（存档用）



        public string GetUUID() => uuid;
        public string GetTag() => tag;
    }
}