# UnityKit

UnityKit is a Unity Package Manager package containing reusable game development tools and systems.

## Installation

Add this repository as a Git package in Unity Package Manager, or copy it into your project's `Packages` directory.

## Package layout

- `Runtime/` contains runtime assemblies and systems, grouped by feature.
- `Editor/` contains editor-only assemblies and tools.
- `Examples/` contains package examples.
- `Documentation/` contains package documentation.

## Modules

### Movement 2D
Beginner-friendly 2D character movement controller with horizontal movement, jumping, double jump, sprinting, dashing, ground detection, sprite flipping, and Animator integration.

- Component: `Runtime/Movement/Movement2D.cs`
- Generator: `Tools > UnityKit > 2D Movement Generator`

### Health System
Beginner-friendly health system with damage, healing, invulnerability, automatic destruction, and Unity Events.

- Component: `Runtime/Health/Health.cs`
- Generator: `Tools > UnityKit > Health System Generator`

### Damage System
Beginner-friendly damage dealer with configurable damage amount and type, collision/trigger support, damage over time, cooldowns, and tag/layer filtering.

- Component: `Runtime/Damage/DamageDealer.cs`
- Damage Types: `Runtime/Damage/DamageType.cs`
- Generator: `Tools > UnityKit > Damage System Generator`
