using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Grows grass on every floor found inside the green box (visible when the object is selected).
/// The top of the box must be BELOW the ceiling. The mesh is generated, never saved in the scene.
/// </summary>

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class GrassField : MonoBehaviour
{
    [Header("Area")]
    [SerializeField] private Vector3 size = new Vector3(20f, 4f, 20f);
    [SerializeField] private LayerMask floorLayers = ~0;
    [SerializeField, Range(0f, 1f)] private float minFloorNormalY = 0.7f; // Skips walls and steep slopes

    [Header("Amount")]
    [SerializeField, Range(0.1f, 20f)] private float tuftsPerSquareMeter = 4f;
    [SerializeField, Range(1, 12)] private int bladesPerTuft = 5;
    [SerializeField, Range(0f, 1f)] private float patchiness = 0.5f;      // 0 = even carpet, 1 = separate patches
    [SerializeField] private int maxTufts = 20000;
    [SerializeField] private int seed = 1;

    [Header("Blade")]
    [SerializeField] private Vector2 heightRange = new Vector2(0.7f, 1.6f);
    [SerializeField] private float bladeWidth = 0.09f;
    [SerializeField] private float tuftRadius = 0.25f;
    [SerializeField, Range(2, 8)] private int segments = 5;

    [Header("Sprite mode")]
    [SerializeField] private bool useSprite = false;                      // Rectangles instead of pointed blades
    [SerializeField] private float spriteAspect = 1f;                     // Sprite width / height

    private Mesh mesh;
    private bool needsRebuild;

    private readonly List<Vector3> vertices = new List<Vector3>();
    private readonly List<Vector3> normals = new List<Vector3>();
    private readonly List<Vector2> uvs = new List<Vector2>();
    private readonly List<Vector4> roots = new List<Vector4>();
    private readonly List<int> triangles = new List<int>();

    private void OnEnable()
    {
        needsRebuild = true;
    }

    private void OnValidate()
    {
        needsRebuild = true;
    }

    private void Update()
    {
        // In the editor, regrow when the object is moved
        if (!Application.isPlaying && transform.hasChanged)
        {
            transform.hasChanged = false;
            needsRebuild = true;
        }

        if (needsRebuild)
        {
            needsRebuild = false;
            Rebuild();
        }
    }

    private void OnDisable()
    {
        if (mesh == null) return;

        GetComponent<MeshFilter>().sharedMesh = null;
        if (Application.isPlaying) Destroy(mesh);
        else DestroyImmediate(mesh);
        mesh = null;
    }

    [ContextMenu("Rebuild Grass")]
    public void Rebuild()
    {
        vertices.Clear();
        normals.Clear();
        uvs.Clear();
        roots.Clear();
        triangles.Clear();

        Physics.SyncTransforms();
        System.Random random = new System.Random(seed);

        int wanted = Mathf.RoundToInt(Mathf.Abs(size.x * size.z) * tuftsPerSquareMeter);
        int count = Mathf.Min(wanted, maxTufts);
        int placed = 0;

        for (int i = 0; i < count; i++)
        {
            Vector3 local = new Vector3(Range(random, -0.5f, 0.5f) * size.x, size.y * 0.5f, Range(random, -0.5f, 0.5f) * size.z);
            float patchRoll = Range(random, 0f, 1f);
            Vector3 origin = transform.TransformPoint(local);

            float noise = Mathf.PerlinNoise(origin.x * 0.25f + 100f, origin.z * 0.25f + 100f);
            if (Mathf.Lerp(1f, Mathf.SmoothStep(0f, 1f, noise * 2f - 0.5f), patchiness) < patchRoll) continue;

            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, size.y, floorLayers, QueryTriggerInteraction.Ignore)) continue;
            if (hit.normal.y < minFloorNormalY || hit.collider.CompareTag("Player")) continue;

            AddTuft(hit.point, random);
            placed++;
        }

        if (mesh == null)
        {
            mesh = new Mesh { name = "Generated Grass", hideFlags = HideFlags.DontSave };
        }

        mesh.Clear();
        mesh.indexFormat = IndexFormat.UInt32;
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetUVs(1, roots);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();

        // The shader moves vertices, so make bounds bigger or grass disappears at screen edges
        Bounds bounds = mesh.bounds;
        bounds.Expand(heightRange.y * 2f);
        mesh.bounds = bounds;

        GetComponent<MeshFilter>().sharedMesh = mesh;
        GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

        if (placed == 0)
        {
            Debug.LogWarning("GrassField: no floor found. The box must contain a floor with a Collider, and its top must be below the ceiling.", this);
        }
    }

    private void AddTuft(Vector3 center, System.Random random)
    {
        for (int i = 0; i < bladesPerTuft; i++)
        {
            float angle = Range(random, 0f, Mathf.PI * 2f);
            float distance = Mathf.Sqrt(Range(random, 0f, 1f)) * tuftRadius;
            Vector3 root = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
            root.y -= 0.03f; // Slightly in the ground so there is no gap

            AddBlade(root, Range(random, heightRange.x, heightRange.y), Range(random, 0f, 180f), Range(random, 0f, 1f));
        }
    }

    private void AddBlade(Vector3 root, float height, float yaw, float randomValue)
    {
        Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
        Vector3 right = rotation * Vector3.right;
        Vector3 normal = transform.InverseTransformDirection(rotation * Vector3.forward);

        float width = useSprite ? height * spriteAspect : bladeWidth;
        Vector3 localRoot = transform.InverseTransformPoint(root);
        Vector4 rootData = new Vector4(localRoot.x, localRoot.y, localRoot.z, randomValue);
        int first = vertices.Count;

        for (int s = 0; s <= segments; s++)
        {
            float t = (float)s / segments;
            float taper = useSprite ? 1f : 1f - t * t * 0.95f;
            Vector3 middle = root + Vector3.up * (height * t);
            Vector3 side = right * (width * 0.5f * taper);

            vertices.Add(transform.InverseTransformPoint(middle - side));
            vertices.Add(transform.InverseTransformPoint(middle + side));
            uvs.Add(new Vector2(0f, t));
            uvs.Add(new Vector2(1f, t));

            for (int k = 0; k < 2; k++)
            {
                normals.Add(normal);
                roots.Add(rootData);
            }

            if (s == segments) break;

            int v = first + s * 2;
            triangles.Add(v);
            triangles.Add(v + 2);
            triangles.Add(v + 1);
            triangles.Add(v + 1);
            triangles.Add(v + 2);
            triangles.Add(v + 3);
        }
    }

    private static float Range(System.Random random, float min, float max)
    {
        return min + (float)random.NextDouble() * (max - min);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.zero, size);
    }
}