using System.Text.Json;
using ModelContextProtocol.Protocol;
using Studio.Shared.Sessions;

namespace Studio.Mcp.Tools;

/// <summary>What an agent cannot know by itself: on whose behalf it works, and what time it is.</summary>
internal static class WhoAmI
{
    public const string Name = "who_am_i";

    /// <summary>In which the database counts days.</summary>
    private const string TimeZone = "Europe/Warsaw";

    public static Tool Tool { get; } =
        new()
        {
            Name = Name,
            Description =
                "The person on whose behalf you work, with their id for filters such as ownerId and assigneeId, what they may do, "
                + "and the present time. Call it before a question about me, my, today or this month.",
            InputSchema = JsonElement.Parse("""{"type":"object","properties":{},"additionalProperties":false}"""),
            Annotations = new ToolAnnotations
            {
                ReadOnlyHint = true,
                DestructiveHint = false,
                OpenWorldHint = false,
            },
        };

    public static CallToolResult Answer(CurrentUser person, DateTimeOffset now) =>
        ToolCaller.Succeeded(
            JsonSerializer.Serialize(
                new
                {
                    person.Id,
                    person.Name,
                    person.Login,
                    person.Permissions,
                    MayChange = !person.IsReadOnly,
                    Now = TimeZoneInfo.ConvertTime(now, TimeZoneInfo.FindSystemTimeZoneById(TimeZone)),
                    TimeZone,
                },
                JsonSerializerOptions.Web
            )
        );
}
