# 🥽 CSE 566 — Virtual Reality  
## Assignment 2: VR Bird Feeding Experience  
**Stony Brook University | Spring 2026**

---

<div align="center">

![Unity](https://img.shields.io/badge/Unity-2022.3%2B-black?logo=unity&logoColor=white)
![Platform](https://img.shields.io/badge/Platform-Meta%20Quest-blue?logo=meta&logoColor=white)
![Language](https://img.shields.io/badge/Language-C%23-239120?logo=csharp&logoColor=white)
![XR SDK](https://img.shields.io/badge/SDK-Oculus%20Integration-black?logo=oculus&logoColor=white)
![License](https://img.shields.io/badge/License-Academic%20Use-orange)

</div>

---

## Overview

An immersive **Virtual Reality experience** built for the Meta Quest headset in which the player explores a richly detailed outdoor environment, collects fruits from trees and orchards, and feeds them to colour-coded birds perched throughout the world. The project was developed as Assignment 2 for **CSE 566 – Virtual Reality** at Stony Brook University.

---

## Demo Video

> Full walkthrough of the VR Bird Feeding Experience — fruit collection, feeding zones, day/night cycle, balloon ride, and extra credit features running live on Meta Quest.

<div align="center">

[![VR Bird Feeding Experience — CSE 566 Demo | Meta Quest | Unity](https://img.youtube.com/vi/nL0MW38zyr0/maxresdefault.jpg)](https://youtu.be/nL0MW38zyr0)

*Click the thumbnail above to watch the full demo on YouTube*

</div>

---

## Features

### Core Gameplay
| Feature | Description |
|---|---|
| **Fruit Collection** | Pick up 5 fruit types (Apple, Pear, Fig, Grape, Strawberry) scattered across the world |
| **Bird Feeding** | Deliver each fruit to its matching colour-coded bird species using feeding zones |
| **Gaze-Based Interaction** | Look at objects to interact — no controller required for selection |
| **Inventory System** | Real-time tracking of collected and fed fruits via the Game Manager singleton |

### Environment & World
| Feature | Description |
|---|---|
| **Terrain** | Custom sculpted Unity terrain with layered grass, rock, soil, and sand textures |
| **Day/Night Cycle** | Dynamic sun/moon lighting that transitions smoothly over time |
| **Hot Air Balloon** | Rideable balloon with collision and map-based navigation system |
| **Minimap** | Overhead minimap showing player position and key world landmarks |

### Extra Credit Features
| Feature | Description |
|---|---|
| **Bird Flight System** | Birds patrol waypoints with smooth animated flight paths |
| **Balloon Map System** | Elevated view + minimap that activates when riding the balloon |
| **Camera View Toggle** | Switch between first-person and third-person perspectives in VR |
| **Checklist UI** | In-world HUD checklist tracking assignment objectives in real time |
| **Virtual Basket** | Physical basket for holding collected fruits before delivery |

---

## Scripts

All custom gameplay logic lives in `Assets/Scripts/`:

| Script | Purpose |
|---|---|
| `GameManager.cs` | Singleton managing global fruit inventory, events, and win conditions |
| `BirdFeeding.cs` | Handles feeding interaction logic at bird feeding zones |
| `BirdFlight.cs` | Waypoint-based bird patrol and animated flight controller |
| `BalloonCollision.cs` | Physics and collision response for the hot air balloon |
| `BalloonMapSystem.cs` | Activates minimap view when player enters the balloon |
| `CameraViewToggle.cs` | Toggles between first-person and third-person VR camera modes |
| `ChecklistUI.cs` | Renders and updates the in-world assignment checklist HUD |
| `DayNightCycle.cs` | Controls directional light rotation to simulate day/night transitions |
| `FeedingZone.cs` | Trigger zone that accepts specific fruit types for bird feeding |
| `Fruit.cs` | Base component attached to all grabbable fruit objects |
| `FruitSelector.cs` | Manages which fruit type is currently held/selected by the player |
| `GazeSystem.cs` | Raycasts from the headset to detect gaze-targeted interactables |
| `MinimapSystem.cs` | Drives the overhead minimap camera and player marker |
| `PlayerController.cs` | VR locomotion, movement, and XR rig management |
| `VirtualBasket.cs` | Basket container logic for holding multiple fruit items |

---

## Project Structure

```
Assignment_2_PM/
├── Assets/
│   ├── Scripts/          ← All custom C# gameplay scripts
│   ├── Scenes/           ← SampleScene.unity (main scene)
│   ├── Oculus/           ← Oculus Integration SDK
│   ├── XR/               ← Unity XR packages
│   ├── TerrainSampleAssets/  ← Terrain textures and heightmaps
│   └── ...               ← Materials, prefabs, third-party assets
├── Packages/             ← Unity package manifest
├── ProjectSettings/      ← Unity project configuration
├── Project requirements and descriptions   ← Assignment brief (PDF)
└── VR_Assignment_2_Report (1).pdf          ← Full project report
```

---

## Fruit & Bird Colour Mapping

| Fruit | Colour | Bird Zone |
|---|---|---|
| 🍎 Apple | Red | Red feeding zone |
| 🍐 Pear | Yellow | Yellow feeding zone |
| 🫐 Fig | Pink | Pink feeding zone |
| 🍇 Grape | Green | Green feeding zone |
| 🍓 Strawberry | Blue | Blue feeding zone |

**Required quantities:** Apple ×3, Pear ×2, Fig ×2, Grape ×3, Strawberry ×2

---

## APK Build

A pre-built APK for direct sideloading onto Meta Quest is included in the repository (tracked via Git LFS):

```
Prit_Mhala_VR_finaldemo_assignment_finalPM.apk
```

**To install:**
1. Enable Developer Mode on your Meta Quest headset
2. Connect via USB and use SideQuest or `adb install` to sideload the APK

---

## Requirements & Setup (Unity Editor)

1. **Unity 2022.3 LTS** or later
2. **Oculus Integration SDK** (already included in `Assets/Oculus/`)
3. **XR Plugin Management** — configured for Android/Oculus
4. **Android Build Support** module installed in Unity Hub
5. Open the project in Unity, load `Assets/Scenes/SampleScene.unity`, and build to Android

---

## Documentation

- [`VR_Assignment_2_Report (1).pdf`](./VR_Assignment_2_Report%20(1).pdf) — Full written report covering design decisions, implementation details, and extra credit
- [`Project requirements and descriptions`](./Project%20requirements%20and%20descriptions) — Original assignment specification PDF

---

## Author

**Prit Mhala**  
MS Computer Science — Stony Brook University  
Course: CSE 566 – Virtual Reality | Spring 2026

---

*Built with Unity, Oculus Integration SDK, and lots of virtual fruit.*
