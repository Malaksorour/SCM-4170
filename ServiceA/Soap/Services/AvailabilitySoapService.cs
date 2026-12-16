
using CoreWCF;
using Grpc.Core;
using ServiceA.Services;
using ServiceA.Soap.Models;

using GrpcAvailabilityResponse = ServiceB.AvailabilityResponse;

namespace ServiceA.Soap.Services;

public class AvailabilitySoapService : IAvailabilitySoapService
{
    private readonly CapacityClient _capacityClient;

    public AvailabilitySoapService(CapacityClient capacityClient)
    {
        _capacityClient = capacityClient;
    }

    public async Task<AvailabilityResponse> GetAvailabilityAsync(
        AvailabilityRequest request)
    {
        if (request == null ||
            string.IsNullOrWhiteSpace(request.ResourceId))
        {
            throw new FaultException("Resource ID is required.");
        }

        GrpcAvailabilityResponse result;

        try
        {
            result = await _capacityClient.GetAvailabilityAsync(
                request.ResourceId);
        }
        catch (RpcException)
        {
            throw new FaultException(
                "Capacity Service is currently unavailable.");
        }

        if (!result.Success)
        {
            throw new FaultException(
                $"Invalid resource ID: {request.ResourceId}");
        }

        return new AvailabilityResponse
        {
            ResourceId = result.ResourceId,
            TotalCapacity = result.TotalCapacity,
            AvailableCapacity = result.AvailableCapacity,
            Message = result.Message
        };
    }
}
