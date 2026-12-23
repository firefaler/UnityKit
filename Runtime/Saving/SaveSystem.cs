using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace UnityKit.Runtime.Saving
{
    /// <summary>
    /// Beginner-friendly save/load system using JSON serialization.
    ///
    /// Features:
    ///   - Save and load custom serializable data classes
    ///   - Multiple independent save slots
    ///   - Versioned save format for forward compatibility
    ///   - Safe file handling (atomic writes via temp file)
    ///   - Protection against missing, invalid, or corrupted save files
    ///   - Slot name validation to prevent path traversal
    ///   - Meaningful error messages via Debug.Log
    ///
    /// Example usage:
    ///
    ///     [System.Serializable]
    ///     public class PlayerSaveData
    ///     {
    ///         public int level;
    ///         public int coins;
    ///         public float health;
    ///     }
    ///
    ///     // Save
    ///     var data = new PlayerSaveData { level = 5, coins = 250, health = 100f };
    ///     SaveSystem.Save("Slot1", data);
    ///
    ///     // Load
    ///     var loaded = SaveSystem.Load<PlayerSaveData>("Slot1");
    ///
    ///     // Check
    ///     bool exists = SaveSystem.Exists("Slot1");
    ///
    ///     // Delete
    ///     SaveSystem.Delete("Slot1");
    ///
    /// Save files are stored under Application.persistentDataPath/UnityKitSaves/.
    /// The system does not depend on any other UnityKit module.
    /// </summary>
    public static class SaveSystem
    {
        #region Configuration

        private const int SaveVersion = 1;
        private const string SaveFolderName = "UnityKitSaves";
        private const string SaveFileExtension = ".json";

        private static string SaveDirectory
        {
            get { return Path.Combine(Application.persistentDataPath, SaveFolderName); }
        }

        #endregion

        #region Static Constructor

        static SaveSystem()
        {
            try
            {
                Directory.CreateDirectory(SaveDirectory);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Failed to create save directory: {ex.Message}");
            }
        }

        #endregion

        #region Public API

        public static bool Save<T>(string slotName, T data) where T : class
        {
            if (!ValidateSlotName(slotName))
            {
                return false;
            }

            if (data == null)
            {
                Debug.LogError("[SaveSystem] Cannot save null data.");
                return false;
            }

            try
            {
                string jsonData = JsonUtility.ToJson(data, true);

                var envelope = new SaveEnvelope
                {
                    version = SaveVersion,
                    savedAt = DateTime.UtcNow.ToString("o"),
                    dataType = typeof(T).Name,
                    data = jsonData
                };

                string envelopeJson = JsonUtility.ToJson(envelope, true);
                string filePath = GetSavePath(slotName);

                string tempPath = filePath + ".tmp";
                File.WriteAllText(tempPath, envelopeJson, Encoding.UTF8);

                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }
                File.Move(tempPath, filePath);

                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Failed to save '{slotName}': {ex.Message}");
                return false;
            }
        }

        #endregion

        #region Public API

        public static T Load<T>(string slotName) where T : class, new()
        {
            if (!ValidateSlotName(slotName))
            {
                return null;
            }

            string filePath = GetSavePath(slotName);

            if (!File.Exists(filePath))
            {
                Debug.LogWarning($"[SaveSystem] Save file not found: '{slotName}'");
                return null;
            }

            try
            {
                string envelopeJson = File.ReadAllText(filePath, Encoding.UTF8);

                if (string.IsNullOrWhiteSpace(envelopeJson))
                {
                    Debug.LogError($"[SaveSystem] Save file is empty: '{slotName}'");
                    return null;
                }

                var envelope = JsonUtility.FromJson<SaveEnvelope>(envelopeJson);

                if (envelope == null)
                {
                    Debug.LogError($"[SaveSystem] Invalid save file format: '{slotName}'");
                    return null;
                }

                if (envelope.version != SaveVersion)
                {
                    Debug.LogWarning(
                        $"[SaveSystem] Save version mismatch for '{slotName}'. " +
                        $"Expected {SaveVersion}, found {envelope.version}."
                    );
                }

                if (!string.IsNullOrEmpty(envelope.dataType) &&
                    envelope.dataType != typeof(T).Name)
                {
                    Debug.LogWarning(
                        $"[SaveSystem] Data type mismatch for '{slotName}'. " +
                        $"Expected {typeof(T).Name}, found {envelope.dataType}."
                    );
                }

                T result = JsonUtility.FromJson<T>(envelope.data);

                if (result == null)
                {
                    Debug.LogError($"[SaveSystem] Failed to deserialize data for '{slotName}'.");
                    return null;
                }

                return result;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Failed to load '{slotName}': {ex.Message}");
                return null;
            }
        }

        public static bool Exists(string slotName)
        {
            if (!ValidateSlotName(slotName))
            {
                return false;
            }

            return File.Exists(GetSavePath(slotName));
        }

        public static bool Delete(string slotName)
        {
            if (!ValidateSlotName(slotName))
            {
                return false;
            }

            string filePath = GetSavePath(slotName);

            if (!File.Exists(filePath))
            {
                return false;
            }

            try
            {
                File.Delete(filePath);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Failed to delete '{slotName}': {ex.Message}");
                return false;
            }
        }

        public static string GetSavePath(string slotName)
        {
            return Path.Combine(SaveDirectory, slotName + SaveFileExtension);
        }

        public static int SaveFormatVersion
        {
            get { return SaveVersion; }
        }

        #endregion

        #region Private Methods

        private static bool ValidateSlotName(string slotName)
        {
            if (string.IsNullOrWhiteSpace(slotName))
            {
                Debug.LogError("[SaveSystem] Slot name cannot be null, empty, or whitespace.");
                return false;
            }

            if (slotName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                Debug.LogError($"[SaveSystem] Slot name '{slotName}' contains invalid filename characters.");
                return false;
            }

            if (slotName.Contains("/") || slotName.Contains("\\"))
            {
                Debug.LogError($"[SaveSystem] Slot name '{slotName}' cannot contain path separators.");
                return false;
            }

            if (slotName.Contains(".."))
            {
                Debug.LogError($"[SaveSystem] Slot name '{slotName}' cannot contain path traversal sequences.");
                return false;
            }

            return true;
        }

        #endregion
    }

    /// <summary>
    /// Versioned wrapper for save file contents.
    /// This is the format that gets written to disk as JSON.
    /// </summary>
    [Serializable]
    public class SaveEnvelope
    {
        public int version;
        public string savedAt;
        public string dataType;
        public string data;
    } }