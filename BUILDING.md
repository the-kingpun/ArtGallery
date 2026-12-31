# Building from source

`dotnet build src -c Release -p:RefDir=<folder>` with a folder that holds copies of these files (`refs` in this repository by default, which git ignores):

- from `valheim_Data/Managed`: `assembly_valheim.dll`, `assembly_utils.dll`, `assembly_guiutils.dll`, `gui_framework.dll`, `SoftReferenceableAssets.dll`, `Splatform.dll`, `Unity.InputSystem.dll`, `Unity.TextMeshPro.dll`, `netstandard.dll` and the `UnityEngine*.dll` files
- from `BepInEx/core`: `BepInEx.dll` and `0Harmony.dll`

`python3 tools/make_assets.py assets` draws the textures, and `python3 tools/make_banners.py assets` those of the banners. After that, `python3 tools/make_templates.py assets templates` draws the templates for players, which belong in the package. These need the Python packages Pillow, NumPy, SciPy and psd-tools.

`dotnet run --project tests -- <128x128 png> <300x200 jpg> <300x200 progressive jpg> <folder with turned photos, see the test>` runs the tests of the parts that work without the game.

A new frame is a new entry in `src/Game/FrameStyle.cs`, with two texts in `src/Game/Pieces.cs` and an icon named `piece_<id>.png`. Its ornaments go into `src/Game/Ornaments.cs`.

`dotnet run --project tools/preview -- <folder>` checks the models of all frames without the game. `python3 tools/preview/render.py` then renders them with Blender's `bpy` package, for previews and icons. It needs a picture named `art.png` in the same folder. For the theatre sign, the variable `MARQUEE` sets the lights, see its first lines. `render_banners.py` does the same for banners, see its first lines.

A new banner is a new entry in `src/Game/BannerStyle.cs`, with two texts in `src/Game/Banners.cs`, its cloth in `tools/make_banners.py` and an icon named `piece_banner_<id>.png`.
