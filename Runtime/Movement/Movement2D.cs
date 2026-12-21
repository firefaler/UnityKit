using UnityEngine;

namespace UnityKit.Runtime.Movement
{
    /// <summary>
    /// Beginner-friendly 2D character movement controller.
    ///
    /// Features:
    ///   - Horizontal movement with configurable speed
    ///   - Jumping with optional double jump
    ///   - Sprinting with speed multiplier
    ///   - Dashing with configurable speed and duration
    ///   - Ground detection via OverlapCircle
    ///   - Optional sprite flipping based on movement direction
    ///   - Optional Animator integration
    ///
    /// Attach this to a GameObject with a Rigidbody2D and optional ground check Transform.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [AddComponentMenu("UnityKit/Movement/Movement 2D")]
    public class Movement2D : MonoBehaviour
    {
        #region References

        [Header("References")]
        [Tooltip("Rigidbody2D used for movement. If not assigned, it will be looked up automatically on Awake.")]
        [SerializeField]
        private Rigidbody2D _rigidbody;

        [Tooltip("Optional Transform used for ground detection. Position defines the center of the ground check circle.")]
        [SerializeField]
        private Transform _groundCheck;

        [Tooltip("Optional SpriteRenderer flipped horizontally when the character changes direction.")]
        [SerializeField]
        private SpriteRenderer _spriteRenderer;

        [Tooltip("Optional Animator driven by movement parameters (Speed, IsGrounded, IsJumping, IsDashing).")]
        [SerializeField]
        private Animator _animator;

        #endregion

        #region Movement Settings

        [Header("Movement")]
        [Tooltip("Enable or disable horizontal left/right movement.")]
        [SerializeField]
        private bool _enableHorizontalMovement = true;

        [Tooltip("Base movement speed in units per second.")]
        [SerializeField]
        private float _moveSpeed = 5f;

        #endregion

        #region Jump Settings

        [Header("Jump")]
        [Tooltip("Enable or disable jumping.")]
        [SerializeField]
        private bool _enableJumping = true;

        [Tooltip("Force applied upward when jumping.")]
        [SerializeField]
        private float _jumpForce = 8f;

        [Tooltip("Enable jumping a second time while in the air.")]
        [SerializeField]
        private bool _enableDoubleJump = false;

        [Tooltip("Layers considered as ground for ground detection.")]
        [SerializeField]
        private LayerMask _groundLayer;

        [Tooltip("Radius of the ground check circle positioned at _groundCheck.")]
        [SerializeField]
        private float _groundCheckRadius = 0.2f;

        #endregion

        #region Sprint Settings

        [Header("Sprint")]
        [Tooltip("Enable or disable sprinting (hold Left Shift by default).")]
        [SerializeField]
        private bool _enableSprint = false;

        [Tooltip("Multiplier applied to movement speed while sprinting.")]
        [SerializeField]
        private float _sprintMultiplier = 1.5f;

        #endregion

        #region Dash Settings

        [Header("Dash")]
        [Tooltip("Enable or disable dashing (press Left Ctrl by default).")]
        [SerializeField]
        private bool _enableDash = false;

        [Tooltip("Movement speed during a dash.")]
        [SerializeField]
        private float _dashSpeed = 15f;

        [Tooltip("Duration of the dash in seconds.")]
        [SerializeField]
        private float _dashDuration = 0.2f;

        #endregion

        #region Animation Settings

        [Header("Animation")]
        [Tooltip("Flip the sprite horizontally based on movement direction.")]
        [SerializeField]
        private bool _enableSpriteFlipping = true;

        [Tooltip("Drive Animator parameters based on movement state.")]
        [SerializeField]
        private bool _enableAnimatorIntegration = false;

        #endregion

        #region Private State

        private bool _isGrounded;
        private bool _hasUsedDoubleJump;
        private bool _isDashing;
        private float _dashTimer;
        private float _lastGroundedTime;
        private float _horizontalInput;
        private const float _groundedGraceTime = 0.1f;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_rigidbody == null)
            {
                _rigidbody = GetComponent<Rigidbody2D>();
            }

            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponent<SpriteRenderer>();
            }

            if (_animator == null)
            {
                _animator = GetComponent<Animator>();
            }

            if (_rigidbody == null)
            {
                Debug.LogError($"[Movement2D] No Rigidbody2D found on {gameObject.name}. " +
                               "Movement2D requires a Rigidbody2D component.", this);
                enabled = false;
                return;
            }

            _rigidbody.freezeRotation = true;
        }

        private void Update()
        {
            HandleGroundDetection();
            HandleInput();
            UpdateDashTimer();
            UpdateAnimator();
        }

        private void FixedUpdate()
        {
            if (_rigidbody == null || !enabled)
            {
                return;
            }

            HandleMovement();
        }

        #endregion

        #region Ground Detection

        private void HandleGroundDetection()
        {
            if (_groundCheck != null)
            {
                _isGrounded = Physics2D.OverlapCircle(_groundCheck.position, _groundCheckRadius, _groundLayer) != null;
            }
            else if (_rigidbody != null)
            {
#if UNITY_6000_0_OR_NEWER
                _isGrounded = Mathf.Abs(_rigidbody.linearVelocity.y) < 0.01f;
#else
                _isGrounded = Mathf.Abs(_rigidbody.velocity.y) < 0.01f;
#endif
            }

            if (_isGrounded)
            {
                _hasUsedDoubleJump = false;
                _lastGroundedTime = Time.time;
            }
        }

        #endregion

        #region Input Handling

        private void HandleInput()
        {
            if (_rigidbody == null || !enabled)
            {
                return;
            }

            if (_enableDash && Input.GetKeyDown(KeyCode.LeftControl) && !_isDashing)
            {
                StartDash();
                return;
            }

            if (_enableJumping && Input.GetButtonDown("Jump"))
            {
                HandleJump();
            }

            if (!_isDashing && _enableHorizontalMovement)
            {
                _horizontalInput = Input.GetAxisRaw("Horizontal");
            }
            else if (_isDashing)
            {
                _horizontalInput = 0f;
            }
        }

        private void HandleJump()
        {
            if (_isGrounded || Time.time - _lastGroundedTime <= _groundedGraceTime)
            {
                PerformJump();
                _hasUsedDoubleJump = false;
            }
            else if (_enableDoubleJump && !_hasUsedDoubleJump && !_isGrounded)
            {
                PerformJump();
                _hasUsedDoubleJump = true;
            }
        }

        private void PerformJump()
        {
            if (_rigidbody == null)
            {
                return;
            }

            Vector2 velocity = GetRigidbodyVelocity();
            velocity.y = _jumpForce;
            SetRigidbodyVelocity(velocity);
        }

        #endregion

        #region Movement

        private void HandleMovement()
        {
            if (_horizontalInput == 0f && !_isDashing)
            {
                return;
            }

            float currentSpeed = _moveSpeed;

            if (_enableSprint && Input.GetKey(KeyCode.LeftShift))
            {
                currentSpeed *= _sprintMultiplier;
            }

            if (_isDashing)
            {
                Vector2 dashVelocity = new Vector2(_horizontalInput * _dashSpeed, GetRigidbodyVelocity().y);
                SetRigidbodyVelocity(dashVelocity);
            }
            else
            {
                Vector2 moveVelocity = new Vector2(_horizontalInput * currentSpeed, GetRigidbodyVelocity().y);
                SetRigidbodyVelocity(moveVelocity);
            }

            HandleSpriteFlipping();
        }

        private void HandleSpriteFlipping()
        {
            if (!_enableSpriteFlipping || _spriteRenderer == null || _isDashing)
            {
                return;
            }

            if (_horizontalInput > 0f)
            {
                _spriteRenderer.flipX = false;
            }
            else if (_horizontalInput < 0f)
            {
                _spriteRenderer.flipX = true;
            }
        }

        #endregion

        #region Dash

        private void StartDash()
        {
            if (!_enableDash || _rigidbody == null)
            {
                return;
            }

            _isDashing = true;
            _dashTimer = _dashDuration;

            float dashDirection = _horizontalInput != 0f ? _horizontalInput : (_spriteRenderer != null && _spriteRenderer.flipX ? -1f : 1f);
            Vector2 dashVelocity = new Vector2(dashDirection * _dashSpeed, GetRigidbodyVelocity().y);
            SetRigidbodyVelocity(dashVelocity);
        }

        private void UpdateDashTimer()
        {
            if (!_isDashing)
            {
                return;
            }

            _dashTimer -= Time.deltaTime;

            if (_dashTimer <= 0f)
            {
                _isDashing = false;
                _dashTimer = 0f;
            }
        }

        #endregion

        #region Animator

        private void UpdateAnimator()
        {
            if (!_enableAnimatorIntegration || _animator == null)
            {
                return;
            }

            _animator.SetFloat("Speed", Mathf.Abs(_horizontalInput));
            _animator.SetBool("IsGrounded", _isGrounded);
            _animator.SetBool("IsJumping", !_isGrounded);
            _animator.SetBool("IsDashing", _isDashing);
        }

        #endregion

        #if UNITY_6000_0_OR_NEWER
        private Vector2 GetRigidbodyVelocity() => _rigidbody.linearVelocity;
        private void SetRigidbodyVelocity(Vector2 v) => _rigidbody.linearVelocity = v;
#else
        private Vector2 GetRigidbodyVelocity() => _rigidbody.velocity;
        private void SetRigidbodyVelocity(Vector2 v) => _rigidbody.velocity = v;
#endif

        #region Public API

        public bool IsGrounded => _isGrounded;

        public bool IsDashing => _isDashing;

        public float HorizontalInput => _horizontalInput;

        public void Jump()
        {
            HandleJump();
        }

        public void Dash()
        {
            if (_enableDash && !_isDashing)
            {
                StartDash();
            }
        }

        #endregion
    }
}
