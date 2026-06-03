# AxiomForge

[!["Buy Me A Coffee"](https://img.shields.io/badge/Buy%20Me%20a%20Coffee-ffdd00?style=for-the-badge&logo=buy-me-a-coffee&logoColor=black)](https://buymeacoffee.com/yourusername)

**A lightweight, Lua-scriptable 3D game engine built with Raylib.**

## Features

-  **3D Rendering** - Powered by Raylib
-  **AABB Physics** - Custom collision system with gravity, jumping, and sliding
-  **Lua Scripting** - Full game logic control via NLua
-  **Screen GUI System** - Anchored UI elements (frames, text, health bars)
-  **Modular Parts** - Spawn and manipulate boxes, spheres, and custom shapes
-  **Third-Person Camera** - Orbital controls with right-click + drag
-  **Player API** - Full player property access from Lua

## Dependencies

- Raylib_cs 8.0.0+
- NLua 1.7.9+

## Quick Start

```bash
git clone https://github.com/yourusername/AxiomForge.git
cd AxiomForge
dotnet add package Raylib-cs --version 8.0.0
dotnet add package NLua --version 1.7.3
dotnet restore
dotnet run
```

## Lua files go in the Scripts/ folder in the executable location

```lua
function OnStart()
    print("Game started!")
end

function OnUpdate()
    -- Your game logic here
end
```
