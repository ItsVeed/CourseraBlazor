using System.ComponentModel.DataAnnotations;

namespace EventEase.Models;

/// <summary>Validates that a boolean is true, e.g. a required "accept terms" checkbox.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class MustBeTrueAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) => value is true;
}
