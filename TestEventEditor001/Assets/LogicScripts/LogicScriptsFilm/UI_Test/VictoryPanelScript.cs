using UnityEngine;

public class VictoryPanelScript : UIScriptBase
{
    public override void OnAllStateInjected()
    {
        base.OnAllStateInjected();   // RegisterUI + 注册到 UIManager
        if (View != null) View.SetActive(false);   // 初始隐藏，胜利时才打开
    }

    protected override void RegisterUI()
    {
        RegisterButton("RestartButton", OnRestart);
        RegisterButton("QuitButton", OnQuit);
    }

    private void OnRestart()
    {
        if (ProductionLauncher.Instance != null)
            ProductionLauncher.Instance.ResetAndRelaunch();
        if (WaveManager.Instance != null)
            WaveManager.Instance.ResetGame();
    }

    private void OnQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
