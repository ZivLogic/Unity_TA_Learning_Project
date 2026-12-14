using System;

[Serializable]
public class HealthContainer
{
    public HealthEntry[] entries;

    [Serializable]
    public class HealthEntry : ILogicStateEntry
    {
        public string uuid;
        public string tag;
        public float CurrentHealth;
        public float MaxHealth;

        public string GetUUID() => uuid;
        public string GetTag() => tag;
    }
}
