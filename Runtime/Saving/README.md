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

## Generator

A visual generator is available via:

**Tools > UnityKit > Save System Generator**

The generator creates a Save Manager script that integrates with the UnityKit Runtime Save System.

### How to Use the Generator

1. Open the generator from the menu: **Tools > UnityKit > Save System Generator**
2. Configure the script name, class name, namespace, and output folder
3. Set the default save slot name
4. Choose which methods to generate (Save, Load, Exists, Delete, Reset)
5. Optionally enable "Save on Application Quit"
6. Click **Generate Script**

The generated script is a `MonoBehaviour` component that wraps `SaveSystem` calls with type-safe methods. Attach it to a GameObject in your scene to use it.

### Generated Script Example

```csharp
using UnityEngine;
using UnityKit.Runtime.Saving;

namespace MyGame.Saving
{
    /// <summary>
    /// Generated Save Manager: MySaveManager
    /// Provides easy integration with the UnityKit Runtime Save System.
    /// </summary>
    [AddComponentMenu("UnityKit/Saving/MySaveManager")]
    public class MySaveManager : MonoBehaviour
    {
        #region Save Data
        [System.Serializable]
        public class SaveData
        {
            public int level = 1;
            public int coins = 0;
            public float health = 100f;
            public string playerName = "Player";
        }
        #endregion

        #region Fields
        [Header("Save Settings")]
        [SerializeField] private string _saveSlot = "Slot1";
        [SerializeField] private SaveData _data = new SaveData();
        #endregion

        #region Save
        public bool Save()
        {
            return SaveSystem.Save(_saveSlot, _data);
        }
        #endregion

        #region Load
        public bool Load()
        {
            var loaded = SaveSystem.Load<SaveData>(_saveSlot);
            if (loaded != null)
            {
                _data = loaded;
                return true;
            }
            return false;
        }
        #endregion

        // ... more methods based on configuration
    }
}
```

### Runtime API Methods Used

The generated scripts call the following methods from `UnityKit.Runtime.Saving.SaveSystem`:

| Method | Signature | Description |
|--------|-----------|-------------|
| `SaveSystem.Save<T>` | `public static bool Save<T>(string slotName, T data) where T : class` | Saves data to a save slot |
| `SaveSystem.Load<T>` | `public static T Load<T>(string slotName) where T : class, new()` | Loads data from a save slot |
| `SaveSystem.Exists` | `public static bool Exists(string slotName)` | Checks if a save file exists |
| `SaveSystem.Delete` | `public static bool Delete(string slotName)` | Deletes a save file |

## Limitations

- Only `[System.Serializable]` classes can be saved. GameObjects, Transforms, and other Unity object references cannot be serialized directly.
- `JsonUtility` does not support serializing `Dictionary`, `List` of interfaces, or polymorphic types out of the box.
- Save files are stored as plain text JSON and are not encrypted. Do not store sensitive data (passwords, etc.) without additional encryption.
- The static API means there is no built-in auto-save; developers must call `Save` explicitly at appropriate times.
- The generator creates a `MonoBehaviour` wrapper; it does not generate a standalone static class.
- Generated scripts depend on `UnityKit.Runtime.Saving.SaveSystem` and cannot be used without the UnityKit Runtime assembly.
