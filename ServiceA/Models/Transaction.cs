namespace ServiceA.Models;

public class Transaction
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    public string TeamId { get; set; } = string.Empty;

    public string CourseId { get; set; } = string.Empty;

    public string ResourceId { get; set; } = string.Empty;

    public int Seats { get; set; }

    public string Status { get; set; } = "Active";
}