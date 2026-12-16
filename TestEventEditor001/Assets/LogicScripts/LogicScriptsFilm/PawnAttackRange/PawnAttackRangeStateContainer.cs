using System;
using UnityEngine;

//Æå×Ó¹¥»÷·¶Î§ - ¸¸×´Ì¬ÈİÆ÷
//´¢´æËùÓĞ PawmAttackRange ÊµÀıµÄ×´Ì¬

[Serializable]
public class PawnAttackRangeStateContainer
{
    public PawnAttackRangeEntry[] entries;

    [Serializable]
    public class PawnAttackRangeEntry : ILogicStateEntry
    {
        public string uuid;
        public string tag;

        //¾ßÌåÊôĞÔ
        public SerializableVector2Int attackRange;
        public SerializableVector2Int attackRange2;
        public int level;
        public float experience;

        //½Ó¿ÚÊµÏÖ
        public string GetUUID() => uuid;
        public string GetTag() => tag;
    }
}