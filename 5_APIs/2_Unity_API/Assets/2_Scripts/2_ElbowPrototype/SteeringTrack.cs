using UnityEngine;

/// <summary>
/// One 3D steering tunnel: a tube mesh around a polyline, a start ball and an end ball.
/// The study session builds a new path for every trial and asks this component where the cursor is
/// relative to the path (distance to the centre line, progress along it).
/// </summary>
public class SteeringTrack : MonoBehaviour
{
    [Range(6, 32)] public int sides = 16;

    public Vector3[] Points { get; private set; } = new Vector3[0];
    public float Width { get; private set; }
    public float Length { get; private set; }
    public Vector3 StartPoint => Points.Length > 0 ? Points[0] : Vector3.zero;
    public Vector3 EndPoint => Points.Length > 0 ? Points[Points.Length - 1] : Vector3.zero;
    /// <summary>Radius of the start/end balls (a little larger than the tube).</summary>
    public float BallRadius => Width * 0.5f + 0.012f;

    private float[] cumulative = new float[0];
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

    /// <summary>Rebuilds the tube around world-space points (at least 2).</summary>
    public void Build(Vector3[] worldPoints, float width)
    {
        Points = worldPoints;
        Width = width;
        int n = worldPoints.Length;
        cumulative = new float[n];
        for (int i = 1; i < n; i++) cumulative[i] = cumulative[i - 1] + Vector3.Distance(worldPoints[i - 1], worldPoints[i]);
        Length = n > 0 ? cumulative[n - 1] : 0;

        // Tube in this object's local space
        float r = width * 0.5f;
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

        float d = BallRadius * 2f;
        startBall.position = worldPoints[0];
        endBall.position = worldPoints[n - 1];
        startBall.localScale = endBall.localScale = Vector3.one * d;
    }

    /// <summary>
    /// Closest point on the centre line, searched in segments [fromSegment - back, fromSegment + ahead]
    /// so the cursor cannot jump to a far part of the path that happens to pass close by.
    /// Returns the distance to the centre line; segment and progress (0-1 by arc length) come out.
    /// </summary>
    public float Project(Vector3 p, int fromSegment, int back, int ahead, out int segment, out float progress)
    {
        int n = Points.Length;
        segment = 0; progress = 0;
        if (n < 2) return float.PositiveInfinity;
        int lo = Mathf.Clamp(fromSegment - back, 0, n - 2), hi = Mathf.Clamp(fromSegment + ahead, 0, n - 2);
        float best = float.PositiveInfinity;
        for (int i = lo; i <= hi; i++)
        {
            Vector3 a = Points[i], ab = Points[i + 1] - a;
            float len2 = ab.sqrMagnitude;
            float u = len2 > 1e-9f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / len2) : 0f;
            float dist = Vector3.Distance(p, a + u * ab);
            if (dist < best)
            {
                best = dist;
                segment = i;
                progress = Length > 0 ? (cumulative[i] + u * Mathf.Sqrt(len2)) / Length : 0f;
            }
        }
        return best;
    }

    public int SegmentCount => Mathf.Max(0, Points.Length - 1);
}
