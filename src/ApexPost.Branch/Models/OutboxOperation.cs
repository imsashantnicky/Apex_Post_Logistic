namespace ApexPost.Branch.Models;

/// <summary>The changes that can be made without a connection.</summary>
public enum OutboxOperation
{
    /// <summary>A new shipment.</summary>
    CreateShipment,

    /// <summary>A new status of a shipment.</summary>
    ChangeStatus,

    /// <summary>A parcel received at the counter.</summary>
    SaveIntake,
}
