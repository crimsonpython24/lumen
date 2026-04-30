namespace Prototype4
{
    public interface IDamageable
    {
        void TakeDamage(int damage);
        bool IsDead { get; }
    }
}
