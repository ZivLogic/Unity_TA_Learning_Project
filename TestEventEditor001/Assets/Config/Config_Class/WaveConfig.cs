using System;
using UnityEngine;

[Serializable]
[Config(configId: "wave_config", priority: 100)]
public class WaveConfig : ConfigDefinition
{
    public float WaveInterval = 10f;              // 波次间隔（秒）
    public int EnemiesPerWave = 3;                // 每波敌人数量
    public string EnemyBlueprintId = "test_AI";   // 敌人蓝图 ID
    public int TotalWaves = 3;                    //总波次
}
