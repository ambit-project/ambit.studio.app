using ModelContextProtocol.Protocol;
using Studio.Mcp.Services;

namespace Studio.Mcp.Tools;

/// <summary>An operation of a service that the database marks with <c>@tool</c>.</summary>
/// <param name="IsReading">A view or a function. Everything else changes something.</param>
internal sealed record ServiceTool(ServiceModule Module, string Path, bool IsReading, Tool Tool);
