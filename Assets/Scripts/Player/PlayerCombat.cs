using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerCombat : MonoBehaviour
{
    [Header("References")]
    public PlayerTool playerTool;
    public PlayerHealth playerHealth;
    public BuildManager buildManager;
    public InventoryUI inventoryUI;
    public UIStateManager uiStateManager;
    public Transform attackPoint;

    [Header("Attack")]
    public float attackCooldown = 0.6f;
    public float hitDelay = 0.18f;
    public float attackRadius = 1.2f;
    public LayerMask damageMask;

    [Header("Axe Damage")]
    public float axeEnemyDamage = 2f;

    private float nextAttackTime;

    private void Start()
    {
        if (playerHealth == null)
        {
            playerHealth = GetComponent<PlayerHealth>();
        }
    }

    private void Update()
    {
        if (playerHealth != null &&
            (playerHealth.IsDead ||
             playerHealth.IsRespawning))
        {
            return;
        }

        if (!Input.GetMouseButtonDown(0))
            return;

        if (Time.time < nextAttackTime)
            return;

        if (playerTool == null)
            return;

        if (!playerTool.hasSword &&
            !playerTool.hasAxe)
        {
            return;
        }

        if (buildManager != null &&
            buildManager.IsBuildModeActive())
        {
            return;
        }

        if (inventoryUI != null &&
            inventoryUI.IsOpen())
        {
            return;
        }

        if (uiStateManager != null &&
            uiStateManager.IsAnyMenuOpen())
        {
            return;
        }

        Attack();
    }

    private void Attack()
    {
        if (playerHealth != null &&
            playerHealth.IsDead)
        {
            return;
        }

        bool usingSword = playerTool.hasSword;
        bool usingAxe = playerTool.hasAxe && !usingSword;

        if (!usingSword && !usingAxe)
            return;

        float damage =
            usingSword
                ? playerTool.swordDamage
                : axeEnemyDamage;

        nextAttackTime =
            Time.time + attackCooldown;

        if (usingSword)
        {
            playerTool.PlaySwordSwing();
        }

        StartCoroutine(
            WeaponHitRoutine(damage)
        );
    }

    private IEnumerator WeaponHitRoutine(float damage)
    {
        yield return new WaitForSeconds(hitDelay);

        if (playerHealth != null &&
            (playerHealth.IsDead ||
             playerHealth.IsRespawning))
        {
            yield break;
        }

        PerformWeaponHit(damage);
    }

    private void PerformWeaponHit(float damage)
    {
        if (attackPoint == null)
        {
            Debug.LogError(
                "PlayerCombat: AttackPoint fehlt!"
            );

            return;
        }

        Collider[] hits =
            Physics.OverlapSphere(
                attackPoint.position,
                attackRadius,
                damageMask,
                QueryTriggerInteraction.Collide
            );

        HashSet<IDamageable> damagedTargets =
            new HashSet<IDamageable>();

        foreach (Collider hit in hits)
        {
            IDamageable damageable =
                hit.GetComponentInParent<IDamageable>();

            if (damageable == null)
                continue;

            if (damagedTargets.Contains(damageable))
                continue;

            damagedTargets.Add(damageable);

            DamageInfo damageInfo =
                new DamageInfo(
                    damage,
                    DamageType.Physical,
                    gameObject
                );

            damageable.TakeDamage(damageInfo);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (attackPoint == null)
            return;

        Gizmos.DrawWireSphere(
            attackPoint.position,
            attackRadius
        );
    }
}