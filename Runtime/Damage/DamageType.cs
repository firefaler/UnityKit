namespace UnityKit.Runtime.Damage
{
    /// <summary>
    /// Defines the type of damage being dealt.
    /// Extend this enum to add custom damage types for your game.
    /// </summary>
    public enum DamageType
    {
        Physical,
        Fire,
        Ice,
        Poison,
        Electric,
        Explosion,
        Custom
    }
}