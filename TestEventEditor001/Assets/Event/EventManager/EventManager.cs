using JetBrains.Annotations;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


namespace EventSystemV2
{
    public class EventManager : MonoBehaviour
    {
        public static EventManager Instance { get; private set; }
        //static表示静态，代表这一个实例整个游戏只有一个，后面的括号get表示可引用；private set表示外部只可读不可改，内部可以改，合起来就是一个入口


        private void Awake()
        {
            if (Instance == null)                            //如果不存在该实例，则创建
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);               //确保切换场景时不会销毁
            }
            else Destroy(gameObject);                        //如果实例已存在，后续增加的实例直接删除

            //先清空缓存
            EventGlobalCache.ClearAllMemorCache();

            //初始化全局缓存
            EventGlobalCache.ReloadAllFromDisk();

            //初始化系统层配置
            EventSystemManager.SysManageInit();
        }

        

        //主循环
        private void Start()
        {
            
        }

        // Update is called once per frame
        void Update()
        {

        }


        #region UUID寻址与全局分发

        // UUID → 入口索引（单投/多投）
        private readonly Dictionary<string, EventEntryBase> _uuidIndex = new Dictionary<string, EventEntryBase>();

        // 全局入口列表（全局广播用）
        private readonly List<EventEntryBase> _globalEntries = new List<EventEntryBase>();

        public void RegisterTarget(string uuid, EventEntryBase entry)
        {
            if (string.IsNullOrEmpty(uuid) || entry == null)
            {
                Debug.LogWarning("uuid为空或事件入口为空");
                return;
            }
            _uuidIndex[uuid] = entry;

            // 【新增】同时注册到全局列表
            if (!_globalEntries.Contains(entry)) _globalEntries.Add(entry);
        }

        public void UnregisterTarget(string uuid)
        {
            if (string.IsNullOrEmpty(uuid)) return;

            if (_uuidIndex.TryGetValue(uuid, out var entry))
            {
                _uuidIndex.Remove(uuid);
                // 【新增】从全局列表移除
                _globalEntries.Remove(entry);
            }
        }

        public EventEntryBase FindEntry(string uuid)
        {
            return _uuidIndex.TryGetValue(uuid, out var e) ? e : null;
        }

        // 单投/多投统一入口
        public void DispatchToTargets(List<string> uuids, string key, PackageEvent evt)
        {
            if (uuids == null) return;
            foreach (var uuid in uuids)
            {
                var entry = FindEntry(uuid);
                if (entry == null)
                {
                    Debug.LogWarning($"入口为空！UUID = {uuid}");
                    continue;
                }
                entry?.Receive(key, evt);
            }
        }

        // 【核心修改】全局分发：遍历所有注册的入口
        public void DispatchGlobal(string listenMethodName, PackageEvent evt)
        {
            foreach (var entry in _globalEntries)
            {
                // 让每个入口自己去查表，如果它注册了这个 listenMethodName，就会执行
                entry.Receive(listenMethodName, evt);
            }
        }
        #endregion
    }
}

