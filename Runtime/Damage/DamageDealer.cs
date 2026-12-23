using UnityEngine;
using UnityEngine.Events;

namespace UnityKit.Runtime.Damage
{
    /// <summary>
    /// Beginner-friendly damage dealer component.
    ///
    /// Features:
    ///   - Configurable damage amount and type
    ///   - 2D and 3D collision / trigger damage
    ///   - Optional damage over time (DoT)
    ///   - Configurable cooldown between damage instances
    ///   - Tag and layer filtering
    ///   - Self-damage prevention
    ///   - Multiple target support
    ///   - Unity Events for damage dealt, target hit, cooldown
    ///
    /// Attach this to a GameObject with a Collider2D or Collider.
    /// Targets must have a Health component to receive damage.
    /// </summary>
    [AddComponentMenu("UnityKit/Damage/Damage Dealer")]
    public class DamageDealer : MonoBehaviour
    {
        #region Damage Settings

        [Header("Damage")]
        [Tooltip("Amount of damage to deal per hit.")]
        [SerializeField]
        private float _damageAmount = 10f;

        [Tooltip("Type of damage being dealt.")]
        [SerializeField]
        private DamageType _damageType = DamageType.Physical;

        [Tooltip("Enable or disable damage dealing.")]
        [SerializeField]
        private bool _enableDamage = true;

        [Tooltip("If enabled, damage is applied repeatedly over time while targets remain in contact.")]
        [SerializeField]
        private bool _enableDamageOverTime = false;

        [Tooltip("Interval in seconds between damage-over-time applications.")]
        [SerializeField]
        private float _damageInterval = 1f;

        [Tooltip("Cooldown in seconds between damage instances to the same target.")]
        [SerializeField]
        private float _cooldown = 0f;

        [Tooltip("If enabled, the damage dealer can damage itself.")]
        [SerializeField]
        private bool _allowSelfDamage = false;

        [Tooltip("If enabled, multiple targets can be damaged simultaneously.")]
        [SerializeField]
        private bool _damageMultipleTargets = true;

        #endregion

        #region Filtering

        [Header("Filtering")]
        [Tooltip("Only targets with one of these tags can be damaged. Leave empty to accept any tag.")]
        [SerializeField]
        private string[] _allowedTags = System.Array.Empty<string>();

        [Tooltip("Only targets on these layers can be damaged. Use the layer mask to filter.")]
        [SerializeField]
        private LayerMask _allowedLayers = Physics.AllLayers;

        #endregion

        #region Unity Events

        [Header("Events")]
        [Tooltip("Invoked when damage is successfully dealt to a target.")]
        [SerializeField]
        private DamageDealtEvent _onDamageDealt = new DamageDealtEvent();

        [Tooltip("Invoked when a valid target is hit.")]
        [SerializeField]
        private UnityEvent<GameObject> _onTargetHit = new UnityEvent<GameObject>();

        [Tooltip("Invoked when cooldown starts for a target.")]
        [SerializeField]
        private UnityEvent<GameObject> _onCooldownStarted = new UnityEvent<GameObject>();

        [Tooltip("Invoked when cooldown finishes for a target.")]
        [SerializeField]
        private UnityEvent<GameObject> _onCooldownFinished = new UnityEvent<GameObject>();

        #endregion

        #region Private State

        // Tracks cooldown timers per target
        private readonly System.Collections.Generic.Dictionary<GameObject, float> _targetCooldowns = new();

        // Tracks targets currently inside a trigger for DoT
        private readonly System.Collections.Generic.HashSet<GameObject> _dotTargets = new();

        // Timers for damage over time
        private float _dotTimer;

        #endregion
        #region Collision Detection - 2D

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (!_enableDamage)
            {
                return;
            }

            TryDamageTarget(collision.gameObject);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (!_enableDamage || !_enableDamageOverTime)
            {
                return;
            }

            TryDamageTarget(collision.gameObject);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!_enableDamage)
            {
                return;
            }

            TryDamageTarget(other.gameObject);

            if (_enableDamageOverTime)
            {
                _dotTargets.Add(other.gameObject);
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!_enableDamage || !_enableDamageOverTime)
            {
                return;
            }

            TryDamageTarget(other.gameObject);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (_enableDamageOverTime)
            {
                _dotTargets.Remove(other.gameObject);
            }
        }

        #endregion

        #region Collision Detection - 3D

        private void OnCollisionEnter(Collision collision)
        {
            if (!_enableDamage)
            {
                return;
            }

            TryDamageTarget(collision.gameObject);
        }

        private void OnCollisionStay(Collision collision)
        {
            if (!_enableDamage || !_enableDamageOverTime)
            {
                return;
            }

            TryDamageTarget(collision.gameObject);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_enableDamage)
            {
                return;
            }

            TryDamageTarget(other.gameObject);

            if (_enableDamageOverTime)
            {
                _dotTargets.Add(other.gameObject);
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (!_enableDamage || !_enableDamageOverTime)
            {
                return;
            }

            TryDamageTarget(other.gameObject);
        }

        private void OnTriggerExit(Collider other)
        {
            if (_enableDamageOverTime)
            {
                _dotTargets.Remove(other.gameObject);
            }
        }

        #endregion

        #region Unity Lifecycle

        private void OnEnable()
        {
            _targetCooldowns.Clear();
            _dotTargets.Clear();
            _dotTimer = 0f;
        }

        private void OnDisable()
        {
            _targetCooldowns.Clear();
            _dotTargets.Clear();
        }

        private void Update()
        {
            UpdateCooldowns();

            if (_enableDamageOverTime && _dotTargets.Count > 0)
            {
                _dotTimer -= Time.deltaTime;
                if (_dotTimer <= 0f)
                {
                    _dotTimer = _damageInterval;
                    ApplyDamageToDotTargets();
                }
            }
        }
    #endregion
        #region Damage Logic

        private void TryDamageTarget(GameObject target)
        {
            if (target == null)
            {
                return;
            }

            if (!CanDamageTarget(target))
            {
                return;
            }

            if (IsOnCooldown(target))
            {
                return;
            }

            var health = target.GetComponent<Health.Health>();
            if (health == null)
            {
                return;
            }

            DealDamage(target, health);
        }

        private bool CanDamageTarget(GameObject target)
        {
            if (target == gameObject && !_allowSelfDamage)
            {
                return false;
            }

            if (_allowedTags.Length > 0)
            {
                bool hasMatchingTag = false;
                foreach (string tag in _allowedTags)
                {
                    if (target.CompareTag(tag))
                    {
                        hasMatchingTag = true;
                        break;
                    }
                }

                if (!hasMatchingTag)
                {
                    return false;
                }
            }

            int targetLayer = target.layer;
            if ((_allowedLayers.value & (1 << targetLayer)) == 0)
            {
                return false;
            }

            return true;
        }

        private bool IsOnCooldown(GameObject target)
        {
            if (_cooldown <= 0f)
            {
                return false;
            }

            if (_targetCooldowns.TryGetValue(target, out float remaining))
            {
                return remaining > 0f;
            }

            return false;
        }

        private void DealDamage(GameObject target, Health.Health health)
        {
            health.TakeDamage(_damageAmount);

            _onDamageDealt?.Invoke(target, _damageAmount, _damageType);
            _onTargetHit?.Invoke(target);

            if (_cooldown > 0f)
            {
                _targetCooldowns[target] = _cooldown;
                _onCooldownStarted?.Invoke(target);
            }
        }

        private void ApplyDamageToDotTargets()
        {
            var targetsToRemove = new System.Collections.Generic.List<GameObject>();

            foreach (GameObject target in _dotTargets)
            {
                if (target == null)
                {
                    targetsToRemove.Add(target);
                    continue;
                }

                if (!CanDamageTarget(target))
                {
                    continue;
                }

                if (IsOnCooldown(target))
                {
                    continue;
                }

                var health = target.GetComponent<Health.Health>();
                if (health == null)
                {
                    continue;
                }

                DealDamage(target, health);
            }

            foreach (GameObject target in targetsToRemove)
            {
                _dotTargets.Remove(target);
            }
        }

        private void UpdateCooldowns()
        {
            var targetsToFinish = new System.Collections.Generic.List<GameObject>();

            foreach (var kvp in _targetCooldowns)
            {
                if (kvp.Key == null)
                {
                    targetsToFinish.Add(kvp.Key);
                    continue;
                }

                _targetCooldowns[kvp.Key] = kvp.Value - Time.deltaTime;

                if (_targetCooldowns[kvp.Key] <= 0f)
                {
                    _targetCooldowns[kvp.Key] = 0f;
                    targetsToFinish.Add(kvp.Key);
                }
            }

            foreach (GameObject target in targetsToFinish)
            {
                if (_targetCooldowns.ContainsKey(target))
                {
                    _targetCooldowns.Remove(target);
                    _onCooldownFinished?.Invoke(target);
                }
            }
        }
#endregion
        #region Public API

        /// <summary>
        /// Returns the current damage amount.
        /// </summary>
        public float DamageAmount => _damageAmount;

        /// <summary>
        /// Returns the current damage type.
        /// </summary>
        public DamageType DamageType => _damageType;

        /// <summary>
        /// Returns true if damage dealing is currently enabled.
        /// </summary>
        public bool IsDamageEnabled => _enableDamage;

        /// <summary>
        /// Returns true if the specified target is currently on cooldown.
        /// </summary>
        /// <param name="target">The target GameObject to check.</param>
        public bool IsTargetOnCooldown(GameObject target)
        {
            return IsOnCooldown(target);
        }

        /// <summary>
        /// Manually deals damage to a target with a Health component.
        /// </summary>
        /// <param name="target">The target GameObject to damage.</param>
        public void DealDamageTo(GameObject target)
        {
            if (target == null)
            {
                return;
            }

            var health = target.GetComponent<Health.Health>();
            if (health != null)
            {
                DealDamage(target, health);
            }
        }

        /// <summary>
        /// Enables or disables damage dealing.
        /// </summary>
        /// <param name="enabled">True to enable damage, false to disable.</param>
        public void SetDamageEnabled(bool enabled)
        {
            _enableDamage = enabled;
        }

        #endregion

        #region Private Methods

        private void CleanupDestroyedTargets()
        {
            var nullKeys = new System.Collections.Generic.List<GameObject>();

            foreach (GameObject key in _targetCooldowns.Keys)
            {
                if (key == null)
                {
                    nullKeys.Add(key);
                }
            }

            foreach (GameObject key in nullKeys)
            {
                _targetCooldowns.Remove(key);
            }

            _dotTargets.RemoveWhere(t => t == null);
        }

        #endregion
    }

    /// <summary>
    /// UnityEvent that passes the target, damage amount, and damage type.
    /// </summary>
    [System.Serializable]
    public class DamageDealtEvent : UnityEvent<GameObject, float, DamageType> { }
}