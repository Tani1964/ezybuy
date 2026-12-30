using System.ComponentModel.DataAnnotations;

namespace ezybuy.Validation;

// Rejects amounts the database could not store exactly as numeric(18,2), and negative ones.
[AttributeUsage(AttributeTargets.Property)]
public class MoneyAttribute : ValidationAttribute
{
    private const decimal Max = 9999999999999999.99m;

    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        if (value is not decimal amount)
        {
            return ValidationResult.Success;
        }

        string? problem = amount switch
        {
            < 0 => "cannot be negative",
            > Max => $"cannot be more than {Max}",
            _ when decimal.Round(amount, 2) != amount => "cannot have more than 2 decimal places",
            _ => null
        };

        return problem == null
            ? ValidationResult.Success
            : new ValidationResult($"{context.DisplayName} {problem}.", [context.MemberName!]);
    }
}
