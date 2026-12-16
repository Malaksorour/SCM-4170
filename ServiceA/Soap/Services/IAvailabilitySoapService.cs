using CoreWCF;
using ServiceA.Soap.Models;

namespace ServiceA.Soap.Services;

[ServiceContract]
public interface IAvailabilitySoapService
{
    [OperationContract]
    Task<AvailabilityResponse> GetAvailabilityAsync(
        AvailabilityRequest request);
}