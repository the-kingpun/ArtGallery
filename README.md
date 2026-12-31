# Art Gallery

Picture frames, banners and theatre signs for Valheim that show your own images.

![The seven picture frames](https://raw.githubusercontent.com/the-kingpun/ArtGallery/main/docs/images/frames.jpg)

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
- **Theatre Marquee**: a sign with light bulbs that run around it, in the same ratios as the frames.
- **Banners** that move in the wind and are pushed aside by players, as the game's own banners are:
  - **Custom Banner**: the size and shape of the game's banner
  - **Straight Custom Banner**: whole cloth on a dark rod
  - **Tattered Custom Banner**: torn, on a golden rod with a crest of wings
  - **Horned Custom Banner**: two tails under golden horns

All are in the Hammer under **Decor** and need a workbench nearby. Frames are 8 cm thick, apart from the desktop frames.

| Desktop frames | Banners |
| :---: | :---: |
| ![Small frames on stands](https://raw.githubusercontent.com/the-kingpun/ArtGallery/main/docs/images/desktop-frames.jpg) | ![The four banners](https://raw.githubusercontent.com/the-kingpun/ArtGallery/main/docs/images/banners.jpg) |

![The theatre marquee with its running lights](https://raw.githubusercontent.com/the-kingpun/ArtGallery/main/docs/images/marquee.gif)

The pictures are renders of the models, not screenshots.

## Install

A mod manager installs everything that is needed. By hand: this mod needs BepInEx and [Jotunn](https://thunderstore.io/c/valheim/p/ValheimModding/Jotunn/). Put `ArtGallery.dll` in `BepInEx/plugins`. In multiplayer, install it on the server and on every player's game.

## Use

- Before placing, press **N** to change the ratio and **Shift+N** to go back.
- Press **Use** on a placed frame and enter where the image is: a file (`D:\Pictures\tree.png`), a network folder (`\\nas\pictures\tree.png`) or a web address (`https://...`). An empty text removes the image.
- PNG and JPG work. In frames, and with a colored matte, see-through parts show an empty canvas. Photos from phones are turned the right way up.
- Press **Shift+Use** to change how an image fits that has other proportions than the frame:
  - **Scale and crop** fills the frame and cuts off the rest evenly. This is the default, except for the slim frame.
  - **Stretch** pulls the image to the size of the frame.
  - **Matte** shows the whole image, a little smaller than the frame, with a colored matte with slanted edges around it.
  - **Transparent matte** is only for the frameless picture. The image has the same size as with a matte, but nothing is around it, for PNG and JPG alike.
- With a colored matte, press **Alt+Use** to enter its color as a hex code, such as `F4EFE4`. The default color in the settings is used for frames that you place from then on. Frames that are already placed keep theirs.

## Theatre Marquee

Choosing an image and its fit works as for frames. Without an image, the sign shows an empty board for letters.

Every third bulb is lit, and the lights move clockwise by one bulb every half second. Press **Ctrl+Use** to change their color with a hex code, such as `3C8CFF`. `000000` turns them off. The sign also lights up its surroundings in that color.

The bulbs are a moving texture that all signs of one color share, and each sign has a single real light, so many signs do not slow the game down much.

## Banners

Choosing an image works as for frames. These things are different:

- Before placing, **N** changes between hanging on a wall and standing on a pole.
- **Shift+Use** goes through **Scale and crop**, **Stretch** and **Whole image**, which keeps the image away from the edges of the cloth.
- **Alt+Use** changes the color of the cloth. It shows around a whole image and through the see-through parts of a PNG, so a PNG with only an emblem looks as if it was sewn on.
- Folds, weave and torn edges are laid over every image. The back shows the image mirrored.

### Templates

The `templates` folder beside the DLL has a template for each banner, with the edge of the cloth, the part that goes over the rod and the area that is safe for text and faces. The PSD files are for Photoshop and other programs that open them, such as GIMP, Krita and Photopea. Put your picture on the layer **YOUR IMAGE**, hide the folds and the guides, and save as PNG or JPG. The PNG files are flat, to put below your picture as a guide.

| Banner | Pixels |
|---|---|
| Custom Banner (`classic`) | 812 x 2048 |
| Straight (`straight`) | 1024 x 2048 |
| Tattered (`tattered`) | 682 x 2048 |
| Horned (`swallowtail`) | 878 x 2048 |

Other sizes work too, as long as the proportions are the same. Hide the layer **Cloth color** and save as PNG to keep the cloth color of the game around your picture.

## Multiplayer

The server and all players need the mod. Images from web addresses are downloaded by every player. For files and network folders, the other players get a copy through the server, at most 1024 pixels on the long side. The copy has no photo details such as the location, and other players see the name of the file but not its folder.

Copies are kept in the `ArtGallery` folder beside the game's saved worlds. Move that folder along when you move a world to another server.

## Scaling

Frames, signs and banners can be resized with [Infinity Hammer](https://thunderstore.io/c/valheim/p/JereKuusela/Infinity_Hammer/). It is optional.

## Settings

`BepInEx/config/kingpun.artgallery.cfg` has the build menu categories, the ratio key, the size and default color of mattes, the largest image size, soft transparency and the space a server uses for shared images.

## License

By KingpunMods. GPL-3.0, with the source code [on GitHub](https://github.com/the-kingpun/ArtGallery).
