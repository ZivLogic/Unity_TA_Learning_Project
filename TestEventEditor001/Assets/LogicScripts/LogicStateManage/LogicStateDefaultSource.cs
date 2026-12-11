using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// 逻辑状态默认配置热更源。
/// 只热更"已有容器的数值"，不热更容器定义（registry 固定读出厂的，代码打包后无法新增容器）。
/// DefaultSubDir = "LogicState/Default" 会派生：
///   出厂 DefaultDir = StreamingAssets/LogicState/Default
///   热更 HotDir    = persistentDataPath/LogicState/Default（即本地默认目录）
/// </summary>
public class LogicStateDefaultSource : ConfigSourceBase
{
    public override string SourceId => "LogicState";
    public override string DefaultSubDir => ConfigDirs.LogicStateDefault;
    public override IConfigSerializer Serializer => ConfigSerializers.JsonUtility;

    private readonly Dictionary<string, Type> _containerTypeCache = new();

    public override string[] GetFileNames()
    {
        var registry = LoadFactoryRegistry();
        if (registry?.entries == null) return Array.Empty<string>();

        var names = new List<string>();
        foreach (var entry in registry.entries)
            if (!string.IsNullOrEmpty(entry.savePath))
                names.Add(entry.savePath);
        return names.ToArray();
    }

    public override bool ValidateFile(string fileName, string content)
    {
        var registry = LoadFactoryRegistry();
        if (registry?.entries == null) return false;

        foreach (var entry in registry.entries)
        {
            if (entry.savePath != fileName) continue;

            var type = FindContainerType(entry.containerType);
            if (type == null) return false;
            try { return JsonUtility.FromJson(content, type) != null; }
            catch (Exception e)
            {
                Debug.LogError($"[{SourceId}] {fileName} 校验失败: {e.Message}");
                return false;
            }
        }
        Debug.LogWarning($"[{SourceId}] 未在注册表找到文件: {fileName}");
        return false;
    }

    public override void OnHotUpdated()
    {
        // 逻辑状态加载在 InitGame 阶段（阶段4），热更在阶段2，热更后自然读到新数据，无需立即重载。
        // 未来若支持运行时热更，再在这里调 LogicStateManager 重载。
        Debug.Log($"[{SourceId}] 默认配置已更新");
    }

    /// <summary>读出厂的注册表（registry 固定，不热更）。</summary>
    private LogicStateRegistry LoadFactoryRegistry()
    {
        string path = Path.Combine(DefaultDir, ConfigDirs.LogicStateRegistryFile);
        if (!File.Exists(path)) return null;
        try { return JsonUtility.FromJson<LogicStateRegistry>(File.ReadAllText(path)); }
        catch (Exception e)
        {
            Debug.LogError($"[{SourceId}] 注册表解析失败: {e.Message}");
            return null;
        }
    }

    private Type FindContainerType(string containerType)
    {
        if (string.IsNullOrEmpty(containerType)) return null;
        if (_containerTypeCache.TryGetValue(containerType, out var cached)) return cached;

        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            foreach (var t in asm.GetTypes())
            {
                if (t.Name == containerType)
                {
                    _containerTypeCache[containerType] = t;
                    return t;
                }
            }
        }
        return null;
    }
}
