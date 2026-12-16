
using ServiceB.Data;

namespace SCM4170.Tests;

public class CapacityStoreTests
{
    [Fact]
    public void ReserveSeats_ValidRequest_ReservesSeats()
    {
        var store = new CapacityStore();

        var result = store.ReserveSeats("TX-1", "4170-R1", 3);

        Assert.True(result.Success);
        Assert.Equal(4187, result.RemainingCapacity);
        Assert.Equal(4187, store.GetAvailableCapacity("4170-R1"));
    }

    [Fact]
    public void ReserveSeats_MoreThanFiveSeats_IsRejected()
    {
        var store = new CapacityStore();

        var result = store.ReserveSeats("TX-1", "4170-R1", 6);

        Assert.False(result.Success);
        Assert.Equal(4190, store.GetAvailableCapacity("4170-R1"));
    }

    [Fact]
    public void ReserveSeats_DuplicateTransaction_IsRejected()
    {
        var store = new CapacityStore();

        store.ReserveSeats("TX-1", "4170-R1", 3);
        var result = store.ReserveSeats("TX-1", "4170-R1", 2);

        Assert.False(result.Success);
        Assert.Equal(4187, store.GetAvailableCapacity("4170-R1"));
    }

    [Fact]
    public void ReserveSeats_UnknownResource_IsRejected()
    {
        var store = new CapacityStore();

        var result = store.ReserveSeats("TX-1", "INVALID-R99", 2);

        Assert.False(result.Success);
        Assert.Equal(-1, store.GetAvailableCapacity("INVALID-R99"));
    }

    [Fact]
    public void AdjustReservation_ValidRequest_UpdatesReservation()
    {
        var store = new CapacityStore();
        store.ReserveSeats("TX-1", "4170-R1", 3);

        var result = store.AdjustReservation("TX-1", 5);

        Assert.True(result.Success);
        Assert.Equal(4185, result.RemainingCapacity);
        Assert.Equal(4185, store.GetAvailableCapacity("4170-R1"));
    }

    [Fact]
    public void AdjustReservation_InvalidRequest_PreservesCapacity()
    {
        var store = new CapacityStore();
        store.ReserveSeats("TX-1", "4170-R1", 3);

        var result = store.AdjustReservation("TX-1", 6);

        Assert.False(result.Success);
        Assert.Equal(4187, store.GetAvailableCapacity("4170-R1"));
    }

    [Fact]
    public void ReleaseSeats_ExistingReservation_ReleasesSeats()
    {
        var store = new CapacityStore();
        store.ReserveSeats("TX-1", "4170-R1", 3);

        var result = store.ReleaseSeats("TX-1");

        Assert.True(result.Success);
        Assert.Equal(4190, result.RemainingCapacity);
        Assert.Equal(4190, store.GetAvailableCapacity("4170-R1"));
    }

    [Fact]
    public void ReleaseSeats_Twice_SecondReleaseIsRejected()
    {
        var store = new CapacityStore();
        store.ReserveSeats("TX-1", "4170-R1", 3);
        store.ReleaseSeats("TX-1");

        var result = store.ReleaseSeats("TX-1");

        Assert.False(result.Success);
        Assert.Equal(4190, store.GetAvailableCapacity("4170-R1"));
    }

    [Fact]
    public void AdjustReservation_UnknownTransaction_IsRejected()
    {
        var store = new CapacityStore();

        var result = store.AdjustReservation("UNKNOWN", 2);

        Assert.False(result.Success);
        Assert.Equal(4190, store.GetAvailableCapacity("4170-R1"));
    }
}
