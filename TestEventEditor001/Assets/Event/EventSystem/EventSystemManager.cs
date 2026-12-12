using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EventSystemV2
{
    public static class EventSystemManager
    {
        //定义配置容器
        private static SysIdConfigRoot SysIdConfig = new();
        private static EventConfigRoot EventConfig = new();

        //现有的所有ID
        private static Dictionary<string, SysIdItem> IsEnableID = new();
        private static Dictionary<string, SysIdItem> NoEnableID = new();

        //发布事件与系统ID的关系映射
        private static Dictionary<string, string> PublishEventDict = new();

        //监听方法 → 系统ID（方法级映射：一个事件有多个监听方法，可分属不同系统）
        private static Dictionary<string, string> ListenMethodDict = new();

        //是否可发布/监听
        private static Dictionary<string, bool> CanPublishDict = new();
        private static Dictionary<string, bool> CanListenDict = new();



        //初始化配置
        public static void SysManageInit()
        {
            //先清空
            ClearAllSysConfig();
            //再加载
            SysIdConfig = new SysIdConfigRoot();
            EventConfig = new EventConfigRoot();
            //加载配置
            SysIdConfig = EventConfigHelper.LoadSysConfig();
            EventConfig = EventConfigHelper.LoadEventConfig();

            foreach (var ID in SysIdConfig.ItemsIsEnable)
            {
                IsEnableID[ID.Value.SysId] = ID.Value;
                //Debug.Log($"启用的系统名：{ID.Value.SysId}");
            }
            foreach (var ID in SysIdConfig.ItemsNoEnable)
            {
                NoEnableID[ID.Value.SysId] = ID.Value;
            }
            foreach (var evt in EventConfig.Items)
            {
                foreach (var ID in IsEnableID)
                {
                    foreach (var kv in evt.Value.PublishSysId)
                    {
                        if (kv != ID.Key || !evt.Value.GlobalEnable)
                        { continue; }
                        PublishEventDict[evt.Value.EventClassFullName] = ID.Key;
                        //Debug.Log($"系统层注册发布事件：{evt.Value.EventClassFullName}, 系统ID：{ID.Key}");
                    }
                }
                // 监听侧：方法级映射（一个事件多个监听方法可分属不同系统，用 ListenMethodToSystemID）
                if (evt.Value.ListenMethodToSystemID == null) continue;
                if (!evt.Value.GlobalEnable) continue;
                foreach (var kv in evt.Value.ListenMethodToSystemID)
                {
                    if (string.IsNullOrEmpty(kv.Value)) continue;
                    ListenMethodDict[kv.Key] = kv.Value;
                }

            }

        }

        //清空配置/缓存
        public static void ClearAllSysConfig()
        {
            SysIdConfig = null;
            EventConfig = null;
            IsEnableID.Clear();
            NoEnableID.Clear();
            PublishEventDict.Clear();
            ListenMethodDict.Clear();
            CanPublishDict.Clear();
            CanListenDict.Clear();
        }

        //校验是否可发布（发布侧系统开关：系统未启用则拦截）
        public static bool CanPublish(string eventClassFullName)
        {
            if (CanPublishDict.TryGetValue(eventClassFullName, out bool canPublish))
                return canPublish;

            if (PublishEventDict.TryGetValue(eventClassFullName, out var SysID))
            {
                if (IsEnableID.TryGetValue(SysID, out var value))
                {
                    if (value.PublishEvent.TryGetValue(eventClassFullName, out bool publish))
                    {
                        CanPublishDict[eventClassFullName] = publish;
                        return publish;
                    }
                }
            }
            return false;
        }

        //校验是否可监听（监听侧系统开关：方法所属系统未启用则拦截）
        public static bool CanListen(string listenFullName)
        {
            if (CanListenDict.TryGetValue(listenFullName, out bool canListen))
                return canListen;

            if (ListenMethodDict.TryGetValue(listenFullName, out var sysId))
            {
                bool enabled = IsEnableID.ContainsKey(sysId);
                CanListenDict[listenFullName] = enabled;
                return enabled;
            }
            return false;
        }
    }
}
