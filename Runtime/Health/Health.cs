using UnityEngine;
using UnityEngine.Events;

namespace UnityKit.Runtime.Health
{
    /// <summary>
    /// Beginner-friendly health system component.
    ///
    /// Features:
    ///   - Configurable maximum and starting health
    ///   - Take damage and heal methods
    ///   - Optional invulnerability
    ///   - Optional automatic destruction when health reaches zero
    ///   - Unity Events for health changes, damage, healing, and death
    ///   - Health is clamped between 0 and maximum health
    ///
    /// Attach this to any GameObject that needs a health system.
    /// </summary>
    [AddComponentMenu("UnityKit/Health/Health")]
    public class Health : MonoBehaviour
    {
        #region Health Settings

        [Header("Health")]
        [Tooltip("Maximum health value. Current health cannot exceed this value.")]
        [SerializeField]
        private float _maxHealth = 100f;

        [Tooltip("Starting health value when the game begins.")]
        [SerializeField]
        private float _startingHealth = 100f;

        [Tooltip("If enabled, the object cannot take damage while invulnerable.")]
        [SerializeField]
        private bool _enableInvulnerability = false;

        [Tooltip("If enabled, the GameObject will be destroyed when health reaches zero.")]
        [SerializeField]
        private bool _enableAutoDestroy = false;

        [Tooltip("Delay in seconds before the GameObject is destroyed after death.")]
        [SerializeField]
        private float _destructionDelay = 0f;

        [Tooltip("If enabled, dead objects can still be healed (brings them back to life).")]
        [SerializeField]
        private bool _allowHealWhenDead = false;

        #endregion

        #region Unity Events

        [Header("Events")]
        [Tooltip("Invoked whenever current health changes (damage or heal).")]
        [SerializeField]
        private HealthChangedEvent _onHealthChanged = new HealthChangedEvent();

        [Tooltip("Invoked when the object takes damage.")]
        [SerializeField]
        private UnityEvent _onDamaged = new UnityEvent();

        [Tooltip("Invoked when the object is healed.")]
        [SerializeField]
        private UnityEvent _onHealed = new UnityEvent();

        [Tooltip("Invoked when health reaches zero and the object dies.")]
        [SerializeField]
        private UnityEvent _onDeath = new UnityEvent();

        #endregion

        #region Private State

        private float _currentHealth;
        private bool _isDead;
        private float _invulnerabilityTimer;
        private float _invulnerabilityDuration;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            _currentHealth = _startingHealth;
            _isDead = _currentHealth <= 0f;
        }

        private void Update()
        {
            UpdateInvulnerabilityTimer();
        }

        #endregion

        #region Damage and Healing

        public void TakeDamage(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            if (_isDead)
            {
                return;
            }

            if (_enableInvulnerability)
            {
                return;
            }

            float previousHealth = _currentHealth;
            _currentHealth = Mathf.Max(0f, _currentHealth - amount);

            if (_currentHealth < previousHealth)
            {
                _onHealthChanged?.Invoke(_currentHealth, _maxHealth);
                _onDamaged?.Invoke();

                if (_currentHealth <= 0f && !_isDead)
                {
                    _isDead = true;
                    _onDeath?.Invoke();

                    if (_enableAutoDestroy)
                    {
                        Destroy(gameObject, _destructionDelay);
                    }
                }
            }
        }

        public void Heal(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            if (_isDead && !_allowHealWhenDead)
            {
                return;
            }

            if (_isDead && _allowHealWhenDead)
            {
                _isDead = false;
            }

            float previousHealth = _currentHealth;
            _currentHealth = Mathf.Min(_maxHealth, _currentHealth + amount);

            if (_currentHealth > previousHealth)
            {
                _onHealthChanged?.Invoke(_currentHealth, _maxHealth);
                _onHealed?.Invoke();
            }
        }

        public void SetHealth(float value)
        {
            float clampedValue = Mathf.Clamp(value, 0f, _maxHealth);
            bool wasDead = _isDead;

            _currentHealth = clampedValue;
            _isDead = _currentHealth <= 0f;

            if (_currentHealth != value || wasDead != _isDead)
            {
                _onHealthChanged?.Invoke(_currentHealth, _maxHealth);

                if (_isDead && !wasDead)
                {
                    _onDeath?.Invoke();

                    if (_enableAutoDestroy)
                    {
                        Destroy(gameObject, _destructionDelay);
                    }
                }
                else if (!_isDead && wasDead)
                {
                    _onHealed?.Invoke();
                }
            }
        }

        public void ResetHealth()
        {
            _currentHealth = _startingHealth;
            _isDead = _currentHealth <= 0f;
            _onHealthChanged?.Invoke(_currentHealth, _maxHealth);
        }

        #endregion

        #region Public API

        public float CurrentHealth => _currentHealth;

        public float MaxHealth => _maxHealth;

        public bool IsDead => _isDead;

        public float HealthNormalized => _maxHealth > 0f ? _currentHealth / _maxHealth : 0f;

        public void SetInvulnerable(float duration)
        {
            _enableInvulnerability = true;
            _invulnerabilityDuration = duration;
            _invulnerabilityTimer = duration;
        }

        public bool IsInvulnerable => _enableInvulnerability && _invulnerabilityTimer > 0f;

        #endregion

        #region Private Methods

        private void UpdateInvulnerabilityTimer()
        {
            if (!_enableInvulnerability || _invulnerabilityTimer <= 0f)
            {
                return;
            }

            _invulnerabilityTimer -= Time.deltaTime;

            if (_invulnerabilityTimer <= 0f)
            {
                _invulnerabilityTimer = 0f;
                _enableInvulnerability = false;
            }
        }

        #endregion
    }

    [System.Serializable]
    public class HealthChangedEvent : UnityEvent<float, float> { }
}
