using System;
using UnityEngine;

// ===== 玩家方强度数据（假数据，后续由脚本通过接口上报）=====
[Serializable]
public class PlayerStrengthData
{
    public float playerDPS = 10f;        // 玩家 DPS
    public float coreHealth = 500f;      // 核心血量
    public float buildingHealth = 0f;    // 建筑血量（折算进有效核心血量）
    public float resourceRate = 10f;     // 资源速率
    public float control = 0f;           // 控制强度 0~1
}

// ===== 怪物方强度数据 =====
[Serializable]
public class EnemyStrengthData
{
    public float enemyDPS = 10f;          // 怪物 DPS
    public float enemyTotalHealth = 500f; // 怪物总血量
}

// ===== 平衡结果 =====
public class BalanceResult
{
    public float KillTime;
    public float BreachTime;
    public float Ratio;
    public string Suggestion;
}

// ===== 预测器：预测玩家未来强度 + 反馈修正（简易在线学习）=====
public class BalancePredictor
{
    public float GrowthRate = 1.1f;      // 成长率：持续学习，逼近真实成长率（系统偏差）
    public float SmoothFactor = 0.3f;     // 平滑系数 = 追回速率
    private float _correction = 1f;       // 临时修正：应趋近 1

    public float Predict(float currentStrength, int currentWave, int targetWave)
        => currentStrength * Mathf.Pow(GrowthRate, targetWave - currentWave) * _correction;

    public void FeedBack(float previousStrength, float actualStrength)
    {
        float actualGrowth = actualStrength / previousStrength;   // 这一波实际成长率

        // 1. 修正系统偏差：让 GrowthRate 逼近真实成长率
        GrowthRate = Mathf.Lerp(GrowthRate, actualGrowth, SmoothFactor);

        // 2. 修正临时偏差：用新 GrowthRate 重算误差，_correction 应收敛到 1
        float predicted = previousStrength * GrowthRate;
        float error = actualStrength / predicted;
        _correction = Mathf.Lerp(_correction, error, SmoothFactor);

        Debug.Log($"[Balance] 实际成长率={actualGrowth:F3}, GrowthRate→{GrowthRate:F3}, 修正系数→{_correction:F3}");
    }
}


// ===== 平衡管理器（诊断器，只读，给建议不改数据）=====
public class BalanceManager
{
    public float ResourceGrowthFactor = 0.05f;
    public float ControlFactor = 0.5f;

    private readonly BalancePredictor _predictor = new BalancePredictor();
    private int _currentWave = 1;

    public BalanceResult Evaluate(PlayerStrengthData player, EnemyStrengthData enemy, int wave)
    {
        _currentWave = wave;

        float effectiveCoreHealth = player.coreHealth + player.buildingHealth;
        float growth = 1f + player.resourceRate * ResourceGrowthFactor;
        float effectivePlayerDPS = player.playerDPS * growth;
        float effectiveEnemyDPS = enemy.enemyDPS * (1f - player.control * ControlFactor);

        float killTime = enemy.enemyTotalHealth / effectivePlayerDPS;
        float breachTime = effectiveCoreHealth / effectiveEnemyDPS;
        float ratio = killTime / breachTime;

        string suggestion;
        if (ratio < 0.8f) suggestion = "玩家偏强，建议加强怪物血量/攻击";
        else if (ratio > 1.2f) suggestion = "玩家偏弱，建议加强玩家攻击/核心血量/资源";
        else suggestion = "强度接近，平衡正常";

        Debug.Log($"[Balance] 第{wave}波: 击杀={killTime:F2}s, 攻破={breachTime:F2}s, 强度比={ratio:F2} → {suggestion}");

        return new BalanceResult { KillTime = killTime, BreachTime = breachTime, Ratio = ratio, Suggestion = suggestion };
    }

    /// <summary>预测玩家在 targetWave 的 DPS（用预测器）</summary>
    public float PredictPlayerDPS(float currentDPS, int targetWave)
        => _predictor.Predict(currentDPS, _currentWave, targetWave);

    /// <summary>波次结束反馈：实测 vs 预测，修正预测权威</summary>
    public void FeedBack(float previousDPS, float actualDPS)
    => _predictor.FeedBack(previousDPS, actualDPS);

}
