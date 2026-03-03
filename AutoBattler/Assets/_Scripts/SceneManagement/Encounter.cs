using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class EnemyWave
{
    public List<GameObject> enemies;
}

[CreateAssetMenu(fileName = "New Encounter", menuName = "ScriptableObjects/Encounter")]
public class Encounter : ScriptableObject
{
    public List<EnemyWave> wavesList;
}