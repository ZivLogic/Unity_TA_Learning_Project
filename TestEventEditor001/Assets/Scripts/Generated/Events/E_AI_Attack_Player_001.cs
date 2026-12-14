using UnityEngine;
using System.Collections.Generic;
using EventSystemV2;

public class E_AI_Attack_Player_001 : PackageEvent
{
    public string TargetId;
    public List<string> TargetIds;

    public float damage;

    public E_AI_Attack_Player_001()
    {
        EventClassFullName = "E_AI_Attack_Player_001";
        QueueType = EventQueueType.Logic;
    }
}
