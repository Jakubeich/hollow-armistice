using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

namespace HollowArmistice.Client.Map;

/// <summary>Model read from a GLB file: one mesh with colours in its vertices, propellers apart. The file has no pictures, so nothing has to be imported.</summary>
public sealed class FigureModel
{
    public ArrayMesh Body = null!; public readonly List<(ArrayMesh Mesh, Vector3 Hub)> Props = []; public Vector3 Min, Max; public Vector3 Size => Max - Min; public int Triangles;
    static readonly Dictionary<string, FigureModel?> All = [];
    public static void Forget() { foreach (var m in All.Values) if (m != null) { m.Body.Dispose(); foreach (var p in m.Props) p.Mesh.Dispose(); } All.Clear(); }
    public static FigureModel? Get(string name) => All.TryGetValue(name, out var m) ? m : All[name] = Read(Godot.FileAccess.GetFileAsBytes($"res://assets/models/{name}.glb"));
    /// <summary>How much of the state's colour a material takes.</summary>
    static float Share(string material) => material switch { "cloth" or "cloth2" => 0.42f, "paint" or "paint2" or "green" => 0.40f, "helmet" => 0.34f, "navy" => 0.16f, "canvas" => 0.12f, _ => 0 };
    sealed class Part { public List<Vector3> P = [], N = []; public List<Color> C = []; public List<Vector2> U = []; public List<int> I = []; }
    static FigureModel? Read(byte[] d)
    {
        if (d.Length < 20 || BitConverter.ToUInt32(d, 0) != 0x46546C67) return null; int len = BitConverter.ToInt32(d, 12), bin = 20 + len + 8; using var doc = JsonDocument.Parse(d.AsMemory(20, len)); var j = doc.RootElement; var r = new FigureModel(); var body = new Part();
        JsonElement[] A(string k) => j.TryGetProperty(k, out var e) ? [.. e.EnumerateArray()] : []; var nodes = A("nodes"); var meshes = A("meshes"); var acc = A("accessors"); var views = A("bufferViews"); var mats = A("materials");
        int Int(JsonElement e, string k, int or = 0) => e.TryGetProperty(k, out var v) ? v.GetInt32() : or; float[] Floats(JsonElement e, string k, params float[] or) => e.TryGetProperty(k, out var v) ? [.. v.EnumerateArray().Select(x => x.GetSingle())] : or;
        (int at, int step, int n, int type) View(int a) { var x = acc[a]; var v = views[x.GetProperty("bufferView").GetInt32()]; int type = x.GetProperty("componentType").GetInt32(), size = (type is 5126 or 5125 ? 4 : type == 5123 ? 2 : 1) * (x.GetProperty("type").GetString() == "VEC3" ? 3 : 1); return (bin + Int(v, "byteOffset") + Int(x, "byteOffset"), Int(v, "byteStride", size), x.GetProperty("count").GetInt32(), type); }
        void Add(Part to, JsonElement mesh, Transform3D t)
        {
            foreach (var p in mesh.GetProperty("primitives").EnumerateArray())
            {
                int first = to.P.Count; var at = p.GetProperty("attributes"); var a = View(at.GetProperty("POSITION").GetInt32()); var b = View(at.GetProperty("NORMAL").GetInt32()); Vector3 V((int at, int step, int n, int type) w, int i) => new(BitConverter.ToSingle(d, w.at + i * w.step), BitConverter.ToSingle(d, w.at + i * w.step + 4), BitConverter.ToSingle(d, w.at + i * w.step + 8));
                var col = new Color(0.5f, 0.5f, 0.5f, 0); var look = new Vector2(0.6f, 0); if (Int(p, "material", -1) is >= 0 and var m) { var q = mats[m].GetProperty("pbrMetallicRoughness"); var c = Floats(q, "baseColorFactor", 1, 1, 1, 1); col = new(MathF.Sqrt(c[0]), MathF.Sqrt(c[1]), MathF.Sqrt(c[2]), Share(mats[m].GetProperty("name").GetString()!)); look = new(q.TryGetProperty("roughnessFactor", out var ro) ? ro.GetSingle() : 1, Math.Min(0.6f, q.TryGetProperty("metallicFactor", out var me) ? me.GetSingle() : 1)); }
                for (int i = 0; i < a.n; i++) { to.P.Add(t * V(a, i)); to.N.Add((t.Basis * V(b, i)).Normalized()); to.C.Add(col); to.U.Add(look); }
                // the format winds triangles against the clock, the engine along it
                var x = View(p.GetProperty("indices").GetInt32()); int At(int i) => first + (x.type == 5125 ? BitConverter.ToInt32(d, x.at + i * 4) : x.type == 5123 ? BitConverter.ToUInt16(d, x.at + i * 2) : d[x.at + i]); for (int i = 0; i + 2 < x.n; i += 3) { to.I.Add(At(i)); to.I.Add(At(i + 2)); to.I.Add(At(i + 1)); }
            }
        }
        void Walk(int n, Transform3D up)
        {
            var e = nodes[n]; var t = Floats(e, "translation", 0, 0, 0); var q = Floats(e, "rotation", 0, 0, 0, 1); var s = Floats(e, "scale", 1, 1, 1); var here = up * new Transform3D(new Basis(new Quaternion(q[0], q[1], q[2], q[3])).ScaledLocal(new(s[0], s[1], s[2])), new(t[0], t[1], t[2]));
            if (Int(e, "mesh", -1) is >= 0 and var m) { if (e.GetProperty("name").GetString()!.StartsWith("prop")) { var part = new Part(); Add(part, meshes[m], new Transform3D(here.Basis, Vector3.Zero)); r.Props.Add((Build(part), here.Origin)); } else Add(body, meshes[m], here); }
            if (e.TryGetProperty("children", out var c)) foreach (var x in c.EnumerateArray()) Walk(x.GetInt32(), here);
        }
        var inner = new HashSet<int>(nodes.SelectMany(n => n.TryGetProperty("children", out var c) ? c.EnumerateArray().Select(x => x.GetInt32()).ToArray() : [])); for (int i = 0; i < nodes.Length; i++) if (!inner.Contains(i)) Walk(i, Transform3D.Identity);
        r.Min = body.P.Aggregate((a, b) => a.Min(b)); r.Max = body.P.Aggregate((a, b) => a.Max(b)); r.Triangles = body.I.Count / 3; r.Body = Build(body); return r;
    }
    static ArrayMesh Build(Part p)
    {
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = p.P.ToArray(); a[(int)Mesh.ArrayType.Normal] = p.N.ToArray(); a[(int)Mesh.ArrayType.Color] = p.C.ToArray(); a[(int)Mesh.ArrayType.TexUV] = p.U.ToArray(); a[(int)Mesh.ArrayType.Index] = p.I.ToArray(); var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); GC.KeepAlive(a); /* the engine reads the array without holding it */ return m;
    }
}

public enum Pose : byte { Stand, March, Fight, Fly }

/// <summary>Real models standing on a flat map. They live in a scene of their own whose camera looks down at an angle; one unit of the scene is one point of the screen, so a figure stands exactly where the map wants it. Every kind of model is drawn by a single call.</summary>
public partial class Figures : TextureRect
{
    /// <summary>Numbers of one placed model: twelve of its position, four of a plain colour the engine wants, four of the state's colour.</summary>
    const int Stride = 20;
    struct Item { public string Kind; public Vector2 At, To, Face; public float Px, Lift, Fade; public Color Tint; public Pose Pose; public int Seed; }
    sealed class Batch { public MultiMeshInstance3D Node = null!; public MultiMesh Mesh = null!; public float[] Data = new float[16 * Stride]; public int N, Room; }
    /// <summary>Angle of the camera above the horizon.</summary>
    const float Tilt = 0.66f; static readonly float Sin = MathF.Sin(Tilt), Cos = MathF.Cos(Tilt);
    readonly List<Item> _items = []; readonly Dictionary<string, Batch> _batches = []; SubViewport _view = null!; Camera3D _camera = null!; ShaderMaterial _paint = null!, _ground = null!; QuadMesh _spot = null!; double _time, _last; bool _moves, _empty = true; Basis _look;
    /// <summary>Time spent on placing the models, how many of them there are and how many triangles; read by the stress test.</summary>
    public long Ticks; public int Count => _items.Count; public int Triangles { get; private set; }
    public const int Limit = 260;
    /// <summary>Seconds between two steps of the animation while the map stands still.</summary>
    const double Pace = 0.045;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore; ShowBehindParent = true; ExpandMode = ExpandModeEnum.IgnoreSize; SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.PremultAlpha };
        _view = new SubViewport { OwnWorld3D = true, TransparentBg = true, Msaa3D = Viewport.Msaa.Msaa4X, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, Size = new(64, 64), GuiDisableInput = true, HandleInputLocally = false }; AddChild(_view);
        _look = new Basis(Vector3.Right, -Tilt); _camera = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, KeepAspect = Camera3D.KeepAspectEnum.Height, Near = 200, Far = 3800, Basis = _look, Position = _look.Z * 2000, Size = 64, Current = true }; _view.AddChild(_camera);
        _view.AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = Colors.Black, AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new("B9C3D2"), AmbientLightEnergy = 0.55f, ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled } });
        DirectionalLight3D Light(Vector3 from, float e, string c) { var l = new DirectionalLight3D { LightEnergy = e, LightColor = new(c), LightSpecular = 0.6f, Basis = Basis.LookingAt(-from.Normalized(), Vector3.Up) }; _view.AddChild(l); return l; } var sun = Light(new(-0.8f, 1.0f, 0.35f), 3.0f, "FFF0D8"); sun.ShadowEnabled = true; sun.DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal; sun.DirectionalShadowMaxDistance = 3800; sun.DirectionalShadowFadeStart = 1; sun.ShadowBias = 1.2f; sun.ShadowNormalBias = 1.5f; sun.ShadowBlur = 0.8f; sun.ShadowOpacity = 0.95f; RenderingServer.DirectionalShadowAtlasSetSize(4096, true); Light(new(0.9f, 0.5f, 0.2f), 0.6f, "BFD2F0");
        _paint = new() { Shader = GD.Load<Shader>("res://shaders/figure.gdshader") }; _ground = new() { Shader = GD.Load<Shader>("res://shaders/ground.gdshader") }; _spot = new QuadMesh { Size = Vector2.One, Orientation = PlaneMesh.OrientationEnum.Y }; Texture = _view.GetTexture();
    }
    public void Clear() => _items.Clear();
    public bool Full => _items.Count >= Limit;
    /// <summary>Puts a model on the map. At is the place of its feet on the screen, face the direction on the screen it looks to, px roughly its height; with a second place the model travels there and back.</summary>
    public void Add(string kind, Vector2 at, float px, Vector2 face, Color tint, Pose pose = Pose.Stand, float fade = 1, int seed = 0, float lift = 0, Vector2? to = null) { if (!Full) _items.Add(new() { Kind = kind, At = at, To = to ?? at, Px = px, Face = face, Tint = tint, Pose = pose, Fade = fade, Seed = seed, Lift = lift }); }
    /// <summary>Places the models after the map was drawn, so they never lag behind it.</summary>
    public void Stage()
    {
        _moves = _items.Any(i => i.Pose != Pose.Stand || i.At != i.To); var h = new HashCode(); h.Add(Size); foreach (var i in _items) { h.Add(i.Kind); h.Add(i.At); h.Add(i.To); h.Add(i.Face); h.Add(i.Px); h.Add(i.Tint); h.Add(i.Pose); h.Add(i.Fade); h.Add(i.Lift); }
        // a second picture costs about two milliseconds: when only something else on the map changed, the last one stays
        int now = h.ToHashCode(); if (now == _shown) return; _shown = now; Place();
    }
    int _shown;
    public override void _Process(double dt)
    {
        if (!IsVisibleInTree()) return; _time += dt; if (!_moves || App.I.Settings.ReducedMotion || _time - _last < Pace) return; Place();
    }
    Batch Of(string key, Mesh mesh, ShaderMaterial m)
    {
        if (_batches.TryGetValue(key, out var b)) return b; var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = mesh }; var n = new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = m, CastShadow = m == _paint ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new(new(-9000, -9000, -9000), new(18000, 18000, 18000)) }; _view.AddChild(n); return _batches[key] = new() { Node = n, Mesh = mm };
    }
    static void Put(Batch b, Basis r, Vector3 o, Color c, float a)
    {
        if ((b.N + 1) * Stride > b.Data.Length) Array.Resize(ref b.Data, b.Data.Length * 2); int i = b.N++ * Stride; var d = b.Data; d[i] = r.X.X; d[i + 1] = r.Y.X; d[i + 2] = r.Z.X; d[i + 3] = o.X; d[i + 4] = r.X.Y; d[i + 5] = r.Y.Y; d[i + 6] = r.Z.Y; d[i + 7] = o.Y; d[i + 8] = r.X.Z; d[i + 9] = r.Y.Z; d[i + 10] = r.Z.Z; d[i + 11] = o.Z; d[i + 12] = d[i + 13] = d[i + 14] = d[i + 15] = 1; d[i + 16] = c.R; d[i + 17] = c.G; d[i + 18] = c.B; d[i + 19] = a;
    }
    /// <summary>Point of the ground that the camera shows at a place of the screen.</summary>
    Vector3 Ground(Vector2 p) => new(p.X - Size.X / 2, 0, (p.Y - Size.Y / 2) / Sin);
    static float Turn(Vector2 face) { var g = new Vector2(face.X, face.Y / Sin); return MathF.Atan2(-g.X, -g.Y); }
    void Place()
    {
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); _last = _time; if (_items.Count == 0 && _empty || Size.X < 4 || Size.Y < 4) return; _empty = _items.Count == 0; float t = App.I.Settings.ReducedMotion ? 0 : (float)_time; foreach (var b in _batches.Values) b.N = 0; Triangles = 0;
        var size = new Vector2I((int)Size.X, (int)Size.Y); if (_view.Size != size) { _view.Size = size; _camera.Size = Size.Y; }
        foreach (var i in _items)
        {
            string kind = i.Kind; bool foot = kind is "infantry" or "marine" or "cavalry" or "mountain" or "para", plane = i.Pose == Pose.Fly; float beat = t * 2.6f + i.Seed * 0.37f; if ((kind is "infantry" or "marine" or "cavalry") && i.Pose == Pose.March && (int)MathF.Floor(beat) % 2 != 0) kind += "_b"; else if (kind == "infantry" && i.Pose == Pose.Stand) kind = "infantry_c"; else if (kind == "infantry" && i.Pose == Pose.Fight) kind = "infantry_f";
            var m = FigureModel.Get(kind); if (m == null) continue; var first = foot && kind != i.Kind ? FigureModel.Get(i.Kind) ?? m : m; float k = i.Px / Math.Max(first.Size.Y, Math.Max(first.Size.Z, first.Size.X) * 0.55f); var at = i.At; var face = i.Face;
            if (i.At != i.To) { var way = i.To - i.At; float q = App.I.Settings.ReducedMotion ? 0.5f : Mathf.PosMod(t * 38 / Math.Max(60, way.Length()) + i.Seed * 0.317f, 2); at = i.At + way * (q < 1 ? q : 2 - q); face = q < 1 ? way : -way; }
            if (at.X < -80 || at.Y < -80 || at.X > Size.X + 80 || at.Y > Size.Y + 110) continue;
            float yaw = Turn(face); var turn = new Basis(Vector3.Up, yaw); if (!foot && !plane) at.Y -= (MathF.Abs(MathF.Cos(yaw)) * m.Size.Z + MathF.Abs(MathF.Sin(yaw)) * m.Size.X) * 0.5f * k * Sin; var o = Ground(at); float shake = i.Pose == Pose.Fight && !foot ? 0.05f * MathF.Max(0, MathF.Sin(t * 5 + i.Seed)) * i.Px : 0; var spot = Of("~ground", _spot, _ground);
            bool ship = kind.StartsWith("ship_"); var mid = turn * new Vector3((m.Min.X + m.Max.X) / 2, 0, (m.Min.Z + m.Max.Z) / 2) * k; if (ship) Put(spot, turn.ScaledLocal(new(m.Size.X * k * 1.9f, 1, m.Size.Z * k * 1.12f)), o + mid + new Vector3(0, 0.2f, 0), new(0.86f, 0.93f, 0.97f), 0.42f * i.Fade); else Put(spot, turn.ScaledLocal(new(Math.Max(m.Size.X, m.Size.Y * 0.4f) * k * 1.45f, 1, Math.Max(m.Size.Z, m.Size.Y * 0.4f) * k * 1.3f)), o + mid + new Vector3(0.10f * i.Px + i.Lift * 0.5f, 0.2f, -0.03f * i.Px), Colors.Black, (plane ? 0.30f : 0.55f) * (0.4f + 0.6f * i.Fade));
            var body = turn; if (plane) body *= new Basis(Vector3.Back, 0.10f * MathF.Sin(t * 0.9f + i.Seed)); var feet = o + new Vector3(0, -m.Min.Y * k * (ship ? 0 : 1) + i.Lift / Cos + (i.Pose == Pose.March && foot ? MathF.Abs(MathF.Sin(beat * MathF.PI)) * i.Px * 0.025f : 0), 0) - turn * new Vector3(0, 0, -shake); if (ship) feet.Y += 0.02f * i.Px * MathF.Sin(t * 1.1f + i.Seed);
            var r = body.Scaled(Vector3.One * k); Put(Of(kind, m.Body, _paint), r, feet, i.Tint, i.Fade); Triangles += m.Triangles; for (int p = 0; p < m.Props.Count; p++) { var (mesh, hub) = m.Props[p]; var spin = new Basis(Vector3.Back, plane ? t * 21 + p : p * 0.7f + i.Seed); Put(Of(kind + "~" + p, mesh, _paint), r * spin, feet + r * hub, i.Tint, i.Fade); }
            if (i.Pose == Pose.Fight && !App.I.Settings.ReducedMotion && Mathf.PosMod(t * 1.7f + i.Seed * 0.61f, 1) < 0.13f) { var muzzle = feet + r * new Vector3(0, m.Min.Y + m.Size.Y * (foot ? 0.80f : 0.72f), m.Min.Z * 1.06f); Put(spot, _look * new Basis(Vector3.Right, MathF.PI / 2).Scaled(Vector3.One * i.Px * 0.42f), muzzle, new(1, 0.80f, 0.38f), 0.95f); }
        }
        foreach (var b in _batches.Values) { if (b.N > b.Room) { b.Room = Math.Max(16, b.N * 2); b.Mesh.InstanceCount = b.Room; } b.Node.Visible = b.N > 0; if (b.N == 0) continue; if (b.Data.Length < b.Room * Stride) Array.Resize(ref b.Data, b.Room * Stride); b.Mesh.Buffer = b.Data.AsSpan(0, b.Room * Stride).ToArray(); b.Mesh.VisibleInstanceCount = b.N; }
        _view.RenderTargetUpdateMode = SubViewport.UpdateMode.Once; Ticks += System.Diagnostics.Stopwatch.GetTimestamp() - t0;
    }
}
