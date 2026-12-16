using UnityEngine;

public enum GameFlowPhase
{
    MainMenu,   // 开始界面
    Playing,    // 游戏进行
    Paused,     // 暂停
    Victory,    // 结算
}

/// <summary>
/// 游戏流程状态机：维护游戏流程阶段，作为「输入状态切换」的唯一权威。
/// UI 面板不再自己切输入状态，只负责表现。
/// </summary>
public class GameFlowManager : MonoBehaviour
{
    public static GameFlowManager Instance { get; private set; }
    public GameFlowPhase CurrentPhase { get; private set; } = GameFlowPhase.MainMenu;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        // 初始阶段：主菜单 → ForbidAll
        ApplyPhaseInput(GameFlowPhase.MainMenu);
    }

    // ===== 流程切换入口（唯一权威，带阶段约束）=====

    public void StartGame()
    {
        if (CurrentPhase != GameFlowPhase.MainMenu) return;   // 只有主菜单能开始
        SwitchTo(GameFlowPhase.Playing);
        WaveManager.Instance?.StartGame();                     // 开第一波
    }

    public void TogglePause()
    {
        // 只在「进行 ↔ 暂停」间切换；主菜单/结算阶段不允许暂停
        if (CurrentPhase == GameFlowPhase.Playing)
            SwitchTo(GameFlowPhase.Paused);
        else if (CurrentPhase == GameFlowPhase.Paused)
            SwitchTo(GameFlowPhase.Playing);
    }

    public void EnterVictory()
    {
        if (CurrentPhase != GameFlowPhase.Playing) return;
        SwitchTo(GameFlowPhase.Victory);
    }

    public void Restart()
    {
        if (ProductionLauncher.Instance != null)
            ProductionLauncher.Instance.ResetAndRelaunch();
        if (WaveManager.Instance != null)
            WaveManager.Instance.ResetGame();
        SwitchTo(GameFlowPhase.MainMenu);
    }

    // ===== 内部 =====

    private void SwitchTo(GameFlowPhase phase)
    {
        if (CurrentPhase == phase) return;
        CurrentPhase = phase;
        ApplyPhaseInput(phase);
        ApplyPhasePanels(phase);
    }

    private void ApplyPhaseInput(GameFlowPhase phase)
    {
        switch (phase)
        {
            case GameFlowPhase.MainMenu: InputManager.Instance?.ApplyIntent("EnterMainMenu"); break;
            case GameFlowPhase.Playing: InputManager.Instance?.ApplyIntent("EnterGame"); break;
            case GameFlowPhase.Paused: InputManager.Instance?.ApplyIntent("PauseGame"); break;
            case GameFlowPhase.Victory: InputManager.Instance?.ApplyIntent("EnterVictory"); break;
        }
    }

    private void ApplyPhasePanels(GameFlowPhase phase)
    {
        switch (phase)
        {
            case GameFlowPhase.MainMenu: UIManager.Instance?.Open("start_panel"); break;
            case GameFlowPhase.Playing: UIManager.Instance?.CloseAll(); break;
            case GameFlowPhase.Paused: UIManager.Instance?.Open("pawn_info_ui"); break;  // 暂停菜单（建议改名 pause_menu）
            case GameFlowPhase.Victory: UIManager.Instance?.Open("victory_panel"); break;
        }
    }
}
