using System.ComponentModel.DataAnnotations;

namespace EventEase.Models;

public class Event
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    public DateTime Date { get; set; }

    [Required, StringLength(150)]
    public string Location { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    /// <summary>Maximum number of tickets (seats) that can be registered.</summary>
    [Range(1, 100_000)]
    public int Capacity { get; set; } = 100;
}
