using UnityEngine;

/// <summary>
/// Straight tube with a staging marker before the timed tunnel and a goal on the exit plane.
/// </summary>
public class SteeringTrack : MonoBehaviour
{
    private const int sides = 64;
    public SteeringProtocol.Axis Axis { get; private set; }
    public Vector3 StagingPoint => Axis.origin - Axis.direction * SteeringProtocol.StagingOffset;
    public float Length => SteeringProtocol.Length;

    private MeshFilter tubeFilter;
    private MeshRenderer tubeRenderer;
    private Transform startBall, endBall;
    private Renderer startRenderer, endRenderer;
    private Mesh mesh;

    public void Init(Material tube, Material ball)
    {
        var tubeGo = new GameObject("Tube");
        tubeGo.transform.SetParent(transform, false);
        tubeFilter = tubeGo.AddComponent<MeshFilter>();
        tubeRenderer = tubeGo.AddComponent<MeshRenderer>();
        tubeRenderer.sharedMaterial = tube;
        tubeRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        tubeRenderer.receiveShadows = false;
        mesh = new Mesh { name = "Steering tube" };
        tubeFilter.sharedMesh = mesh;
        startBall = MakeBall("Start", ball, out startRenderer);
        endBall = MakeBall("End", ball, out endRenderer);
        Show(false);
    }

    private Transform MakeBall(string name, Material m, out Renderer r)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(transform, false);
        r = go.GetComponent<Renderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go.transform;
    }

    public void Show(bool visible)
    {
        if (tubeRenderer != null) tubeRenderer.enabled = visible;
        if (startRenderer != null) startRenderer.enabled = visible;
        if (endRenderer != null) endRenderer.enabled = visible;
    }

    public void HideStart() => startRenderer.enabled = false;

    public void SetBallColors(Color start, Color end)
    {
        SetColor(startRenderer, start);
        SetColor(endRenderer, end);
    }

    private static MaterialPropertyBlock block;
    public static void SetColor(Renderer r, Color c)
    {
        if (r == null) return;
        if (block == null) block = new MaterialPropertyBlock();
        r.GetPropertyBlock(block);
        block.SetColor("_BaseColor", c);
        block.SetColor("_Color", c);
        r.SetPropertyBlock(block);
    }

    public void Build(Vector3[] worldPoints, float width)
    {
        Axis = new SteeringProtocol.Axis(worldPoints[0], worldPoints[1]);
        const int n = 2;
        float r = (width + SteeringProtocol.CursorDiameter) * 0.5f;
        var verts = new Vector3[n * sides];
        var tris = new int[(n - 1) * sides * 6];
        Vector3 prevNormal = Vector3.zero;
        for (int i = 0; i < n; i++)
        {
            Vector3 a = worldPoints[Mathf.Max(0, i - 1)], b = worldPoints[Mathf.Min(n - 1, i + 1)];
            Vector3 t = (b - a).normalized;
            Vector3 normal = Vector3.Cross(t, Vector3.up);
            if (normal.sqrMagnitude < 1e-6f) normal = Vector3.Cross(t, Vector3.right);
            normal.Normalize();
            if (i > 0 && Vector3.Dot(normal, prevNormal) < 0) normal = -normal; // no twist flips
            prevNormal = normal;
            Vector3 binormal = Vector3.Cross(t, normal);
            Vector3 c = transform.InverseTransformPoint(worldPoints[i]);
            Vector3 nl = transform.InverseTransformDirection(normal), bl = transform.InverseTransformDirection(binormal);
            for (int j = 0; j < sides; j++)
            {
                float ang = 2f * Mathf.PI * j / sides;
                verts[i * sides + j] = c + r * (Mathf.Cos(ang) * nl + Mathf.Sin(ang) * bl);
            }
        }
        int k = 0;
        for (int i = 0; i < n - 1; i++)
            for (int j = 0; j < sides; j++)
            {
                int a0 = i * sides + j, a1 = i * sides + (j + 1) % sides;
                int b0 = a0 + sides, b1 = a1 + sides;
                tris[k++] = a0; tris[k++] = b0; tris[k++] = a1;
                tris[k++] = a1; tris[k++] = b0; tris[k++] = b1;
            }
        mesh.Clear();
        mesh.vertices = verts;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        startBall.position = StagingPoint;
        endBall.position = worldPoints[1];
        startBall.localScale = endBall.localScale = Vector3.one * (SteeringProtocol.MarkerRadius * 2f);
    }
}
