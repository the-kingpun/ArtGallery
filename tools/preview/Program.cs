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
        var v = mesh.Vertices;
        most = Math.Max(most, mesh.Parts.Sum(p => p.Count / 3));
        float x = v.Max(p => Math.Abs(p.x)) - shape.Width / 2f, y = v.Max(p => Math.Abs(p.y)) - shape.Height / 2f;
        bool broken = v.Concat(mesh.Normals).Any(p => float.IsNaN(p.x + p.y + p.z));
        bool tooWide = Math.Max(x, y) > style.Border + 0.001f, tooThick = style.Behind - v.Min(p => p.z) > FrameStyle.Depth + 0.001f;
        if (broken || tooWide || tooThick)
        {
            problems++;
            Console.WriteLine($"{style.Id} {shape.Label}: broken {broken}, sticks out {x:0.000} and {y:0.000} of {style.Border}, thickness {style.Behind - v.Min(p => p.z):0.000}");
        }
        using var file = new StreamWriter(Path.Combine(folder, style.Id + k + ".txt"));
        file.WriteLine(string.Join(" ", style.Finishes.Select(f => f.Texture + ":" + f.Gloss + ":" + f.Metal)));
        file.WriteLine($"{shape.Width} {shape.Height} {style.PictureHeight} {style.Border} {style.Behind}");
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
