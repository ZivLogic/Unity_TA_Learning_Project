using UnityEngine;

public class BalanceDebugger : MonoBehaviour
{
    public PlayerStrengthData player = new PlayerStrengthData();
    public EnemyStrengthData enemy = new EnemyStrengthData();
    public float waveGrowth = 1.2f;           // 怪物每波成长倍率
    public float playerGrowthPerWave = 1.15f; // 玩家每波实际成长（模拟解锁设施/天赋）

    private void Start()
    {
        var mgr = new BalanceManager();
        float currentDPS = player.playerDPS;

        for (int wave = 1; wave <= 5; wave++)
        {
            // 1. 预测下一波
            float predictedDPS = mgr.PredictPlayerDPS(currentDPS, wave + 1);

            // 2. 本波怪物 + 评估（用当前 DPS）
            var waveEnemy = new EnemyStrengthData
            {
                enemyDPS = enemy.enemyDPS * Mathf.Pow(waveGrowth, wave - 1),
                enemyTotalHealth = enemy.enemyTotalHealth * Mathf.Pow(waveGrowth, wave - 1),
            };
            var curPlayer = new PlayerStrengthData
            {
                playerDPS = currentDPS,
                coreHealth = player.coreHealth,
                buildingHealth = player.buildingHealth,
                resourceRate = player.resourceRate,
                control = player.control,
            };
            mgr.Evaluate(curPlayer, waveEnemy, wave);

            // 3. 记录上一波
            float previousDPS = currentDPS;

            // 4. 玩家成长（实际）
            currentDPS *= playerGrowthPerWave;

            // 5. 反馈：上一波 → 这一波
            mgr.FeedBack(previousDPS, currentDPS);
        }
    }

}
