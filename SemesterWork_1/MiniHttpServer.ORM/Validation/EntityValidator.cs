using System.Reflection;

namespace MiniHttpServer.ORM.Validation;

public record ValidationError(string Property, string Message);

public class EntityValidationException : Exception
{
    public IReadOnlyList<ValidationError> Errors { get; }

    public EntityValidationException(IReadOnlyList<ValidationError> errors)
        : base("Сущность не прошла проверку: " + string.Join("; ", errors.Select(e => e.Message)))
    {
        Errors = errors;
    }
}

public static class EntityValidator
{
    public static IReadOnlyList<ValidationError> Validate(object entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        var errors = new List<ValidationError>();

        foreach (PropertyInfo property in entity.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!property.CanRead || property.GetIndexParameters().Length != 0)
            {
                continue;
            }

            object? value = property.GetValue(entity);

            foreach (ValidationAttribute attribute in property.GetCustomAttributes<ValidationAttribute>(true))
            {
                if (!attribute.IsValid(value))
                {
                    errors.Add(new ValidationError(property.Name, attribute.GetMessage(property.Name)));
                }
            }
        }

        return errors;
    }

    public static void EnsureValid(object entity)
    {
        IReadOnlyList<ValidationError> errors = Validate(entity);

        if (errors.Count > 0)
        {
            throw new EntityValidationException(errors);
        }
    }
}
