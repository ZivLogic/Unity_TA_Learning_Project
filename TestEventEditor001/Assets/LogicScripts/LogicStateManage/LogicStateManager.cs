using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;


//逻辑状态管理器：统一保存/加载所有逻辑状态

//保存流程：
//1.读取顶级注册表
//2.遍历每个父容器
//3.收集所有脚本实例的数据
//4.写入对应的父容器JSON

//加载流程：
//1.读取顶级注册表
//2.遍历每个父容器
//3.遍历父容器种的子容器
//4.通过UUID查找实体
//5.调用脚本的LoadFromEntry

public class LogicStateManager : MonoBehaviour
{
    private static LogicStateManager _instance;
    public static LogicStateManager Instance => _instance;

    /// <summary>所有逻辑状态是否注入完成</summary>
    public bool IsAllStateInjected { get; private set; }

    /// <summary>
    /// 加载模式：true = 续进度（读运行时存档）；false = 重置（只读保底默认，跳过存档）。
    /// 开发期在 Inspector 勾选切换；后续可抽到开发控制脚本。
    /// </summary>
    [SerializeField] private bool _useRuntimeSave = true;


    /// <summary>反更改标记（重载/阶段回退时用）</summary>
    public void ResetStateInjected()
    {
        IsAllStateInjected = false;
    }

    // 逻辑状态存档目录（运行时写，游戏存一半的状态，永不热更）
    private static string SaveDir => Path.Combine(ConfigPaths.SaveRoot, ConfigDirs.LogicState);

    // 逻辑状态保底默认目录（预留，每局初始重置用，以后走热更）
    private static string DefaultDir => Path.Combine(ConfigPaths.DefaultRoot, ConfigDirs.LogicStateDefault);

    // 本地默认目录（热更 + 首次复制，persistentDataPath 下可写）
    private static string LocalDefaultDir => Path.Combine(ConfigPaths.SaveRoot, ConfigDirs.LogicStateDefault);



    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);

        EnsureLocalDefault();   // ← 新增

        Debug.Log("[LogicStateManager] 逻辑脚本数值注入器初始化完成");
    }

    /// <summary>
    /// 首次启动：把出厂默认配置复制到本地默认目录。
    /// 之后热更只更新本地默认目录，出厂目录保持只读。
    /// 注：热更若已成功，本地默认目录已存在，这里会直接跳过。
    /// </summary>
    private void EnsureLocalDefault()
    {
        if (Directory.Exists(LocalDefaultDir)) return;
        if (!Directory.Exists(DefaultDir)) return;   // 出厂默认还没生成，跳过

        Directory.CreateDirectory(LocalDefaultDir);
        foreach (var file in Directory.GetFiles(DefaultDir))
        {
            string fileName = Path.GetFileName(file);
            File.Copy(file, Path.Combine(LocalDefaultDir, fileName), true);
        }
        Debug.Log("[LogicStateManager] 首次启动，已复制出厂默认配置到本地默认目录");
    }


    /// <summary>从 LogicState 目录读注册表（存档目录优先，回退保底默认目录）。</summary>
    private LogicStateRegistry LoadRegistry()
    {
        string json = ReadRegistryFile();   // ← 原来 ReadStateFile(RegistryFileName)
        if (string.IsNullOrEmpty(json)) return null;
        try { return JsonUtility.FromJson<LogicStateRegistry>(json); }
        catch (Exception e)
        {
            Debug.LogError($"[LogicStateManager] 注册表解析失败: {e.Message}");
            return null;
        }
    }

    /// <summary>
    /// 读注册表：固定从出厂默认目录读。
    /// 未来 registry 接热更时，改为先读本地默认目录（LocalDefaultDir），回退出厂目录。
    /// </summary>
    private string ReadRegistryFile()
    {
        string defPath = Path.Combine(DefaultDir, ConfigDirs.LogicStateRegistryFile);
        if (File.Exists(defPath)) return File.ReadAllText(defPath);
        return null;
    }


    #region 保存
    public void SaveAllStates()
    {
        SaveAllStatesTo(SaveDir);
    }

    /// <summary>一键把当前所有实体状态保存为包内保底默认配置（开发期工具，打包后只读）。</summary>
    [ContextMenu("Save Current As Default")]
    public void SaveCurrentAsDefault()
    {
        SaveAllStatesTo(DefaultDir);
    }

    private void SaveAllStatesTo(string targetDir)
    {
        Debug.Log("[LogicStateManager] ========= 开始保存所有逻辑状态 =========");

        var registry = LoadRegistry();
        if (registry?.entries == null)
        {
            Debug.LogWarning("[LogicStateManager]注册表为空");
            return;
        }

        foreach (var entry in registry.entries)
        {
            SaveContainer(entry, targetDir);
        }

        Debug.Log("[LogicStateManager] ======== 保存完成 =========");
    }


    //保存单个父容器
    private void SaveContainer(LogicStateRegistry.LogicStateEntry entry, string targetDir)
    {
        var scriptType = FindScriptType(entry.scriptName);
        if (scriptType == null)
        {
            Debug.LogError($"[LogicStateManager] 找不到脚本类型：{entry.scriptName}");
            return;
        }

        var entries = new List<ILogicStateEntry>();
        foreach (var script in FindAllScripts(scriptType))
        {
            if (script is not LogicScriptBase logicBase) continue;
            if (logicBase.Entity != null && !logicBase.Entity.SaveState) continue;
            var data = logicBase.SaveToEntry();
            if (data != null) entries.Add(data);
        }

        WriteContainerToJson(entry, entries, targetDir);
        Debug.Log($"[LogicStateManager] 保存{entry.scriptName}: {entries.Count}条数据");
    }



    private void WriteContainerToJson(LogicStateRegistry.LogicStateEntry entry, List<ILogicStateEntry> entries, string targetDir)
    {
        var containerType = FindContainerType(entry.containerType);
        if (containerType == null)
        {
            Debug.LogError($"[LogicStateManager] 容器类型不存在：{entry.containerType}");
            return;
        }

        // 1. 构造容器对象（如 PlayerStateContainer）
        var container = Activator.CreateInstance(containerType);

        // 2. 反射设 entries 数组
        var entriesField = containerType.GetField("entries");
        var entryType = entriesField.FieldType.GetElementType();   // 如 PlayerStateEntry
        var array = Array.CreateInstance(entryType, entries.Count);
        for (int i = 0; i < entries.Count; i++)
            array.SetValue(entries[i], i);
        entriesField.SetValue(container, array);

        // 3. JsonUtility 序列化（与加载侧 FromJson 统一）
        string json = JsonUtility.ToJson(container, true);

        // 4. 写文件
        if (!Directory.Exists(targetDir)) Directory.CreateDirectory(targetDir);
        string path = Path.Combine(targetDir, entry.savePath);
        File.WriteAllText(path, json);
    }

    #endregion

    #region 加载
    private readonly Dictionary<string, Type> _containerTypeCache = new();

    /// <summary>按 containerType 类名反射找类型（带缓存，替代 ConfigManager.GetConfigType）。</summary>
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
        Debug.LogWarning($"[LogicStateManager] 找不到容器类型: {containerType}");
        return null;
    }


    //加载所有逻辑状态
    public void LoadAllStates()
    {
        IsAllStateInjected = false;   // 【新增】重载前重置，防提前就绪

        Debug.Log("[LogicStateManager] ========== 开始加载所有逻辑状态 ===========");

        var registry = LoadRegistry();
        if (registry?.entries == null)
        {
            Debug.LogWarning("[LogicStateManager] 注册表为空");
            NotifyAllScriptsReady();   // 即使没注册表，也要标"就绪"
            return;
        }

        foreach (var entry in registry.entries)
            LoadContainer(entry);

        NotifyAllScriptsReady();       // 【新增】统一通知
        Debug.Log("[LogicStateManager] =========== 加载完成 ==========");
    }

    //加载单个父容器
    private void LoadContainer(LogicStateRegistry.LogicStateEntry entry)
    {
        // 1. 拿容器类型（复用 ConfigManager 的扫描结果，避免再反射扫一遍）
        var containerType = FindContainerType(entry.containerType);
        if (containerType == null)
        {
            Debug.LogWarning($"[LogicStateManager] 容器类型不存在：{entry.containerId}");
            return;
        }

        // 2. 读存档文件（存档目录优先，回退保底默认目录）
        string json = ReadStateFile(entry.savePath);
        if (string.IsNullOrEmpty(json))
        {
            Debug.Log($"[LogicStateManager] 无存档或默认配置，跳过：{entry.savePath}");
            return;
        }

        // 3. 反序列化到容器类型
        object containerConfig;
        try { containerConfig = JsonUtility.FromJson(json, containerType); }
        catch (Exception e)
        {
            Debug.LogError($"[LogicStateManager] 状态反序列化失败 {entry.savePath}: {e.Message}");
            return;
        }
        if (containerConfig == null) return;

        // 4. 反射拿 entries
        var entriesField = containerType.GetField("entries");
        var entriesArray = entriesField?.GetValue(containerConfig) as Array;
        if (entriesArray == null) return;

        // 5. 遍历子容器（原逻辑不变）
        int LoadedCount = 0;
        foreach (var childEntry in entriesArray)
        {
            if (childEntry is not ILogicStateEntry stateEntry) continue;

            var entity = MasterFactory.Instance.FindByUUID(stateEntry.GetUUID());
            if (entity == null && !string.IsNullOrEmpty(stateEntry.GetTag()))
                entity = MasterFactory.Instance.FindFirstByTag(stateEntry.GetTag());

            if (entity == null)
            {
                Debug.LogWarning($"[LogicStateManager] 找不到实体：{stateEntry.GetUUID()}");
                continue;
            }

            var script = FindScriptOnEntity(entity, entry.scriptName);
            if (script == null)
            {
                Debug.LogWarning($"[LogicStateManager] 实体上没脚本：{entry.scriptName}");
                continue;
            }

            script.LoadFromEntry(stateEntry);
            LoadedCount++;
        }
        Debug.Log($"[LogicStateManager] 加载{entry.scriptName} : {LoadedCount} 条数据");
    }

    /// <summary>读状态文件：存档目录优先，回退保底默认目录；都没有返回 null。</summary>
    private string ReadStateFile(string fileName)
    {
        // 续进度模式：先读运行时存档
        if (_useRuntimeSave)
        {
            string savePath = Path.Combine(SaveDir, fileName);
            if (File.Exists(savePath)) return File.ReadAllText(savePath);
        }

        // 本地默认（热更后的默认数据）
        string localPath = Path.Combine(LocalDefaultDir, fileName);
        if (File.Exists(localPath)) return File.ReadAllText(localPath);

        // 出厂默认（兜底）
        string defPath = Path.Combine(DefaultDir, fileName);
        if (File.Exists(defPath)) return File.ReadAllText(defPath);

        return null;
    }

    /// <summary>初始化所有实体，可选恢复存档（重新开始传 false，不读档）</summary>
    public void InitializeAllEntities(bool restoreFromSave)
    {
        foreach (var entity in MasterFactory.Instance.GetAllEntities())
            InitializeEntity(entity, restoreFromSave);
    }



    #endregion

    #region 运行中注入逻辑状态

    /// <summary>初始化单个实体：可选恢复存档 + 就绪通知。供运行时动态生成（波次刷怪）调用。</summary>
    public void InitializeEntity(Entity entity, bool restoreFromSave)
    {
        if (entity == null) return;

        // 加载配置（规则表、Buff 配置，幂等，与存档无关）
        foreach (var s in entity.LogicScripts)
            if (s is EntityStateMachineBase sm) sm.LoadConfigs();

        // 1. 可选：从存档/默认配置恢复数据
        if (restoreFromSave)
        {
            var registry = LoadRegistry();
            if (registry?.entries != null)
            {
                foreach (var entry in registry.entries)
                {
                    var script = FindScriptOnEntity(entity, entry.scriptName);
                    if (script == null) continue;
                    var stateEntry = FindStateEntry(entry, entity);
                    if (stateEntry != null)
                        script.LoadFromEntry(stateEntry);
                }
            }
        }

        // 2. 就绪通知（无论是否恢复存档都要执行）
        foreach (var s in entity.LogicScripts)
        {
            if (s is LogicScriptBase logic)
            {
                try { logic.OnAllStateInjected(); }
                catch (Exception e) { Debug.LogError($"[LogicStateManager] {s.name} 就绪回调异常：{e}"); }
            }
        }
    }

    /// <summary>从状态容器里找某实体的子条目（按 UUID 匹配）。</summary>
    private ILogicStateEntry FindStateEntry(LogicStateRegistry.LogicStateEntry entry, Entity entity)
    {
        string json = ReadStateFile(entry.savePath);
        if (string.IsNullOrEmpty(json)) return null;

        var containerType = FindContainerType(entry.containerType);
        if (containerType == null) return null;

        object containerConfig;
        try { containerConfig = JsonUtility.FromJson(json, containerType); }
        catch { return null; }
        if (containerConfig == null) return null;

        var entriesField = containerType.GetField("entries");
        var entriesArray = entriesField?.GetValue(containerConfig) as Array;
        if (entriesArray == null) return null;

        foreach (var child in entriesArray)
        {
            if (child is ILogicStateEntry stateEntry && stateEntry.GetUUID() == entity.UUID)
                return stateEntry;
        }
        return null;
    }


    #endregion

    #region 工具方法 

    //查找脚本类型
    private readonly Dictionary<string, Type> _typeCache = new();

    private Type FindScriptType(string scriptName)
    {
        if (_typeCache.TryGetValue(scriptName, out var cached)) return cached;

        var type = Type.GetType(scriptName);
        if (type == null)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                type = assembly.GetType(scriptName);
                if (type != null) break;
            }
        }
        if (type != null) _typeCache[scriptName] = type;
        return type;
    }

    //查找场景中所有该类型的脚本
    // 原：FindObjectsOfType(scriptType) 全场景扫
    // 新：查 MasterFactory 权威缓存
    private List<LogicScriptBase> FindAllScripts(Type scriptType)
    {
        return MasterFactory.Instance.GetScriptsByType(scriptType);
    }

    //在实体上查找指定脚本
    private LogicScriptBase FindScriptOnEntity(Entity entity, string scriptName)
    {
        foreach (var script in entity.LogicScripts)
        {
            if (script.GetType().Name == scriptName && script is LogicScriptBase logicBase)
            {
                return logicBase;
            }
        }
        return null;
    }

    //统一通知
    private void NotifyAllScriptsReady()
    {
        var allScripts = MasterFactory.Instance.GetAllScripts();
        var sorted = SortScriptsByDependency(allScripts);

        foreach (var s in sorted)
        {
            try { s.OnAllStateInjected(); }
            catch (Exception e)
            {
                Debug.LogError($"[LogicStateManager] {s.name} 就绪回调异常：{e}");
            }
        }

        IsAllStateInjected = true;
        Debug.Log($"[LogicStateManager] 所有脚本数据注入完成，共 {allScripts.Count} 个");
    }

    /// <summary>按 WaitForScripts 依赖拓扑排序（同 Entity 内排序）。</summary>
    private List<LogicScriptBase> SortScriptsByDependency(List<LogicScriptBase> scripts)
    {
        var result = new List<LogicScriptBase>();
        var visited = new HashSet<LogicScriptBase>();
        var visiting = new HashSet<LogicScriptBase>();

        void Visit(LogicScriptBase script)
        {
            if (visited.Contains(script)) return;
            if (visiting.Contains(script))
            {
                Debug.LogWarning($"[LogicStateManager] 检测到脚本依赖环：{script.GetType().Name}，跳过");
                return;
            }
            visiting.Add(script);

            foreach (var depType in script.WaitForScripts)
            {
                var dep = FindDependency(script, scripts, depType);
                if (dep != null) Visit(dep);
            }

            visiting.Remove(script);
            visited.Add(script);
            result.Add(script);
        }

        foreach (var script in scripts)
            Visit(script);

        return result;
    }

    /// <summary>找同 Entity 内的依赖脚本实例。</summary>
    private LogicScriptBase FindDependency(LogicScriptBase script, List<LogicScriptBase> scripts, Type depType)
    {
        foreach (var s in scripts)
        {
            if (s != script && s.Entity == script.Entity && depType.IsAssignableFrom(s.GetType()))
                return s;
        }
        return null;
    }

    #endregion
}