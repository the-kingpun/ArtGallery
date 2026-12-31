using System;
using System.IO;
using System.Linq;
using ArtGallery.Core;

int failed = 0, passed = 0;
void Check(bool ok, string what)
{
    if (ok) { passed++; return; }
    failed++;
    Console.WriteLine("FAILED: " + what);
}
bool Near(float a, float b) => Math.Abs(a - b) < 0.0005f;

// Shapes
Check(Shape.Ratios.Count == 13, "13 ratios");
Check(Shape.Ratios.Select(s => s.Label).Distinct().Count() == 13, "ratio names differ");
Check(Shape.Ratios.All(s => Near(Math.Min(s.Width, s.Height), 1f)), "short side is a metre");
Check(Shape.Ratios.Any(s => s.Label.StartsWith("21:9") && Near(s.Width / s.Height, 21f / 9f)), "21:9 is wide");
Check(Shape.Ratios.Any(s => s.Label.StartsWith("5:7") && Near(s.Width / s.Height, 5f / 7f)), "5:7 is tall");
Check(Shape.Next(12, 1, 13) == 0 && Shape.Next(0, -1, 13) == 12, "ratios go round");

// Cropping
ImagePart part = ImageFit.Crop(2000, 1000, 1, 1);
Check(Near(part.X, 0.25f) && Near(part.Width, 0.5f) && Near(part.Height, 1f) && Near(part.Y, 0f), "wide image in a square");
part = ImageFit.Crop(1000, 2000, 1, 1);
Check(Near(part.Y, 0.25f) && Near(part.Height, 0.5f) && Near(part.Width, 1f), "tall image in a square");
part = ImageFit.Crop(1920, 1080, 16, 9);
Check(Near(part.Width, 1f) && Near(part.Height, 1f), "same ratio is not cropped");
int w = 4000, h = 3000;
ImageFit.Limit(ref w, ref h, 1024);
Check(w == 1024 && h == 768, "long side 1024");
w = 800; h = 600;
ImageFit.Limit(ref w, ref h, 1024);
Check(w == 800 && h == 600, "small images stay");
w = 1; h = 9000;
ImageFit.Limit(ref w, ref h, 1024);
Check(w == 1 && h == 1024, "never zero wide");

// Paths. AsTyped does what the game's text window does.
string AsTyped(string s) => s.Replace("\\n", "\n").Replace("\\t", "\t");
foreach (string path in new[] { @"D:\new\tree.png", @"\\nas\textures\night.jpg", @"C:\Users\Ann\My Pictures\a.png" })
{
    Check(ImagePath.Clean(AsTyped(path)) == path, "survives the text window: " + path);
    Check(ImagePath.Clean(AsTyped("\"" + path + "\"")) == path, "quotes: " + path);
    Check(ImagePath.Kind(path) == PathKind.File, "file: " + path);
}
Check(ImagePath.Kind("https://example.com/a.png?x=1") == PathKind.Web, "web");
Check(ImagePath.Kind("ftp://example.com/a.png") == PathKind.Invalid, "ftp");
Check(ImagePath.Kind("file:///C:/a.png") == PathKind.Invalid, "file address");
Check(ImagePath.Kind("a.png") == PathKind.Invalid, "name without folder");
Check(ImagePath.Kind(ImagePath.Clean("  ")) == PathKind.Empty, "empty");
Check(ImagePath.FileName(@"\\nas\art\a b.png") == "a b.png", "name only");

// Image files, made by tools/make_assets.py and by hand
Check(ImageData.ReadSize(File.ReadAllBytes(args[0]), out w, out h) && w == 128 && h == 128, "png size");
Check(ImageData.ReadSize(File.ReadAllBytes(args[1]), out w, out h) && w == 300 && h == 200, "jpg size");
Check(ImageData.ReadSize(File.ReadAllBytes(args[2]), out w, out h) && w == 300 && h == 200, "progressive jpg size");
Check(!ImageData.ReadSize(System.Text.Encoding.ASCII.GetBytes("<!DOCTYPE html><html><head></head></html>"), out w, out h), "web page is no image");
Check(!ImageData.ReadSize(new byte[0], out w, out h) && !ImageData.ReadSize(null, out w, out h), "nothing");
byte[] jpg = File.ReadAllBytes(args[1]);
for (int i = 0; i < 700 && i < jpg.Length; i++) ImageData.ReadSize(jpg.Take(i).ToArray(), out w, out h);
string hash = ImageData.Hash(jpg);
Check(ImageData.IsHash(hash), "hash");
Check(!ImageData.IsHash("../../../etc/passwd") && !ImageData.IsHash(null) && !ImageData.IsHash(hash.ToUpper()) && !ImageData.IsHash(hash + "/"), "no hash");

// Matte
ImageFit.Matte(2000, 1000, 1, 1, 5, out float mw, out float mh);
Check(Near(mw, 0.95f) && Near(mh, 0.475f), "wide image with matte");
ImageFit.Matte(1000, 2000, 2, 1, 0, out mw, out mh);
Check(Near(mw, 0.5f) && Near(mh, 1f), "tall image without margin");
Check(HexColor.Parse("#f4efe4") == "F4EFE4" && HexColor.Parse("0af") == "00AAFF", "colors");
Check(HexColor.Parse("red") == null && HexColor.Parse("12345") == null && HexColor.Parse(null) == null && HexColor.Parse("") == null, "no colors");
Check(HexColor.Edge("FFFFFF") == "CCCCCC" && HexColor.Edge("000000") == "595959", "edge color");

// Photos that have to be turned: args[3] holds 1.jpg to 8.jpg and, for each, the pixels as another program turns them
for (int o = 1; o <= 8; o++)
{
    byte[] photo = File.ReadAllBytes(Path.Combine(args[3], o + ".jpg"));
    Check(Orientation.Read(photo) == o, "orientation " + o);
    byte[] before = File.ReadAllBytes(Path.Combine(args[3], "stored.raw")), after = File.ReadAllBytes(Path.Combine(args[3], o + ".raw"));
    Check(Orientation.Apply(o, before, 5, 3).SequenceEqual(after), "turned " + o);
    for (int i = 0; i < photo.Length; i++) Orientation.Read(photo.Take(i).ToArray());
}

// See-through images: 5 x 3, visible in the middle of the left side
var clear = new byte[15];
clear[5] = 200;
Check(Transparency.Has(clear) && !Transparency.Has(new byte[] { 255, 254, 250 }), "see-through");
int[] near = Transparency.Neighbours(clear, 5, 3, 2);
Check(near.SequenceEqual(new[] { 5, 5, 2, 3, 4, 5, 5, 5, 8, 9, 5, 5, 12, 13, 14 }), "colors of neighbours");
Check(Transparency.Neighbours(clear, 5, 3, 99).All(i => i == 5), "colors reach everything");
Check(Transparency.Neighbours(new byte[6], 3, 2, 9).SequenceEqual(Enumerable.Range(0, 6)), "nothing visible");

// Categories
Check(CategoryList.Parse("").Single() == "Decor", "Decor by default");
Check(CategoryList.Parse("Furniture, Gallery,, gallery ").SequenceEqual(new[] { "Furniture", "Gallery" }), "category list");

Console.WriteLine(passed + " passed, " + failed + " failed");
return failed;
