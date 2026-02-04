using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "Combat/Enemy Wave")]
public class enemyWave : ScriptableObject
{
    public List<GameObject> enemies;
}