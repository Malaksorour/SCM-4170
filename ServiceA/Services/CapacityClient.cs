
using Grpc.Net.Client;
using ServiceB;

namespace ServiceA.Services;

public class CapacityClient
{
    private readonly CapacityService.CapacityServiceClient _client;

    public CapacityClient()
    {
        var address = Environment.GetEnvironmentVariable("CAPACITY_SERVICE_URL")
                      ?? "http://localhost:5064";

        var channel = GrpcChannel.ForAddress(address);
        _client = new CapacityService.CapacityServiceClient(channel);
    }

    public async Task<AvailabilityResponse> GetAvailabilityAsync(string resourceId)
    {
        return await _client.GetAvailabilityAsync(
            new AvailabilityRequest { ResourceId = resourceId });
    }

    public async Task<ReservationResponse> ReserveSeatsAsync(
        string transactionId, string resourceId, int seats)
    {
        return await _client.ReserveSeatsAsync(
            new ReservationRequest
            {
                TransactionId = transactionId,
                ResourceId = resourceId,
                Seats = seats
            });
    }

    public async Task<ReservationResponse> AdjustReservationAsync(
        string transactionId, int newSeats)
    {
        return await _client.AdjustReservationAsync(
            new AdjustRequest
            {
                TransactionId = transactionId,
                NewSeats = newSeats
            });
    }

    public async Task<ReservationResponse> ReleaseSeatsAsync(string transactionId)
    {
        return await _client.ReleaseSeatsAsync(
            new ReleaseRequest { TransactionId = transactionId });
    }
}
