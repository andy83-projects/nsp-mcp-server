using Nsp.TuningTables;
using Xunit;

namespace Nsp.Mcp.Tools.Tests;

public sealed class ReadOnlyTableInventoryTests
{
    [Theory]
    [InlineData("Engine Functions - Overboost Cut - Cut Pressure", "Cut Pressure")]
    [InlineData("Engine Configuration - Fuel System - Injectors - Injector 1 - Dead Time", "Dead Time")]
    [InlineData("Fuel Tuning - Target Lambda", "Target Lambda")]
    [InlineData("  Fuel Tuning - Corrections - Cylinder 12 ", "Cylinder 12")]
    [InlineData("Dwell", "Dwell")]
    public void SearchTextIsTheLastPathSegment(string identity, string expected) =>
        Assert.Equal(expected, ReadOnlyTableInventory.SearchTextFor(identity));

    [Theory]
    [InlineData("Engine Functions - Decel - Min RPM", "Decel")]
    [InlineData("Fuel Tuning - Target Lambda", "Fuel Tuning")]
    [InlineData("Dwell", null)]
    public void ParentSearchTextIsTheSecondLastSegment(string identity, string? expected) =>
        Assert.Equal(expected, ReadOnlyTableInventory.ParentSearchTextFor(identity));

    [Fact] public void SlashInsideASegmentIsNotASeparator() =>
        Assert.Equal("Transient TPS Scaling",
            ReadOnlyTableInventory.SearchTextFor("Fuel Tuning - MAP Prediction / Fuel Film - Transient TPS Scaling"));

    [Fact] public void EliteInventoryHoldsThePerInjectorTablesAndIsUnique()
    {
        Assert.True(ReadOnlyTableInventory.IsKnown("engine configuration - fuel system - injectors - injector 1 - flow rate"));
        Assert.True(ReadOnlyTableInventory.IsKnown("Engine Functions - Overboost Cut - Cut Pressure"));
        Assert.False(ReadOnlyTableInventory.IsKnown("Fuel Tuning - Stage 1 - Flow Rate")); // the Nexus R3 location
        var ids = Elite2500Tables.HelpIdentities;
        Assert.Equal(ids.Count, ids.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(ids, id => Assert.False(string.IsNullOrWhiteSpace(ReadOnlyTableInventory.SearchTextFor(id))));
    }

    [Fact] public void InventoryDoesNotMakeATableWritable()
    {
        // Write tools resolve targets through the catalog only.
        var catalog = new TableCatalog(KnownTables.All);
        Assert.Null(catalog.TryGet("Engine Functions - Overboost Cut - Cut Pressure"));
        Assert.Null(catalog.TryGet("Engine Configuration - Fuel System - Injectors - Injector 1 - Dead Time"));
    }

    [Theory]
    [InlineData("Haltech NSP - \"C:\\Maps\\example.e2500-3-10-0.nexmap\"", "Elite 2500")]
    [InlineData("Haltech NSP - \"C:\\Maps\\car.E1500-2-40-1.nexmap\"", "Elite 1500")]
    [InlineData("Haltech NSP - \"C:\\Maps\\something.nexmap\"", null)]
    [InlineData(null, null)]
    public void EcuIsReadFromTheMapFileName(string? title, string? expected) =>
        Assert.Equal(expected, ReadOnlyTableInventory.EcuFromMapTitle(title));
}
