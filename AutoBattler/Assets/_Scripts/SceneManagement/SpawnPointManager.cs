using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Centralized spawn point manager for player and enemy spawn locations.
/// - Designer places empty GameObjects in the inspector for player and enemy spawn positions.
/// - Provides ordered spawn iteration that repeats when exhausted.
/// - Draws gizmos in the editor for visual placement.
/// </summary>
public class SpawnPointManager : MonoBehaviour
{
    [Header("Player Spawn Points")]
    [Tooltip("Ordered list of possible player spawn points (will cycle)")]
    public Transform[] playerSpawnPoints = new Transform[0];

    [Header("Enemy Spawn Points")]
    [Tooltip("Ordered list of possible enemy spawn points (will cycle)")]
    public Transform[] enemySpawnPoints = new Transform[0];

    // internal indices
    private int playerIndex = 0;
    private int enemyIndex = 0;

    /// <summary>
    /// Get next player spawn transform (cycles)
    /// </summary>
    public Transform GetNextPlayerSpawn()
    {
        if (playerSpawnPoints == null || playerSpawnPoints.Length == 0) return null;
        var t = playerSpawnPoints[playerIndex % playerSpawnPoints.Length];
        playerIndex = (playerIndex + 1) % playerSpawnPoints.Length;
        return t;
    }

    /// <summary>
    /// Get next enemy spawn transform (cycles)
    /// </summary>
    public Transform GetNextEnemySpawn()
    {
        if (enemySpawnPoints == null || enemySpawnPoints.Length == 0) return null;
        var t = enemySpawnPoints[enemyIndex % enemySpawnPoints.Length];
        enemyIndex = (enemyIndex + 1) % enemySpawnPoints.Length;
        return t;
    }

    private void OnDrawGizmos()
    {
        DrawPoints(playerSpawnPoints, Color.cyan, "P");
        DrawPoints(enemySpawnPoints, Color.red, "E");
    }

    private void DrawPoints(Transform[] points, Color color, string labelPrefix)
    {
        if (points == null) return;
        Gizmos.color = color;
        for (int i = 0; i < points.Length; i++)
        {
            var t = points[i];
            if (t == null) continue;
            Gizmos.DrawSphere(t.position, 0.15f);
#if UNITY_EDITOR
            UnityEditor.Handles.color = color;
            UnityEditor.Handles.Label(t.position + Vector3.up * 0.2f, $"{labelPrefix}{i}");
#endif
        }
    }
}
