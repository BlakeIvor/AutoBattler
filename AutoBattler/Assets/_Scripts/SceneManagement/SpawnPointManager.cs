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

    private void Awake()
    {
        // If arrays are empty, attempt to auto-fill from direct children to avoid silent null spawns.
        TryAutoFillFromChildren();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        // Keep arrays populated in editor if designer forgot to assign them.
        TryAutoFillFromChildren();
    }
#endif

    private void TryAutoFillFromChildren()
    {
        // Do not override if already assigned
        if ((enemySpawnPoints == null || enemySpawnPoints.Length == 0) && transform.childCount > 0)
        {
            var children = new System.Collections.Generic.List<Transform>();
            foreach (Transform t in transform)
            {
                // Exclude any child named "PlayerSpawns" to allow grouping, otherwise include all
                if (t == null) continue;
                children.Add(t);
            }

            if (children.Count > 0)
            {
                enemySpawnPoints = children.ToArray();
                Debug.Log("[SpawnPointManager] Auto-filled enemySpawnPoints from direct children. Assign explicitly to override.");
            }
        }

        if ((playerSpawnPoints == null || playerSpawnPoints.Length == 0) && transform.childCount > 0)
        {
            // If there are children and player spawn points are empty, try to fill with the same children
            // Designers should override this in inspector when needed.
            playerSpawnPoints = enemySpawnPoints != null ? (Transform[])enemySpawnPoints.Clone() : new Transform[0];
        }
    }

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

    /// <summary>
    /// Get enemy spawn transform by index (wraps around). Useful to assign spawn positions per-enemy in a wave.
    /// </summary>
    public Transform GetEnemySpawnAtIndex(int index)
    {
        if (enemySpawnPoints == null || enemySpawnPoints.Length == 0) return null;
        int idx = index % enemySpawnPoints.Length;
        if (idx < 0) idx += enemySpawnPoints.Length;
        return enemySpawnPoints[idx];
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
