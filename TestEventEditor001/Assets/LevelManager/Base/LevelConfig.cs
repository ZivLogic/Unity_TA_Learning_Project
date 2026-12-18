using System;

/// <summary>关卡配置：四步流程的数据</summary>
[Serializable]
public class LevelConfig
{
    // ===== 第一步：元数据 =====
    public string levelId;
    public string displayName;
    public int seed;                      //关卡种子

    // ===== 第二步：初始状态 =====
    public int totalWaves = 3;              // 总波次（坚持 N 波胜利）
    public float waveInterval = 10f;        // 波次间隔（秒）
    public float firstWaveDelay = 5f;   // 首波延迟（初始建设时间）
    public string enemyBlueprintId = "test_AI";   // 敌人蓝图

    // ===== 第三步：波次成长（先简化，后续从波次表读）=====
    public float enemyStrengthGrowth = 1.2f;   // 每波怪物强度成长倍率
    public int enemiesPerWave = 3;             // 每波敌人数量
}
