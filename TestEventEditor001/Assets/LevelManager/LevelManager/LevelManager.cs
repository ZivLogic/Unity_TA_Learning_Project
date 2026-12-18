using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 关卡管理器：关卡循环引擎 + 修正表 + 快照。
/// 四步：StartLevel(元数据+初始) → Update(波次推进) → EndLevel(结算交接)。
/// </summary>
public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance { get; private set; }

    // 修正表 + 上下文（后续接入修正系统）
    private readonly ModifierTable _modifiers = new();
    private LevelContext _context;

    // 关卡状态
    private LevelConfig _config;
    private bool _levelRunning;
    private int _currentWave;
    private float _waveTimer;
    private bool _waveActive;
    private readonly List<Entity> _aliveEnemies = new();

    [Header("生成点")]
    public Vector3 SpawnCenter = new Vector3(500f, 2f, 500f);
    public float SpawnRadius = 8f;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        _context = new LevelContext(_modifiers);
    }

    // ===== 第一步 + 第二步：开始关卡（元数据 + 初始状态）=====
    public void StartLevel(LevelConfig config)
    {
        if (config == null) return;
        _config = config;
        _levelRunning = true;
        _currentWave = 0;
        _waveActive = false;
        _waveTimer = config.firstWaveDelay;   // ← 首波用 firstWaveDelay
        _aliveEnemies.Clear();

        Debug.Log($"[Level] 关卡开始：{config.levelId}（共 {config.totalWaves} 波，首波 {config.firstWaveDelay}s 后）");
    }


    // ===== 第三步：流程推进（波次循环）=====
    private void Update()
    {
        if (!_levelRunning) return;
        _context.CurrentWave = _currentWave;
        _context.IsRunning = _waveActive;

        if (_waveActive)
        {
            // 清理死亡敌人（回池）
            for (int i = _aliveEnemies.Count - 1; i >= 0; i--)
            {
                var e = _aliveEnemies[i];
                if (e == null || e.Lifecycle == EntityLifecycleState.Dead)
                {
                    if (e != null && e.Root != null)
                        MasterFactory.Instance.PoolFactory.ReturnToPool(e);
                    _aliveEnemies.RemoveAt(i);
                }
            }

            // 全灭 → 胜利判定 或 下一波
            if (_aliveEnemies.Count == 0)
            {
                if (_currentWave >= _config.totalWaves)
                {
                    EndLevel(true);
                    return;
                }
                _waveActive = false;
                _waveTimer = _config.waveInterval;
                Debug.Log($"[Level] 第 {_currentWave} 波清空，{_waveTimer}s 后下一波");
            }
        }
        else
        {
            _waveTimer -= Time.deltaTime;
            if (_waveTimer <= 0f) StartWave();
        }
    }

    private void StartWave()
    {
        _currentWave++;
        _waveActive = true;
        _aliveEnemies.Clear();

        var blueprint = MasterFactory.Instance?.GetBlueprint(_config.enemyBlueprintId);
        if (blueprint == null) return;

        float strength = Mathf.Pow(_config.enemyStrengthGrowth, _currentWave - 1);

        for (int i = 0; i < _config.enemiesPerWave; i++)
        {
            Entity entity = MasterFactory.Instance.PoolFactory.GetFromPool(blueprint.poolId);
            bool fromPool = entity != null;
            if (!fromPool)
                entity = MasterFactory.Instance.CreateEntity(blueprint);
            if (entity == null) continue;

            entity.SaveState = false;   // 临时实体不存档

            Vector2 circle = Random.insideUnitCircle * SpawnRadius;
            entity.Root.transform.position = SpawnCenter + new Vector3(circle.x, 0f, circle.y);

            if (!fromPool)
                LogicStateManager.Instance?.InitializeEntity(entity, false);

            _aliveEnemies.Add(entity);
        }

        Debug.Log($"[Level] 第 {_currentWave} 波开始，生成 {_config.enemiesPerWave} 个敌人（强度 ×{strength:F2}）");
    }

    // ===== 第四步：结算交接 =====
    private void EndLevel(bool victory)
    {
        _levelRunning = false;
        _waveActive = false;
        _aliveEnemies.Clear();

        var result = new LevelResult { Victory = victory };
        Debug.Log($"[Level] 关卡结束：{(victory ? "胜利" : "失败")}");

        // 交接给 GameFlow（统一切结算阶段，胜负数据放 result）
        GameFlowManager.Instance?.EnterVictory();
    }

    // 重置（重新开始用）
    public void ResetLevel()
    {
        _levelRunning = false;
        _waveActive = false;
        _currentWave = 0;
        _aliveEnemies.Clear();
    }
}
