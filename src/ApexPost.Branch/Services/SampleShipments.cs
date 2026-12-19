using ApexPost.Client;
using static ApexPost.Client.ShipmentStatus;

namespace ApexPost.Branch.Services;

/// <summary>The fictional shipments and scans that <see cref="InMemoryShipmentDataService"/> starts with.</summary>
internal static class SampleShipments
{
    private const int FirstNumber = 30000001;

    // Recipient, street, city, weight in kg, status, age in days.
    private static readonly (string Name, string Street, string City, double Kg, ShipmentStatus Status, int Days)[]
        Rows =
        [
            ("Ava Example", "12 Quay Street", "Harbour Point", 1.2, Created, 0),
            ("Ben Sample", "4 Mill Lane", "Northgate", 0.5, InTransit, 2),
            ("Chloe Demo", "88 Station Road", "Westfield", 7.25, Delivered, 6),
            ("Dev Placeholder", "3 Runway Close", "Airport City", 2.5, PickedUp, 1),
            ("Ella Specimen", "19 Anchor Walk", "Old Quay", 12.4, OutForDelivery, 3),
            ("Finn Example", "7 North Parade", "Northgate", 3.1, Failed, 5),
            ("Grace Sample", "51 Market Square", "Harbour Point", 0.8, Created, 0),
            ("Hugo Demo", "6 Orchard View", "Westfield", 18.0, InTransit, 2),
            ("Isla Placeholder", "23 Cargo Way", "Airport City", 4.75, Delivered, 8),
            ("Jack Specimen", "14 Rope Yard", "Old Quay", 29.5, InTransit, 3),
            ("Kim Example", "5 Dock Road", "Harbour Point", 2.2, OutForDelivery, 2),
            ("Leo Sample", "31 Castle Street", "Northgate", 0.35, Created, 0),
            ("Mia Demo", "9 Meadow Drive", "Westfield", 6.0, PickedUp, 1),
            ("Noah Placeholder", "2 Terminal Avenue", "Airport City", 1.9, InTransit, 4),
            ("Olive Specimen", "40 Harbour Steps", "Old Quay", 9.6, Delivered, 9),
            ("Paul Example", "27 Lighthouse Road", "Harbour Point", 15.3, Delivered, 7),
            ("Quinn Sample", "11 Gate House Lane", "Northgate", 5.5, Failed, 6),
            ("Rosa Demo", "64 Park Crescent", "Westfield", 0.1, Created, 1),
            ("Sam Placeholder", "8 Hangar Street", "Airport City", 22.8, OutForDelivery, 3),
            ("Tara Specimen", "17 Chandlers Row", "Old Quay", 3.4, PickedUp, 1),
            ("Umar Example", "45 Ferry Road", "Harbour Point", 8.15, InTransit, 2),
            ("Vera Sample", "29 Abbey Street", "Northgate", 1.05, Delivered, 10),
            ("Will Demo", "73 Station Road", "Westfield", 11.0, InTransit, 3),
            ("Xena Placeholder", "16 Control Tower Road", "Airport City", 0.65, Created, 0),
            ("Yara Specimen", "33 Anchor Walk", "Old Quay", 30.0, InTransit, 4),
            ("Zoe Example", "58 Beach Road", "Harbour Point", 2.85, Failed, 8),
            ("Adam Sample", "20 Mill Lane", "Northgate", 13.7, OutForDelivery, 2),
            ("Bella Demo", "1 Orchard View", "Westfield", 4.2, Delivered, 5),
            ("Carl Placeholder", "36 Cargo Way", "Airport City", 7.9, PickedUp, 0),
            ("Dina Specimen", "10 Rope Yard", "Old Quay", 1.6, InTransit, 1),
        ];

    /// <summary>Builds the shipments; <paramref name="scans"/> receives their scan history, oldest first.</summary>
    public static IEnumerable<ShipmentResponse> Build(IDictionary<string, List<ScanResponse>> scans)
    {
        for (var index = 0; index < Rows.Length; index++)
        {
            var (name, street, city, weightKg, status, days) = Rows[index];
            var trackingNumber = $"APX-{FirstNumber + index}";
            var createdAtUtc = DateTime.UtcNow.AddDays(-days);
            var history = HistoryOf(trackingNumber, status, city, createdAtUtc);
            scans[trackingNumber] = history;
            yield return new ShipmentResponse
            {
                TrackingNumber = trackingNumber,
                Recipient = new RecipientResponse
                {
                    Name = name,
                    Phone = $"+44 20 7946 {100 + index:0000}",
                    Address = street,
                    City = city,
                },
                WeightKg = weightKg,
                Status = status,
                LatestScan = LatestOf(history),
                CreatedAtUtc = createdAtUtc,
                Version = history.Count + 1,
            };
        }
    }

    private static LatestScanResponse? LatestOf(List<ScanResponse> history) => history is [.., var last]
        ? new LatestScanResponse
        {
            ScanType = last.ScanType,
            Location = last.Location,
            ScannedAtUtc = last.ScannedAtUtc,
        }
        : null;

    // The scans that brought the shipment to its status. OutForDelivery has no scan of its own in the API.
    private static List<ScanResponse> HistoryOf(
        string trackingNumber,
        ShipmentStatus status,
        string city,
        DateTime createdAtUtc)
    {
        List<(ScanType Type, string Location, string? Notes)> steps = [];
        if (status >= PickedUp)
        {
            steps.Add((ScanType.Pickup, "Central Counter", null));
        }

        if (status >= InTransit)
        {
            steps.Add((ScanType.InTransit, "Central Hub", null));
            steps.Add((ScanType.InTransit, $"{city} Depot", "Arrived at the depot"));
        }

        if (status is Delivered or Failed)
        {
            steps.Add(status == Delivered
                ? (ScanType.Delivered, city, "Handed to the recipient")
                : (ScanType.Failed, city, "Nobody at home"));
        }

        // Spread evenly between the creation and now, so no scan lies in the future.
        var gap = (DateTime.UtcNow - createdAtUtc) / (steps.Count + 1);
        return steps
            .Select((step, index) => new ScanResponse
            {
                ScanId = $"scan::{Guid.NewGuid()}",
                TrackingNumber = trackingNumber,
                ScanType = step.Type,
                CourierId = "CR-101",
                Location = step.Location,
                Notes = step.Notes,
                ScannedAtUtc = createdAtUtc + (gap * (index + 1)),
                ReceivedAtUtc = createdAtUtc + (gap * (index + 1)),
            })
            .ToList();
    }
}
