public class ImpEnemy : Enemy
{
    protected override int MaxHealth => 2;
    protected override float MoveSpeed => 3f;
    protected override int AttackDamage => 1;
    protected override float AttackInterval => 0.8f;
}
