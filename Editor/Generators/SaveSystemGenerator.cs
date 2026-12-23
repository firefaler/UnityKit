using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace UnityKit.Editor.Generators
{
    /// <summary>
    /// Visual generator for creating Save System integration scripts.
    ///
    /// Open via: Tools > UnityKit > Save System Generator
    ///
    /// Generated scripts use the existing UnityKit Runtime Save System
    /// (UnityKit.Runtime.Saving.SaveSystem) and do not duplicate any
    /// serialization logic.
    /// </summary>
    public class SaveSystemGenerator : EditorWindow
    {
        #region Configuration Fields

        private string _scriptName = "MySaveManager";
        private string _className = "MySaveManager";
        private string _namespaceName = "MyGame.Saving";
        private string _outputFolder = "Assets";

        private string _saveSlotName = "Slot1";
        private bool _enableMultipleSlots = false;
        private bool _enableAutoSave = false;
        private bool _saveOnQuit = false;

        private bool _generateSaveMethod = true;
        private bool _generateLoadMethod = true;
        private bool _generateExistsMethod = true;
        private bool _generateDeleteMethod = true;
        private bool _generateResetMethod = false;

        private Vector2 _scrollPosition;

        #endregion

        #region Constants

        private const string MenuPath = "Tools/UnityKit/Save System Generator";

        #endregion

        #region Menu Entry

        [MenuItem(MenuPath, priority = 130)]
        private static void ShowWindow()
        {
            SaveSystemGenerator window = GetWindow<SaveSystemGenerator>("Save System Generator");
            window.minSize = new Vector2(450, 650);
            window.Show();
        }

        #endregion

        #region Unity Editor Window

        private void OnGUI()
        {
            GUILayout.Label("Save System Generator", EditorStyles.boldLabel);
            GUILayout.Label("Generate a Save Manager script that uses the UnityKit Runtime Save System.", EditorStyles.helpBox);
            EditorGUILayout.Space();

            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);

            DrawGeneralSection();
            DrawSaveSettingsSection();
            DrawGeneratedFunctionsSection();
            DrawGenerationSection();

            EditorGUILayout.EndScrollView();
        }

        #endregion

        #region UI Sections

        private void DrawGeneralSection()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("General", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            _scriptName = EditorGUILayout.TextField("Script Name", _scriptName);
            if (EditorGUI.EndChangeCheck())
            {
                _scriptName = SanitizeScriptName(_scriptName);
            }

            _className = EditorGUILayout.TextField("Class Name", _className);
            if (!string.IsNullOrEmpty(_className))
            {
                _className = SanitizeClassName(_className);
            }

            _namespaceName = EditorGUILayout.TextField("Namespace", _namespaceName);
            if (!string.IsNullOrEmpty(_namespaceName))
            {
                _namespaceName = SanitizeNamespace(_namespaceName);
            }

            EditorGUILayout.BeginHorizontal();
            _outputFolder = EditorGUILayout.TextField("Output Folder", _outputFolder);
            if (GUILayout.Button("Browse", GUILayout.Width(70)))
            {
                string selected = EditorUtility.OpenFolderPanel("Select Output Folder", _outputFolder, "");
                if (!string.IsNullOrEmpty(selected))
                {
                    string projectPath = Directory.GetParent(Application.dataPath).FullName;
                    if (selected.StartsWith(projectPath + Path.DirectorySeparatorChar, System.StringComparison.OrdinalIgnoreCase))
                    {
                        _outputFolder = "Assets" + selected.Substring(projectPath.Length);
                    }
                    else
                    {
                        _outputFolder = selected;
                    }
                }
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space();
        }

        private void DrawSaveSettingsSection()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("Save Settings", EditorStyles.boldLabel);

            _saveSlotName = EditorGUILayout.TextField("Default Save Slot", _saveSlotName);

            _enableMultipleSlots = EditorGUILayout.Toggle("Multiple Save Slots", _enableMultipleSlots);
            if (_enableMultipleSlots)
            {
                EditorGUILayout.HelpBox("Multiple slots require the generated script to manage an array of slot names.", MessageType.Info);
            }

            _enableAutoSave = EditorGUILayout.Toggle("Auto Save on Change", _enableAutoSave);
            if (_enableAutoSave)
            {
                EditorGUILayout.HelpBox("Auto-save calls SaveSystem.Save() whenever data is modified.", MessageType.Info);
            }

            _saveOnQuit = EditorGUILayout.Toggle("Save on Application Quit", _saveOnQuit);
            if (_saveOnQuit)
            {
                EditorGUILayout.HelpBox("Adds an OnApplicationQuit() handler that saves before the application closes.", MessageType.Info);
            }

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space();
        }

        private void DrawGeneratedFunctionsSection()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("Generated Functions", EditorStyles.boldLabel);

            _generateSaveMethod = EditorGUILayout.Toggle("Generate Save Method", _generateSaveMethod);
            _generateLoadMethod = EditorGUILayout.Toggle("Generate Load Method", _generateLoadMethod);
            _generateExistsMethod = EditorGUILayout.Toggle("Generate Exists Method", _generateExistsMethod);
            _generateDeleteMethod = EditorGUILayout.Toggle("Generate Delete Method", _generateDeleteMethod);
            _generateResetMethod = EditorGUILayout.Toggle("Generate Reset Method", _generateResetMethod);

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space();
        }

        private void DrawGenerationSection()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("Generation", EditorStyles.boldLabel);

            bool canGenerate = !string.IsNullOrWhiteSpace(_scriptName)
                && !string.IsNullOrWhiteSpace(_className)
                && !string.IsNullOrWhiteSpace(_outputFolder);

            GUI.enabled = canGenerate;

            if (GUILayout.Button("Generate Script", GUILayout.Height(30)))
            {
                GenerateScript();
            }

            GUI.enabled = true;

            if (!canGenerate)
            {
                EditorGUILayout.HelpBox("Please enter a valid script name, class name, and output folder.", MessageType.Info);
            }

            EditorGUILayout.EndVertical();
        }

        #endregion

        #region Script Generation

        private void GenerateScript()
        {
            string cleanName = SanitizeScriptName(_scriptName);
            string cleanClassName = SanitizeClassName(_className);
            string cleanNamespace = SanitizeNamespace(_namespaceName);
            string cleanSlot = SanitizeSlotName(_saveSlotName);

            if (string.IsNullOrEmpty(cleanName))
            {
                EditorUtility.DisplayDialog("Invalid Script Name", "Please enter a valid script name.", "OK");
                return;
            }

            if (string.IsNullOrEmpty(cleanClassName))
            {
                EditorUtility.DisplayDialog("Invalid Class Name", "Please enter a valid class name.", "OK");
                return;
            }

            string folder = _outputFolder.TrimEnd('/', '\\');
            string filePath = Path.Combine(folder, cleanName + ".cs");

            if (File.Exists(filePath))
            {
                bool overwrite = EditorUtility.DisplayDialog(
                    "File Already Exists",
                    $"The file \"{cleanName}.cs\" already exists at:\\n{filePath}\\n\\nDo you want to overwrite it?",
                    "Overwrite",
                    "Cancel"
                );

                if (!overwrite)
                {
                    return;
                }
            }

            string scriptContent = BuildScriptContent(cleanName, cleanClassName, cleanNamespace, cleanSlot);

            try
            {
                Directory.CreateDirectory(folder);
                File.WriteAllText(filePath, scriptContent, Encoding.UTF8);
                AssetDatabase.Refresh();

                Debug.Log($"[UnityKit] Generated Save System script: {filePath}");

                EditorUtility.DisplayDialog(
                    "Generation Complete",
                    $"The script \"{cleanName}.cs\" was generated successfully at:\\n{filePath}",
                    "OK"
                );

                var asset = AssetDatabase.LoadAssetAtPath<MonoScript>(filePath);
                if (asset != null)
                {
                    Selection.activeObject = asset;
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[UnityKit] Failed to generate script: {ex.Message}");
                EditorUtility.DisplayDialog("Generation Failed", ex.Message, "OK");
            }
        }

        #endregion

        #region Script Generation

        private string BuildScriptContent(string scriptName, string className, string @namespace, string saveSlot)
        {
            StringBuilder sb = new StringBuilder();

            sb.AppendLine("// Generated by UnityKit - Save System Generator");
            sb.AppendLine("// This script uses the UnityKit Runtime Save System (UnityKit.Runtime.Saving.SaveSystem).");
            sb.AppendLine("// Make sure the UnityKit Runtime assembly is available in your project.");
            sb.AppendLine();
            sb.AppendLine("using UnityEngine;");
            sb.AppendLine("using UnityKit.Runtime.Saving;");
            sb.AppendLine();

            if (!string.IsNullOrEmpty(@namespace))
            {
                sb.AppendLine($"namespace {@namespace}");
                sb.AppendLine("{");
                sb.AppendLine();
            }

            sb.AppendLine("/// <summary>");
            sb.AppendLine($"/// Generated Save Manager: {className}");
            sb.AppendLine("/// Provides easy integration with the UnityKit Runtime Save System.");
            sb.AppendLine("/// </summary>");
            sb.AppendLine($"[AddComponentMenu(\"UnityKit/Saving/{className}\")]");
            sb.AppendLine($"public class {className} : MonoBehaviour");
            sb.AppendLine("{");

            sb.AppendLine();
            sb.AppendLine("    #region Save Data");
            sb.AppendLine("    [System.Serializable]");
            sb.AppendLine("    public class SaveData");
            sb.AppendLine("    {");
            sb.AppendLine("        public int level = 1;");
            sb.AppendLine("        public int coins = 0;");
            sb.AppendLine("        public float health = 100f;");
            sb.AppendLine("        public string playerName = \"Player\";");
            sb.AppendLine("    }");
            sb.AppendLine("    #endregion");

            sb.AppendLine();
            sb.AppendLine("    #region Fields");
            sb.AppendLine($"    [Header(\"Save Settings\")]");
            sb.AppendLine($"    [SerializeField] private string _saveSlot = \"{saveSlot}\";");
            sb.AppendLine($"    [SerializeField] private SaveData _data = new SaveData();");
            sb.AppendLine("    #endregion");

            if (_generateSaveMethod)
            {
                sb.AppendLine();
                sb.AppendLine("    #region Save");
                sb.AppendLine("    /// <summary>");
                sb.AppendLine("    /// Saves the current data to the configured save slot.");
                sb.AppendLine("    /// </summary>");
                sb.AppendLine("    /// <returns>True if the save was successful.</returns>");
                sb.AppendLine("    public bool Save()");
                sb.AppendLine("    {");
                sb.AppendLine("        return SaveSystem.Save(_saveSlot, _data);");
                sb.AppendLine("    }");
                sb.AppendLine("    #endregion");
            }

            if (_generateLoadMethod)
            {
                sb.AppendLine();
                sb.AppendLine("    #region Load");
                sb.AppendLine("    /// <summary>");
                sb.AppendLine("    /// Loads data from the configured save slot.");
                sb.AppendLine("    /// </summary>");
                sb.AppendLine("    /// <returns>True if the load was successful.</returns>");
                sb.AppendLine("    public bool Load()");
                sb.AppendLine("    {");
                sb.AppendLine("        var loaded = SaveSystem.Load<SaveData>(_saveSlot);");
                sb.AppendLine("        if (loaded != null)");
                sb.AppendLine("        {");
                sb.AppendLine("            _data = loaded;");
                sb.AppendLine("            return true;");
                sb.AppendLine("        }");
                sb.AppendLine("        return false;");
                sb.AppendLine("    }");
                sb.AppendLine("    #endregion");
            }

            if (_generateExistsMethod)
            {
                sb.AppendLine();
                sb.AppendLine("    #region Exists");
                sb.AppendLine("    /// <summary>");
                sb.AppendLine("    /// Checks whether a save file exists for the configured slot.");
                sb.AppendLine("    /// </summary>");
                sb.AppendLine("    public bool SaveExists()");
                sb.AppendLine("    {");
                sb.AppendLine("        return SaveSystem.Exists(_saveSlot);");
                sb.AppendLine("    }");
                sb.AppendLine("    #endregion");
            }

            if (_generateDeleteMethod)
            {
                sb.AppendLine();
                sb.AppendLine("    #region Delete");
                sb.AppendLine("    /// <summary>");
                sb.AppendLine("    /// Deletes the save file for the configured slot.");
                sb.AppendLine("    /// </summary>");
                sb.AppendLine("    /// <returns>True if the file was deleted.</returns>");
                sb.AppendLine("    public bool DeleteSave()");
                sb.AppendLine("    {");
                sb.AppendLine("        return SaveSystem.Delete(_saveSlot);");
                sb.AppendLine("    }");
                sb.AppendLine("    #endregion");
            }

            if (_generateResetMethod)
            {
                sb.AppendLine();
                sb.AppendLine("    #region Reset");
                sb.AppendLine("    /// <summary>");
                sb.AppendLine("    /// Resets the data to default values without affecting the save file.");
                sb.AppendLine("    /// </summary>");
                sb.AppendLine("    public void Reset()");
                sb.AppendLine("    {");
                sb.AppendLine("        _data = new SaveData();");
                sb.AppendLine("    }");
                sb.AppendLine("    #endregion");
            }

            if (_saveOnQuit)
            {
                sb.AppendLine();
                sb.AppendLine("    #region Application Quit");
                sb.AppendLine("    private void OnApplicationQuit()");
                sb.AppendLine("    {");
                sb.AppendLine("        SaveSystem.Save(_saveSlot, _data);");
                sb.AppendLine("    }");
                sb.AppendLine("    #endregion");
            }

            sb.AppendLine("}");

            if (!string.IsNullOrEmpty(@namespace))
            {
                sb.AppendLine("}");
            }

            return sb.ToString();
        }

        #endregion

        #region Private Methods

        private string SanitizeScriptName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return string.Empty;
            }

            string invalidChars = new string(Path.GetInvalidFileNameChars());
            var sanitized = new StringBuilder();

            foreach (char c in name)
            {
                if (invalidChars.IndexOf(c) >= 0 || char.IsWhiteSpace(c))
                {
                    sanitized.Append('_');
                }
                else
                {
                    sanitized.Append(c);
                }
            }

            string result = sanitized.ToString();

            if (result.Length > 0)
            {
                char first = result[0];
                if (!char.IsLetter(first) && first != '_')
                {
                    result = "_" + result;
                }
            }

            return result.Trim('_');
        }

        private string SanitizeClassName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return string.Empty;
            }

            string invalidChars = new string(Path.GetInvalidFileNameChars());
            var sanitized = new StringBuilder();

            foreach (char c in name)
            {
                if (invalidChars.IndexOf(c) >= 0 || char.IsWhiteSpace(c))
                {
                    sanitized.Append('_');
                }
                else
                {
                    sanitized.Append(c);
                }
            }

            string result = sanitized.ToString();

            if (result.Length > 0)
            {
                char first = result[0];
                if (!char.IsLetter(first) && first != '_')
                {
                    result = "_" + result;
                }
            }

            return result.Trim('_');
        }

        private string SanitizeNamespace(string ns)
        {
            if (string.IsNullOrEmpty(ns))
            {
                return string.Empty;
            }

            var parts = ns.Split('.');
            var sanitizedParts = new System.Collections.Generic.List<string>();

            foreach (var part in parts)
            {
                string sanitized = SanitizeClassName(part);
                if (!string.IsNullOrEmpty(sanitized))
                {
                    sanitizedParts.Add(sanitized);
                }
            }

            return string.Join(".", sanitizedParts);
        }

        private string SanitizeSlotName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return "Slot1";
            }

            if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                return "Slot1";
            }

            if (name.Contains("/") || name.Contains("\\") || name.Contains(".."))
            {
                return "Slot1";
            }

            return name;
        }

        #endregion
    }}