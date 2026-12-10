public class SkeletonEnemy : Enemy
{
    protected override int MaxHealth => 4;
    protected override float MoveSpeed => 1.6f;
    protected override int AttackDamage => 2;
    protected override float AttackInterval => 1.2f;
}
