# Save & Load System

This folder contains the UnityKit Save & Load System module.

## Contents

- `SaveSystem.cs` - Core save/load manager with static API

## Overview

The Save System provides beginner-friendly JSON-based save/load functionality for Unity games.
It allows developers to save and load custom serializable data classes using named save slots.

Save files are stored under `Application.persistentDataPath/UnityKitSaves/`.

The system is independent of all other UnityKit modules (Movement, Health, Damage, etc.).

## Basic Usage

### 1. Define your save data class

Create a `[System.Serializable]` class with the data you want to save:

```csharp
using UnityKit.Runtime.Saving;

[System.Serializable]
public class PlayerSaveData
{
    public int level;
    public int coins;
    public float health;
    public string playerName;
}
```

### 2. Save data

```csharp
var data = new PlayerSaveData
{
    level = 5,
    coins = 250,
    health = 100f,
    playerName = "Hero"
};

bool success = SaveSystem.Save("Slot1", data);
if (success)
{
    Debug.Log("Game saved successfully.");
}
```

### 3. Load data

```csharp
PlayerSaveData loaded = SaveSystem.Load<PlayerSaveData>("Slot1");
if (loaded != null)
{
    Debug.Log($"Loaded level {loaded.level}, {loaded.coins} coins.");
}
else
{
    Debug.Log("No save found, starting new game.");
}
```

### 4. Check whether a save exists

```csharp
bool exists = SaveSystem.Exists("Slot1");
if (exists)
{
    // Load existing save
}
else
{
    // Start new game
}
```

### 5. Delete a save

```csharp
bool deleted = SaveSystem.Delete("Slot1");
```

## API Reference

### `SaveSystem.Save<T>(string slotName, T data)`

Saves data to the specified save slot.

- **Type parameter `T`**: The type of the data object. Must be a class.
- **Parameter `slotName`**: The name of the save slot (used as filename).
- **Parameter `data`**: The data object to save.
- **Returns**: `true` if the save was successful, `false` otherwise.

### `SaveSystem.Load<T>(string slotName)`

Loads data from the specified save slot.

- **Type parameter `T`**: The type of the data object. Must be a class with a parameterless constructor.
- **Parameter `slotName`**: The name of the save slot.
- **Returns**: The loaded data object, or `null` if the save does not exist or could not be loaded.

### `SaveSystem.Exists(string slotName)`

Checks whether a save file exists for the specified slot.

- **Parameter `slotName`**: The name of the save slot.
- **Returns**: `true` if a save file exists, `false` otherwise.

### `SaveSystem.Delete(string slotName)`

Deletes the save file for the specified slot.

- **Parameter `slotName`**: The name of the save slot.
- **Returns**: `true` if the file was deleted, `false` if it did not exist or deletion failed.

### `SaveSystem.GetSavePath(string slotName)`

Returns the full file path for the specified save slot.

- **Parameter `slotName`**: The name of the save slot.
- **Returns**: The full file path as a string.

### `SaveSystem.SaveFormatVersion`

Returns the current save format version (read-only property).

## Slot Name Validation

Slot names are validated to prevent invalid file paths and path traversal attacks:

- Must not be null, empty, or whitespace
- Must not contain invalid filename characters
- Must not contain path separators (`/` or `\`)
- Must not contain path traversal sequences (`..`)

If validation fails, an error is logged and the operation returns `false` (or `null` for Load).

## Data Safety

- **Save format versioning**: Each save file includes a version number. Loading a save with a mismatched version logs a warning.
- **Data type checking**: Each save file records the type of data it contains. Loading with a mismatched type logs a warning.
- **Missing files**: `Load` returns `null` and logs a warning if the save file does not exist.
- **Invalid/corrupted JSON**: `Load` catches parsing exceptions, logs an error, and returns `null`.
- **Atomic writes**: Saves are written to a temporary file first, then moved to the final location. This protects against incomplete writes if the application crashes during a save operation.
- **Empty files**: `Load` detects empty files and logs an error.

## Limitations

- Only `[System.Serializable]` classes can be saved. GameObjects, Transforms, and other Unity object references cannot be serialized directly.
- `JsonUtility` does not support serializing `Dictionary`, `List` of interfaces, or polymorphic types out of the box.
- Save files are stored as plain text JSON and are not encrypted. Do not store sensitive data (passwords, etc.) without additional encryption.
- The static API means there is no built-in auto-save; developers must call `Save` explicitly at appropriate times.