using System.ComponentModel.DataAnnotations;

namespace EventEase.Models;

/// <summary>
/// Editable draft of an <see cref="Event"/>. Form inputs bind to this copy so invalid or
/// half-typed values never reach the shared event until the draft passes validation.
/// </summary>
public class EventEditModel : IValidatableObject
{
    public static readonly DateTime MinDate = new(2000, 1, 1);
    public static readonly DateTime MaxDate = new(2100, 12, 31);

    [Required(ErrorMessage = "Event name is required.")]
    [StringLength(100, ErrorMessage = "Event name must be 100 characters or fewer.")]
    public string? Name { get; set; }

    // Nullable so a cleared or unparseable date input is reported as "required" instead of silently ignored.
    [Required(ErrorMessage = "Event date is required.")]
    public DateTime? Date { get; set; }

    [Required(ErrorMessage = "Location is required.")]
    [StringLength(150, ErrorMessage = "Location must be 150 characters or fewer.")]
    public string? Location { get; set; }

    public static EventEditModel FromEvent(Event source) => new()
    {
        Name = source.Name,
        Date = source.Date,
        Location = source.Location,
    };

    /// <summary>Returns a new event with this draft's (trimmed) values applied to <paramref name="original"/>.</summary>
    public Event ApplyTo(Event original) => new()
    {
        Id = original.Id,
        Description = original.Description,
        Capacity = original.Capacity,
        Name = Name!.Trim(),
        Date = Date!.Value.Date,
        Location = Location!.Trim(),
    };

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Name is not null && Name.Trim().Length is > 0 and < 3)
        {
            yield return new ValidationResult("Event name must be at least 3 characters.", [nameof(Name)]);
        }

        if (Date is { } date && (date < MinDate || date > MaxDate))
        {
            yield return new ValidationResult(
                $"Event date must be between {MinDate:d MMM yyyy} and {MaxDate:d MMM yyyy}.", [nameof(Date)]);
        }
    }
}
