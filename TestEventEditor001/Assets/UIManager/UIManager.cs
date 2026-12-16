using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// UI 管理器：panelId → 面板脚本 索引，O(1) 查询，不遍历 Entity 根。
/// panelId 约定 = UI 蓝图的 blueprintId。
/// </summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    private readonly Dictionary<string, UIScriptBase> _panels = new();

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void RegisterPanel(string panelId, UIScriptBase panel) => _panels[panelId] = panel;
    public void UnregisterPanel(string panelId, UIScriptBase panel)
    {
        if (_panels.TryGetValue(panelId, out var existing) && existing == panel)
            _panels.Remove(panelId);
    }


    public UIScriptBase GetPanel(string panelId)
        => _panels.TryGetValue(panelId, out var p) ? p : null;

    public void Open(string panelId)
    {
        if (_panels.TryGetValue(panelId, out var p)) p.Open();
    }

    public void Close(string panelId)
    {
        if (_panels.TryGetValue(panelId, out var p)) p.Close();
    }

    public void CloseAll()
    {
        foreach (var p in _panels.Values) p.Close();
    }

    public void ResetAll()
    {
        _panels.Clear();
    }

}
