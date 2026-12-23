using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityKit.Runtime.Damage;

namespace UnityKit.Editor.Generators
{
    /// <summary>
    /// Visual generator for creating standalone damage dealer scripts.
    ///
    /// Open via: Tools > UnityKit > Damage System Generator
    ///
    /// Generated scripts are completely independent of UnityKit.Editor and
    /// UnityKit.Runtime and can be used in any Unity project.
    /// </summary>
    public class DamageGenerator : EditorWindow
    {
        #region Configuration Fields

        private float _damageAmount = 10f;
        private int _damageTypeIndex = 0;
        private bool _enableDamage = true;
        private bool _enableDamageOverTime = false;
        private float _damageInterval = 1f;
        private float _cooldown = 0f;
        private bool _allowSelfDamage = false;
        private bool _damageMultipleTargets = true;

        private bool _use2D = true;
        private bool _useCollision = true;
        private bool _useTrigger = false;

        private string[] _allowedTags = System.Array.Empty<string>();
        private LayerMask _allowedLayers = Physics.AllLayers;

        private string _scriptName = "MyDamageDealer";
        private string _outputFolder = "Assets";
        private Vector2 _scrollPosition;

        #endregion

        #region Constants

        private const string MenuPath = "Tools/UnityKit/Damage System Generator";

        #endregion
        #region Menu Entry

        [MenuItem(MenuPath, priority = 120)]
        private static void ShowWindow()
        {
            DamageGenerator window = GetWindow<DamageGenerator>("Damage System Generator");
            window.minSize = new Vector2(450, 650);
            window.Show();
        }

        #endregion

        #region Unity Editor Window

        private void OnGUI()
        {
            GUILayout.Label("Damage System Generator", EditorStyles.boldLabel);
            GUILayout.Label("Configure damage features and generate a standalone C# script.", EditorStyles.helpBox);
            EditorGUILayout.Space();

            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);

            DrawDamageSection();
            DrawCollisionSection();
            DrawFilteringSection();
            DrawGenerationSection();

            EditorGUILayout.EndScrollView();
        }

        #endregion

        #region UI Sections

        private void DrawDamageSection()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("Damage Settings", EditorStyles.boldLabel);

            _damageAmount = EditorGUILayout.FloatField("Damage Amount", _damageAmount);
            if (_damageAmount < 0f)
            {
                _damageAmount = 0f;
            }

            string[] damageTypes = System.Enum.GetNames(typeof(DamageType));
            _damageTypeIndex = EditorGUILayout.Popup("Damage Type", _damageTypeIndex, damageTypes);

            _enableDamage = EditorGUILayout.Toggle("Enable Damage", _enableDamage);
            _enableDamageOverTime = EditorGUILayout.Toggle("Enable Damage Over Time", _enableDamageOverTime);
            if (_enableDamageOverTime)
            {
                _damageInterval = EditorGUILayout.FloatField("Damage Interval (s)", _damageInterval);
                if (_damageInterval < 0.1f)
                {
                    _damageInterval = 0.1f;
                }
            }

            _cooldown = EditorGUILayout.FloatField("Cooldown (s)", _cooldown);
            if (_cooldown < 0f)
            {
                _cooldown = 0f;
            }

            _allowSelfDamage = EditorGUILayout.Toggle("Allow Self Damage", _allowSelfDamage);
            _damageMultipleTargets = EditorGUILayout.Toggle("Damage Multiple Targets", _damageMultipleTargets);

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space();
        }

        private void DrawCollisionSection()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("Collision Settings", EditorStyles.boldLabel);

            _use2D = EditorGUILayout.Toggle("Use 2D Physics", _use2D);
            _useCollision = EditorGUILayout.Toggle("Use Collision", _useCollision);
            _useTrigger = EditorGUILayout.Toggle("Use Trigger", _useTrigger);

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space();
        }

        private void DrawFilteringSection()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("Filtering", EditorStyles.boldLabel);

            EditorGUILayout.LabelField("Allowed Tags (comma-separated, leave empty for any):");
            string tagsInput = EditorGUILayout.TextField(string.Join(", ", _allowedTags));
            if (!string.IsNullOrWhiteSpace(tagsInput))
            {
                string[] tags = tagsInput.Split(',');
                var cleaned = new System.Collections.Generic.List<string>();
                foreach (string t in tags)
                {
                    string trimmed = t.Trim();
                    if (!string.IsNullOrEmpty(trimmed) && !cleaned.Contains(trimmed))
                    {
                        cleaned.Add(trimmed);
                    }
                }
                _allowedTags = cleaned.ToArray();
            }
            else
            {
                _allowedTags = System.Array.Empty<string>();
            }

            _allowedLayers = EditorGUILayout.LayerField("Allowed Layers", _allowedLayers);

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space();
        }

        private void DrawGenerationSection()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("Generation", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            _scriptName = EditorGUILayout.TextField("Script Name", _scriptName);
            if (EditorGUI.EndChangeCheck())
            {
                _scriptName = SanitizeScriptName(_scriptName);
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

            EditorGUILayout.Space();

            bool canGenerate = !string.IsNullOrWhiteSpace(_scriptName) && !string.IsNullOrWhiteSpace(_outputFolder);
            GUI.enabled = canGenerate;

            if (GUILayout.Button("Generate Script", GUILayout.Height(30)))
            {
                GenerateScript();
            }

            GUI.enabled = true;

            if (!canGenerate)
            {
                EditorGUILayout.HelpBox("Please enter a valid script name and output folder.", MessageType.Info);
            }

        }

        #endregion

        #region Script Generation

        private void GenerateScript()
        {
            string cleanName = SanitizeScriptName(_scriptName);

            if (string.IsNullOrEmpty(cleanName))
            {
                EditorUtility.DisplayDialog("Invalid Script Name", "Please enter a valid script name.", "OK");
                return;
            }

            string folder = _outputFolder.TrimEnd('/', '\\');
            string filePath = Path.Combine(folder, cleanName + ".cs");

            if (File.Exists(filePath))
            {
                bool overwrite = EditorUtility.DisplayDialog(
                    "File Already Exists",
                    $"The file \"{cleanName}.cs\" already exists at:\n{filePath}\n\nDo you want to overwrite it?",
                    "Overwrite",
                    "Cancel"
                );

                if (!overwrite)
                {
                    return;
                }
            }

            string scriptContent = BuildScriptContent(cleanName);

            try
            {
                Directory.CreateDirectory(folder);
                File.WriteAllText(filePath, scriptContent, Encoding.UTF8);
                AssetDatabase.Refresh();

                Debug.Log($"[UnityKit] Generated damage script: {filePath}");

                EditorUtility.DisplayDialog(
                    "Generation Complete",
                    $"The script \"{cleanName}.cs\" was generated successfully at:\n{filePath}",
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

        private string BuildScriptContent(string scriptName)
        {
            StringBuilder sb = new StringBuilder();

            sb.AppendLine("// Generated by UnityKit - Damage System Generator");
            sb.AppendLine("// This script is standalone and does not depend on UnityKit.Editor or UnityKit.Runtime.");
            sb.AppendLine();
            sb.AppendLine("using UnityEngine;");
            sb.AppendLine("using UnityEngine.Events;");
            sb.AppendLine();
            sb.AppendLine("/// <summary>");
            sb.AppendLine($"/// Generated damage dealer: {scriptName}");
            sb.AppendLine("/// </summary>");
            sb.AppendLine("[AddComponentMenu(\"UnityKit/Damage/Damage Dealer\")]");
            sb.AppendLine($"public class {scriptName} : MonoBehaviour");
            sb.AppendLine("{");

            sb.AppendLine();
            sb.AppendLine("    #region Damage Settings");
            sb.AppendLine("    [Header(\"Damage\")]");
            sb.AppendLine($"    [SerializeField] private float _damageAmount = {_damageAmount}f;");
            sb.AppendLine($"    [SerializeField] private int _damageTypeIndex = {_damageTypeIndex};");
            sb.AppendLine($"    [SerializeField] private bool _enableDamage = {(_enableDamage ? "true" : "false")};");
            sb.AppendLine($"    [SerializeField] private bool _enableDamageOverTime = {(_enableDamageOverTime ? "true" : "false")};");
            sb.AppendLine($"    [SerializeField] private float _damageInterval = {_damageInterval}f;");
            sb.AppendLine($"    [SerializeField] private float _cooldown = {_cooldown}f;");
            sb.AppendLine($"    [SerializeField] private bool _allowSelfDamage = {(_allowSelfDamage ? "true" : "false")};");
            sb.AppendLine($"    [SerializeField] private bool _damageMultipleTargets = {(_damageMultipleTargets ? "true" : "false")};");
            sb.AppendLine("    #endregion");

            sb.AppendLine();
            sb.AppendLine("    #region Filtering");
            sb.AppendLine("    [Header(\"Filtering\")]");
            sb.AppendLine("    [SerializeField] private string[] _allowedTags = new string[0];");
            sb.AppendLine($"    [SerializeField] private LayerMask _allowedLayers = {(_allowedLayers.value)};");
            sb.AppendLine("    #endregion");

            sb.AppendLine();
            sb.AppendLine("    #region Private State");
            sb.AppendLine("    private readonly System.Collections.Generic.Dictionary<GameObject, float> _targetCooldowns = new();");
            sb.AppendLine("    private readonly System.Collections.Generic.HashSet<GameObject> _dotTargets = new();");
            sb.AppendLine("    private float _dotTimer;");
            sb.AppendLine("    #endregion");

            sb.AppendLine();
            sb.AppendLine("    private void OnEnable()");
            sb.AppendLine("    {");
            sb.AppendLine("        _targetCooldowns.Clear();");
            sb.AppendLine("        _dotTargets.Clear();");
            sb.AppendLine("        _dotTimer = 0f;");
            sb.AppendLine("    }");

            sb.AppendLine();
            sb.AppendLine("    private void OnDisable()");
            sb.AppendLine("    {");
            sb.AppendLine("        _targetCooldowns.Clear();");
            sb.AppendLine("        _dotTargets.Clear();");
            sb.AppendLine("    }");

            sb.AppendLine();
            sb.AppendLine("    private void Update()");
            sb.AppendLine("    {");
            sb.AppendLine("        UpdateCooldowns();");
            sb.AppendLine("        if (_enableDamageOverTime && _dotTargets.Count > 0)");
            sb.AppendLine("        {");
            sb.AppendLine("            _dotTimer -= Time.deltaTime;");
            sb.AppendLine("            if (_dotTimer <= 0f)");
            sb.AppendLine("            {");
            sb.AppendLine("                _dotTimer = _damageInterval;");
            sb.AppendLine("                ApplyDamageToDotTargets();");
            sb.AppendLine("            }");
            sb.AppendLine("        }");
            sb.AppendLine("    }");

            if (_use2D && _useCollision)
            {
                sb.AppendLine();
                sb.AppendLine("    private void OnCollisionEnter2D(Collision2D collision)");
                sb.AppendLine("    {");
                sb.AppendLine("        if (!_enableDamage) return;");
                sb.AppendLine("        TryDamageTarget(collision.gameObject);");
                sb.AppendLine("    }");
                sb.AppendLine();
                sb.AppendLine("    private void OnCollisionStay2D(Collision2D collision)");
                sb.AppendLine("    {");
                sb.AppendLine("        if (!_enableDamage || !_enableDamageOverTime) return;");
                sb.AppendLine("        TryDamageTarget(collision.gameObject);");
                sb.AppendLine("    }");
            }

            if (_use2D && _useTrigger)
            {
                sb.AppendLine();
                sb.AppendLine("    private void OnTriggerEnter2D(Collider2D other)");
                sb.AppendLine("    {");
                sb.AppendLine("        if (!_enableDamage) return;");
                sb.AppendLine("        TryDamageTarget(other.gameObject);");
                sb.AppendLine("        if (_enableDamageOverTime) _dotTargets.Add(other.gameObject);");
                sb.AppendLine("    }");
                sb.AppendLine();
                sb.AppendLine("    private void OnTriggerStay2D(Collider2D other)");
                sb.AppendLine("    {");
                sb.AppendLine("        if (!_enableDamage || !_enableDamageOverTime) return;");
                sb.AppendLine("        TryDamageTarget(other.gameObject);");
                sb.AppendLine("    }");
                sb.AppendLine();
                sb.AppendLine("    private void OnTriggerExit2D(Collider2D other)");
                sb.AppendLine("    {");
                sb.AppendLine("        if (_enableDamageOverTime) _dotTargets.Remove(other.gameObject);");
                sb.AppendLine("    }");
            }

            if (!_use2D && _useCollision)
            {
                sb.AppendLine();
                sb.AppendLine("    private void OnCollisionEnter(Collision collision)");
                sb.AppendLine("    {");
                sb.AppendLine("        if (!_enableDamage) return;");
                sb.AppendLine("        TryDamageTarget(collision.gameObject);");
                sb.AppendLine("    }");
                sb.AppendLine();
                sb.AppendLine("    private void OnCollisionStay(Collision collision)");
                sb.AppendLine("    {");
                sb.AppendLine("        if (!_enableDamage || !_enableDamageOverTime) return;");
                sb.AppendLine("        TryDamageTarget(collision.gameObject);");
                sb.AppendLine("    }");
            }

            if (!_use2D && _useTrigger)
            {
                sb.AppendLine();
                sb.AppendLine("    private void OnTriggerEnter(Collider other)");
                sb.AppendLine("    {");
                sb.AppendLine("        if (!_enableDamage) return;");
                sb.AppendLine("        TryDamageTarget(other.gameObject);");
                sb.AppendLine("        if (_enableDamageOverTime) _dotTargets.Add(other.gameObject);");
                sb.AppendLine("    }");
                sb.AppendLine();
                sb.AppendLine("    private void OnTriggerStay(Collider other)");
                sb.AppendLine("    {");
                sb.AppendLine("        if (!_enableDamage || !_enableDamageOverTime) return;");
                sb.AppendLine("        TryDamageTarget(other.gameObject);");
                sb.AppendLine("    }");
                sb.AppendLine();
                sb.AppendLine("    private void OnTriggerExit(Collider other)");
                sb.AppendLine("    {");
                sb.AppendLine("        if (_enableDamageOverTime) _dotTargets.Remove(other.gameObject);");
                sb.AppendLine("    }");
            }

            sb.AppendLine();

            sb.AppendLine("    private void TryDamageTarget(GameObject target)");
            sb.AppendLine("    {");
            sb.AppendLine("        if (target == null) return;");
            sb.AppendLine("        if (!CanDamageTarget(target)) return;");
            sb.AppendLine("        if (IsOnCooldown(target)) return;");
            sb.AppendLine("        var health = target.GetComponent<IHealth>();");
            sb.AppendLine("        if (health == null) return;");
            sb.AppendLine("        DealDamage(target, health);");
            sb.AppendLine("    }");

            sb.AppendLine();
            sb.AppendLine("    private bool CanDamageTarget(GameObject target)");
            sb.AppendLine("    {");
            sb.AppendLine("        if (target == gameObject && !_allowSelfDamage) return false;");
            sb.AppendLine("        if (_allowedTags.Length > 0)");
            sb.AppendLine("        {");
            sb.AppendLine("            bool hasMatchingTag = false;");
            sb.AppendLine("            foreach (string tag in _allowedTags)");
            sb.AppendLine("            {");
            sb.AppendLine("                if (target.CompareTag(tag))");
            sb.AppendLine("                {");
            sb.AppendLine("                    hasMatchingTag = true;");
            sb.AppendLine("                    break;");
            sb.AppendLine("                }");
            sb.AppendLine("            }");
            sb.AppendLine("            if (!hasMatchingTag) return false;");
            sb.AppendLine("        }");
            sb.AppendLine("        int targetLayer = target.layer;");
            sb.AppendLine("        if ((_allowedLayers.value & (1 << targetLayer)) == 0) return false;");
            sb.AppendLine("        return true;");
            sb.AppendLine("    }");

            sb.AppendLine();

            sb.AppendLine("    private bool IsOnCooldown(GameObject target)");
            sb.AppendLine("    {");
            sb.AppendLine("        if (_cooldown <= 0f) return false;");
            sb.AppendLine("        if (_targetCooldowns.TryGetValue(target, out float remaining))");
            sb.AppendLine("        {");
            sb.AppendLine("            return remaining > 0f;");
            sb.AppendLine("        }");
            sb.AppendLine("        return false;");
            sb.AppendLine("    }");

            sb.AppendLine();
            sb.AppendLine("    private void DealDamage(GameObject target, IHealth health)");
            sb.AppendLine("    {");
            sb.AppendLine("        health.TakeDamage(_damageAmount);");
            sb.AppendLine("    }");

            sb.AppendLine();

            sb.AppendLine("    private void ApplyDamageToDotTargets()");
            sb.AppendLine("    {");
            sb.AppendLine("        var targetsToRemove = new System.Collections.Generic.List<GameObject>();");
            sb.AppendLine("        foreach (GameObject target in _dotTargets)");
            sb.AppendLine("        {");
            sb.AppendLine("            if (target == null)");
            sb.AppendLine("            {");
            sb.AppendLine("                targetsToRemove.Add(target);");
            sb.AppendLine("                continue;");
            sb.AppendLine("            }");
            sb.AppendLine("            if (!CanDamageTarget(target)) continue;");
            sb.AppendLine("            if (IsOnCooldown(target)) continue;");
            sb.AppendLine("            var health = target.GetComponent<IHealth>();");
            sb.AppendLine("            if (health == null) continue;");
            sb.AppendLine("            DealDamage(target, health);");
            sb.AppendLine("        }");
            sb.AppendLine("        foreach (GameObject target in targetsToRemove)");
            sb.AppendLine("        {");
            sb.AppendLine("            _dotTargets.Remove(target);");
            sb.AppendLine("        }");
            sb.AppendLine("    }");

            sb.AppendLine();
            sb.AppendLine("    private void UpdateCooldowns()");
            sb.AppendLine("    {");
            sb.AppendLine("        var targetsToFinish = new System.Collections.Generic.List<GameObject>();");
            sb.AppendLine("        foreach (var kvp in _targetCooldowns)");
            sb.AppendLine("        {");
            sb.AppendLine("            if (kvp.Key == null)");
            sb.AppendLine("            {");
            sb.AppendLine("                targetsToFinish.Add(kvp.Key);");
            sb.AppendLine("                continue;");
            sb.AppendLine("            }");
            sb.AppendLine("            _targetCooldowns[kvp.Key] = kvp.Value - Time.deltaTime;");
            sb.AppendLine("            if (_targetCooldowns[kvp.Key] <= 0f)");
            sb.AppendLine("            {");
            sb.AppendLine("                _targetCooldowns[kvp.Key] = 0f;");
            sb.AppendLine("                targetsToFinish.Add(kvp.Key);");
            sb.AppendLine("            }");
            sb.AppendLine("        }");
            sb.AppendLine("        foreach (GameObject target in targetsToFinish)");
            sb.AppendLine("        {");
            sb.AppendLine("            if (_targetCooldowns.ContainsKey(target))");
            sb.AppendLine("            {");
            sb.AppendLine("                _targetCooldowns.Remove(target);");
            sb.AppendLine("            }");
            sb.AppendLine("        }");
            sb.AppendLine("    }");

            sb.AppendLine();

            sb.AppendLine("    #region Public API");
            sb.AppendLine("    public float DamageAmount => _damageAmount;");
            sb.AppendLine("    public int DamageTypeIndex => _damageTypeIndex;");
            sb.AppendLine("    public bool IsDamageEnabled => _enableDamage;");
            sb.AppendLine("    public bool IsTargetOnCooldown(GameObject target) => IsOnCooldown(target);");
            sb.AppendLine("    public void DealDamageTo(GameObject target)");
            sb.AppendLine("    {");
            sb.AppendLine("        if (target == null) return;");
            sb.AppendLine("        var health = target.GetComponent<IHealth>();");
            sb.AppendLine("        if (health != null) DealDamage(target, health);");
            sb.AppendLine("    }");
            sb.AppendLine("    public void SetDamageEnabled(bool enabled) => _enableDamage = enabled;");
            sb.AppendLine("    #endregion");

            sb.AppendLine("}");

            sb.AppendLine();
            sb.AppendLine("// Interface for health components that can receive damage.");
            sb.AppendLine("// Any component implementing this interface can be targeted by the generated damage dealer.");
            sb.AppendLine("public interface IHealth");
            sb.AppendLine("{");
            sb.AppendLine("    void TakeDamage(float amount);");
            sb.AppendLine("}");

            return sb.ToString();
        }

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

        #endregion
    }
}

