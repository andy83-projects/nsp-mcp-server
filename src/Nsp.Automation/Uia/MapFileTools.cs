using System.ComponentModel;
using System.IO;
using System.Text.Json;
using System.Windows.Automation;
using ModelContextProtocol.Server;
using Nsp.Audit;
using Nsp.Automation.Core;
using Nsp.Automation.WindowManager;

namespace Nsp.Automation.Uia;

[McpServerToolType]
public sealed class MapFileTools(NspWindowLocator locator, NspAppDriverOptions options, AuditLogger audit)
{
    private const string SaveTitle = "Save Map As";
    private const string ReportTitle = "IO Report (List of all Wiring Allocations)";
    private AutomationElement Main => locator.Locate(options.ExpectedOpenFileName).Window;

    [McpServerTool(Name = "nsp_save_map_as", Destructive = true)]
    [Description("Save the open map under a new full .nexmap path (File > Save As), then verify NSP's title and that the file exists. The folder must exist. NSP may add its version tag to the name; use the returned savedPath. Never overwrites an existing file. NSP must be disconnected. Later saves go to the new file. Requires confirm=true; no upload.")]
    public async Task<object> SaveMapAs(string filePath, bool confirm)
    {
        string? before = null, after = null, saved = null, error = null;
        var saveAttempted = false;
        try
        {
            var path = Path.GetFullPath(filePath);
            if (!path.EndsWith(".nexmap", StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("The file name must end in .nexmap.");
            var folder = Path.GetDirectoryName(path)!;
            if (!Directory.Exists(folder)) throw new ArgumentException("The destination folder does not exist.");
            // NSP can insert its version tag: "name.nexmap" becomes "name.nexR3-1-37-0.nexmap".
            if (MapFileNames.Matching(Path.GetFileName(path), Directory.EnumerateFiles(folder).Select(f => Path.GetFileName(f))).Length != 0)
                throw new ArgumentException("A map with that name already exists. Choose a new name; nothing was saved.");
            lock (MenuNavigator.InteractionLock)
            {
                var main = Main;
                before = main.Current.Name;
                LiveUi.RequireOffline(main);
                OwnedWindows.DefaultInput(LiveUi.Handle(main));
                if (confirm)
                {
                    OperationContext.Checkpoint("Opening Save As");
                    var menu = LiveUi.Scope(main, "MainMenuStrip");
                    LiveUi.Click(main, LiveUi.Unique(menu, null, "File", "MenuItem"));
                    Thread.Sleep(200);
                    LiveUi.Click(main, LiveUi.Unique(menu, null, "Save As", "MenuItem"));
                    var dialog = SettingsUi.WaitDialog(main, "owned-title:" + SaveTitle, SaveTitle);
                    using var deferred = OperationContext.DeferCancellation();
                    try
                    {
                        // This dialog ignores a name set through ValuePattern and saves its
                        // own default instead. Real keystrokes update the name it uses.
                        var edit = LiveUi.Unique(dialog, "1001", null, "Edit");
                        edit.SetFocus();
                        MenuNavigator.SendKeysToWindow(dialog, "^a" + SendKeysText.Escape(path));
                        Thread.Sleep(300);
                        if (!string.Equals(LiveUi.Value(edit), path, StringComparison.OrdinalIgnoreCase))
                            throw new InvalidOperationException("The typed file name did not read back exactly; nothing was saved.");
                        saveAttempted = true;
                        LiveUi.Click(main, LiveUi.Unique(dialog, "1", null, "Button"));
                    }
                    catch
                    {
                        if (!saveAttempted) MenuNavigator.SendKeysToWindow(dialog, "{ESC}");
                        throw;
                    }
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    while (saved is null && watch.Elapsed < TimeSpan.FromSeconds(10))
                    {
                        Thread.Sleep(200);
                        after = locator.LocateNative().Title;
                        saved = MapFileNames.Matching(Path.GetFileName(path), Directory.EnumerateFiles(folder).Select(f => Path.GetFileName(f)))
                            .Select(name => Path.Combine(folder, name))
                            .SingleOrDefault(full => after.Contains("\"" + full + "\"", StringComparison.OrdinalIgnoreCase));
                    }
                    if (saved is null) throw new InvalidOperationException("NSP did not confirm the requested file. Check which file it saved before continuing.");
                    if (!string.IsNullOrWhiteSpace(options.ExpectedOpenFileName)) options.ExpectedOpenFileName = Path.GetFileName(saved);
                }
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or ElementNotAvailableException or IOException or NspWindowNotFoundException)
        { error = ex.Message; }
        await audit.AppendAsync(new AuditLogEntry
        {
            Timestamp = DateTimeOffset.UtcNow, ToolName = "nsp_save_map_as", DryRun = !confirm, Success = error is null, DriverUsed = "uia",
            InputsJson = JsonSerializer.Serialize(new { filePath }), BeforeValueJson = JsonSerializer.Serialize(before),
            AfterValueJson = JsonSerializer.Serialize(new { title = after, saved }), ErrorMessage = error,
        });
        return new { success = error is null, dryRun = !confirm, titleBefore = before, titleAfter = after, savedPath = saved, saveAttempted, errorMessage = error };
    }

    [McpServerTool(Name = "nsp_read_io_report", ReadOnly = true)]
    [Description("Read every ECU pin from NSP's IO Report: pin, Haltech wire color code, and the row's labels (resource and any assigned function). Opens and closes the report; no edit, save or upload. A disabled function shows no assignment, even if its page has a pin selected.")]
    public object ReadIoReport()
    {
        lock (MenuNavigator.InteractionLock)
        {
            var main = Main;
            OwnedWindows.DefaultInput(LiveUi.Handle(main));
            MenuNavigator.SendKeysToWindow(main, "{F2}");
            var dialog = SettingsUi.WaitDialog(main, "owned-title:" + ReportTitle, ReportTitle);
            try
            {
                OperationContext.Checkpoint("Reading IO Report");
                IoReportRow[] rows = [];
                for (var attempt = 0; attempt < 20; attempt++)
                {
                    var next = IoReportRows.Parse(LiveUi.NativeLabels(dialog).GroupBy(l => l.Parent).Select(g => g.Select(l => l.Text)));
                    if (next.Length > 0 && next.Length == rows.Length) { rows = next; break; }
                    rows = next;
                    Thread.Sleep(250); // the list fills in after the window opens
                }
                if (rows.Length == 0) throw new InvalidOperationException("The IO Report opened but no pin rows could be read.");
                return new { success = true, map = main.Current.Name, pinCount = rows.Length, pins = rows };
            }
            finally { MenuNavigator.SendKeysToWindow(dialog, "{ESC}"); }
        }
    }
}
