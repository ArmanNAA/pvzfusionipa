using UnityEngine;

public enum ZombieKind
{
    [InspectorName("无")]
    None = -1,
    [InspectorName("普通僵尸")]
    Normal = 0,
    [InspectorName("植物僵尸")]
    Plant = 1,
    [InspectorName("究极僵尸")]
    Ultimate = 2,
    [InspectorName("进化僵尸")]
    Evolved = 3,
}
