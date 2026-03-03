using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class EnemyWave
{
    public List<GameObject> enemies;
}

public class Encounter :MonoBehaviour 
{
    public List<EnemyWave> allWaves;
}