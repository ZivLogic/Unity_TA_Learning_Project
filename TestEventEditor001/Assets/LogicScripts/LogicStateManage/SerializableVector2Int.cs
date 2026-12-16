using System;
using UnityEngine;

/// <summary>
/// 可序列化的 Vector2Int。JsonUtility 不支持 Unity 的 Vector2Int，存档用这个替代。
/// </summary>
[Serializable]
public struct SerializableVector2Int
{
    public int x;
    public int y;

    public SerializableVector2Int(int x, int y)
    {
        this.x = x;
        this.y = y;
    }

    public Vector2Int ToVector2Int() => new Vector2Int(x, y);

    public static SerializableVector2Int FromVector2Int(Vector2Int v) => new SerializableVector2Int(v.x, v.y);
}
