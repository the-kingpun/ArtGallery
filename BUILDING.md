# Building from source

`dotnet build src -c Release -p:RefDir=<folder>` with a folder that holds copies of these files (`refs` in this repository by default, which git ignores):

- from `valheim_Data/Managed`: `assembly_valheim.dll`, `assembly_utils.dll`, `assembly_guiutils.dll`, `gui_framework.dll`, `SoftReferenceableAssets.dll`, `Splatform.dll`, `Unity.InputSystem.dll`, `Unity.TextMeshPro.dll`, `netstandard.dll` and the `UnityEngine*.dll` files
- from `BepInEx/core`: `BepInEx.dll` and `0Harmony.dll`

`python3 tools/make_assets.py assets thunderstore` draws the wood texture and the icons.

`dotnet run --project tests -- <128x128 png> <300x200 jpg> <300x200 progressive jpg> <folder with turned photos, see the test>` runs the tests of the parts that work without the game.

A new frame is a new entry in `src/Game/FrameStyle.cs`, with two texts in `src/Game/Pieces.cs` and an icon named `piece_<id>.png`.
