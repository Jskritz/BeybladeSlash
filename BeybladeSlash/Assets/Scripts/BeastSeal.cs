using UnityEngine;

// The beast's seal over the bey as its power is unleashed: inked stroke by stroke, held for a
// moment, then broken into cut-paper pieces. Sizes are in bey widths.
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class BeastSeal : MonoBehaviour
{
    [SerializeField] private BeyFeelSettings settings;

    private const int Cells = 6;               // the seal breaks into two triangles per cell
    private const int Corners = Cells * Cells * 6;

    private static readonly int MainTex = Shader.PropertyToID("_MainTex");
    private static readonly int Progress = Shader.PropertyToID("_Progress");

    private readonly Vector3[] flat = new Vector3[Corners];
    private readonly Vector3[] points = new Vector3[Corners];
    private readonly Color[] colors = new Color[Corners];

    private Mesh mesh;
    private MeshRenderer view;
    private MaterialPropertyBlock block;
    private Texture2D drawing;

    public void Dress(Texture2D seal)
    {
        Build();
        drawing = seal;
        view.enabled = false;
    }

    // Age is the time since the power was unleashed, and strength fades the seal if it is lost
    public void Draw(float age, Color color, float strength)
    {
        Build();
        float breaking = (age - settings.sealDrawTime - settings.sealHoldTime) / settings.sealShatterTime;
        view.enabled = drawing != null && strength > 0f && breaking < 1f;
        if (!view.enabled)
            return;

        float burst = Mathf.Clamp01(breaking);
        float thrown = 1f - Mathf.Pow(1f - burst, 3f);
        color.a = settings.sealAlpha * strength * (1f - Mathf.SmoothStep(0f, 1f, burst));

        for (int i = 0; i < Corners; i += 3)
            Place(i, thrown, burst);

        for (int i = 0; i < Corners; i++)
            colors[i] = color;

        mesh.vertices = points;
        mesh.colors = colors;

        float drawn = Mathf.Clamp01(age / settings.sealDrawTime);
        transform.localScale = Vector3.one * (settings.sealSize * Mathf.Lerp(0.85f, 1f, drawn));

        view.GetPropertyBlock(block);
        block.SetTexture(MainTex, drawing);
        // Runs past 1 so that the white of the pen leaves the last strokes too
        block.SetFloat(Progress, drawn >= 1f ? 2f : drawn * 1.12f);
        view.SetPropertyBlock(block);
    }

    // Moves one piece out from the middle, turning and dropping as it goes
    private void Place(int first, float thrown, float burst)
    {
        Vector3 middle = (flat[first] + flat[first + 1] + flat[first + 2]) / 3f;
        int piece = first / 3;

        Vector3 to = middle * (1f + thrown * Mathf.Lerp(0.25f, 0.85f, Chance(piece)));
        to.y -= burst * burst * 0.25f * Chance(piece + 3);
        Quaternion turn = Quaternion.Euler(0f, 0f, (Chance(piece + 9) - 0.5f) * 290f * thrown);

        for (int i = first; i < first + 3; i++)
            points[i] = to + turn * (flat[i] - middle);
    }

    // The same number every time for the same piece
    private static float Chance(int seed) => Mathf.Repeat(Mathf.Sin(seed * 127.1f + 311.7f) * 43758.5453f, 1f);

    private void Build()
    {
        if (mesh != null)
            return;

        view = GetComponent<MeshRenderer>();
        block = new MaterialPropertyBlock();
        var uv = new Vector2[Corners];
        var triangles = new int[Corners];
        Vector2[] lower = { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
        Vector2[] upper = { new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0f) };

        for (int i = 0; i < Corners; i++)
        {
            int cell = i / 6;
            Vector2 corner = (i % 6 < 3 ? lower : upper)[i % 3];
            uv[i] = (new Vector2(cell % Cells, cell / Cells) + corner) / Cells;
            flat[i] = uv[i] - new Vector2(0.5f, 0.5f);
            triangles[i] = i;
        }

        mesh = new Mesh { name = "Beast seal" };
        mesh.MarkDynamic();
        mesh.vertices = flat;
        mesh.uv = uv;
        mesh.triangles = triangles;
        // Room for the pieces to fly without being culled
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 3f);
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    private void OnDestroy() => Destroy(mesh);
}
