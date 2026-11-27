using System.ComponentModel.DataAnnotations;

namespace EventEase.Models;

/// <summary>Input model for the registration form. Stored registrations are <see cref="Attendee"/> records.</summary>
public class Registration
{
    public const int MaxTicketsPerRegistration = 5;

    public int EventId { get; set; }

    [Required(ErrorMessage = "Please enter your full name.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 100 characters.")]
    [RegularExpression(@"^\s*\p{L}[\p{L}\s'.-]*$",
        ErrorMessage = "Name can only contain letters, spaces, apostrophes, hyphens and full stops.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter your email address.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [StringLength(254)]
    public string Email { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Please enter a valid phone number.")]
    [StringLength(30)]
    public string? Phone
    {
        get => _phone;
        // Optional field: a cleared input arrives as "", which [Phone] would reject - treat it as "not provided".
        set => _phone = string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private string? _phone;

    [Range(1, MaxTicketsPerRegistration, ErrorMessage = "You can book between 1 and 5 tickets.")]
    public int Tickets { get; set; } = 1;

    [MustBeTrue(ErrorMessage = "You must accept the terms and conditions.")]
    public bool AcceptTerms { get; set; }
}
