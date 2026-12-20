using System;
using UnityEngine;

// One Chrono Rift wave: which enemies come out of the portals and how many
[CreateAssetMenu(menuName = "ChronoBlade/Rift Wave")]
public class WaveDefinition : ScriptableObject
{
    [Serializable]
    public class Group
    {
        public GameObject prefab;
        public int count = 1;
    }

    [Tooltip("Shown under \"WAVE X\"")]
    public string subtitle = "";
    public Group[] groups = Array.Empty<Group>();
    [Tooltip("Enemy move speed multiplier")]
    public float speedMultiplier = 1f;
    [Tooltip("Time between two spawns, s")]
    public float spawnInterval = 0.45f;
    [Tooltip("The Hollow King fights this wave (the groups are his escort)")]
    public bool boss;

    public int EnemyCount
    {
        get
        {
            int n = boss ? 1 : 0;
            foreach (var g in groups) n += g.count;
            return n;
        }
    }
}
