using System.Text.Json;

namespace Nsp.Mcp.Tools;

public enum ToolAccessMode { ReadOnly, Full }

/// <summary>
/// Server-side gate on which tools a client may call. Enforced by the server, so it does not
/// depend on the AI client's approval settings or on a tool's confirm argument.
/// ReadOnly is the default and fails closed: a tool that is not on one of the lists below
/// (including any tool added later) is treated as a write and refused.
/// </summary>
public sealed class ToolAccessPolicy(ToolAccessMode mode)
{
    public const string ConfigKey = "Nsp:AccessMode";
    public const string RefusalCode = "read_only_mode";

    /// <summary>Tools that only read NSP, the audit log or server state.</summary>
    private static readonly HashSet<string> ReadTools = new(StringComparer.Ordinal)
    {
        "nsp_operation_status", "nsp_probe_recovery_state", "nsp_get_app_state", "nsp_open_function_manager",
        "nsp_get_function_state", "nsp_get_io_assignment", "nsp_get_field_value", "nsp_list_validation_errors",
        "nsp_list_tables", "nsp_get_audit_log", "nsp_list_setting_choices", "nsp_get_table_axes", "nsp_read_cell",
        "nsp_read_table_snapshot", "nsp_discover_pages", "nsp_list_settings", "nsp_list_setting_options",
        "nsp_inspect_table", "nsp_discover_tables", "nsp_native_region", "nsp_input_diagnostics", "nsp_inspect_legacy",
        "nsp_inspect_region", "nsp_capture_screenshot", "nsp_probe_ui_tree", "nsp_find_ui_element",
        "nsp_list_process_windows",
    };

    /// <summary>
    /// Tools that move around NSP or back out of something without changing the map: page
    /// navigation, opening a dialog to read it, cancelling a dialog, and worker recovery.
    /// </summary>
    private static readonly HashSet<string> NavigateTools = new(StringComparer.Ordinal)
    {
        "nsp_navigate_to_page", "nsp_step_navigation", "nsp_step_tree_control", "nsp_search_navigation_tree",
        "nsp_open_settings_dialog", "nsp_cancel_dialog", "nsp_cancel_axis_setup", "nsp_cancel_operation",
        "nsp_recover_worker", "nsp_complete_recovery",
    };

    /// <summary>Allowed in ReadOnly only with action=Cancel; OK, Apply and Close can commit.</summary>
    private const string FinishDialogTool = "nsp_finish_settings_dialog";

    public ToolAccessMode Mode => mode;

    /// <summary>Anything other than an explicit "Full" (missing, empty, misspelt) is ReadOnly.</summary>
    public static ToolAccessMode Parse(string? value) =>
        string.Equals(value?.Trim(), "Full", StringComparison.OrdinalIgnoreCase) ? ToolAccessMode.Full : ToolAccessMode.ReadOnly;

    public static ToolAccessPolicy FromConfiguration(string? value) => new(Parse(value));

    /// <summary>Whether the tool is advertised to clients in this mode.</summary>
    public bool IsListed(string toolName) =>
        mode == ToolAccessMode.Full || ReadTools.Contains(toolName) || NavigateTools.Contains(toolName) || toolName == FinishDialogTool;

    /// <summary>Null when the call may proceed, otherwise the reason it is refused.</summary>
    public string? Refusal(string? toolName, IEnumerable<KeyValuePair<string, JsonElement>>? arguments)
    {
        if (mode == ToolAccessMode.Full) return null;
        if (toolName is null) return "The server is in read-only mode and the request named no tool.";
        if (ReadTools.Contains(toolName) || NavigateTools.Contains(toolName)) return null;
        if (toolName == FinishDialogTool)
        {
            var action = arguments?.Where(a => a.Key == "action").Select(a => a.Value)
                .Where(v => v.ValueKind == JsonValueKind.String).Select(v => v.GetString()).FirstOrDefault();
            return string.Equals(action?.Trim(), "Cancel", StringComparison.OrdinalIgnoreCase) ? null
                : "The server is in read-only mode: nsp_finish_settings_dialog is limited to action=Cancel. OK, Apply and Close can commit a change.";
        }
        return $"The server is in read-only mode and '{toolName}' can change NSP or the map. Nothing was sent to NSP. " +
               $"A person at the Windows machine can restart the server with {ConfigKey}=Full to allow edits; do not look for another tool to make this change.";
    }
}
