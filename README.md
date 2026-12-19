# The_Sunken_Curse
Some secrets were never meant to be discovered. Dive into the forgotten depths of the ocean, uncover ancient mysteries, and face the deadly curse lurking in the darkness. Dare to explore, fight to survive, and escape before the ocean claims you forever...
# 🌊 THE SUNKEN CURSE

### Recover the Treasure. Escape the Deep.


**The Sunken Curse** is a single-player, first-person 3D underwater pirate adventure and survival game developed using **Unity 6 and C#**. Dive into the depths of a forgotten ocean, explore a mysterious sunken pirate ship, uncover hidden secrets, and recover a legendary treasure guarded by an ancient supernatural creature.

With limited oxygen, dangerous encounters, mysterious obstacles, and a relentless Guardian, every decision determines whether you escape with the treasure or become another lost soul beneath the waves.

**Dare to dive. Fight to survive. Escape the curse.**


## 🎮 Game Overview

The adventure begins with a helicopter journey over a remote ocean location. After jumping and deploying a parachute, the player plunges into the ocean and begins an underwater expedition.

The mission is to explore a forgotten pirate shipwreck, collect essential supplies, discover hidden clues, overcome obstacles, and retrieve the legendary treasure.

But the treasure is not unguarded. An ancient underwater Guardian protects the shipwreck, making survival a challenge.

### Main Objectives
- Explore the mysterious underwater world.
- Investigate the sunken pirate ship.
- Manage oxygen and health to survive.
- Collect essential oxygen supplies.
- Discover clues and unlock restricted areas.
- Avoid or outsmart the Guardian.
- Recover the legendary treasure.
- Return to the escape point safely.


## ✨ Key Features

- **Cinematic Introduction:** Helicopter sequence, parachute descent, and underwater entry.
- **3D Underwater Exploration:** First-person swimming with vertical movement.
- **Oxygen & Health System:** Manage survival resources during exploration.
- **Guardian AI:** Finite State Machine (FSM)-based enemy behaviour.
- **Treasure Hunting:** Explore the shipwreck and discover hidden treasures.
- **Survival Challenges:** Navigate dangerous underwater areas while managing resources.
- **Immersive Environment:** Underwater atmosphere with visual and environmental effects.

## 👾 Guardian AI – Finite State Machine

The Guardian is an ancient supernatural creature protecting the legendary treasure.

Its behaviour is controlled through a Finite State Machine (FSM), allowing it to transition between different states based on the player's actions and surroundings.

| State | Behaviour |
|---|---|
| Patrol | Moves around designated patrol points. |
| Investigate | Investigates the player's last known position. |
| Chase | Pursues the player when detected. |
| Attack | Attacks when the player enters its range. |
| Search | Searches after losing sight of the player. |
| Return | Returns to its patrol route. |

This system creates a challenging survival experience where players must use awareness and strategy to avoid the Guardian.

## 🫧 Survival Mechanics

**Oxygen System**
- Oxygen decreases during underwater exploration.
- Oxygen supplies restore available oxygen.
- Low oxygen triggers warnings.
- At zero oxygen, player health begins to decrease.

**Health System**
- Player health starts at 100%.
- Health decreases due to enemy attacks and oxygen depletion.
- Reaching zero health results in defeat.

## 🗺️ Game Environment

The underwater world features interconnected exploration areas:

1. Ocean Entry Zone
2. Wreck Exterior
3. Flooded Main Corridor
4. Crew Quarters
5. Captain's Cabin
6. Treasure Chamber
7. Escape Route

## 🕹️ Game Controls

| Key | Action |
|---|---|
| W / A / S / D | Move / Swim |
| Mouse | Look Around |
| Space | Swim Up |
| Left Ctrl / C | Swim Down |
| Shift | Swim Faster |
| E | Interact / Collect |
| Esc | Pause Menu |
| Enter | Confirm / Restart |

## 🛠️ Technologies Used

| Technology | Purpose |
|---|---|
| Unity 6 (6000.3.27f1) LTS | Game Engine |
| C# | Programming Language |
| Unity Editor | Game Development |
| Finite State Machine | Guardian AI |
| Windows | Target Platform |

## 📂 Project Structure

```text
TheSunkenCurse/
│
├── Assets/
├── Packages/
├── ProjectSettings/
├── .gitignore
└── README.md
```

## 💻 Installation & Setup

### Requirements
- Windows PC
- Unity Hub
- Unity 6 (6000.3.27f1) LTS

### Run the Project in Unity

1. Clone this repository:

   ```bash
   git clone https://github.com/your-username/The-Sunken-Curse.git
   ```

2. Open Unity Hub.
3. Select Add Project from Disk.
4. Choose the cloned project folder.
5. Open it using Unity 6 (6000.3.27f1).
6. Open the main game scene.
7. Press Play to start your adventure.

### Windows Build

A standalone Windows build can be generated through Unity's Build Profiles.

A downloadable Windows release can be added to the GitHub Releases section once the executable and its supporting files have been packaged.

## 📸 Game Screenshots

Gameplay screenshots and previews will be added here.

Suggested screenshots:
- Main Menu
- Helicopter Introduction
- Underwater Exploration
- Guardian Encounter
- Treasure Chamber
- Victory Screen

## 🚀 Future Improvements

- Enhanced underwater animations and visual effects.
- Improved Guardian AI behaviour.
- Additional environmental storytelling.
- More immersive sound design.
- Additional interactive objects and collectibles.
- Gameplay and performance optimization.

## 👥 Development Team

Developed collaboratively by:

| Team Member |
|---|
| Lavish Kumar |
| Gracy |
| Krishiv Sharma |

## 📌 Project Information

| Category | Details |
|---|---|
| Project Name | The Sunken Curse |
| Genre | Underwater Adventure / Survival |
| Game Type | Single-Player |
| Perspective | First-Person 3D |
| Game Engine | Unity 6 |
| Programming Language | C# |
| AI Technique | Finite State Machine |
| Platform | Windows |
| Development Status | Playable Prototype |
| Team Size | 3 Members |

---

### Enter the Depths. Uncover the Forgotten. Escape the Curse.

