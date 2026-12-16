using System;
using UnityEngine;

//逻辑脚本基类：只接收数据，不主动加载
public abstract class LogicScriptBase : MonoBehaviour, IEntityAware
{
    public Entity Entity { get; set; }

    //父容器ID(子类重写)
    public abstract string ContainerId { get; }

    //从容器加载数据（子类重写）
    //统一方法只负责传输，脚本自己拆分数据
    public abstract void LoadFromEntry(ILogicStateEntry entry);

    //保存数据到子容器（子类重写）
    public abstract ILogicStateEntry SaveToEntry();


    // 所有数据注入完成后调用，默认空实现
    // 需要的脚本重写它（如相机脚本在此时初始化）
    public virtual void OnAllStateInjected() { }

    // 池化钩子：入池清理 / 出池恢复（子类按需重写）
    public virtual void OnPooled() { }
    public virtual void OnUnpooled() { }

    /// <summary>脚本依赖声明：本脚本 OnAllStateInjected 前，这些类型要先完成初始化。</summary>
    public virtual Type[] WaitForScripts => Array.Empty<Type>();


}