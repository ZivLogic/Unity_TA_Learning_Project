using System.Collections.Generic;
using UnityEngine;

public class WaveManager : MonoBehaviour
{
    public static WaveManager Instance { get; private set; }

    [Header("生成点")]
    public Vector3 SpawnCenter = new Vector3(520f, 2f, 520f);  // 生成中心（玩家初始位置）
    public float SpawnRadius = 8f;                              // 散开半径

    private WaveConfig _config;
    private int _currentWave;
    private float _waveTimer;
    private bool _waveActive;
    private readonly List<Entity> _aliveEnemies = new();

    private bool _gameStarted;

    public int TotalWaves = 3;   // 总波次，打完即胜利



    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        _config = ConfigAPI.Get<WaveConfig>();
        _waveTimer = _config != null ? _config.WaveInterval : 5f;
    }

    private void Update()
    {
        if (!_gameStarted) return;   // ← 没点开始，不跑波次

        if (_waveActive)
        {
            // 清理已死亡的敌人
            for (int i = _aliveEnemies.Count - 1; i >= 0; i--)
            {
                var e = _aliveEnemies[i];
                if (e == null || e.Lifecycle == EntityLifecycleState.Dead)
                {
                    if (e != null && e.Root != null)
                        //MasterFactory.Instance?.DestroyEntity(e.UUID);   // 权威销毁
                        MasterFactory.Instance.PoolFactory.ReturnToPool(e);
                    _aliveEnemies.RemoveAt(i);
                }
            }

            // 全灭 → 进入下一波倒计时
            if (_aliveEnemies.Count == 0)
            {
                // 打完所有波 → 胜利
                if (_config != null && _currentWave >= _config.TotalWaves)
                {
                    OnVictory();
                    return;
                }

                _waveActive = false;
                _waveTimer = _config != null ? _config.WaveInterval : 5f;
                Debug.Log($"[Wave] 第 {_currentWave} 波清空，{_waveTimer} 秒后下一波");
            }

        }
        else
        {
            _waveTimer -= Time.deltaTime;
            if (_waveTimer <= 0f)
                StartWave();
        }
    }

    public void StartGame()
    {
        _gameStarted = true;
        _waveTimer = 0f;   // 立即开第一波
    }


    private void StartWave()
    {
        _currentWave++;
        _waveActive = true;
        _aliveEnemies.Clear();

        int count = _config != null ? _config.EnemiesPerWave : 3;
        var blueprint = MasterFactory.Instance?.GetBlueprint(
            _config != null ? _config.EnemyBlueprintId : "test_AI");
        if (blueprint == null) return;

        string poolId = blueprint.poolId;
        if (string.IsNullOrEmpty(poolId))
        {
            Debug.LogError($"[Wave] 蓝图 {blueprint.blueprintId} 没配置 poolId，无法池化");
            return;
        }

        for (int i = 0; i < count; i++)
        {
            // 优先出池，池空则新建
            Entity entity = MasterFactory.Instance.PoolFactory.GetFromPool(poolId);
            bool fromPool = entity != null;
            if (!fromPool)
                entity = MasterFactory.Instance.CreateEntity(blueprint);
            if (entity == null) continue;

            entity.SaveState = false;   // 临时实体不存档

            // 散开生成
            Vector2 circle = Random.insideUnitCircle * SpawnRadius;
            entity.Root.transform.position = SpawnCenter + new Vector3(circle.x, 0f, circle.y);

            // 只有新建的实体需要初始化（出池的已在 OnUnpooled 恢复状态）
            if (!fromPool)
                LogicStateManager.Instance?.InitializeEntity(entity, false);

            _aliveEnemies.Add(entity);
        }

        Debug.Log($"[Wave] 第 {_currentWave} 波开始，生成 {count} 个敌人");
    }

    private void OnVictory()
    {
        _waveActive = false;
        _gameStarted = false;
        Debug.Log("[Wave] 所有波次完成，游戏胜利！");
        if (UIManager.Instance != null)
            UIManager.Instance.Open("victory_panel");
    }

    public void ResetGame()
    {
        _gameStarted = false;
        _currentWave = 0;
        _waveActive = false;
        _aliveEnemies.Clear();
        _waveTimer = _config != null ? _config.WaveInterval : 5f;
    }


}
