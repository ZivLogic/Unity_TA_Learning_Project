using UnityEngine;

public class LevelSelectPanelScript : UIScriptBase
{
    public override void OnAllStateInjected()
    {
        base.OnAllStateInjected();
        if (View != null) View.SetActive(false);   // 初始隐藏，选关阶段才打开
    }

    protected override void RegisterUI()
    {
        RegisterButton("EnterButton", OnEnterClicked);
        RegisterButton("BackButton", OnBackClicked);
    }

    private void OnEnterClicked()
    {
        // 先写死一个默认关卡，后续从关卡列表读
        var config = new LevelConfig { levelId = "level_001", totalWaves = 3 };
        GameFlowManager.Instance?.StartLevel(config);
    }

    private void OnBackClicked()
    {
        GameFlowManager.Instance?.EnterMainMenu();
    }

}
