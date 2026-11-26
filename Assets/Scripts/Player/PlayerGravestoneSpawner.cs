using UnityEngine;

public class PlayerGravestoneSpawner : MonoBehaviour
{
    [Header("Gravestone")]
    public GameObject gravestonePrefab;

    [Header("Ground Placement")]

    public LayerMask groundMask;
    public float raycastHeight = 3f;
    public float groundOffset = 0f;

    public GameObject SpawnGravestone()
    {
        if (gravestonePrefab == null)
        {
            Debug.LogError(
                "GRABSTEIN: Gravestone Prefab fehlt!"
            );

            return null;
        }

        Vector3 spawnPosition = transform.position;

        Vector3 rayStart =
            transform.position +
            Vector3.up * raycastHeight;

        if (Physics.Raycast(
            rayStart,
            Vector3.down,
            out RaycastHit hit,
            raycastHeight * 2f,
            groundMask,
            QueryTriggerInteraction.Ignore))
        {
            spawnPosition =
                hit.point +
                Vector3.up * groundOffset;
        }
        else
        {
            Debug.LogWarning(
                "GRABSTEIN: Kein Boden gefunden!"
            );
        }

        GameObject gravestone =
            Instantiate(
                gravestonePrefab,
                spawnPosition,
                Quaternion.identity
            );

        Debug.Log(
            $"GRABSTEIN: Erzeugt bei {gravestone.transform.position}"
        );

        return gravestone;
    }
}