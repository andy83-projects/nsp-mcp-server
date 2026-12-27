using System.Reflection;
using System.Text.Json;
using ModelContextProtocol.Server;
using Nsp.Mcp.Tools;
using Xunit;

namespace Nsp.Mcp.Tools.Tests;

public sealed class ToolAccessPolicyTests
{
    private static Dictionary<string, JsonElement> Args(object value) =>
        JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(JsonSerializer.Serialize(value))!;

    [Theory]
    [InlineData(null)] [InlineData("")] [InlineData("ReadOnly")] [InlineData("readonly")]
    [InlineData("full access")] [InlineData("true")] [InlineData("Ful")]
    public void AnythingButExplicitFullIsReadOnly(string? configured) =>
        Assert.Equal(ToolAccessMode.ReadOnly, ToolAccessPolicy.Parse(configured));

    [Theory] [InlineData("Full")] [InlineData("full")] [InlineData(" FULL ")]
    public void ExplicitFullIsFull(string configured) => Assert.Equal(ToolAccessMode.Full, ToolAccessPolicy.Parse(configured));

    [Theory]
    [InlineData("nsp_write_cell")] [InlineData("nsp_write_table_range")] [InlineData("nsp_write_axis_breakpoint")]
    [InlineData("nsp_set_setting")] [InlineData("nsp_set_field_value")] [InlineData("nsp_set_function_enabled")]
    [InlineData("nsp_set_io_assignment")] [InlineData("nsp_select_setting_choice")] [InlineData("nsp_activate_setting_action")]
    [InlineData("nsp_save_map")] [InlineData("nsp_open_map")]
    // Generic input tools can reach anything on screen, including connect and upload.
    [InlineData("nsp_act_on_ui_element")] [InlineData("nsp_invoke_ui_element")] [InlineData("nsp_click_in_screenshot")]
    [InlineData("nsp_send_keyboard_shortcut")]
    public void ReadOnlyRefusesAndHidesWrites(string tool)
    {
        var policy = new ToolAccessPolicy(ToolAccessMode.ReadOnly);
        Assert.NotNull(policy.Refusal(tool, Args(new { confirm = true })));
        Assert.False(policy.IsListed(tool));
        Assert.Null(new ToolAccessPolicy(ToolAccessMode.Full).Refusal(tool, null));
        Assert.True(new ToolAccessPolicy(ToolAccessMode.Full).IsListed(tool));
    }

    [Theory]
    [InlineData("nsp_get_app_state")] [InlineData("nsp_read_table_snapshot")] [InlineData("nsp_list_settings")]
    [InlineData("nsp_get_audit_log")] [InlineData("nsp_capture_screenshot")]
    [InlineData("nsp_navigate_to_page")] [InlineData("nsp_open_settings_dialog")] [InlineData("nsp_cancel_dialog")]
    [InlineData("nsp_recover_worker")] [InlineData("nsp_operation_status")] [InlineData("nsp_cancel_operation")]
    public void ReadOnlyAllowsReadsNavigationAndRecovery(string tool)
    {
        var policy = new ToolAccessPolicy(ToolAccessMode.ReadOnly);
        Assert.Null(policy.Refusal(tool, null));
        Assert.True(policy.IsListed(tool));
    }

    [Fact] public void UnknownOrFutureToolsFailClosed()
    {
        var policy = new ToolAccessPolicy(ToolAccessMode.ReadOnly);
        Assert.NotNull(policy.Refusal("nsp_upload_to_ecu", null));
        Assert.NotNull(policy.Refusal("NSP_GET_APP_STATE", null)); // names are exact
        Assert.NotNull(policy.Refusal(null, null));
        Assert.False(policy.IsListed("nsp_upload_to_ecu"));
    }

    [Theory]
    [InlineData("Cancel", true)] [InlineData("cancel", true)]
    [InlineData("OK", false)] [InlineData("Apply", false)] [InlineData("Close", false)] [InlineData("", false)]
    public void FinishDialogIsCancelOnlyInReadOnly(string action, bool allowed)
    {
        var policy = new ToolAccessPolicy(ToolAccessMode.ReadOnly);
        Assert.Equal(allowed, policy.Refusal("nsp_finish_settings_dialog", Args(new { action, confirm = true })) is null);
    }

    [Fact] public void FinishDialogWithoutAStringActionIsRefused()
    {
        var policy = new ToolAccessPolicy(ToolAccessMode.ReadOnly);
        Assert.NotNull(policy.Refusal("nsp_finish_settings_dialog", null));
        Assert.NotNull(policy.Refusal("nsp_finish_settings_dialog", Args(new { action = 1 })));
    }

    /// <summary>Ties the lists to the tools' own annotations for the tool classes this test project can load.</summary>
    [Fact] public void PolicyAgreesWithToolAnnotations()
    {
        var policy = new ToolAccessPolicy(ToolAccessMode.ReadOnly);
        var tools = typeof(TableTools).Assembly.GetTypes().SelectMany(t => t.GetMethods())
            .Select(m => m.GetCustomAttribute<McpServerToolAttribute>()).Where(a => a?.Name is not null).ToList();
        Assert.NotEmpty(tools);
        string[] navigation = ["nsp_cancel_operation"];
        foreach (var tool in tools)
        {
            var allowed = policy.Refusal(tool!.Name, null) is null;
            if (tool.ReadOnly) Assert.True(allowed, tool.Name + " is annotated ReadOnly but refused");
            else Assert.True(!allowed || navigation.Contains(tool.Name), tool.Name + " is not annotated ReadOnly but allowed");
        }
    }
}
