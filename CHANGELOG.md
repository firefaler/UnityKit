# Changelog

All notable changes to UnityKit will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.3.1] - 2026-12-23

### Added

- `SaveSystemGenerator` Editor window under `Tools > UnityKit > Save System Generator`
- Generated Save Manager scripts that wrap `UnityKit.Runtime.Saving.SaveSystem`
- Configurable generated methods: Save, Load, Exists, Delete, Reset
- Optional "Save on Application Quit" handler in generated scripts

## [1.3.0] - 2026-12-23

### Added

- `SaveSystem` runtime component under `Runtime/Saving/SaveSystem.cs`
- JSON-based save/load with multiple independent save slots
- Versioned save format (`SaveEnvelope`) with data type tracking
- Safe file handling via atomic writes (temp file + move)
- Slot name validation to prevent path traversal
- Protection against missing, invalid, or corrupted save files
- `SaveSystem.Save<T>`, `SaveSystem.Load<T>`, `SaveSystem.Exists`, `SaveSystem.Delete`
- `Runtime/Saving/README.md` with usage guide and API reference

## [1.2.1] - 2026-12-21

### Fixed

- `DamageGenerator.cs`: Added missing `MenuPath` constant so the "Damage System Generator" menu item appears under `Tools > UnityKit >`
- `HealthGenerator.cs`: `TakeDamage` method is now correctly generated when "Generate Damage Method" is enabled
- `DamageGenerator.cs`: Generated damage dealer scripts are now genuinely standalone — they define a local `IHealth` interface instead of referencing `UnityKit.Runtime.Health.Health`
- `Runtime/Health/README.md`: Updated to document the implemented Health component instead of stating the directory is empty

## [1.2.0] - 2026-12-21

### Added
- `DamageDealer` runtime component with configurable damage amount/type, 2D/3D collision & trigger support, damage over time, cooldowns, tag/layer filtering, and Unity Events
- `DamageType` enum with Physical, Fire, Ice, Poison, Electric, Explosion, and Custom damage types
- `DamageGenerator` Editor window under `Tools > UnityKit > Damage System Generator`
- Standalone C# script generation for damage dealer that does not depend on UnityKit.Editor or UnityKit.Runtime

## [1.1.0] - 2026-12-21

### Added
- `Health` runtime component with configurable max/starting health, damage, healing, invulnerability, auto-destruction, and Unity Events
- `HealthGenerator` Editor window under `Tools > UnityKit > Health System Generator`
- Standalone C# script generation for health system that does not depend on UnityKit.Editor or UnityKit.Runtime

## [1.0.0] - 2026-12-21

### Added
- Initial project skeleton
- `UnityKit.Runtime` assembly definition
- `UnityKit.Editor` assembly definition
- `Movement2D` runtime component with horizontal movement, jumping, double jump, sprinting, dashing, ground detection, sprite flipping, and Animator integration
- `Movement2DGenerator` Editor window under `Tools > UnityKit > 2D Movement Generator`
- Standalone C# script generation that does not depend on UnityKit.Editor or UnityKit.Runtime

### Fixed
- Malformed `UnityKit.Editor.asmdef` (contained two concatenated JSON objects)

### Changed
- Improved `package.json` with UPM metadata (keywords, samples, repository, license, author)