using Godot;

public partial class HealthComponent : Node2D
{
    public int MaxHealth { get; set; } = 100;
    public int CurrentHealth { get; set; } = 100;

    public void TakeDamage(int amount)
    {
        if (amount < 0)
            amount = 0;

        int remaining = CurrentHealth - amount;
        CurrentHealth = remaining < 0 ? 0 : remaining;
    }
}
