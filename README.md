# Room in VR

**Plan a floor in 2D, generate it as a walkable 3D space and furnish it in virtual reality on the Meta Quest 3.**

University team project at Technische Hochschule Nürnberg, built with Unity 6 and C# by a team of three. This repository is a public showcase of our own source code and documentation. The full Unity project stays private because it contains licensed third-party asset packs (furniture and lamp models) that may not be redistributed.

## What it does

1. **Floor-plan editor (2D).** Draw the outer contour, straight and curved walls with exact dimensions, select and delete elements, zoom and pan. Place window and door openings.
2. **Floor generator (3D).** One click turns the plan into a true-to-scale floor with ground, walls, collisions, window frames with glass and a teleport area.
3. **Walk and furnish in VR.** Teleport, turn in 45° steps and use virtual hands. Pick furniture and lamps from a catalogue menu and place them with a ghost preview that shows valid and invalid positions.
4. **Customise.** Paint walls and floors from a surface catalogue, pull outer walls into roof slopes with a knee wall, switch lamps on and off per room.
5. **Save and load.** Store floor plan, furniture, colours and finishes in three save slots.

## My part (Abdullah Kassim)

| Area | Scripts |
| --- | --- |
| Project planning: scope, interview with the client, 25 GitHub issues in four milestones | [docs/planung](docs/planung) |
| Floor-plan editor and its data model | [Scripts/Planning](Scripts/Planning) |
| Furniture catalogue menu and data | [Scripts/Placement/UI](Scripts/Placement/UI), [Scripts/Placement/Data](Scripts/Placement/Data) |
| Save and load system | [Scripts/Saving](Scripts/Saving) |
| Surface catalogue and paint menu | [Scripts/Surfaces](Scripts/Surfaces) |
| Quest scene controls and the final demo | [Scripts/QuestSceneControls.cs](Scripts/QuestSceneControls.cs) |

Thilo Müller built the data model, floor generator, walls and openings, furniture placement and lighting. Dennis Schechtel built the Quest project base, roof slopes and surface painting. All three of us reviewed each other's changes.

## Architecture

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/architecture-dark.svg" />
  <img src="images/architecture-light.svg" alt="Architecture: the player draws a plan in the floor-plan editor, the floor generator builds a walkable floor from it, and the furniture placement, surface painter and room lighting act on that floor. The editor saves and loads three save slots, which respawn furniture." width="900" />
</picture>

Diagram created with [Archify](https://github.com/tt-a1i/archify) from the code in this repository.

## Tech stack

| Area | Technology |
| --- | --- |
| Engine | Unity 6 (6000.6.7f1), Universal Render Pipeline |
| Language | C# |
| XR | OpenXR, XR Interaction Toolkit 3.6, Meta Quest 3 |
| Input | Unity Input System, controllers and virtual hands |
| Planning | GitHub Issues and Milestones |

Package versions are in [manifest.json](manifest.json).

## Repository contents

```
Scripts/      all C# code written by the team (about 60 files, 8,800 lines)
docs/         planning documents and developer guides (German)
manifest.json Unity package list
```

Links in the docs to issues point to the private team repository.

## Credits

Sound effects from Freesound, used under their Creative Commons licences (attribution in the full project). Furniture models from the "Furniture Mega Pack" and lamp models from the "Awesome Lamp Collection" (Unity Asset Store, not included here).

© 2026 Abdullah Kassim, Thilo Müller, Dennis Schechtel. Published for viewing only.
