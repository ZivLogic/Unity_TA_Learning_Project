using System;
using System.Collections.Generic;

[Serializable]
public class AIStateContainer
{
    public AIStateEntry[] entries;

    [Serializable]
    public class AIStateEntry : ILogicStateEntry
    {
        public string uuid;
        public string tag;
        public string Lifecycle;
        public string Action;
        public string PrePausedLifecycle;
        public string PrePausedAction;
        public List<string> Buffs;

        public SerializableVector3 Position;   // 实体位置（存档用）


        public string GetUUID() => uuid;
        public string GetTag() => tag;
    }
}