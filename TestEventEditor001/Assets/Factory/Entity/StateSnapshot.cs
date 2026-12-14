using System;
using UnityEngine;

[Serializable]
public class EntityStateSnapshot
{
    public string UUID;
    public string Lifecycle;
    public string Action;
    public string[] Tags;
    public Vector3 Position;   // 新增：事件发生时的位置
}
