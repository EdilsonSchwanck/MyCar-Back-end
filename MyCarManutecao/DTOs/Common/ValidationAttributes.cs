using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace MyCarManutecao.DTOs.Common;


[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed partial class StrongPasswordAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        if (value is not string pwd) return ValidationResult.Success; // [Required] cuida do nulo

        var ok = pwd.Length is >= 8 and <= 128
                 && Upper().IsMatch(pwd)
                 && Lower().IsMatch(pwd)
                 && Digit().IsMatch(pwd)
                 && Symbol().IsMatch(pwd);

        return ok
            ? ValidationResult.Success
            : new ValidationResult(
                "A senha deve ter entre 8 e 128 caracteres, com letra maiúscula, minúscula, número e símbolo.");
    }

    [GeneratedRegex("[A-Z]")] private static partial Regex Upper();
    [GeneratedRegex("[a-z]")] private static partial Regex Lower();
    [GeneratedRegex("[0-9]")] private static partial Regex Digit();
    [GeneratedRegex("[^a-zA-Z0-9]")] private static partial Regex Symbol();
}


[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed partial class BrazilianPlateAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        if (value is not string plate) return ValidationResult.Success;
        return PlateRegex().IsMatch(plate.Trim())
            ? ValidationResult.Success
            : new ValidationResult("Placa inválida. Use o formato ABC-1234 ou ABC1D23.");
    }

    [GeneratedRegex("^[A-Za-z]{3}-?[0-9][A-Za-z0-9][0-9]{2}$")]
    private static partial Regex PlateRegex();
}


[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class DecimalRangeAttribute : RangeAttribute
{
    public DecimalRangeAttribute(string minimum, string maximum) : base(typeof(decimal), minimum, maximum)
    {
        ParseLimitsInInvariantCulture = true;
        ConvertValueInInvariantCulture = true;
        ErrorMessage = $"O valor deve estar entre {minimum} e {maximum}.";
    }
}


[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class ReasonableDateAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        if (value is not DateTime date) return ValidationResult.Success;
        var min = new DateTime(1950, 1, 1);
        var max = DateTime.UtcNow.AddYears(10);
        return date >= min && date <= max
            ? ValidationResult.Success
            : new ValidationResult("Data fora do intervalo permitido.");
    }
}
