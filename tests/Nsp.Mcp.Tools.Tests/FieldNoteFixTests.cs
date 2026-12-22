using Nsp.Automation.Core;
using Xunit;

namespace Nsp.Mcp.Tools.Tests;

public sealed class FieldNoteFixTests
{
    [Fact] public void LastResortOnlyAppliesToFullPageHeadingsNotAlreadySearched()
    {
        Assert.Equal("Wiring", NavigationQueries.LastResort("Engine Configuration - Fuel System", ["Fuel System"]));
        Assert.Null(NavigationQueries.LastResort("Engine Configuration - Fuel System - Wiring", ["wiring"]));
        Assert.Null(NavigationQueries.LastResort("Base Fuel Tuning", ["Base"]));
        Assert.Null(NavigationQueries.LastResort(null, ["Fuel"]));
    }
    [Fact] public void EngineConfigurationTriesWiringSecondAndOthersTryItLast()
    {
        Assert.Equal(new[] { "a", "Wiring", "b" }, NavigationQueries.AddLastResort("Engine Configuration - Fuel System", ["a", "b"]));
        Assert.Equal(new[] { "a", "b", "Wiring" }, NavigationQueries.AddLastResort("Sensors - Oil Pressure", ["a", "b"]));
        Assert.Equal(new[] { "a", "b" }, NavigationQueries.AddLastResort("Base Fuel Tuning", ["a", "b"]));
    }
    [Fact] public void IoReportKeepsPinColorNoteAndLabels()
    {
        var rows = IoReportRows.Parse([
            ["Nexus R3"],
            ["Vehicle Speed Input, for Vehicle Speed Drive Train Sensor", "----", " ", "[GY/R], C6", "SPI2"],
            ["[W], A23, CAN 1 H", "CAN1"], ["[B], A11"]]);
        Assert.Equal(new[] { "A11", "A23", "C6" }, rows.Select(r => r.Pin));
        Assert.Equal("CAN 1 H", rows[1].PinNote);
        Assert.Equal("GY/R", rows[2].WireColor);
        Assert.Equal(new[] { "Vehicle Speed Input, for Vehicle Speed Drive Train Sensor", "SPI2" }, rows[2].Labels);
    }
    [Fact] public void SavedNameMayCarryNspVersionTagOnly()
    {
        string[] files = ["draft.nexR3-1-37-0.nexmap", "draft2.nexmap", "draft.old.nexR3-1-37-0.nexmap", "draft.txt"];
        Assert.Equal(new[] { "draft.nexR3-1-37-0.nexmap" }, MapFileNames.Matching("Draft.nexmap", files));
        Assert.Equal(new[] { "draft2.nexmap" }, MapFileNames.Matching("draft2.nexmap", files));
        Assert.Empty(MapFileNames.Matching("other.nexmap", files));
    }
    [Fact] public void FileNamesAreTypedLiterally()
    {
        Assert.Equal("C:\\a {(}1{)} {+}x{%}.nexmap", SendKeysText.Escape("C:\\a (1) +x%.nexmap"));
        Assert.Throws<ArgumentException>(() => SendKeysText.Escape("a\nb"));
    }
    [Fact] public async Task WaitingReadsAreServedInOrderAndExpire()
    {
        var operations = new AutomationOperations();
        var running = operations.TryBegin("slow")!;
        Assert.False(await operations.WaitForTurnAsync(TimeSpan.FromMilliseconds(120)));
        var first = operations.WaitForTurnAsync(TimeSpan.FromSeconds(5));
        var second = operations.WaitForTurnAsync(TimeSpan.FromMilliseconds(400));
        running.Dispose();
        Assert.True(await first);
        using (var lease = operations.TryBegin("first")!) Assert.False(await second);
        Assert.True(await operations.WaitForTurnAsync(TimeSpan.FromSeconds(1)));
    }
    [Fact] public async Task CancelledWaiterLeavesTheQueue()
    {
        var operations = new AutomationOperations();
        var running = operations.TryBegin("slow")!;
        using var stop = new CancellationTokenSource(80);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => operations.WaitForTurnAsync(TimeSpan.FromSeconds(5), stop.Token));
        running.Dispose();
        Assert.True(await operations.WaitForTurnAsync(TimeSpan.FromMilliseconds(200)));
    }
}
