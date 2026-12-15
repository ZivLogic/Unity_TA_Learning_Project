using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public abstract class UIScriptBase : LogicScriptBase
{
    public override string ContainerId => "";

    /// <summary>面板是否打开</summary>
    public bool IsOpen { get; private set; }

    /// <summary>UI 实例（UIFactory 实例化到画布、挂在 Entity.ViewObject 上的预制体）</summary>
    protected GameObject View => Entity?.ViewObject;

    public virtual string PanelId => Entity?.EntityId ?? GetType().Name;


    // ============ 注册时机（统一入口） ============

    /// <summary>子类重写：注册自己的控件回调（对齐 RegisterEvents / RegisterInputs 的语义）</summary>
    protected virtual void RegisterUI() { }

    public override void OnAllStateInjected()
    {
        RegisterUI();
        if (UIManager.Instance != null)
            UIManager.Instance.RegisterPanel(PanelId, this);
    }

    private void OnDestroy()
    {
        if (UIManager.Instance != null)
            UIManager.Instance.UnregisterPanel(PanelId);
    }


    // ============ 通用注册方法（子类复用） ============

    protected T GetUI<T>(string path = null) where T : Component
    {
        if (View == null)
        {
            Debug.LogWarning($"[UIScript] {GetType().Name} 的 ViewObject 为空");
            return null;
        }
        if (string.IsNullOrEmpty(path))
            return View.GetComponentInChildren<T>();
        var t = View.transform.Find(path);
        return t != null ? t.GetComponent<T>() : null;
    }

    /// <summary>通用按钮注册：按钮路径 → 回调方法</summary>
    protected void RegisterButton(string path, UnityAction onClick)
    {
        var btn = GetUI<Button>(path);
        if (btn != null) btn.onClick.AddListener(onClick);
        else Debug.LogWarning($"[UIScript] {GetType().Name} 找不到按钮：{path}");
    }

    // ============ 打开 / 关闭 + 鼠标 + 输入暂停 ============

    public virtual void Open()
    {
        if (IsOpen) return;
        IsOpen = true;
        if (View != null)
        {
            View.SetActive(true);
            View.transform.SetAsLastSibling();   // ← 修复2：打开的面板移到最上面
        }
        if (UIManager.Instance != null)
            UIManager.Instance.OnPanelOpened();
        UnlockCursor();
    }

    public virtual void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        if (View != null) View.SetActive(false);
        if (UIManager.Instance != null)
            UIManager.Instance.OnPanelClosed();
        LockCursor();
    }



    protected void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    protected void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public override void LoadFromEntry(ILogicStateEntry entry) { }
    public override ILogicStateEntry SaveToEntry() => null;
}
