# Art Gallery

Picture frames for Valheim that show your own images. **This is an early test version.**

- **Pine Picture Frame** in 2:3, 4:5, 3:4, 5:7, 1:1, 16:9 and 21:9, upright and sideways.
- **Frameless Picture** in the sizes of the game's building pieces, from 1x1 to 4x4 m, to build your own frame around.

Both are in the Hammer under **Decor**, need a workbench nearby, and are 8 cm thick.

## Use

- Before placing, press **N** to change the ratio and **Shift+N** to go back.
- Press **Use** on a placed frame and enter where the image is: a file (`D:\Pictures\tree.png`), a network folder (`\\nas\pictures\tree.png`) or a web address (`https://...`). An empty text removes the image.
- PNG and JPG work. The image fills the frame, and what does not fit is cut off evenly.

## Multiplayer

The server and all players need the mod. Images from web addresses are downloaded by every player. For files and network folders, the other players get a copy through the server, at most 1024 pixels on the long side. The copy has no photo details such as the location, and other players see the name of the file but not its folder.

Copies are kept in the `ArtGallery` folder beside the game's saved worlds. Move that folder along when you move a world to another server.

## Scaling

Frames can be resized with [Infinity Hammer](https://thunderstore.io/c/valheim/p/JereKuusela/Infinity_Hammer/). It is optional.

## Settings

`BepInEx/config/kingpun.artgallery.cfg` has the build menu categories, the ratio key, the largest image size and the space a server uses for shared images.

License: GPL-3.0
