using System.ComponentModel.DataAnnotations;

namespace CoSpace.Infrastructure;

/// <summary>Pole logiczne musi być zaznaczone (np. akceptacja regulaminu).</summary>
[AttributeUsage(AttributeTargets.Property)]
public class MustBeTrueAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) => value is true;
}
