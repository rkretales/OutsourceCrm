namespace OutsourceCrm.Api.Infrastructure;

public static class Text
{
    /// <summary>Trims optional text and stores an empty answer as null.</summary>
    public static string? OrNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Trims required text, refusing a blank value as a validation error on <paramref name="field"/>.</summary>
    public static string Required(string? value, string field) =>
        string.IsNullOrWhiteSpace(value) ? throw new FieldValidationException(field, ["This cannot be blank."]) : value.Trim();
}
