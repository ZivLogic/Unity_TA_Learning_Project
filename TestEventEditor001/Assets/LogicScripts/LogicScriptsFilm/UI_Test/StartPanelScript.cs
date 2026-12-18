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
        GameFlowManager.Instance?.EnterLevelSelect();   // 原来是 StartGame，现在先进选关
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
