using Prototype4.Combat;
using UnityEngine;

public class RangedEnemyIndicator : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("How far from the player the indicator sits.")]
    [SerializeField]
    private float orbitRadius = 1.5f;

    [Tooltip("Base sprite pointing up, then rotated.")]
    [SerializeField]
    private SpriteRenderer spriteRenderer;

    private Transform playerTransform;

    void Start()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        // Assuming this object is a child of the player
        playerTransform = transform.parent;
        if (playerTransform == null)
        {
            Debug.LogError("RangedEnemyIndicator must be a child of the Player!");
            enabled = false;
        }
    }

    void LateUpdate()
    {
        Transform nearestEnemy = FindNearestRangedEnemy();

        if (nearestEnemy == null)
        {
            spriteRenderer.enabled = false;
            return;
        }

        spriteRenderer.enabled = true;

        // Direction from player to enemy
        Vector2 dir = (nearestEnemy.position - playerTransform.position).normalized;

        // Place the indicator on a circle around the player
        transform.position = (Vector2)playerTransform.position + dir * orbitRadius;

        // Rotate to point toward the enemy (sprite should point "up" by default)
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
        transform.rotation = Quaternion.Euler(0, 0, angle);
    }

    Transform FindNearestRangedEnemy()
    {
        RangedEnemy[] allRanged = FindObjectsByType<RangedEnemy>(FindObjectsSortMode.None);
        Transform nearest = null;
        float minDist = Mathf.Infinity;

        foreach (RangedEnemy enemy in allRanged)
        {
            if (enemy.IsDead)
                continue; // assuming Enemy has IsDead property

            float dist = Vector2.Distance(playerTransform.position, enemy.transform.position);
            if (dist < minDist)
            {
                minDist = dist;
                nearest = enemy.transform;
            }
        }
        return nearest;
    }
}
