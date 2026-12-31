namespace Studio.Gateway.Tests.Marketing;

/// <summary>The way of a request, and every step that is not on it.</summary>
public sealed class RequestStatesTests(TestDatabase database) : IAsyncLifetime
{
    private static readonly Dictionary<string, string[]> Allowed = new()
    {
        ["new"] = ["update", "take", "cancel"],
        ["in_progress"] = ["take", "submit", "cancel"],
        ["in_review"] = ["accept", "return", "cancel"],
        ["done"] = [],
        ["cancelled"] = [],
    };

    private MarketingPerson _anna = null!;
    private MarketingPerson _iga = null!;

    public static TheoryData<string> States => [.. Allowed.Keys];

    public async ValueTask InitializeAsync()
    {
        _anna = await MarketingPerson.StartAsync(database, "sales");
        _iga = await MarketingPerson.StartAsync(database, "marketing");
    }

    public async ValueTask DisposeAsync()
    {
        await _anna.DisposeAsync();
        await _iga.DisposeAsync();
    }

    [Fact]
    public async Task ARequestGoesFromAnOrderToAnAcceptedPost()
    {
        var request = await _anna.OrderAsync();
        await _iga.DoAsync("take", request);
        await _iga.DoAsync("submit", request, new() { ["result"] = "First text" });
        await _anna.DoAsync("return", request, new() { ["comment"] = " Shorter, please " });
        Assert.Equal($"{_iga.Id}", await OfAsync(request, "assignee_id::text"));
        await _iga.DoAsync("submit", request, new() { ["result"] = "Second text" });
        await _anna.DoAsync("accept", request);

        Assert.Equal(
            "done Second text true",
            await OfAsync(request, "concat_ws(' ', status, result, (closed_at is not null)::text)")
        );
        Assert.Equal(
            [
                "anna: - > new",
                "iga: new > in_progress",
                "iga: in_progress > in_review",
                "anna: in_review > in_progress, Shorter, please",
                "iga: in_progress > in_review",
                "anna: in_review > done",
            ],
            await _anna.Db.RowsAsync<string>(
                """
                select case actor_id when @anna then 'anna' when @iga then 'iga' end || ': '
                       || coalesce(from_status, '-') || ' > ' || to_status || coalesce(', ' || comment, '')
                from marketing_app.request_status_history where request_id = @request order by id
                """,
                new
                {
                    anna = _anna.Id,
                    iga = _iga.Id,
                    request,
                }
            )
        );
    }

    [Theory]
    [MemberData(nameof(States))]
    public async Task OnlyTheStepsOfItsStateArePossible(string state)
    {
        var request = await InStateAsync(state);
        var before = await OfAsync(request, "row(r.*)::text");
        (string Step, MarketingPerson Who, Dictionary<string, object?>? More)[] steps =
        [
            ("update", _anna, await _anna.PostAsync()),
            ("take", _iga, null),
            ("submit", _iga, new() { ["result"] = "Text" }),
            ("accept", _anna, null),
            ("return", _anna, new() { ["comment"] = "Better" }),
            ("cancel", _anna, null),
        ];

        foreach (var (step, who, more) in steps.Where(step => !Allowed[state].Contains(step.Step)))
        {
            await who.AssertRefusedAsync("U1971", null, step, request, more);
        }
        Assert.Equal(before, await OfAsync(request, "row(r.*)::text"));

        // And each of the others is, on a request of its own.
        foreach (var (step, who, more) in steps.Where(step => Allowed[state].Contains(step.Step)))
        {
            await who.DoAsync(step, await InStateAsync(state), more);
        }
    }

    [Fact]
    public async Task ACancelledRequestRemembersWhoWorkedOnIt()
    {
        var request = await InStateAsync("in_progress");
        await _anna.DoAsync("cancel", request);
        Assert.Equal(
            $"cancelled {_iga.Id} true",
            await OfAsync(request, "concat_ws(' ', status, assignee_id, (closed_at is not null)::text)")
        );
    }

    private async Task<Guid> InStateAsync(string state)
    {
        var request = await _anna.OrderAsync();
        if (state == "cancelled")
        {
            await _anna.DoAsync("cancel", request);
        }
        if (state is "in_progress" or "in_review" or "done")
        {
            await _iga.DoAsync("take", request);
        }
        if (state is "in_review" or "done")
        {
            await _iga.DoAsync("submit", request, new() { ["result"] = "Text" });
        }
        if (state == "done")
        {
            await _anna.DoAsync("accept", request);
        }
        Assert.Equal(state, await _anna.StatusAsync(request));
        return request;
    }

    private Task<string> OfAsync(Guid request, string what) =>
        _anna.Db.OneAsync<string>(
            $"select {what} from marketing_app.requests as r where id = @request",
            new { request }
        );
}
