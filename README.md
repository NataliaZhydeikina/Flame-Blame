# Flame & Blame

**Flame & Blame** is a short 3D game about fire safety and animal rescue. As a first responder, put out a living room fire, rescue a cat and a kitten from a window, and remove a cigarette-related hazard in the yard.

## Gameplay video

<p align="center">
  <a href="https://www.youtube.com/watch?v=YWp45v3xTBM">
    <picture>
      <source type="image/webp" srcset="Assets/video-preview.webp">
      <img src="Assets/video-preview.webp" width="800" alt="Flame &amp; Blame gameplay: extinguish a fire and rescue two cats">
    </picture>
  </a>
</p>

## About the game

Explore the environment from a first-person perspective, aim a stream of water, and complete rescue objectives. On-screen prompts show the current objective. Complete the mission by extinguishing the sofa fire, bringing both cats to the carrier, and putting out the cigarette butt.

## Controls

| Action | Control |
| --- | --- |
| Move | `W`, `A`, `S`, `D` |
| Look around | Mouse |
| Spray water | Hold left mouse button |
| Interact, pick up, or place an item | `E` |
| Climb the ladder | `W` |
| Descend the ladder | `S` |
| Restart the mission | `R` |
| Release the cursor | `Esc` |

## How to play

1. Select **Start Mission** from the main menu. Select **Controls** to review the controls.
2. Aim the water at the sofa and extinguish the fire.
3. Find the ladder near the entrance, pick it up with `E`, and place it beneath the window with the cats.
4. Climb the ladder, pick up a cat with `E`, descend, and carry it to the teal pet carrier. Repeat for the kitten.
5. In the yard, spray the cigarette in the character's hand, then spray the cigarette butt on the ground until its ember goes out.

## Running the project in Unity

1. Open the `Flame&Blame` project in **Unity 6.0 (6000.6.11f1)** or a compatible Unity 6 version.
2. Wait for assets to import and packages to resolve in the Package Manager.
3. In the Project window, open `Assets/Scenes/MainMenu.unity`.
4. Press **Play**. You can also open `Assets/Scenes/RescueMission.unity` to start directly in the mission.

## Project structure

- `Assets/Scenes/` — main menu and rescue mission scenes.
- `Assets/Rescue/Scripts/` — mission, hose, and rescue objective logic.
- `Assets/Rescue/Menu/` — main menu logic.
- `Assets/Rescue/Models/` — environment models and assets.
- `Assets/Rescue/Audio/` and `Assets/Rescue/Resources/Audio/` — audio assets.
- `Packages/manifest.json` — Unity package dependencies.

## Technologies

- Unity 6.0 (`6000.6.11f1`)
- C#
- Universal Render Pipeline (URP)
- Unity Input System

## Asset licenses

Check the license files distributed with third-party models and audio assets. The Quiet Library audio license is at `Assets/Rescue/Resources/Audio/LICENSE - Quiet Library.txt`.
