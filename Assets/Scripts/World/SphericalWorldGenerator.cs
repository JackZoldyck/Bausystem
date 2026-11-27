using System.Collections.Generic;
using UnityEngine;

public class SphericalWorldGenerator : MonoBehaviour
{
    [Header("World")]
    public float worldRadius = 2000f;
    public Material worldMaterial;

    [Header("Chunks")]
    [Range(4, 128)]
    public int chunksPerFace = 64;

    [Range(2, 64)]
    public int chunkResolution = 8;

    [Range(1, 5)]
    public int activeChunkRadius = 2;

    [Header("Distant World")]
    [Range(2, 64)]
    public int distantResolution = 16;

    public float distantSurfaceOffset = 5f;

    [Header("References")]
    public Transform viewer;

    [Header("Streaming")]
    public float updateInterval = 0.5f;

    private Transform distantWorld;
    private Transform activeChunks;

    private float nextUpdateTime;

    private readonly Dictionary<Vector3Int, GameObject> loadedChunks =
        new Dictionary<Vector3Int, GameObject>();

    private readonly Vector3[] faceDirections =
    {
        Vector3.up,
        Vector3.down,
        Vector3.left,
        Vector3.right,
        Vector3.forward,
        Vector3.back
    };

    private void Start()
    {
        GenerateWorld();
    }

    private void Update()
    {
        if (viewer == null)
            return;

        if (Time.time < nextUpdateTime)
            return;

        nextUpdateTime = Time.time + updateInterval;

        UpdateChunks();
    }

    [ContextMenu("Generate World")]
    public void GenerateWorld()
    {
        ClearWorld();

        GameObject distantObject =
            new GameObject("DistantWorld");

        distantObject.transform.SetParent(transform, false);

        distantWorld = distantObject.transform;

        GameObject chunksObject =
            new GameObject("ActiveChunks");

        chunksObject.transform.SetParent(transform, false);

        activeChunks = chunksObject.transform;

        GenerateDistantWorld();

        UpdateChunks();

        Debug.Log(
            $"SphericalWorld: Welt generiert. Radius: {worldRadius}"
        );
    }

    private void GenerateDistantWorld()
    {
        for (int i = 0; i < faceDirections.Length; i++)
        {
            CreateMeshObject(
                $"FarFace_{i}",
                distantWorld,
                GenerateMesh(
                    faceDirections[i],
                    Vector2.zero,
                    Vector2.one,
                    distantResolution,
                    worldRadius + distantSurfaceOffset
                )
            );
        }
    }

    private void UpdateChunks()
    {
        if (viewer == null || activeChunks == null)
            return;

        Vector3 localViewer =
            transform.InverseTransformPoint(viewer.position);

        if (localViewer.sqrMagnitude < 0.001f)
            return;

        Vector3 direction = localViewer.normalized;

        int faceIndex = GetClosestFace(direction);

        Vector3 faceDirection =
            faceDirections[faceIndex];

        GetFaceAxes(
            faceDirection,
            out Vector3 axisA,
            out Vector3 axisB
        );

        Vector3 cubePoint =
            direction / Mathf.Max(
                Mathf.Abs(direction.x),
                Mathf.Abs(direction.y),
                Mathf.Abs(direction.z)
            );

        Vector3 facePoint =
            cubePoint - faceDirection;

        float u =
            Vector3.Dot(facePoint, axisA) * 0.5f + 0.5f;

        float v =
            Vector3.Dot(facePoint, axisB) * 0.5f + 0.5f;

        int centerX =
            Mathf.Clamp(
                Mathf.FloorToInt(u * chunksPerFace),
                0,
                chunksPerFace - 1
            );

        int centerY =
            Mathf.Clamp(
                Mathf.FloorToInt(v * chunksPerFace),
                0,
                chunksPerFace - 1
            );

        HashSet<Vector3Int> requiredChunks =
            new HashSet<Vector3Int>();

        for (int y = -activeChunkRadius;
             y <= activeChunkRadius;
             y++)
        {
            for (int x = -activeChunkRadius;
                 x <= activeChunkRadius;
                 x++)
            {
                int chunkX = centerX + x;
                int chunkY = centerY + y;

                if (chunkX < 0 ||
                    chunkY < 0 ||
                    chunkX >= chunksPerFace ||
                    chunkY >= chunksPerFace)
                {
                    continue;
                }

                Vector3Int key =
                    new Vector3Int(
                        faceIndex,
                        chunkX,
                        chunkY
                    );

                requiredChunks.Add(key);

                if (!loadedChunks.ContainsKey(key))
                {
                    CreateChunk(
                        faceIndex,
                        chunkX,
                        chunkY,
                        key
                    );
                }
            }
        }

        List<Vector3Int> chunksToRemove =
            new List<Vector3Int>();

        foreach (var entry in loadedChunks)
        {
            if (!requiredChunks.Contains(entry.Key))
            {
                chunksToRemove.Add(entry.Key);
            }
        }

        foreach (Vector3Int key in chunksToRemove)
        {
            RemoveChunk(key);
        }
    }

    private void CreateChunk(
        int faceIndex,
        int chunkX,
        int chunkY,
        Vector3Int key)
    {
        float size = 1f / chunksPerFace;

        Vector2 min =
            new Vector2(
                chunkX * size,
                chunkY * size
            );

        Vector2 max =
            min + Vector2.one * size;

        Mesh mesh =
            GenerateMesh(
                faceDirections[faceIndex],
                min,
                max,
                chunkResolution,
                worldRadius
            );

        GameObject chunk =
            CreateMeshObject(
                $"Chunk_{faceIndex}_{chunkX}_{chunkY}",
                activeChunks,
                mesh
            );

        loadedChunks.Add(key, chunk);
    }

    private GameObject CreateMeshObject(
        string objectName,
        Transform parent,
        Mesh mesh)
    {
        GameObject obj =
            new GameObject(objectName);

        obj.transform.SetParent(parent, false);

        MeshFilter meshFilter =
            obj.AddComponent<MeshFilter>();

        MeshRenderer meshRenderer =
            obj.AddComponent<MeshRenderer>();

        meshFilter.sharedMesh = mesh;

        if (worldMaterial != null)
        {
            meshRenderer.sharedMaterial = worldMaterial;
        }

        return obj;
    }

    private Mesh GenerateMesh(
        Vector3 direction,
        Vector2 min,
        Vector2 max,
        int meshResolution,
        float radius)
    {
        Mesh mesh = new Mesh();

        GetFaceAxes(
            direction,
            out Vector3 axisA,
            out Vector3 axisB
        );

        int verticesPerLine = meshResolution + 1;

        Vector3[] vertices =
            new Vector3[verticesPerLine * verticesPerLine];

        Vector2[] uvs =
            new Vector2[vertices.Length];

        int[] triangles =
            new int[meshResolution * meshResolution * 6];

        int triangleIndex = 0;

        for (int y = 0; y <= meshResolution; y++)
        {
            for (int x = 0; x <= meshResolution; x++)
            {
                int index =
                    x + y * verticesPerLine;

                Vector2 percent =
                    new Vector2(
                        x / (float)meshResolution,
                        y / (float)meshResolution
                    );

                Vector2 faceUV =
                    new Vector2(
                        Mathf.Lerp(min.x, max.x, percent.x),
                        Mathf.Lerp(min.y, max.y, percent.y)
                    );

                Vector3 pointOnCube =
                    direction +
                    (faceUV.x - 0.5f) * 2f * axisA +
                    (faceUV.y - 0.5f) * 2f * axisB;

                vertices[index] =
                    pointOnCube.normalized * radius;

                uvs[index] = faceUV;

                if (x == meshResolution ||
                    y == meshResolution)
                {
                    continue;
                }

                int a = index;
                int b = index + 1;
                int c = index + verticesPerLine;
                int d = c + 1;

                triangles[triangleIndex++] = a;
                triangles[triangleIndex++] = c;
                triangles[triangleIndex++] = b;

                triangles[triangleIndex++] = b;
                triangles[triangleIndex++] = c;
                triangles[triangleIndex++] = d;
            }
        }

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uvs;

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        return mesh;
    }

    private void GetFaceAxes(
        Vector3 direction,
        out Vector3 axisA,
        out Vector3 axisB)
    {
        axisA =
            new Vector3(
                direction.y,
                direction.z,
                direction.x
            );

        axisB =
            Vector3.Cross(direction, axisA);
    }

    private int GetClosestFace(Vector3 direction)
    {
        int closest = 0;
        float highestDot = float.NegativeInfinity;

        for (int i = 0; i < faceDirections.Length; i++)
        {
            float dot =
                Vector3.Dot(
                    direction,
                    faceDirections[i]
                );

            if (dot > highestDot)
            {
                highestDot = dot;
                closest = i;
            }
        }

        return closest;
    }

    private void RemoveChunk(Vector3Int key)
    {
        if (!loadedChunks.TryGetValue(key, out GameObject chunk))
            return;

        MeshFilter meshFilter =
            chunk.GetComponent<MeshFilter>();

        if (meshFilter != null &&
            meshFilter.sharedMesh != null)
        {
            if (Application.isPlaying)
                Destroy(meshFilter.sharedMesh);
            else
                DestroyImmediate(meshFilter.sharedMesh);
        }

        if (Application.isPlaying)
            Destroy(chunk);
        else
            DestroyImmediate(chunk);

        loadedChunks.Remove(key);
    }

    private void ClearWorld()
    {
        foreach (var entry in loadedChunks)
        {
            GameObject chunk = entry.Value;

            if (chunk == null)
                continue;

            MeshFilter filter =
                chunk.GetComponent<MeshFilter>();

            if (filter != null &&
                filter.sharedMesh != null)
            {
                if (Application.isPlaying)
                    Destroy(filter.sharedMesh);
                else
                    DestroyImmediate(filter.sharedMesh);
            }
        }

        loadedChunks.Clear();

        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);

            MeshFilter[] filters =
                child.GetComponentsInChildren<MeshFilter>();

            foreach (MeshFilter filter in filters)
            {
                if (filter.sharedMesh == null)
                    continue;

                if (Application.isPlaying)
                    Destroy(filter.sharedMesh);
                else
                    DestroyImmediate(filter.sharedMesh);
            }

            if (Application.isPlaying)
                Destroy(child.gameObject);
            else
                DestroyImmediate(child.gameObject);
        }

        distantWorld = null;
        activeChunks = null;
    }
}