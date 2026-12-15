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
    public void UnregisterPanel(string panelId) => _panels.Remove(panelId);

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

    private int _openPanelCount;

    public void OnPanelOpened()
    {
        _openPanelCount++;
        if (InputManager.Instance != null)
            InputManager.Instance.ModeMgr.Switch("ForbidAll");
    }

    public void OnPanelClosed()
    {
        _openPanelCount = Mathf.Max(0, _openPanelCount - 1);
        if (_openPanelCount == 0 && InputManager.Instance != null)
            InputManager.Instance.ModeMgr.Switch("NormalOperate");
    }

    public void ResetAll()
    {
        _panels.Clear();
        _openPanelCount = 0;
    }

}
