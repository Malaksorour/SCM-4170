
namespace ServiceB.Data;

public class CapacityStore
{
    private readonly object _lock = new();

    private readonly Dictionary<string, int> _totalCapacity = new()
    {
        ["4170-R1"] = 4190,
        ["4170-R2"] = 4195,
        ["4170-R3"] = 4200
    };

    private readonly Dictionary<string, int> _reservedCapacity = new();

    private readonly Dictionary<string, (string ResourceId, int Seats)> _reservations = new();

    public bool ResourceExists(string resourceId)
    {
        lock (_lock)
        {
            return _totalCapacity.ContainsKey(resourceId);
        }
    }

    public string GetReservationResourceId(string transactionId)
    {
        lock (_lock)
        {
            return _reservations.TryGetValue(transactionId, out var reservation)
                ? reservation.ResourceId
                : "";
        }
    }

    public int GetTotalCapacity(string resourceId)
    {
        lock (_lock)
        {
            return _totalCapacity.GetValueOrDefault(resourceId);
        }
    }

    public int GetAvailableCapacity(string resourceId)
    {
        lock (_lock)
        {
            if (!_totalCapacity.ContainsKey(resourceId))
                return -1;

            return _totalCapacity[resourceId]
                - _reservedCapacity.GetValueOrDefault(resourceId);
        }
    }

    public (bool Success, string Message, int RemainingCapacity) ReserveSeats(
        string transactionId,
        string resourceId,
        int seats)
    {
        lock (_lock)
        {
            if (!_totalCapacity.ContainsKey(resourceId))
                return (false, "Resource not found.", -1);

            if (string.IsNullOrWhiteSpace(transactionId))
                return (false, "Transaction ID is required.", -1);

            if (seats <= 0 || seats > 5)
                return (false, "Seats must be between 1 and 5.",
                    GetAvailableCapacity(resourceId));

            if (_reservations.ContainsKey(transactionId))
                return (false, "Transaction already has a reservation.",
                    GetAvailableCapacity(resourceId));

            int available = _totalCapacity[resourceId]
                - _reservedCapacity.GetValueOrDefault(resourceId);

            if (seats > available)
                return (false, "Insufficient capacity.", available);

            _reservations[transactionId] = (resourceId, seats);

            _reservedCapacity[resourceId] =
                _reservedCapacity.GetValueOrDefault(resourceId) + seats;

            int remaining = _totalCapacity[resourceId]
                - _reservedCapacity[resourceId];

            return (true, "Seats reserved successfully.", remaining);
        }
    }

    public (bool Success, string Message, int RemainingCapacity) AdjustReservation(
        string transactionId,
        int newSeats)
    {
        lock (_lock)
        {
            if (!_reservations.ContainsKey(transactionId))
                return (false, "Reservation not found.", -1);

            if (newSeats <= 0 || newSeats > 5)
                return (false, "Seats must be between 1 and 5.", -1);

            var reservation = _reservations[transactionId];

            string resourceId = reservation.ResourceId;
            int oldSeats = reservation.Seats;

            int available = _totalCapacity[resourceId]
                - _reservedCapacity.GetValueOrDefault(resourceId);

            int additionalSeats = newSeats - oldSeats;

            if (additionalSeats > available)
                return (false, "Insufficient capacity.", available);

            _reservedCapacity[resourceId] += additionalSeats;

            _reservations[transactionId] = (resourceId, newSeats);

            int remaining = _totalCapacity[resourceId]
                - _reservedCapacity[resourceId];

            return (true, "Reservation adjusted successfully.", remaining);
        }
    }

    public (bool Success, string Message, int RemainingCapacity) ReleaseSeats(
        string transactionId)
    {
        lock (_lock)
        {
            if (!_reservations.ContainsKey(transactionId))
                return (false, "Reservation not found or already released.", -1);

            var reservation = _reservations[transactionId];

            string resourceId = reservation.ResourceId;
            int seats = reservation.Seats;

            _reservedCapacity[resourceId] -= seats;

            _reservations.Remove(transactionId);

            int remaining = _totalCapacity[resourceId]
                - _reservedCapacity[resourceId];

            return (true, "Reservation released successfully.", remaining);
        }
    }
}


