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
        using var file = new StreamWriter(Path.Combine(folder, style.Id + k + ".txt"));
        file.WriteLine(string.Join(" ", style.Finishes.Concat(style.Desktop ? new[] { Finish.Card } : new Finish[0]).Select(f => f.Texture + ":" + f.Gloss + ":" + f.Metal)));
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
Console.WriteLine(problems + " problems");
return problems;
