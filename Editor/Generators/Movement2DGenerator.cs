using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace UnityKit.Editor.Generators
{
    /// <summary>
    /// Visual generator for creating standalone 2D movement scripts.
    ///
    /// Open via: Tools > UnityKit > 2D Movement Generator
    ///
    /// Generated scripts are completely independent of UnityKit.Editor and
    /// UnityKit.Runtime and can be used in any Unity project.
    /// </summary>
    public class Movement2DGenerator : EditorWindow
    {
        #region Configuration Fields

        private bool _enableHorizontalMovement = true;
        private float _moveSpeed = 5f;

        private bool _enableJumping = true;
        private float _jumpForce = 8f;
        private bool _enableDoubleJump = false;

        private bool _enableSprint = false;
        private float _sprintMultiplier = 1.5f;

        private bool _enableDash = false;
        private float _dashSpeed = 15f;
        private float _dashDuration = 0.2f;

        private bool _enableSpriteFlipping = true;
        private bool _enableAnimatorIntegration = false;

        private string _scriptName = "MyMovement2D";
        private string _outputFolder = "Assets";
        private Vector2 _scrollPosition;

        #endregion

        #region Constants

        private const string MenuPath = "Tools/UnityKit/2D Movement Generator";

        #endregion

        #region Menu Entry

        [MenuItem(MenuPath, priority = 100)]
        private static void ShowWindow()
        {
            Movement2DGenerator window = GetWindow<Movement2DGenerator>("2D Movement Generator");
            window.minSize = new Vector2(450, 600);
            window.Show();
        }

        #endregion

        #region Unity Editor Window

        private void OnGUI()
        {
            GUILayout.Label("2D Movement Generator", EditorStyles.boldLabel);
            GUILayout.Label("Configure movement features and generate a standalone C# script.", EditorStyles.helpBox);
            EditorGUILayout.Space();

            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);

            DrawMovementSection();
            DrawJumpSection();
            DrawSprintSection();
            DrawDashSection();
            DrawAnimationSection();
            DrawGenerationSection();

            EditorGUILayout.EndScrollView();
        }

        #endregion

        #region UI Sections

        private void DrawMovementSection()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("Movement", EditorStyles.boldLabel);

            _enableHorizontalMovement = EditorGUILayout.Toggle("Enable Horizontal Movement", _enableHorizontalMovement);
            if (_enableHorizontalMovement)
            {
                _moveSpeed = EditorGUILayout.FloatField("Movement Speed", _moveSpeed);
                if (_moveSpeed < 0f)
                {
                    _moveSpeed = 0f;
                }
            }

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space();
        }

        private void DrawJumpSection()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("Jump", EditorStyles.boldLabel);

            _enableJumping = EditorGUILayout.Toggle("Enable Jumping", _enableJumping);
            if (_enableJumping)
            {
                _jumpForce = EditorGUILayout.FloatField("Jump Force", _jumpForce);
                _enableDoubleJump = EditorGUILayout.Toggle("Enable Double Jump", _enableDoubleJump);
            }

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space();
        }

        private void DrawSprintSection()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("Sprint", EditorStyles.boldLabel);

            _enableSprint = EditorGUILayout.Toggle("Enable Sprint", _enableSprint);
            if (_enableSprint)
            {
                _sprintMultiplier = EditorGUILayout.FloatField("Sprint Multiplier", _sprintMultiplier);
                if (_sprintMultiplier < 1f)
                {
                    _sprintMultiplier = 1f;
                }
            }

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space();
        }

        private void DrawDashSection()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("Dash", EditorStyles.boldLabel);

            _enableDash = EditorGUILayout.Toggle("Enable Dash", _enableDash);
            if (_enableDash)
            {
                _dashSpeed = EditorGUILayout.FloatField("Dash Speed", _dashSpeed);
                _dashDuration = EditorGUILayout.FloatField("Dash Duration (s)", _dashDuration);
                if (_dashDuration < 0f)
                {
                    _dashDuration = 0f;
                }
            }

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space();
        }

        private void DrawAnimationSection()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("Animation", EditorStyles.boldLabel);

            _enableSpriteFlipping = EditorGUILayout.Toggle("Enable Sprite Flipping", _enableSpriteFlipping);
            _enableAnimatorIntegration = EditorGUILayout.Toggle("Enable Animator Integration", _enableAnimatorIntegration);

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

                Debug.Log($"[UnityKit] Generated movement script: {filePath}");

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

            sb.AppendLine("// Generated by UnityKit - 2D Movement Generator");
            sb.AppendLine("// This script is standalone and does not depend on UnityKit.Editor or UnityKit.Runtime.");
            sb.AppendLine();
            sb.AppendLine("using UnityEngine;");
            sb.AppendLine();
            sb.AppendLine("/// <summary>");
            sb.AppendLine($"/// Generated 2D movement controller: {scriptName}");
            sb.AppendLine("/// </summary>");
            sb.AppendLine("[RequireComponent(typeof(Rigidbody2D))]");
            sb.AppendLine($"public class {scriptName} : MonoBehaviour");
            sb.AppendLine("{");

            sb.AppendLine();
            sb.AppendLine("    #region References");
            sb.AppendLine("    [Header(\"References\")]");
            sb.AppendLine("    [SerializeField] private Rigidbody2D _rigidbody;");
            sb.AppendLine("    [SerializeField] private Transform _groundCheck;");
            sb.AppendLine("    [SerializeField] private SpriteRenderer _spriteRenderer;");
            sb.AppendLine("    [SerializeField] private Animator _animator;");
            sb.AppendLine("    #endregion");

            if (_enableHorizontalMovement)
            {
                sb.AppendLine();
                sb.AppendLine("    #region Movement");
                sb.AppendLine("    [Header(\"Movement\")]");
                sb.AppendLine($"    [SerializeField] private float _moveSpeed = {_moveSpeed}f;");
                sb.AppendLine("    #endregion");
            }

            if (_enableJumping)
            {
                sb.AppendLine();
                sb.AppendLine("    #region Jump");
                sb.AppendLine("    [Header(\"Jump\")]");
                sb.AppendLine($"    [SerializeField] private float _jumpForce = {_jumpForce}f;");
                sb.AppendLine($"    [SerializeField] private bool _enableDoubleJump = {(_enableDoubleJump ? "true" : "false")};");
                sb.AppendLine("    [SerializeField] private LayerMask _groundLayer;");
                sb.AppendLine("    [SerializeField] private float _groundCheckRadius = 0.2f;");
                sb.AppendLine("    #endregion");
            }

            if (_enableSprint)
            {
                sb.AppendLine();
                sb.AppendLine("    #region Sprint");
                sb.AppendLine("    [Header(\"Sprint\")]");
                sb.AppendLine($"    [SerializeField] private float _sprintMultiplier = {_sprintMultiplier}f;");
                sb.AppendLine("    #endregion");
            }

            if (_enableDash)
            {
                sb.AppendLine();
                sb.AppendLine("    #region Dash");
                sb.AppendLine("    [Header(\"Dash\")]");
                sb.AppendLine($"    [SerializeField] private float _dashSpeed = {_dashSpeed}f;");
                sb.AppendLine($"    [SerializeField] private float _dashDuration = {_dashDuration}f;");
                sb.AppendLine("    #endregion");
            }

            sb.AppendLine();
            sb.AppendLine("    #region Private State");
            sb.AppendLine("    private bool _isGrounded;");
            sb.AppendLine("    private bool _hasUsedDoubleJump;");
            sb.AppendLine("    private bool _isDashing;");
            sb.AppendLine("    private float _dashTimer;");
            sb.AppendLine("    private float _horizontalInput;");
            sb.AppendLine("    #endregion");

            sb.AppendLine();
            sb.AppendLine("    private void Awake()");
            sb.AppendLine("    {");
            sb.AppendLine("        if (_rigidbody == null)");
            sb.AppendLine("        {");
            sb.AppendLine("            _rigidbody = GetComponent<Rigidbody2D>();");
            sb.AppendLine("        }");
            sb.AppendLine("        if (_rigidbody == null)");
            sb.AppendLine("        {");
            sb.AppendLine("            Debug.LogError($\"[{scriptName}] No Rigidbody2D found on \" + gameObject.name, this);");
            sb.AppendLine("            enabled = false;");
            sb.AppendLine("            return;");
            sb.AppendLine("        }");
            sb.AppendLine("        _rigidbody.freezeRotation = true;");
            sb.AppendLine("    }");

            sb.AppendLine();
            sb.AppendLine("    private void Update()");
            sb.AppendLine("    {");
            sb.AppendLine("        HandleGroundDetection();");
            sb.AppendLine("        HandleInput();");
            sb.AppendLine("        UpdateDashTimer();");
            if (_enableAnimatorIntegration)
            {
                sb.AppendLine("        UpdateAnimator();");
            }
            sb.AppendLine("    }");

            sb.AppendLine();
            sb.AppendLine("    private void FixedUpdate()");
            sb.AppendLine("    {");
            sb.AppendLine("        if (_rigidbody == null || !enabled)");
            sb.AppendLine("        {");
            sb.AppendLine("            return;");
            sb.AppendLine("        }");
            sb.AppendLine("        HandleMovement();");
            sb.AppendLine("    }");

            sb.AppendLine();
            sb.AppendLine("    private void HandleGroundDetection()");
            sb.AppendLine("    {");
            sb.AppendLine("        if (_groundCheck != null)");
            sb.AppendLine("        {");
            sb.AppendLine("            _isGrounded = Physics2D.OverlapCircle(_groundCheck.position, _groundCheckRadius, _groundLayer) != null;");
            sb.AppendLine("        }");
            sb.AppendLine("        else");
            sb.AppendLine("        {");
#if UNITY_6000_0_OR_NEWER
            sb.AppendLine("            _isGrounded = Mathf.Abs(_rigidbody.linearVelocity.y) < 0.01f;");
#else
            sb.AppendLine("            _isGrounded = Mathf.Abs(_rigidbody.velocity.y) < 0.01f;");
#endif
            sb.AppendLine("        }");
            if (_enableJumping && _enableDoubleJump)
            {
                sb.AppendLine("        if (_isGrounded)");
                sb.AppendLine("        {");
                sb.AppendLine("            _hasUsedDoubleJump = false;");
                sb.AppendLine("        }");
            }
            sb.AppendLine("    }");

            sb.AppendLine();
            sb.AppendLine("    private void HandleInput()");
            sb.AppendLine("    {");
            sb.AppendLine("        if (_rigidbody == null || !enabled)");
            sb.AppendLine("        {");
            sb.AppendLine("            return;");
            sb.AppendLine("        }");
            if (_enableDash)
            {
                sb.AppendLine("        if (_enableDash && Input.GetKeyDown(KeyCode.LeftControl) && !_isDashing)");
                sb.AppendLine("        {");
                sb.AppendLine("            StartDash();");
                sb.AppendLine("            return;");
                sb.AppendLine("        }");
            }
            if (_enableJumping)
            {
                sb.AppendLine("        if (Input.GetButtonDown(\"Jump\"))");
                sb.AppendLine("        {");
                sb.AppendLine("            HandleJump();");
                sb.AppendLine("        }");
            }
            sb.AppendLine("        if (!_isDashing && _enableHorizontalMovement)");
            sb.AppendLine("        {");
            sb.AppendLine("            _horizontalInput = Input.GetAxisRaw(\"Horizontal\");");
            sb.AppendLine("        }");
            sb.AppendLine("        else if (_isDashing)");
            sb.AppendLine("        {");
            sb.AppendLine("            _horizontalInput = 0f;");
            sb.AppendLine("        }");
            sb.AppendLine("    }");

            if (_enableJumping)
            {
                sb.AppendLine();
                sb.AppendLine("    private void HandleJump()");
                sb.AppendLine("    {");
                sb.AppendLine("        if (_isGrounded)");
                sb.AppendLine("        {");
                sb.AppendLine("            PerformJump();");
                sb.AppendLine("            _hasUsedDoubleJump = false;");
                sb.AppendLine("        }");
                if (_enableDoubleJump)
                {
                    sb.AppendLine("        else if (_enableDoubleJump && !_hasUsedDoubleJump && !_isGrounded)");
                    sb.AppendLine("        {");
                    sb.AppendLine("            PerformJump();");
                    sb.AppendLine("            _hasUsedDoubleJump = true;");
                    sb.AppendLine("        }");
                }
                sb.AppendLine("    }");
                sb.AppendLine();
                sb.AppendLine("    private void PerformJump()");
                sb.AppendLine("    {");
                sb.AppendLine("        if (_rigidbody == null)");
                sb.AppendLine("        {");
                sb.AppendLine("            return;");
                sb.AppendLine("        }");
                sb.AppendLine("        Vector2 velocity = GetRigidbodyVelocity();");
                sb.AppendLine($"        velocity.y = {_jumpForce}f;");
                sb.AppendLine("        SetRigidbodyVelocity(velocity);");
                sb.AppendLine("    }");
            }

            sb.AppendLine();
            sb.AppendLine("    private void HandleMovement()");
            sb.AppendLine("    {");
            sb.AppendLine("        if (_horizontalInput == 0f && !_isDashing)");
            sb.AppendLine("        {");
            sb.AppendLine("            return;");
            sb.AppendLine("        }");
            sb.AppendLine("        float currentSpeed = _moveSpeed;");
            if (_enableSprint)
            {
                sb.AppendLine("        if (Input.GetKey(KeyCode.LeftShift))");
                sb.AppendLine("        {");
                sb.AppendLine($"            currentSpeed *= {_sprintMultiplier}f;");
                sb.AppendLine("        }");
            }
            sb.AppendLine("        if (_isDashing)");
            sb.AppendLine("        {");
            sb.AppendLine("            Vector2 dashVelocity = new Vector2(_horizontalInput * _dashSpeed, GetRigidbodyVelocity().y);");
            sb.AppendLine("            SetRigidbodyVelocity(dashVelocity);");
            sb.AppendLine("        }");
            sb.AppendLine("        else");
            sb.AppendLine("        {");
            sb.AppendLine("            Vector2 moveVelocity = new Vector2(_horizontalInput * currentSpeed, GetRigidbodyVelocity().y);");
            sb.AppendLine("            SetRigidbodyVelocity(moveVelocity);");
            sb.AppendLine("        }");
            if (_enableSpriteFlipping)
            {
                sb.AppendLine("        HandleSpriteFlipping();");
            }
            sb.AppendLine("    }");

            if (_enableSpriteFlipping)
            {
                sb.AppendLine();
                sb.AppendLine("    private void HandleSpriteFlipping()");
                sb.AppendLine("    {");
                sb.AppendLine("        if (_spriteRenderer == null)");
                sb.AppendLine("        {");
                sb.AppendLine("            return;");
                sb.AppendLine("        }");
                sb.AppendLine("        if (_horizontalInput > 0f)");
                sb.AppendLine("        {");
                sb.AppendLine("            _spriteRenderer.flipX = false;");
                sb.AppendLine("        }");
                sb.AppendLine("        else if (_horizontalInput < 0f)");
                sb.AppendLine("        {");
                sb.AppendLine("            _spriteRenderer.flipX = true;");
                sb.AppendLine("        }");
                sb.AppendLine("    }");
            }

            if (_enableDash)
            {
                sb.AppendLine();
                sb.AppendLine("    private void StartDash()");
                sb.AppendLine("    {");
                sb.AppendLine("        if (_rigidbody == null)");
                sb.AppendLine("        {");
                sb.AppendLine("            return;");
                sb.AppendLine("        }");
                sb.AppendLine("        _isDashing = true;");
                sb.AppendLine("        _dashTimer = _dashDuration;");
                sb.AppendLine("        float dashDirection = _horizontalInput != 0f ? _horizontalInput : 1f;");
                sb.AppendLine("        Vector2 dashVelocity = new Vector2(dashDirection * _dashSpeed, GetRigidbodyVelocity().y);");
                sb.AppendLine("        SetRigidbodyVelocity(dashVelocity);");
                sb.AppendLine("    }");
                sb.AppendLine();
                sb.AppendLine("    private void UpdateDashTimer()");
                sb.AppendLine("    {");
                sb.AppendLine("        if (!_isDashing)");
                sb.AppendLine("        {");
                sb.AppendLine("            return;");
                sb.AppendLine("        }");
                sb.AppendLine("        _dashTimer -= Time.deltaTime;");
                sb.AppendLine("        if (_dashTimer <= 0f)");
                sb.AppendLine("        {");
                sb.AppendLine("            _isDashing = false;");
                sb.AppendLine("            _dashTimer = 0f;");
                sb.AppendLine("        }");
                sb.AppendLine("    }");
            }

            if (_enableAnimatorIntegration)
            {
                sb.AppendLine();
                sb.AppendLine("    private void UpdateAnimator()");
                sb.AppendLine("    {");
                sb.AppendLine("        if (_animator == null)");
                sb.AppendLine("        {");
                sb.AppendLine("            return;");
                sb.AppendLine("        }");
                sb.AppendLine("        _animator.SetFloat(\"Speed\", Mathf.Abs(_horizontalInput));");
                sb.AppendLine("        _animator.SetBool(\"IsGrounded\", _isGrounded);");
                sb.AppendLine("        _animator.SetBool(\"IsDashing\", _isDashing);");
                sb.AppendLine("    }");
            }

            sb.AppendLine();
            sb.AppendLine("    #if UNITY_6000_0_OR_NEWER");
            sb.AppendLine("    private Vector2 GetRigidbodyVelocity() => _rigidbody.linearVelocity;");
            sb.AppendLine("    private void SetRigidbodyVelocity(Vector2 v) => _rigidbody.linearVelocity = v;");
            sb.AppendLine("    #else");
            sb.AppendLine("    private Vector2 GetRigidbodyVelocity() => _rigidbody.velocity;");
            sb.AppendLine("    private void SetRigidbodyVelocity(Vector2 v) => _rigidbody.velocity = v;");
            sb.AppendLine("    #endif");

            sb.AppendLine();
            sb.AppendLine("    #region Public API");
            sb.AppendLine("    public bool IsGrounded => _isGrounded;");
            sb.AppendLine("    public bool IsDashing => _isDashing;");
            sb.AppendLine("    public float HorizontalInput => _horizontalInput;");
            sb.AppendLine("    #endregion");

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
