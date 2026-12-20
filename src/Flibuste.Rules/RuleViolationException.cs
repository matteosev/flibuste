namespace Flibuste.Rules;

/// <summary>Action interdite par les règles.</summary>
public sealed class RuleViolationException(string message) : InvalidOperationException(message);
