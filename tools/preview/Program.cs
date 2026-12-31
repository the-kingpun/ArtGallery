using System;
using System.Globalization;
using System.IO;
using System.Linq;
using ArtGallery;
using ArtGallery.Core;
using UnityEngine;

// Checks the models of all frames without the game, and writes them to a folder for render.py.
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
string folder = args[0];
Directory.CreateDirectory(folder);
int problems = 0;
foreach (FrameStyle style in FrameStyle.All)
{
    int most = 0;
    for (int k = 0; k < style.Shapes.Count; k++)
    {
        Shape shape = style.Shapes[k];
        MeshData mesh = FrameMesh.MakeBody(style, shape);
        FrameMesh.Desktop(style, shape, out Vector3 position, out Vector3 size);
        if (style.Desktop)
        {
            // Everything has to stand on the table and inside the space that the game knows about.
            MeshData stand = FrameMesh.MakeStand(style, shape);
            double lean = FrameStyle.Lean * Math.PI / 180;
            (double X, double Y, double Z) Placed(Vector3 p) => (p.x * FrameStyle.DesktopScale,
                (p.y * Math.Cos(lean) - p.z * Math.Sin(lean)) * FrameStyle.DesktopScale + position.y,
                (p.y * Math.Sin(lean) + p.z * Math.Cos(lean)) * FrameStyle.DesktopScale + position.z);
            var frame = mesh.Vertices.Select(Placed).ToList();
            var foot = stand.Vertices.Select(Placed).ToList();
            var all = frame.Concat(foot).ToList();
            double low = frame.Min(p => p.Y), footLow = foot.Min(p => p.Y);
            bool outside = all.Any(p => Math.Abs(p.X) > size.x / 2 + 0.001 || p.Y < -0.001 || p.Y > size.y + 0.001 || Math.Abs(p.Z) > size.z / 2 + 0.001);
            // The stand may touch the back of the frame, but not go through it.
            bool through = stand.Vertices.Any(p => p.z < -0.001f);
            if (outside || through || low > 0.006 || Math.Abs(footLow) > 0.001)
            {
                problems++;
                Console.WriteLine($"{style.Id} {shape.Label}: outside {outside}, through {through}, frame {low:0.0000} and stand {footLow:0.0000} above the table");
            }
            if (k == 0) Console.WriteLine($"{style.Id} {shape.Label}: {size.x:0.00} x {size.y:0.00} x {size.z:0.00} m");
            int first = mesh.Vertices.Count;
            mesh.Vertices.AddRange(stand.Vertices);
            mesh.Normals.AddRange(stand.Normals);
            mesh.Uv.AddRange(stand.Uv);
            mesh.Parts.Add(stand.Parts[0].Select(i => i + first).ToList());
        }
        var v = mesh.Vertices;
        most = Math.Max(most, mesh.Parts.Sum(p => p.Count / 3));
        float x = v.Max(p => Math.Abs(p.x)) - shape.Width / 2f, y = v.Max(p => Math.Abs(p.y)) - shape.Height / 2f;
        bool broken = v.Concat(mesh.Normals).Any(p => float.IsNaN(p.x + p.y + p.z));
        bool tooWide = !style.Desktop && Math.Max(x, y) > style.Border + 0.001f, tooThick = style.Behind - v.Min(p => p.z) > FrameStyle.Depth + 0.001f;
        if (broken || tooWide || tooThick)
        {
            problems++;
            Console.WriteLine($"{style.Id} {shape.Label}: broken {broken}, sticks out {x:0.000} and {y:0.000} of {style.Border}, thickness {style.Behind - v.Min(p => p.z):0.000}");
        }
        if (style.Round > 0f)
        {
            var bulbs = MarqueeMesh.Places(shape);
            var gaps = bulbs.Select((p, i) => (bulbs[(i + 1) % bulbs.Count] - p).magnitude).ToList();
            // With a middle at the origin, a clockwise path as seen from the front has only negative turns.
            bool clockwise = bulbs.Select((p, i) => p.x * bulbs[(i + 1) % bulbs.Count].y - p.y * bulbs[(i + 1) % bulbs.Count].x).All(t => t < 0f);
            // In every step one of three is lit, and in the next one it is the bulb that follows.
            bool Lit(int bulb, int step) => (MarqueeMesh.Part(bulb % bulbs.Count) + step) % MarqueeMesh.Every == 0;
            bool runs = Enumerable.Range(0, bulbs.Count).All(i => Enumerable.Range(0, 3).All(s => Lit(i, s) == Lit(i + 1, s + 1)) && Enumerable.Range(0, 3).Count(s => Lit(i, s)) == 1);
            if (bulbs.Count % 3 != 0 || !clockwise || !runs || gaps.Max() - gaps.Min() > 0.012f || gaps.Min() < 0.091f)
            {
                problems++;
                Console.WriteLine($"{style.Id} {shape.Label}: clockwise {clockwise}, runs {runs}");
            }
            Console.WriteLine($"{style.Id} {shape.Label}: {bulbs.Count} bulbs, {gaps.Min():0.000} to {gaps.Max():0.000} m apart");
            MeshData lights = MarqueeMesh.Make(style, shape);
            int first = v.Count;
            v.AddRange(lights.Vertices);
            mesh.Normals.AddRange(lights.Normals);
            mesh.Uv.AddRange(lights.Uv);
            mesh.Parts.Add(lights.Parts[0].Select(i => i + first).ToList());
            most = Math.Max(most, mesh.Parts.Sum(p => p.Count / 3));
        }
        using var file = new StreamWriter(Path.Combine(folder, style.Id + k + ".txt"));
        file.WriteLine(string.Join(" ", style.Finishes.Concat(style.Desktop ? new[] { Finish.Card } : new Finish[0]).Select(f => f.Texture + ":" + f.Gloss + ":" + f.Metal)) + (style.Round > 0f ? " bulbs:0.08:0" : ""));
        file.WriteLine($"{shape.Width} {shape.Height} {style.PictureHeight} {style.Border} {style.Behind}" + (style.Desktop ? $" {position.y} {position.z} {size.x} {size.y} {FrameStyle.DesktopScale} {FrameStyle.Lean}" : ""));
        file.WriteLine(v.Count);
        for (int i = 0; i < v.Count; i++)
        {
            Vector3 n = mesh.Normals[i];
            file.WriteLine($"{v[i].x} {v[i].y} {v[i].z} {n.x} {n.y} {n.z} {mesh.Uv[i].x} {mesh.Uv[i].y}");
        }
        for (int p = 0; p < mesh.Parts.Count; p++)
            for (int i = 0; i < mesh.Parts[p].Count; i += 3)
                file.WriteLine($"{mesh.Parts[p][i]} {mesh.Parts[p][i + 1]} {mesh.Parts[p][i + 2]} {p}");
    }
    Console.WriteLine($"{style.Id}: {style.Shapes.Count} sizes, at most {most} triangles");
}

foreach (var (name, pixels) in new[] { ("bulbs", BulbPainter.Surface()), ("bulbs_light", BulbPainter.Light("FFC86E")), ("bulbs_blue", BulbPainter.Light("3C8CFF")) })
    File.WriteAllBytes(Path.Combine(folder, name + ".raw"), pixels.SelectMany(c => new[] { c.r, c.g, c.b, c.a }).ToArray());

// Banners. The cloth is written in the color and shape that the game gets, from the raw pictures that render_banners.py made.
foreach (BannerStyle style in BannerStyle.All)
{
    foreach (bool pole in new[] { false, true })
    {
        Vector3 rod = BannerMesh.RodAt(style, pole);
        MeshData body = BannerMesh.Body(style, pole), cloth = BannerMesh.Cloth(style);
        bool broken = new[] { body, cloth }.Any(m => m.Vertices.Concat(m.Normals).Any(p => float.IsNaN(p.x + p.y + p.z)));
        float top = cloth.Vertices.Max(p => p.y), bottom = cloth.Vertices.Min(p => p.y), back = body.Vertices.Count > 0 ? body.Vertices.Max(p => p.z) : 0f, low = rod.y + bottom;
        bool wrong = Math.Abs(top - style.Top) > 0.001f || Math.Abs(bottom - style.Bottom) > 0.001f;
        bool inWall = !pole && back > BannerMesh.Wall + 0.001f, inGround = pole && low < 0.25f;
        // The wind moves the cloth by 5 cm at most.
        bool inPole = pole && cloth.Vertices.Where(p => p.y < -0.1f).Max(p => p.z) + rod.z + 0.05f > -BannerMesh.Pole;
        if (broken || wrong || inWall || inGround || inPole)
        {
            problems++;
            Console.WriteLine($"banner {style.Id}, pole {pole}: broken {broken}, cloth {top:0.000} to {bottom:0.000}, back {back:0.000}, above ground {low:0.000}, in pole {inPole}");
        }
        using var file = new StreamWriter(Path.Combine(folder, "banner_" + style.Id + (pole ? "_pole" : "_wall") + ".txt"));
        file.WriteLine($"{style.Width} {style.Length} {rod.x} {rod.y} {rod.z} {(style.Rod > 0f ? 0 : 1)}");
        foreach (MeshData mesh in new[] { body, cloth })
        {
            file.WriteLine(mesh.Vertices.Count + " " + mesh.Parts.Sum(p => p.Count / 3));
            for (int i = 0; i < mesh.Vertices.Count; i++)
            {
                Vector3 v = mesh.Vertices[i], n = mesh.Normals[i];
                file.WriteLine($"{v.x} {v.y} {v.z} {n.x} {n.y} {n.z} {mesh.Uv[i].x} {mesh.Uv[i].y} {BannerMesh.Hang(style, v.y)}");
            }
            for (int p = 0; p < mesh.Parts.Count; p++)
                for (int i = 0; i < mesh.Parts[p].Count; i += 3)
                    file.WriteLine($"{mesh.Parts[p][i]} {mesh.Parts[p][i + 1]} {mesh.Parts[p][i + 2]} {p}");
        }
        if (pole) Console.WriteLine($"banner {style.Id}: {body.Parts.Sum(p => p.Count / 3)} triangles, cloth {cloth.Parts[0].Count / 3}");
    }
    string raw = Path.Combine(folder, "folds_" + style.Id + ".raw");
    if (!File.Exists(raw)) continue;
    Color32[] Load(string name)
    {
        byte[] data = File.ReadAllBytes(Path.Combine(folder, name + ".raw"));
        return Enumerable.Range(0, data.Length / 4).Select(i => new Color32(data[i * 4], data[i * 4 + 1], data[i * 4 + 2], data[i * 4 + 3])).ToArray();
    }
    Color32[] folds = Load("folds_" + style.Id);
    int height = 1024, width = folds.Length / height;
    if (Math.Abs(width / (float)height - style.Width / style.Length) > 0.002f) { problems++; Console.WriteLine(style.Id + ": the cloth has other proportions than its picture"); }
    HexColor.Split(style.Color, out byte r, out byte g, out byte b);
    void Save(string name, Color32[] pixels) => File.WriteAllBytes(Path.Combine(folder, name + ".raw"), pixels.SelectMany(c => new[] { c.r, c.g, c.b, c.a }).ToArray());
    Save("blank_" + style.Id, ClothPainter.Paint(folds, width, height, 1, new Color32(r, g, b, 255), null, Vector2.one, Vector2.zero));
    if (File.Exists(Path.Combine(folder, "art_" + style.Id + ".raw")))
        Save("image_" + style.Id, ClothPainter.Paint(folds, width, height, 2, new Color32(r, g, b, 255), Load("art_" + style.Id), Vector2.one, Vector2.zero));
}
Console.WriteLine(problems + " problems");
return problems;
