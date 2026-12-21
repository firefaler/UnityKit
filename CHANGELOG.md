# Changelog

All notable changes to UnityKit will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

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