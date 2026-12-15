using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class RoughenBake : MonoBehaviour
{
    [Range(0, 4)] public int subdivisions = 3;   // each step = 4x more triangles
    public float strength = 0.4f;                // bump size, in local units
    public float scale = 0.5f;                   // higher = smaller, busier bumps
    [Range(1, 5)] public int octaves = 3;

#if UNITY_EDITOR
    public void Bake()
    {
        var mf = GetComponent<MeshFilter>();
        var mr = GetComponent<MeshRenderer>();
        if (mf == null || mf.sharedMesh == null || mr == null)
        {
            Debug.LogError("RoughenBake: this object needs a MeshFilter with a mesh and a MeshRenderer.", this);
            return;
        }

        Mesh src = mf.sharedMesh;
        var verts = new List<Vector3>(src.vertices);
        var norms = new List<Vector3>(src.normals);
        var uvs = new List<Vector2>(src.uv);
        bool hasUV = uvs.Count == verts.Count;

        var subs = new List<List<int>>();
        for (int s = 0; s < src.subMeshCount; s++)
            subs.Add(new List<int>(src.GetTriangles(s)));

        for (int level = 0; level < subdivisions; level++)
            for (int s = 0; s < subs.Count; s++)
                subs[s] = Subdivide(subs[s], verts, norms, uvs, hasUV);

        // direction per position, so vertices that share a spot move together (no cracks)
        var dirs = new Dictionary<Vector3Int, Vector3>();
        for (int i = 0; i < verts.Count; i++)
        {
            var k = Key(verts[i]);
            dirs[k] = dirs.TryGetValue(k, out var d) ? d + norms[i] : norms[i];
        }

        for (int i = 0; i < verts.Count; i++)
        {
            Vector3 dir = dirs[Key(verts[i])].normalized;
            verts[i] += dir * Fbm(verts[i]) * strength;
        }

        var mesh = new Mesh { name = src.name + "_rough", indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(verts);
        if (hasUV) mesh.SetUVs(0, uvs);
        mesh.subMeshCount = subs.Count;
        for (int s = 0; s < subs.Count; s++) mesh.SetTriangles(subs[s], s);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        string path = AssetDatabase.GenerateUniqueAssetPath("Assets/Models/" + mesh.name + ".asset");
        AssetDatabase.CreateAsset(mesh, path);

        var go = new GameObject(name + "_rough");
        go.layer = gameObject.layer;
        go.transform.SetParent(transform.parent, false);
        go.transform.localPosition = transform.localPosition;
        go.transform.localRotation = transform.localRotation;
        go.transform.localScale = transform.localScale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = mr.sharedMaterials;
        go.AddComponent<MeshCollider>().sharedMesh = mesh;
        Undo.RegisterCreatedObjectUndo(go, "Bake rough copy");

        gameObject.SetActive(false);
        Selection.activeGameObject = go;
        Debug.Log("RoughenBake: created " + go.name + " (" + verts.Count + " vertices). Mesh saved to " + path);
    }
#endif

    static Vector3Int Key(Vector3 p)
    {
        return new Vector3Int(Mathf.RoundToInt(p.x * 1000f),
                              Mathf.RoundToInt(p.y * 1000f),
                              Mathf.RoundToInt(p.z * 1000f));
    }

    float Fbm(Vector3 p)
    {
        float h = 0, amp = 1, f = scale, tot = 0;
        for (int o = 0; o < octaves; o++)
        {
            Vector3 q = p * f + new Vector3(100.37f, 57.13f, 23.71f);
            float n = (Mathf.PerlinNoise(q.x, q.y) + Mathf.PerlinNoise(q.y, q.z) + Mathf.PerlinNoise(q.z, q.x)) / 3f;
            h += amp * (n - 0.5f);
            tot += amp; amp *= 0.5f; f *= 2f;
        }
        return (h / tot) * 2f;
    }

    static List<int> Subdivide(List<int> tris, List<Vector3> v, List<Vector3> n, List<Vector2> uv, bool hasUV)
    {
        var cache = new Dictionary<long, int>();
        var result = new List<int>(tris.Count * 4);

        int Mid(int a, int b)
        {
            long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
            if (cache.TryGetValue(key, out int m)) return m;
            v.Add((v[a] + v[b]) * 0.5f);
            n.Add(((n[a] + n[b]) * 0.5f).normalized);
            if (hasUV) uv.Add((uv[a] + uv[b]) * 0.5f);
            m = v.Count - 1;
            cache[key] = m;
            return m;
        }

        for (int i = 0; i < tris.Count; i += 3)
        {
            int a = tris[i], b = tris[i + 1], c = tris[i + 2];
            int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
            result.AddRange(new[] { a, ab, ca,  ab, b, bc,  ca, bc, c,  ab, bc, ca });
        }
        return result;
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(RoughenBake))]
public class RoughenBakeEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        if (GUILayout.Button("Bake rough copy"))
            ((RoughenBake)target).Bake();
    }
}
#endif