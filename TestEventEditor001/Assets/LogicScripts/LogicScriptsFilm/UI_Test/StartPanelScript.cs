using UnityEngine;

public class StartPanelScript : UIScriptBase
{
    public override void OnAllStateInjected()
    {
        base.OnAllStateInjected();   // RegisterUI + 注册到 UIManager
        Open();                       // 初始打开：显示 + 解锁鼠标
    }

    protected override void RegisterUI()
    {
        RegisterButton("StartButton", OnStartClicked);
        RegisterButton("QuitButton", OnQuitClicked);
    }

    private void OnStartClicked()
    {
        if (UIManager.Instance != null)
            UIManager.Instance.CloseAll();   // 关闭开始面板 + 残留的 ESC 面板
        if (WaveManager.Instance != null)
            WaveManager.Instance.StartGame();
    }


    private void OnQuitClicked()
    {
    #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
    #else
            Application.Quit();
    #endif
    }
}
