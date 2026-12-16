namespace ServiceA.Soap.Models;

public class AvailabilityResponse
{
    public string ResourceId { get; set; } = string.Empty;

    public int TotalCapacity { get; set; }

    public int AvailableCapacity { get; set; }

    public string Message { get; set; } = string.Empty;
}