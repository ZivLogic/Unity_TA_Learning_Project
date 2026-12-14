using System;
using System.Collections.Generic;
using UnityEngine;


// 实体类型
public enum EntityType
{
    Normal,     // 普通3D实体
    UI,         // UI实体
    Map,        // 地图实体
    Audio       // 音频实体
}

// 实体类
public class Entity
{
    public string EntityId;          // 实体ID（来自蓝图）
    public string UUID;              // 唯一标识（自动生成）
    public string Tag;               // Tag
    public EntityType EntityType;    // 实体类型

    public GameObject Root;          // 根节点
    public GameObject LogicObject;   // 逻辑体
    public GameObject ViewObject;    // 视觉体
    public GameObject AudioObject;   // 音频体

    // 改为基类类型
    public EntityBlueprintBase Blueprint;

    // 渲染相关（方便渲染管理器访问）
    public Renderer Renderer;
    public GameObject ModelInstance;   //模型实例引用

    // 音频相关
    public AudioSource AudioSource;                   //主音频源
    public List<AudioSource> AudioSources = new();    //所有音频源

    // 对象池相关
    public bool IsPooled;

    // 逻辑脚本引用
    public List<MonoBehaviour> LogicScripts = new();

    // 是否参与逻辑状态存档（false = 临时实体，如波次敌人，不逐个存档）
    public bool SaveState = true;

    // 脚本引用缓存（GetScript<T> 用）
    private readonly Dictionary<Type, MonoBehaviour> _scriptCache = new();

    /// <summary>按类型获取逻辑脚本（带缓存 + 缺失警告）。替代散落的 foreach 遍历查找。</summary>
    public T GetScript<T>() where T : MonoBehaviour
    {
        var t = typeof(T);
        if (_scriptCache.TryGetValue(t, out var cached) && cached != null)
            return cached as T;

        foreach (var s in LogicScripts)
        {
            if (s is T found)
            {
                _scriptCache[t] = found;
                return found;
            }
        }

        Debug.LogWarning($"[Entity] 未找到脚本 {typeof(T).Name}，实体 {UUID} 可能缺少该脚本（检查蓝图 logicScriptIds）");
        return null;
    }

    #region ===== 三维度状态黑板 =====

    // 1. 生命周期（包含存活、死亡、暂停）
    // 状态机是唯一写入方（internal set），业务层只读
    public EntityLifecycleState Lifecycle { get; internal set; } = EntityLifecycleState.Alive;

    // 2. 动作状态（纯数据，状态机是唯一写入方）
    public EntityActionState Action { get; internal set; } = EntityActionState.Idle;

    // 3. 附加标签（Buff/状态依赖）
    private readonly HashSet<string> _stateTags = new HashSet<string>();
    public void AddTag(string tag) => _stateTags.Add(tag);
    public void RemoveTag(string tag) => _stateTags.Remove(tag);
    public bool HasTag(string tag) => _stateTags.Contains(tag);
    public HashSet<string> GetAllTags() => _stateTags;

    #endregion

}

