using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace UnityKit.Editor.Generators
{
    /// <summary>
    /// Visual generator for creating standalone health system scripts.
    ///
    /// Open via: Tools > UnityKit > Health System Generator
    ///
    /// Generated scripts are completely independent of UnityKit.Editor and
    /// UnityKit.Runtime and can be used in any Unity project.
    /// </summary>
    public class HealthGenerator : EditorWindow
    {
        #region Configuration Fields

        private float _maxHealth = 100f;
        private float _startingHealth = 100f;
        private bool _enableInvulnerability = false;
        private bool _enableAutoDestroy = false;
        private float _destructionDelay = 0f;
        private bool _generateUnityEvents = true;
        private bool _generateDamageMethod = true;
        private bool _generateHealingMethod = true;
        private bool _generateDeathEvent = true;

        private string _scriptName = "MyHealth";
        private string _outputFolder = "Assets";
        private Vector2 _scrollPosition;

        #endregion

        #region Constants

        private const string MenuPath = "Tools/UnityKit/Health System Generator";

        #endregion
        #region Menu Entry

        [MenuItem(MenuPath, priority = 110)]
        private static void ShowWindow()
        {
            HealthGenerator window = GetWindow<HealthGenerator>("Health System Generator");
            window.minSize = new Vector2(450, 600);
            window.Show();
        }

        #endregion

        #region Unity Editor Window

        private void OnGUI()
        {
            GUILayout.Label("Health System Generator", EditorStyles.boldLabel);
            GUILayout.Label("Configure health features and generate a standalone C# script.", EditorStyles.helpBox);
            EditorGUILayout.Space();

            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);

            DrawHealthSection();
            DrawFeaturesSection();
            DrawGenerationSection();

            EditorGUILayout.EndScrollView();
        }

        #endregion

        #region UI Sections

        private void DrawHealthSection()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("Health Settings", EditorStyles.boldLabel);

            _maxHealth = EditorGUILayout.FloatField("Maximum Health", _maxHealth);
            if (_maxHealth < 1f)
            {
                _maxHealth = 1f;
            }

            _startingHealth = EditorGUILayout.FloatField("Starting Health", _startingHealth);
            if (_startingHealth < 0f)
            {
                _startingHealth = 0f;
            }
            if (_startingHealth > _maxHealth)
            {
                _startingHealth = _maxHealth;
            }

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space();
        }

        private void DrawFeaturesSection()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("Features", EditorStyles.boldLabel);

            _enableInvulnerability = EditorGUILayout.Toggle("Enable Invulnerability", _enableInvulnerability);
            _enableAutoDestroy = EditorGUILayout.Toggle("Enable Automatic Destruction", _enableAutoDestroy);
            if (_enableAutoDestroy)
            {
                _destructionDelay = EditorGUILayout.FloatField("Destruction Delay (s)", _destructionDelay);
                if (_destructionDelay < 0f)
                {
                    _destructionDelay = 0f;
                }
            }

            _generateUnityEvents = EditorGUILayout.Toggle("Generate Unity Events", _generateUnityEvents);
            _generateDamageMethod = EditorGUILayout.Toggle("Generate Damage Method", _generateDamageMethod);
            _generateHealingMethod = EditorGUILayout.Toggle("Generate Healing Method", _generateHealingMethod);
            _generateDeathEvent = EditorGUILayout.Toggle("Generate Death Event", _generateDeathEvent);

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

            EditorGUILayout.EndVertical();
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

                Debug.Log($"[UnityKit] Generated health script: {filePath}");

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

            sb.AppendLine("// Generated by UnityKit - Health System Generator");
            sb.AppendLine("// This script is standalone and does not depend on UnityKit.Editor or UnityKit.Runtime.");
            sb.AppendLine();
            sb.AppendLine("using UnityEngine;");
            sb.AppendLine("using UnityEngine.Events;");
            sb.AppendLine();
            sb.AppendLine("/// <summary>");
            sb.AppendLine($"/// Generated health system: {scriptName}");
            sb.AppendLine("/// </summary>");
            sb.AppendLine("[AddComponentMenu(\"UnityKit/Health/Health\")]");
            sb.AppendLine($"public class {scriptName} : MonoBehaviour");
            sb.AppendLine("{");

            sb.AppendLine();
            sb.AppendLine("    #region Health Settings");
            sb.AppendLine("    [Header(\"Health\")]");
            sb.AppendLine($"    [SerializeField] private float _maxHealth = {_maxHealth}f;");
            sb.AppendLine($"    [SerializeField] private float _startingHealth = {_startingHealth}f;");
            sb.AppendLine($"    [SerializeField] private bool _enableInvulnerability = {(_enableInvulnerability ? "true" : "false")};");
            sb.AppendLine($"    [SerializeField] private bool _enableAutoDestroy = {(_enableAutoDestroy ? "true" : "false")};");
            sb.AppendLine($"    [SerializeField] private float _destructionDelay = {_destructionDelay}f;");
            sb.AppendLine("    #endregion");

            if (_generateUnityEvents)
            {
                sb.AppendLine();
                sb.AppendLine("    #region Unity Events");
                sb.AppendLine("    [Header(\"Events\")]");
                sb.AppendLine("    [SerializeField] private HealthChangedEvent _onHealthChanged = new HealthChangedEvent();");
                sb.AppendLine("    [SerializeField] private UnityEvent _onDamaged = new UnityEvent();");
                sb.AppendLine("    [SerializeField] private UnityEvent _onHealed = new UnityEvent();");
                if (_generateDeathEvent)
                {
                    sb.AppendLine("    [SerializeField] private UnityEvent _onDeath = new UnityEvent();");
                }
                sb.AppendLine("    #endregion");
            }

            sb.AppendLine();
            sb.AppendLine("    #region Private State");
            sb.AppendLine("    private float _currentHealth;");
            sb.AppendLine("    private bool _isDead;");
            sb.AppendLine("    private float _invulnerabilityTimer;");
            sb.AppendLine("    #endregion");

            sb.AppendLine();
            sb.AppendLine("    private void Awake()");
            sb.AppendLine("    {");
            sb.AppendLine("        _currentHealth = _startingHealth;");
            sb.AppendLine("        _isDead = _currentHealth <= 0f;");
            sb.AppendLine("    }");

            sb.AppendLine();
            sb.AppendLine("    private void Update()");
            sb.AppendLine("    {");
            sb.AppendLine("        UpdateInvulnerabilityTimer();");
            sb.AppendLine("    }");

            if (_generateHealingMethod) AppendHeal(sb);
            if (_generateDamageMethod) AppendTakeDamage(sb);
            AppendSetHealth(sb);
            AppendResetHealth(sb);
            AppendSetInvulnerable(sb);
            AppendPublicAPI(sb);
            AppendUpdateInvulnerabilityTimer(sb);
            if (_generateUnityEvents) AppendHealthChangedEvent(sb);

            sb.AppendLine("}");

            return sb.ToString();
        }

        private void AppendTakeDamage(StringBuilder sb)
        {
            sb.AppendLine();
            sb.AppendLine("    public void TakeDamage(float amount)");
            sb.AppendLine("    {");
            sb.AppendLine("        if (amount <= 0f) return;");
            sb.AppendLine("        if (_isDead) return;");
            if (_enableInvulnerability)
            {
                sb.AppendLine("        if (_enableInvulnerability) return;");
            }
            sb.AppendLine("        float previousHealth = _currentHealth;");
            sb.AppendLine("        _currentHealth = Mathf.Max(0f, _currentHealth - amount);");
            if (_generateUnityEvents)
            {
                sb.AppendLine("        if (_currentHealth < previousHealth)");
                sb.AppendLine("        {");
                sb.AppendLine("            _onHealthChanged?.Invoke(_currentHealth, _maxHealth);");
                sb.AppendLine("            _onDamaged?.Invoke();");
                if (_generateDeathEvent)
                {
                    sb.AppendLine("            if (_currentHealth <= 0f && !_isDead)");
                    sb.AppendLine("            {");
                    sb.AppendLine("                _isDead = true;");
                    sb.AppendLine("                _onDeath?.Invoke();");
                    sb.AppendLine("                if (_enableAutoDestroy) Destroy(gameObject, _destructionDelay);");
                    sb.AppendLine("            }");
                }
                sb.AppendLine("        }");
            }
            else
            {
                sb.AppendLine("        if (_currentHealth < previousHealth && _currentHealth <= 0f)");
                sb.AppendLine("        {");
                sb.AppendLine("            _isDead = true;");
                if (_enableAutoDestroy)
                {
                    sb.AppendLine("            Destroy(gameObject, _destructionDelay);");
                }
                sb.AppendLine("        }");
            }
            sb.AppendLine("    }");
        }

        private void AppendHeal(StringBuilder sb)
        {
            sb.AppendLine();
            sb.AppendLine("    public void Heal(float amount)");
            sb.AppendLine("    {");
            sb.AppendLine("        if (amount <= 0f) return;");
            sb.AppendLine("        if (_isDead) return;");
            sb.AppendLine("        float previousHealth = _currentHealth;");
            sb.AppendLine("        _currentHealth = Mathf.Min(_maxHealth, _currentHealth + amount);");
            if (_generateUnityEvents)
            {
                sb.AppendLine("        if (_currentHealth > previousHealth)");
                sb.AppendLine("        {");
                sb.AppendLine("            _onHealthChanged?.Invoke(_currentHealth, _maxHealth);");
                sb.AppendLine("            _onHealed?.Invoke();");
                sb.AppendLine("        }");
            }
            sb.AppendLine("    }");
        }

        private void AppendSetHealth(StringBuilder sb)
        {
            sb.AppendLine();
            sb.AppendLine("    public void SetHealth(float value)");
            sb.AppendLine("    {");
            sb.AppendLine("        _currentHealth = Mathf.Clamp(value, 0f, _maxHealth);");
            sb.AppendLine("        _isDead = _currentHealth <= 0f;");
            if (_generateUnityEvents)
            {
                sb.AppendLine("        _onHealthChanged?.Invoke(_currentHealth, _maxHealth);");
            }
            sb.AppendLine("    }");
        }

        private void AppendResetHealth(StringBuilder sb)
        {
            sb.AppendLine();
            sb.AppendLine("    public void ResetHealth()");
            sb.AppendLine("    {");
            sb.AppendLine("        _currentHealth = _startingHealth;");
            sb.AppendLine("        _isDead = _currentHealth <= 0f;");
            if (_generateUnityEvents)
            {
                sb.AppendLine("        _onHealthChanged?.Invoke(_currentHealth, _maxHealth);");
            }
            sb.AppendLine("    }");
        }

        private void AppendSetInvulnerable(StringBuilder sb)
        {
            sb.AppendLine();
            sb.AppendLine("    public void SetInvulnerable(float duration)");
            sb.AppendLine("    {");
            sb.AppendLine("        _enableInvulnerability = true;");
            sb.AppendLine("        _invulnerabilityTimer = duration;");
            sb.AppendLine("    }");
        }

        private void AppendPublicAPI(StringBuilder sb)
        {
            sb.AppendLine();
            sb.AppendLine("    #region Public API");
            sb.AppendLine("    public float CurrentHealth => _currentHealth;");
            sb.AppendLine("    public float MaxHealth => _maxHealth;");
            sb.AppendLine("    public bool IsDead => _isDead;");
            sb.AppendLine("    public float HealthNormalized => _maxHealth > 0f ? _currentHealth / _maxHealth : 0f;");
            sb.AppendLine("    public bool IsInvulnerable => _enableInvulnerability && _invulnerabilityTimer > 0f;");
            sb.AppendLine("    #endregion");
        }

        private void AppendUpdateInvulnerabilityTimer(StringBuilder sb)
        {
            sb.AppendLine();
            sb.AppendLine("    private void UpdateInvulnerabilityTimer()");
            sb.AppendLine("    {");
            sb.AppendLine("        if (!_enableInvulnerability || _invulnerabilityTimer <= 0f) return;");
            sb.AppendLine("        _invulnerabilityTimer -= Time.deltaTime;");
            sb.AppendLine("        if (_invulnerabilityTimer <= 0f)");
            sb.AppendLine("        {");
            sb.AppendLine("            _invulnerabilityTimer = 0f;");
            sb.AppendLine("            _enableInvulnerability = false;");
            sb.AppendLine("        }");
            sb.AppendLine("    }");
        }

        private void AppendHealthChangedEvent(StringBuilder sb)
        {
            sb.AppendLine();
            sb.AppendLine("    [System.Serializable]");
            sb.AppendLine("    public class HealthChangedEvent : UnityEvent<float, float> { }");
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
