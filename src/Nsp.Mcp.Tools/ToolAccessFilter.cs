using System.Text.Json;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace Nsp.Mcp.Tools;

/// <summary>Request filters that apply a <see cref="ToolAccessPolicy"/> before any tool code runs.</summary>
public static class ToolAccessFilter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>Refuses a blocked call. Register it first so it runs before the operation gate.</summary>
    public static McpRequestFilter<CallToolRequestParams, CallToolResult> CreateCall(ToolAccessPolicy policy) => next => async (context, token) =>
    {
        var refusal = policy.Refusal(context.Params?.Name, context.Params?.Arguments);
        if (refusal is null) return await next(context, token);
        return new CallToolResult
        {
            IsError = true,
            Content = [new TextContentBlock { Text = JsonSerializer.Serialize(new { success = false, errorCode = ToolAccessPolicy.RefusalCode,
                accessMode = policy.Mode.ToString(), tool = context.Params?.Name, errorMessage = refusal }, JsonOptions) }],
        };
    };

    /// <summary>Hides blocked tools from tools/list, so a client is not offered what it cannot call.</summary>
    public static McpRequestFilter<ListToolsRequestParams, ListToolsResult> CreateList(ToolAccessPolicy policy) => next => async (context, token) =>
    {
        var result = await next(context, token);
        if (policy.Mode != ToolAccessMode.Full)
            result.Tools = result.Tools.Where(tool => policy.IsListed(tool.Name)).ToList();
        return result;
    };
}
