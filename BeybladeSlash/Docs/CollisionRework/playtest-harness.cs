// Playtest harness. Run while the game is in Play mode, with background running enabled:
//   unity command script eval --project-path <project> -- --file <project>/Docs/CollisionRework/playtest-harness.cs
// Wait for results/latest.done, then: python analyze.py results/latest.csv
// Mode 0 = game as written. Mode 1 = clash script suppressed (Unity bounce only).
var dir = System.IO.Path.GetFullPath(Application.dataPath + "/../Docs/CollisionRework/results");
var goA = GameObject.Find("Character"); var goB = GameObject.Find("Character (1)");
var bodies = new[] { goA.GetComponent<Rigidbody2D>(), goB.GetComponent<Rigidbody2D>() };
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var lastExp = typeof(ExplosionBounce).GetField("lastExplosionTime", flags);
var durF = typeof(CharacterStatus).GetField("durability", flags);
var origPos = bodies.Select(b => b.position).ToArray();
var origDur = new[] { goA, goB }.Select(g => (float)durF.GetValue(g.GetComponent<CharacterStatus>())).ToArray();
var origCapture = Time.captureDeltaTime;

// name, posA, velA, posB, velB, steps
var S = new System.Collections.Generic.List<(string n, Vector2 pa, Vector2 va, Vector2 pb, Vector2 vb, int steps)>();
Vector2 V(float x, float y) => new Vector2(x, y);
S.Add(("solo_full", V(-7, 2), V(23.25f, 0), V(0, -3), V(0, 0), 300));
S.Add(("solo_slow", V(-6, 2), V(3, 0), V(0, -3), V(0, 0), 300));
S.Add(("headon_20_20", V(-3, 0), V(20, 0), V(3, 0), V(-20, 0), 60));
S.Add(("headon_10_10", V(-3, 0), V(10, 0), V(3, 0), V(-10, 0), 60));
S.Add(("offset43_15_15", V(-3, 0.4f), V(15, 0), V(3, -0.4f), V(-15, 0), 60));
S.Add(("graze_20_20", V(-3, 0.525f), V(20, 0), V(3, -0.525f), V(-20, 0), 60));
S.Add(("hit_still_20", V(-4, 0), V(20, 0), V(0, 0), V(0, 0), 60));
S.Add(("hit_still_9", V(-3, 0), V(9, 0), V(0, 0), V(0, 0), 60));
S.Add(("hit_still_off_20", V(-4, 0.9f), V(20, 0), V(0, 0), V(0, 0), 60));
S.Add(("tbone_15_15", V(-3, 0), V(15, 0), V(0, -3), V(0, 15), 60));
S.Add(("chase_20_6", V(-6, 0), V(20, 0), V(-3, 0), V(6, 0), 60));
S.Add(("tap_2", V(-1.6f, 0), V(2, 0), V(0, 0), V(0, 0), 80));
S.Add(("wall_45", V(0, 1), V(10, 10), V(-6, -3), V(0, 0), 35));
S.Add(("wall_shallow", V(-3, 2.5f), V(18, 6), V(-6, -3), V(0, 0), 35));
S.Add(("wall_straight", V(3, 1), V(15, 0), V(-6, -3), V(0, 0), 35));

S.Add(("headon_max", V(-3, 0), V(23.25f, 0), V(3, 0), V(-23.25f, 0), 60));
S.Add(("headon_max_phase", V(-3.2f, 0), V(23.25f, 0), V(3, 0), V(-23.25f, 0), 60));
S.Add(("offset_max", V(-3, 0.4f), V(23.25f, 0), V(3, -0.4f), V(-23.25f, 0), 60));
S.Add(("graze_max", V(-3, 0.55f), V(23.25f, 0), V(3, -0.55f), V(-23.25f, 0), 60));
S.Add(("hit_still_max", V(-4, 0), V(23.25f, 0), V(0, 0), V(0, 0), 60));

// Mirrored hit (the second bey attacks), a chase at similar speeds, and long runs to check everything settles
S.Add(("hit_still_mirror", V(0, 0), V(0, 0), V(-4, 0), V(20, 0), 60));
S.Add(("chase_near_17_14", V(-4, 0), V(17, 0), V(-2.5f, 0), V(14, 0), 60));
S.Add(("settle_headon", V(-5, 0.2f), V(23.25f, 0), V(5, -0.2f), V(-23.25f, 0), 350));
S.Add(("settle_angles", V(-6, -3), V(20, 11.85f), V(6, -3), V(-17, 15.86f), 350));

var csv = new System.Text.StringBuilder("mode,scenario,step,ax,ay,avx,avy,aw,asim,adur,bx,by,bvx,bvy,bw,bsim,bdur\n");
int mode = 0, idx = 0, step = -25, gaps = 0; float lastFixed = -1;
var ci = System.Globalization.CultureInfo.InvariantCulture;
Time.captureDeltaTime = Time.fixedDeltaTime;
UnityEditor.EditorApplication.CallbackFunction tick = null;
void Finish(string msg) {
  UnityEditor.EditorApplication.update -= tick;
  Time.captureDeltaTime = origCapture;
  for (int i = 0; i < 2; i++) {
    var b = bodies[i]; if (!b) continue;
    b.simulated = true; b.linearVelocity = Vector2.zero; b.angularVelocity = 0; b.position = origPos[i]; b.transform.position = origPos[i];
    durF.SetValue(b.GetComponent<CharacterStatus>(), origDur[i]);
    lastExp?.SetValue(b.GetComponent<ExplosionBounce>(), -999f);
  }
  System.IO.File.WriteAllText(dir + "/latest.csv", csv.ToString());
  System.IO.File.WriteAllText(dir + "/latest.done", msg + " gaps=" + gaps);
}
tick = () => {
  try {
    if (!Application.isPlaying) { Finish("play mode ended"); return; }
    if (Time.fixedTime == lastFixed) return;
    if (lastFixed >= 0 && step > 0 && Time.fixedTime - lastFixed > Time.fixedDeltaTime * 1.5f) gaps++;
    lastFixed = Time.fixedTime;
    var s = S[idx];
    // mode 0 = game as written; mode 1 = ExplosionBounce suppressed (pure solver, i.e. what the callback reads)
    for (int i = 0; i < 2; i++) { var e = bodies[i].GetComponent<ExplosionBounce>(); if (mode == 1) lastExp?.SetValue(e, float.MaxValue); }
    if (step < 0) {
      for (int i = 0; i < 2; i++) {
        var b = bodies[i]; var p = i == 0 ? s.pa : s.pb;
        b.simulated = true; b.linearVelocity = Vector2.zero; b.angularVelocity = 0; b.rotation = 0; b.position = p; b.transform.position = p;
        durF.SetValue(b.GetComponent<CharacterStatus>(), 100f);
        if (mode == 0 && step == -25) lastExp?.SetValue(b.GetComponent<ExplosionBounce>(), -999f);
      }
      if (step == -1) { bodies[0].linearVelocity = s.va; bodies[1].linearVelocity = s.vb; }
    }
    if (step >= 0) {
      var row = new System.Collections.Generic.List<string> { mode.ToString(), s.n, step.ToString() };
      foreach (var b in bodies) foreach (var f in new float[] { b.position.x, b.position.y, b.linearVelocity.x, b.linearVelocity.y, b.angularVelocity, b.simulated ? 1 : 0, (float)durF.GetValue(b.GetComponent<CharacterStatus>()) }) row.Add(f.ToString("0.###", ci));
      csv.AppendLine(string.Join(",", row));
    }
    step++;
    if (step >= s.steps) { step = -25; idx++; if (idx >= S.Count) { idx = 0; mode++; if (mode > 1) Finish("ok"); } }
  } catch (System.Exception ex) { Finish("error " + ex); }
};
System.IO.File.Delete(dir + "/latest.done");
UnityEditor.EditorApplication.update += tick;
return "started " + S.Count + " scenarios";
