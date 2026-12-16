using UnityEngine;

public class PauseMenuScript : UIScriptBase
{
    public override void OnAllStateInjected()
    {
        base.OnAllStateInjected();   // 触发 RegisterUI
        if (View != null) View.SetActive(false);   // 初始隐藏
    }

    protected override void RegisterUI()
    {
        RegisterButton("ResumeButton", OnResume);
        RegisterButton("QuitButton", OnQuit);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
            GameFlowManager.Instance?.TogglePause();
    }

    private void OnResume() => GameFlowManager.Instance?.TogglePause();

    private void OnQuit()
    {
    #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;   // 编辑器里：停止 Play 模式
    #else
        Application.Quit();                                // 打包后：真正退出应用
    #endif
    }


}
