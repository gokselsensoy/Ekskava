namespace Domain.ValueObjects
{
    /// <summary>
    /// Bir kayıtta yapılan tek bir alan değişikliği (eski değer -> yeni değer).
    /// </summary>
    public record FieldChange(string Field, string? OldValue, string? NewValue);

    public static class FieldChangeTracker
    {
        public static void Track<T>(List<FieldChange> changes, string field, T oldValue, T newValue)
        {
            if (EqualityComparer<T>.Default.Equals(oldValue, newValue)) return;
            changes.Add(new FieldChange(field, Format(oldValue), Format(newValue)));
        }

        private static string? Format<T>(T value) => value switch
        {
            null => null,
            decimal d => d.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
            DateOnly d => d.ToString("yyyy-MM-dd"),
            TimeOnly t => t.ToString("HH:mm"),
            _ => value.ToString()
        };
    }
}
