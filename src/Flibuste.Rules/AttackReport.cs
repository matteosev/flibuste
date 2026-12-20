namespace Flibuste.Rules;

public enum AttackOutcome
{
    /// <summary>Les deux camps peuvent encore combattre, ou aucun : les coffres restent en place.</summary>
    Stalemate,
    AttackerWins,
    DefenderWins,
}

/// <summary>Un tir : les dés lancés et ce qui a été détruit, emplacement par emplacement.</summary>
public sealed record Volley(IReadOnlyList<int> Dice, IReadOnlyList<Figure> Destroyed);

/// <summary>Compte rendu d'une attaque, pour l'affichage.</summary>
public sealed record AttackReport(
    Volley Fire,
    Volley? Riposte,
    AttackOutcome Outcome,
    IReadOnlyList<int> ChestsTaken,
    bool LairLooted);
