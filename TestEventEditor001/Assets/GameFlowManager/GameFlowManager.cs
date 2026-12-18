using UnityEngine;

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

    // 开始界面点"开始" → 进选关
    public void EnterLevelSelect()
    {
        if (CurrentPhase != GameFlowPhase.MainMenu) return;
        SwitchTo(GameFlowPhase.LevelSelect);
    }

    // 选关界面点"进入" → 进关卡（原来 StartGame 的逻辑搬这）
    public void StartLevel(LevelConfig config)
    {
        if (CurrentPhase != GameFlowPhase.LevelSelect) return;
        SwitchTo(GameFlowPhase.Playing);
        LevelManager.Instance?.StartLevel(config);
    }

    public void EnterMainMenu()
    {
        if (CurrentPhase != GameFlowPhase.LevelSelect) return;   // 只有选关能返回主菜单
        SwitchTo(GameFlowPhase.MainMenu);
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
        if (LevelManager.Instance != null)
            LevelManager.Instance?.ResetLevel();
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
            case GameFlowPhase.LevelSelect: InputManager.Instance?.ApplyIntent("EnterMainMenu"); break;  // 和主菜单一样禁止操作
        }
    }

    private void ApplyPhasePanels(GameFlowPhase phase)
    {
        // 阶段互斥：先关所有面板，再开当前阶段的面板
        UIManager.Instance?.CloseAll();

        switch (phase)
        {
            case GameFlowPhase.MainMenu: UIManager.Instance?.Open("start_panel"); break;
            case GameFlowPhase.LevelSelect: UIManager.Instance?.Open("level_select"); break;
            case GameFlowPhase.Paused: UIManager.Instance?.Open("pawn_info_ui"); break;
            case GameFlowPhase.Victory: UIManager.Instance?.Open("victory_panel"); break;
                // Playing：无面板，已由 CloseAll 清空
        }
    }

}
