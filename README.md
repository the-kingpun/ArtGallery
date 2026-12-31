# Art Gallery

Picture frames for Valheim that show your own images. **This is an early test version.**

- Seven frames, each in 2:3, 4:5, 3:4, 5:7, 1:1, 16:9 and 21:9, upright and sideways:
  - **Pine**: plain pale wood
  - **Slim**: narrow and dark, starts with a matte
  - **Rustic**: weathered boards between strips of pine
  - **Carved**: rows of leaves under old gold paint
  - **Gilded**: golden scrolls and leaves
  - **Baroque**: black with golden ornaments
  - **Oval Rose**: black with golden roses around an oval opening
- **Desktop frames**: each of the seven also comes small, leaning back on a stand, for tables and shelves. They have the same ratios, and the picture is 30 cm on its short side.
- **Frameless Picture** in the sizes of the game's building pieces, from 1x1 to 4x4 m, to build your own frame around. See-through parts of a PNG are see-through in the game too, from both sides.

All are in the Hammer under **Decor**, need a workbench nearby, and are 8 cm thick, apart from the desktop frames.

## Use

- Before placing, press **N** to change the ratio and **Shift+N** to go back.
- Press **Use** on a placed frame and enter where the image is: a file (`D:\Pictures\tree.png`), a network folder (`\\nas\pictures\tree.png`) or a web address (`https://...`). An empty text removes the image.
- PNG and JPG work. In frames, and with a matte, see-through parts show an empty canvas. Photos from phones are turned the right way up.
- Press **Shift+Use** to change how an image fits that has other proportions than the frame:
  - **Scale and crop** fills the frame and cuts off the rest evenly. This is the default, except for the slim frame.
  - **Stretch** pulls the image to the size of the frame.
  - **Matte** shows the whole image, a little smaller than the frame, with a colored matte with slanted edges around it.
- With a matte, press **Alt+Use** to enter its color as a hex code, such as `F4EFE4`. The default color in the settings is used for frames that you place from then on. Frames that are already placed keep theirs.

## Multiplayer

The server and all players need the mod. Images from web addresses are downloaded by every player. For files and network folders, the other players get a copy through the server, at most 1024 pixels on the long side. The copy has no photo details such as the location, and other players see the name of the file but not its folder.

Copies are kept in the `ArtGallery` folder beside the game's saved worlds. Move that folder along when you move a world to another server.

## Scaling

Frames can be resized with [Infinity Hammer](https://thunderstore.io/c/valheim/p/JereKuusela/Infinity_Hammer/). It is optional.

## Settings

`BepInEx/config/kingpun.artgallery.cfg` has the build menu categories, the ratio key, the size and default color of mattes, the largest image size, soft transparency and the space a server uses for shared images.

License: GPL-3.0
