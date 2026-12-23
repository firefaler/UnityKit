# Health System

This folder contains the UnityKit Health System module.

## Contents

- `Health.cs` - Core health/damage component

## Component: Health

Beginner-friendly health system with damage, healing, invulnerability, automatic destruction, and Unity Events.

### Features

- Configurable maximum and starting health
- `TakeDamage(float amount)` - Apply damage to the entity
- `Heal(float amount)` - Restore health
- `SetHealth(float value)` - Set health directly (clamped between 0 and max)
- `ResetHealth()` - Restore health to starting value
- `SetInvulnerable(float duration)` - Temporarily prevent damage
- `IsDead` - Read-only property indicating death state
- Optional invulnerability with timer
- Optional automatic destruction when health reaches zero
- Configurable destruction delay
- Health is clamped between 0 and maximum health

### Unity Events

- `OnHealthChanged` - Invoked whenever current health changes (damage or heal). Parameters: (currentHealth, maxHealth)
- `OnDamaged` - Invoked when the object takes damage
- `OnHealed` - Invoked when the object is healed
- `OnDeath` - Invoked when health reaches zero and the object dies

### Generator

A visual generator is available via:

**Tools > UnityKit > Health System Generator**

The generator creates standalone C# scripts that do not depend on `UnityKit.Editor` or `UnityKit.Runtime`.