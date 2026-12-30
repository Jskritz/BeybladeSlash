using System.Collections.Generic;
using UnityEngine;

public enum TrailStyle
{
    ScaleSerpent,
    ClawRake,
    FlameTail,
    ShellStones
}

// What a powered bey leaves behind it, one shape per beast. It works only from where the bey has
// been drawn, so it looks the same for a local or a remote bey. Sizes are in bey widths.
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class BeastTrail : MonoBehaviour
{
    [SerializeField] private BeyFeelSettings settings;

    private struct Step
    {
        public Vector2 position; // in the world
        public float time;
    }

    private const float Longest = 1f;       // seconds of path kept
    private const float Jump = 3f;          // a move this far at once is a reset, not travel
    private const float Pause = 0.1f;       // longest a moving bey goes without its position changing

    private readonly List<Step> path = new List<Step>();
    private readonly List<(Vector2 position, Vector2 heading, float time)> stones =
        new List<(Vector2, Vector2, float)>();
    private readonly List<Vector3> points = new List<Vector3>();
    private readonly List<Color> colors = new List<Color>();
    private readonly List<int> triangles = new List<int>();

    private Mesh mesh;
    private TrailStyle style;
    private Color color;
    private float travelled; // since the last stone

    public void Dress(TrailStyle next, Color energy)
    {
        style = next;
        color = Color.Lerp(energy, Color.white, 0.1f);
        Clear();
    }

    public void Clear()
    {
        path.Clear();
        stones.Clear();
        travelled = 0f;
        if (mesh != null)
            mesh.Clear();
    }

    public void Draw(bool isLeaving)
    {
        float now = Time.time;
        if (isLeaving)
            Record(transform.position, now);

        path.RemoveAll(step => now - step.time > Longest);
        stones.RemoveAll(stone => now - stone.time > settings.shellStoneTime);

        points.Clear();
        colors.Clear();
        triangles.Clear();

        switch (style)
        {
            case TrailStyle.ScaleSerpent: Serpent(now); break;
            case TrailStyle.ClawRake: Claws(now); break;
            case TrailStyle.FlameTail: Flames(now); break;
            case TrailStyle.ShellStones: Stones(now); break;
        }

        Upload();
    }

    private void Record(Vector2 position, float now)
    {
        if (path.Count > 0)
        {
            Step last = path[path.Count - 1];
            float moved = (position - last.position).magnitude / transform.lossyScale.x;

            // The physics moves a bey less often than frames are drawn, so only changes are kept
            if (moved <= 0f)
                return;

            // A new power, a fresh start after a stop or a bey put somewhere else starts a new trail
            if (moved > Jump || now - last.time > Pause)
                path.Clear();
            else
                travelled += moved;

            if (style == TrailStyle.ShellStones && travelled >= settings.shellStoneSpacing && path.Count > 0)
            {
                stones.Add((position, (position - last.position).normalized, now));
                travelled = 0f;
            }
        }

        path.Add(new Step { position = position, time = now });
    }

    // Where the bey was that long ago and which way it was going, if it was moving and powered then
    private bool Was(float age, float now, out Vector2 position, out Vector2 heading)
    {
        position = heading = default;
        float time = now - age;

        // The latest position stands until the physics moves the bey again
        if (path.Count > 0 && time > path[path.Count - 1].time && time - path[path.Count - 1].time < Pause * 0.4f)
            time = path[path.Count - 1].time;

        for (int i = path.Count - 1; i > 0; i--)
        {
            Step from = path[i - 1], to = path[i];
            if (time > to.time)
                return false;
            if (time < from.time)
                continue;

            Vector2 move = to.position - from.position;
            if (move.sqrMagnitude < 1e-6f)
                return false;

            position = Vector2.Lerp(from.position, to.position, Mathf.InverseLerp(from.time, to.time, time));
            heading = move.normalized;
            return true;
        }

        return false;
    }

    // A chain of pointed scales that swims from side to side
    private void Serpent(float now)
    {
        const int Scales = 30;
        for (int i = Scales; i > 0; i--)
        {
            if (!Was(i * 0.022f, now, out Vector2 at, out Vector2 heading))
                continue;

            float left = 1f - i / (Scales + 1f);
            float swim = Mathf.Sin(i * 0.55f - now * 12f) * 0.14f * Mathf.Min(1f, i / 6f);
            Vector2 centre = Local(at) + Side(heading) * swim;
            Color tint = Faded(color, 0.75f * left);

            Vector2 tip = centre + heading * (0.16f * left);
            Vector2 notch = centre - heading * 0.036f;
            Vector2 back = centre - heading * 0.09f;
            Triangle(tip, back + Side(heading) * (0.2f * left), notch, tint);
            Triangle(tip, notch, back - Side(heading) * (0.2f * left), tint);
        }
    }

    // Three parallel cuts, the middle one longest and widest
    private void Claws(float now)
    {
        for (int claw = -1; claw <= 1; claw++)
        {
            float width = claw == 0 ? 0.145f : 0.1f;
            float behind = Mathf.Abs(claw) * 0.04f;
            Ribbon(now, 26, i => (i * 0.02f + behind, claw * 0.25f), width, color);
        }
    }

    // Three short tongues of flame that weave, each ending in an ember
    private void Flames(float now)
    {
        const int Points = 20;
        float step = settings.flameTailTime / Points;

        for (int tongue = -1; tongue <= 1; tongue++)
        {
            System.Func<int, (float, float)> shape = i =>
            {
                float wave = Mathf.Sin(i * 0.55f - now * 9f + tongue * 2f) * settings.flameTailWave;
                return (i * step, (tongue * settings.flameTailSpread + wave) * Mathf.Min(1f, i / 6f));
            };
            Color tint = tongue == 0 ? Color.Lerp(color, Color.white, 0.45f) : color;
            Ribbon(now, Points, shape, 0.12f, tint);

            (float age, float aside) = shape(Points * 3 / 4);
            if (Was(age, now, out Vector2 at, out Vector2 heading))
                Polygon(Local(at) + Side(heading) * aside, heading, 4, 0.08f, Faded(tint, 0.8f));
        }
    }

    // Plates of shell left where the bey has been, one for every so much ground covered
    private void Stones(float now)
    {
        foreach ((Vector2 position, Vector2 heading, float time) in stones)
        {
            float age = (now - time) / settings.shellStoneTime;
            float radius = 0.28f * (1f - Mathf.Pow(1f - Mathf.Clamp01(age * 5f), 3f));
            Vector2 centre = Local(position);

            Polygon(centre, heading, 6, radius, Faded(color, 0.28f * (1f - age)));
            Outline(centre, heading, 6, radius, 0.05f, Faded(color, 0.9f * (1f - age)));
        }
    }

    // A tapering line along the path. The shape gives each point's age and distance to the side.
    private void Ribbon(float now, int count, System.Func<int, (float age, float aside)> shape, float width,
                        Color tint)
    {
        bool joined = false;
        Vector2 lastLeft = default, lastRight = default;
        Color lastTint = default;

        for (int i = 0; i < count; i++)
        {
            (float age, float aside) = shape(i);
            if (!Was(age, now, out Vector2 at, out Vector2 heading))
            {
                joined = false;
                continue;
            }

            float left = 1f - i / (float)count;
            Vector2 centre = Local(at) + Side(heading) * aside;
            Vector2 half = Side(heading) * (width * left * 0.5f);
            Color faded = Faded(tint, 0.85f * left);

            if (joined)
            {
                Triangle(lastLeft, centre + half, lastRight, lastTint, faded, lastTint);
                Triangle(lastRight, centre + half, centre - half, lastTint, faded, faded);
            }

            (lastLeft, lastRight, lastTint, joined) = (centre + half, centre - half, faded, true);
        }
    }

    private void Polygon(Vector2 centre, Vector2 heading, int sides, float radius, Color tint)
    {
        for (int i = 0; i < sides; i++)
            Triangle(centre, Corner(centre, heading, sides, radius, i),
                     Corner(centre, heading, sides, radius, i + 1), tint);
    }

    private void Outline(Vector2 centre, Vector2 heading, int sides, float radius, float width, Color tint)
    {
        for (int i = 0; i < sides; i++)
        {
            Vector2 a = Corner(centre, heading, sides, radius, i), b = Corner(centre, heading, sides, radius, i + 1);
            Vector2 c = Corner(centre, heading, sides, radius - width, i);
            Vector2 d = Corner(centre, heading, sides, radius - width, i + 1);
            Triangle(a, b, c, tint);
            Triangle(c, b, d, tint);
        }
    }

    private static Vector2 Corner(Vector2 centre, Vector2 heading, int sides, float radius, int i)
    {
        float angle = Mathf.Atan2(heading.y, heading.x) + i * 2f * Mathf.PI / sides;
        return centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Mathf.Max(0f, radius);
    }

    private Vector2 Local(Vector2 world) => transform.InverseTransformPoint(world);

    private static Vector2 Side(Vector2 heading) => new Vector2(-heading.y, heading.x);

    private Color Faded(Color tint, float alpha)
    {
        tint.a = alpha * settings.beastTrailAlpha;
        return tint;
    }

    private void Triangle(Vector2 a, Vector2 b, Vector2 c, Color tint) => Triangle(a, b, c, tint, tint, tint);

    private void Triangle(Vector2 a, Vector2 b, Vector2 c, Color tintA, Color tintB, Color tintC)
    {
        int first = points.Count;
        points.Add(a);
        points.Add(b);
        points.Add(c);
        colors.Add(tintA);
        colors.Add(tintB);
        colors.Add(tintC);
        triangles.Add(first);
        triangles.Add(first + 1);
        triangles.Add(first + 2);
    }

    private void Upload()
    {
        if (mesh == null)
        {
            mesh = new Mesh { name = "Beast trail" };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        mesh.Clear();
        mesh.SetVertices(points);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
    }

    private void OnDestroy() => Destroy(mesh);
}
