namespace Flibuste.Rules;

public interface IDice
{
    /// <summary>Renvoie une valeur entre 1 et 6.</summary>
    int Roll();
}

public sealed class RandomDice(Random random) : IDice
{
    public RandomDice() : this(Random.Shared) { }

    public int Roll() => random.Next(1, 7);
}
