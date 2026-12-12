using System.Text.RegularExpressions;

namespace MiniHttpServer.ORM.Validation;

[AttributeUsage(AttributeTargets.Property)]
public abstract class ValidationAttribute : Attribute
{
    public string? ErrorMessage { get; set; }

    public abstract bool IsValid(object? value);

    public abstract string DefaultMessage(string propertyName);

    public string GetMessage(string propertyName) => ErrorMessage ?? DefaultMessage(propertyName);
}

public sealed class RequiredAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) => value switch
    {
        null => false,
        string text => !string.IsNullOrWhiteSpace(text),
        _ => true
    };

    public override string DefaultMessage(string propertyName) => $"Поле {propertyName} обязательно";
}

public sealed class MaxLengthAttribute : ValidationAttribute
{
    public int Length { get; }

    public MaxLengthAttribute(int length)
    {
        Length = length;
    }

    public override bool IsValid(object? value) => value is not string text || text.Length <= Length;

    public override string DefaultMessage(string propertyName) => $"Поле {propertyName} должно быть не длиннее {Length} символов";
}

public sealed class MinLengthAttribute : ValidationAttribute
{
    public int Length { get; }

    public MinLengthAttribute(int length)
    {
        Length = length;
    }

    public override bool IsValid(object? value) => value is not string text || text.Length >= Length;

    public override string DefaultMessage(string propertyName) => $"Поле {propertyName} должно быть не короче {Length} символов";
}

public sealed class RegexAttribute : ValidationAttribute
{
    private readonly Regex regex;

    public string Pattern { get; }

    public RegexAttribute(string pattern)
    {
        Pattern = pattern;
        regex = new Regex(pattern, RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(200));
    }

    public override bool IsValid(object? value) => value is not string text || text.Length == 0 || regex.IsMatch(text);

    public override string DefaultMessage(string propertyName) => $"Поле {propertyName} имеет неверный формат";
}

public sealed class RangeAttribute : ValidationAttribute
{
    public long Minimum { get; }
    public long Maximum { get; }

    public RangeAttribute(long minimum, long maximum)
    {
        Minimum = minimum;
        Maximum = maximum;
    }

    public override bool IsValid(object? value)
    {
        if (value == null)
        {
            return true;
        }

        try
        {
            long number = Convert.ToInt64(value);
            return number >= Minimum && number <= Maximum;
        }
        catch (Exception exception) when (exception is FormatException or InvalidCastException or OverflowException)
        {
            return false;
        }
    }

    public override string DefaultMessage(string propertyName) => $"Поле {propertyName} должно быть от {Minimum} до {Maximum}";
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class NotMappedAttribute : Attribute
{
}
