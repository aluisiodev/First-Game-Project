# A.I. BOX

Prototype of a first-person psychological horror game, made in Unity.

It is 2031. You work from home, in an apartment on the 22nd floor, and in your bedroom there is an old computer with an AI trapped inside it: the "box". Through the night you split your time between remote work on the notebook, conversations with the AI on the old PC's terminal, and taking care of your own head (medicine, cigarettes, sleep). At 6 or 7 in the morning the character passes out from exhaustion and the next day begins. The choices of each night lead to different endings.

> Personal project in progress. It is not a full game yet: it is the prototype of the bedroom, the first cycle of days and the menu.

## What already exists

- **The room:** apartment on the 22nd floor with a kitchen, bathroom, bed, TV, video game console, 3D printer and a desk with the work notebook and the AI's PC.
- **Real screens on the models:** the notebook, the AI's terminal and the TV show interfaces that work inside the 3D world, without switching to a separate screen.
- **Work notebook (aluOS):** team chat, video calls, tickets with small JavaScript code puzzles (interpreted with Jint) and a browser with fictional sites.
- **AI terminal:** conversations with the AI that lives in the old PC, with answers that change with the day and your choices.
- **Time and character state:** in-game clock (0.2 game minutes per real second), tiredness, psychosis and passing out at the end of the night.
- **Diegetic menu:** the game starts looking at the bedroom from the door. The old PC turns on, runs the "BOX/BIOS" boot and shows the menu on its own CRT monitor. New Game takes the camera to the character's eyes.
- **Visuals:** low resolution rendering with a reduced palette, in the style of PS1 games, with lamp and monitor light in the dark bedroom.
- **Sounds generated in code:** clicks, CRT hum, disk and beeps, with no audio files.

## Languages

The code is in English. The main language of the game is English, with Portuguese as an option.

- The game opens in Portuguese when Windows is in Portuguese, and in English otherwise. The language can be changed only on the start screen (**Settings > Language**), and the choice is kept.
- Done so far: the start screen, the PC boot, the credits and the house (objects, thoughts, notices, status line, TV, game console, building and corridors), the story (thoughts, calls, chat and endings) and the AI on the old PC. The notebook (system, apps, sites and tickets) and the pictures (TV news, calendar and posters) still show Portuguese texts in both languages.
- The texts are in Unity's own localization tables, in `Assets/AIBox/Localization` (**Window > Localization > Resource Tables** in Unity). The code asks for a text by its key: `Loc.T("Menu/new_game")`.
- **AI-Box > Localization > Check texts** finds missing translations and details that should exist only in the Portuguese version. **Forget the chosen language** makes the next Play open in the language of Windows again.

## Related repository

- **[lume-playtest](https://github.com/aluisiodev/lume-playtest):** a small web page to chat with Lume, the AI of this game, in English or Portuguese. It tests the language model that will help her understand what the player types. That model is not part of this prototype yet.

## Controls

| Action | Key |
| --- | --- |
| Walk | WASD |
| Look | Mouse |
| Run | Shift |
| Use / interact | E |
| Leave a screen, release the mouse | Esc |
| Change the TV channel | ← → arrows or A / D |
| Pixel effect: next mode, lower / higher resolution | P, [ and ] |
| Menu on the monitor | Arrows, Enter and Esc (or mouse) |
| Change the language (Settings, on the start screen) | ← → arrows, A / D or Enter (or mouse) |
| Notebook terminal | Enter runs, ↑ ↓ arrows go through the history, Tab completes |
| Peep Studio (notebook IDE) | F5 runs (DEV mode only), Tab inserts 2 spaces |

Test shortcuts in the prototype: **F8** skips one hour and **F9** ends the day.

## How to open

1. Install **Unity 6000.7.1f1** from Unity Hub (with the Universal Render Pipeline, already included in the project).
2. Clone the repository and open the folder in Unity Hub.
3. In the Unity menu, run **AI-Box > Build room prototype**. It builds the `Assets/Scenes/Room_Prototype.unity` scene from code.
4. Open that scene and press Play.

The whole room is built by an editor script (`Assets/AIBox/Editor/RoomPrototypeBuilder.cs`). To change the scene, edit the script and build it again instead of editing the scene by hand.

## Structure

```
Assets/AIBox/
  Editor/        room builder, automated tests and view capture
  Scripts/       game: character, room objects, screens and pixel effect
    Game/        game state, day scripts, chat, AI, sites and interface
    Menu/        diegetic menu: camera, light, PC boot and menu on the monitor
    OS/          windows, icons, files and look of the notebook's system
    Localization/ asks for the texts in the current language
    Work/        tickets and code puzzles of the notebook
    Test/        script that plays by itself for the automated tests
  Localization/  text tables in English and Portuguese, and the localization settings
  Resources/     fonts and images loaded at runtime
  Materials/     room materials
  Textures/      room textures, posters, portraits and newspaper
  Shaders/       color palette of the pixel effect and screen occlusion
  Plugins/       Jint and Acornima (JavaScript of the tickets)
Tools/           Python scripts that draw the pixel art posters and portraits
```

## Automated tests

**AI-Box > Automated test** has scripts that play by themselves and reach each ending (A to E), taking screenshots and writing a log to `Captures/test/`. That folder stays out of Git.

## Credits and licenses

- **Concept and direction:** Aluísio.
- **Engine:** Unity 6 (URP).
- **Fonts** (SIL Open Font License): [Pixelify Sans](https://fonts.google.com/specimen/Pixelify+Sans), [Workbench](https://fonts.google.com/specimen/Workbench), [DotGothic16](https://fonts.google.com/specimen/DotGothic16) and [VT323](https://fonts.google.com/specimen/VT323). Workbench was pinned to a single variation and DotGothic16 was reduced to Latin characters.
- **Surface textures:** [Poly Haven](https://polyhaven.com), CC0 (list in `Assets/AIBox/Textures/Surfaces/CREDITS.txt`).
- **Libraries:** [Jint](https://github.com/sebastienros/jint) (BSD 2-Clause) and [Acornima](https://github.com/adams85/acornima) (BSD 3-Clause), listed in `Assets/AIBox/Plugins/LICENSES.txt`.
- Posters and portraits are pixel art generated by the scripts in `Tools/`. The newspaper and the mascot were also drawn for the project. There are no third-party images with reserved rights. Sounds are generated in code.

Made only with free tools.
