using SpotFix.Domain;

namespace SpotFix.Infrastructure.Data;

internal static class StartingCategories
{
    private static readonly string[] Names =
    [
        "Road damage",
        "Broken streetlights",
        "Waste accumulation",
        "Water leakage",
        "Drainage problems",
        "Damaged public infrastructure",
        "Environmental hazards",
        "Other community issues",
    ];

    public static Category[] All { get; } =
        [.. Names.Select((name, i) => new Category { Id = new Guid($"10000000-0000-4000-8000-{i + 1:D12}"), Name = name })];
}
