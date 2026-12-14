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

    private void StartWave()
    {
        _currentWave++;
        _waveActive = true;
        _aliveEnemies.Clear();

        int count = _config != null ? _config.EnemiesPerWave : 3;
        var blueprint = MasterFactory.Instance?.GetBlueprint(
            _config != null ? _config.EnemyBlueprintId : "test_AI");
        if (blueprint == null) return;

        //获取蓝图对应对象池
        var blueprint_pool = blueprint.poolId;
        if (blueprint_pool == null) return;
        

        for (int i = 0; i < count; i++)
        {
            Entity entity = new Entity();
            var entity_pool = MasterFactory.Instance.PoolFactory.GetFromPool(blueprint_pool);
            entity = entity_pool;
            if (entity == null)
            {
                var entity_Craet = MasterFactory.Instance.CreateEntity(blueprint);
                entity = entity_Craet;
                if (entity == null) continue;
            }

            entity.SaveState = false;   // 波次敌人是临时实体，不逐个存档

            // 散开生成
            Vector2 circle = Random.insideUnitCircle * SpawnRadius;
            entity.Root.transform.position = SpawnCenter + new Vector3(circle.x, 0f, circle.y);

            LogicStateManager.Instance?.InitializeEntity(entity, false);   // ← 新增：初始化（不恢复存档，用默认满血/就绪）

            _aliveEnemies.Add(entity);
        }

        Debug.Log($"[Wave] 第 {_currentWave} 波开始，生成 {count} 个敌人");
    }
}
