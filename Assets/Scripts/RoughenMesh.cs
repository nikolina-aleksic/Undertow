using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[RequireComponent(typeof(MeshFilter))]
public class RoughenMesh : MonoBehaviour
{
    public float strength = 0.25f;
    public float scale = 1.5f;
    public int octaves = 3;
    public Mesh originalMesh;   // remembered so you can reset

    public void Roughen()
    {
        var mf = GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null)
            mf = GetComponentInChildren<MeshFilter>();

        if (mf == null || mf.sharedMesh == null)
        {
            Debug.LogError("RoughenMesh: no mesh found.", this);
            return;
        }

        if (originalMesh == null) originalMesh = mf.sharedMesh;

        var mesh = Instantiate(originalMesh);
        mesh.name = originalMesh.name + "_roughened";
        var v = mesh.vertices;
        var n = mesh.normals;

        for (int i = 0; i < v.Length; i++)
        {
            float h = 0, amp = 1, f = scale, tot = 0;
            for (int o = 0; o < octaves; o++)
            {
                h += amp * (Perlin3(v[i] * f) - 0.5f);
                tot += amp; amp *= 0.5f; f *= 2f;
            }
            v[i] += n[i] * (h / tot) * strength * 2f;
        }
        mesh.vertices = v;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        mf.sharedMesh = mesh;

        var mc = mf.GetComponent<MeshCollider>();
        if (mc != null) mc.sharedMesh = mesh;
    }

    public void ResetMesh()
    {
        if (originalMesh == null) return;
        var mf = GetComponent<MeshFilter>();
        mf.sharedMesh = originalMesh;
        var mc = GetComponent<MeshCollider>();
        if (mc != null) mc.sharedMesh = originalMesh;
    }

    static float Perlin3(Vector3 p)
    {
        return (Mathf.PerlinNoise(p.x, p.y) +
                Mathf.PerlinNoise(p.y, p.z) +
                Mathf.PerlinNoise(p.z, p.x)) / 3f;
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(RoughenMesh))]
public class RoughenMeshEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var t = (RoughenMesh)target;
        var mf = t.GetComponent<MeshFilter>();

        if (GUILayout.Button("Roughen"))
        {
            Undo.RecordObject(mf, "Roughen mesh");
            t.Roughen();
            EditorUtility.SetDirty(mf);
        }
        if (GUILayout.Button("Reset"))
        {
            Undo.RecordObject(mf, "Reset mesh");
            t.ResetMesh();
            EditorUtility.SetDirty(mf);
        }
    }
}
#endif