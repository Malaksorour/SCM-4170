
using Grpc.Core;
using ServiceB.Data;

namespace ServiceB.Services;

public class CapacityGrpcService : CapacityService.CapacityServiceBase
{
    private readonly CapacityStore _store;

    public CapacityGrpcService(CapacityStore store)
    {
        _store = store;
    }

    public override Task<AvailabilityResponse> GetAvailability(
        AvailabilityRequest request,
        ServerCallContext context)
    {
        bool exists = _store.ResourceExists(request.ResourceId);

        if (!exists)
        {
            return Task.FromResult(new AvailabilityResponse
            {
                ResourceId = request.ResourceId,
                Success = false,
                Message = "Resource not found."
            });
        }

        return Task.FromResult(new AvailabilityResponse
        {
            ResourceId = request.ResourceId,
            TotalCapacity = _store.GetTotalCapacity(request.ResourceId),
            AvailableCapacity = _store.GetAvailableCapacity(request.ResourceId),
            Success = true,
            Message = "Availability retrieved successfully."
        });
    }

    public override Task<ReservationResponse> ReserveSeats(
        ReservationRequest request,
        ServerCallContext context)
    {
        var result = _store.ReserveSeats(
            request.TransactionId,
            request.ResourceId,
            request.Seats);

        return Task.FromResult(new ReservationResponse
        {
            Success = result.Success,
            Message = result.Message,
            TransactionId = request.TransactionId,
            ResourceId = request.ResourceId,
            RemainingCapacity = result.RemainingCapacity
        });
    }

    public override Task<ReservationResponse> AdjustReservation(
        AdjustRequest request,
        ServerCallContext context)
    {
        string resourceId =
            _store.GetReservationResourceId(request.TransactionId);

        var result = _store.AdjustReservation(
            request.TransactionId,
            request.NewSeats);

        return Task.FromResult(new ReservationResponse
        {
            Success = result.Success,
            Message = result.Message,
            TransactionId = request.TransactionId,
            ResourceId = resourceId,
            RemainingCapacity = result.RemainingCapacity
        });
    }

    public override Task<ReservationResponse> ReleaseSeats(
        ReleaseRequest request,
        ServerCallContext context)
    {
        string resourceId =
            _store.GetReservationResourceId(request.TransactionId);

        var result = _store.ReleaseSeats(request.TransactionId);

        return Task.FromResult(new ReservationResponse
        {
            Success = result.Success,
            Message = result.Message,
            TransactionId = request.TransactionId,
            ResourceId = resourceId,
            RemainingCapacity = result.RemainingCapacity
        });
    }
}

