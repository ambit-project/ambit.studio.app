using System.Net;
using System.Text.Json;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace Studio.SystemTests;

/// <summary>An agent with the key of a person, all the way from its client to the database and back.</summary>
public sealed class AgentTests(TestDatabase database) : IAsyncLifetime
{
    private const string Address = "/mcp";

    private readonly StudioSystem _system = new(database);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _system.DisposeAsync();

    /// <summary>
    /// The whole list on purpose. Accounts, issuing and correcting invoices, payments, sending an offer to a client and deleting
    /// must never be here.
    /// </summary>
    [Fact]
    public async Task TheseAreAllTheTools()
    {
        string[] reading =
        [
            "billing_invoices_list",
            "crm_activities_list",
            "crm_companies_list",
            "crm_contacts_list",
            "crm_leads_list",
            "crm_leads_without_next_step_list",
            "crm_notes_list",
            "crm_offers_list",
            "crm_people_list",
            "crm_sales_actions_list",
            "crm_sales_by_month",
            "delivery_project_services_list",
            "delivery_projects_list",
            "presales_prospects_list",
            "who_am_i",
        ];
        string[] changing =
        [
            "crm_action_log",
            "crm_activity_complete",
            "crm_activity_create",
            "crm_lead_change_stage",
            "crm_note_create",
        ];
        var person = await _system.AddPersonAsync("sales_manager", "delivery", "accountant");

        await using var full = await ConnectAsync(await database.AddPersonalKeyAsync(person));
        var tools = await full.ListToolsAsync(cancellationToken: Now);
        Assert.Equal(reading, NamesOf(tools.Where(tool => tool.ProtocolTool.Annotations!.ReadOnlyHint is true)));
        Assert.Equal(changing, NamesOf(tools.Where(tool => tool.ProtocolTool.Annotations!.ReadOnlyHint is false)));

        await using var careful = await ConnectAsync(await database.AddPersonalKeyAsync(person, readOnly: true));
        Assert.Equal(reading, NamesOf(await careful.ListToolsAsync(cancellationToken: Now)));
    }

    [Fact]
    public async Task APersonHasOnlyTheToolsOfTheirModules()
    {
        await using var agent = await ConnectAsync(
            await database.AddPersonalKeyAsync(await _system.AddPersonAsync("marketing"))
        );

        Assert.Equal(["who_am_i"], NamesOf(await agent.ListToolsAsync(cancellationToken: Now)));
        var error = await Assert.ThrowsAsync<McpProtocolException>(async () =>
            await CallAsync(agent, "crm_leads_list")
        );
        Assert.Contains("There is no tool crm_leads_list", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ASalesPersonSeesOnlyTheirOwnLeads()
    {
        var anna = await _system.AddPersonAsync("sales");
        var bruno = await _system.AddPersonAsync("sales");
        var lead = await AddLeadAsync(anna, "Lead of Anna");

        await using var own = await ConnectAsync(await database.AddPersonalKeyAsync(anna));
        await using var other = await ConnectAsync(await database.AddPersonalKeyAsync(bruno));

        Assert.Equal(1, (await ReadAsync(own, "crm_leads_list")).GetProperty("items").GetArrayLength());
        Assert.Equal(1, (await ReadAsync(own, "crm_leads_list", ("id", lead))).GetProperty("items").GetArrayLength());
        Assert.Equal(0, (await ReadAsync(other, "crm_leads_list", ("id", lead))).GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task AnAgentKnowsForWhomItWorks()
    {
        var anna = await _system.AddPersonAsync("sales");
        await using var agent = await ConnectAsync(await database.AddPersonalKeyAsync(anna, readOnly: true));

        var answer = await ReadAsync(agent, "who_am_i");

        Assert.Equal(anna.Id, answer.GetProperty("id").GetGuid());
        Assert.False(answer.GetProperty("mayChange").GetBoolean());
        Assert.InRange(
            answer.GetProperty("now").GetDateTimeOffset(),
            DateTimeOffset.UtcNow.AddMinutes(-1),
            DateTimeOffset.UtcNow.AddMinutes(1)
        );
        Assert.Contains("who_am_i", agent.ServerInstructions, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null, 20)]
    [InlineData(5, 5)]
    [InlineData(200, 50)]
    public async Task ThereIsALimitOfRows(int? asked, int given)
    {
        var anna = await _system.AddPersonAsync("sales");
        await using (var admin = await database.OpenAsync("postgres"))
        {
            await admin.ActAsAsync(anna.Id);
            await admin.ExecuteAsync(
                """
                insert into crm.activities (kind, title, assignee_id, starts_at)
                select 'task', 'Task ' || n, @anna, now() - interval '1 hour' from generate_series(1, 60) n
                """,
                new { anna = anna.Id }
            );
        }
        await using var agent = await ConnectAsync(await database.AddPersonalKeyAsync(anna));

        var page = await ReadAsync(
            agent,
            "crm_activities_list",
            ("assigneeId", anna.Id),
            ("isOverdue", true),
            ("pageSize", asked)
        );

        Assert.Equal(
            (true, given),
            (page.GetProperty("hasMore").GetBoolean(), page.GetProperty("items").GetArrayLength())
        );
    }

    [Fact]
    public async Task AChangeIsOfThePersonAndTheHistorySaysThatAnAgentMadeIt()
    {
        var anna = await _system.AddPersonAsync("sales");
        var lead = await AddLeadAsync(anna, "Lead for an agent");
        await using var agent = await ConnectAsync(await database.AddPersonalKeyAsync(anna));
        var version = (await ReadAsync(agent, "crm_leads_list", ("id", lead)))
            .GetProperty("items")[0]
            .GetProperty("rowVersion")
            .GetInt64();

        await ReadAsync(agent, "crm_lead_change_stage", ("id", lead), ("stage", "contacted"), ("rowVersion", version));

        var browser = await _system.SignInAsync(anna);
        using var answer = await browser.SendAsync(HttpMethod.Get, $"/api/crm/lead-changes?leadId={lead}&sort=id");
        var changes = await answer.Content.ReadFromJsonAsync<JsonElement>(Now);
        Assert.Equal(
            [(anna.Id, null), (anna.Id, "agent")],
            changes
                .GetProperty("items")
                .EnumerateArray()
                .Select(one => (one.GetProperty("actorId").GetGuid(), one.GetProperty("source").GetString()))
        );

        // The version from before the change.
        var refused = await CallAsync(
            agent,
            "crm_lead_change_stage",
            ("id", lead),
            ("stage", "offer"),
            ("rowVersion", version)
        );
        Assert.True(refused.IsError);
        Assert.EndsWith("Code: U1901.", TextOf(refused), StringComparison.Ordinal);
        Assert.Matches("^[A-Z][^{}]+\\. ", TextOf(refused));
    }

    [Fact]
    public async Task TheDatabaseRefusesAChangeWithAKeyThatOnlyReads()
    {
        var anna = await _system.AddPersonAsync("sales");
        var key = await database.AddPersonalKeyAsync(anna, readOnly: true);
        await using var agent = await ConnectAsync(key);

        await Assert.ThrowsAsync<McpProtocolException>(async () =>
            await CallAsync(
                agent,
                "crm_activity_create",
                ("kind", "task"),
                ("title", "X"),
                ("startsAt", DateTime.UtcNow)
            )
        );

        // Also when somebody forgets to take the tool off the list.
        var (status, body) = await _system.AskCrmAsync(
            key.Hash,
            "activity-create",
            new
            {
                kind = "task",
                title = "X",
                startsAt = DateTime.UtcNow,
            }
        );
        Assert.Equal(403, status);
        Assert.Contains("only read", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AKeyOpensNothingButTheAddressForAgents()
    {
        var person = await _system.AddPersonAsync("admin", "sales_manager");
        var key = await database.AddPersonalKeyAsync(person);
        using var client = _system.OpenClient();

        foreach (
            var path in (string[])["/api/accounts", "/api/crm/leads", "/api/auth/me", $"/api/profiles/{person.Id}"]
        )
        {
            Assert.Equal(
                HttpStatusCode.Unauthorized,
                await StatusAsync(HttpMethod.Get, path, "Authorization", $"Bearer {key.Text}")
            );
            Assert.Equal(
                HttpStatusCode.Unauthorized,
                await StatusAsync(HttpMethod.Get, path, "X-Session-Hash", Convert.ToHexStringLower(key.Hash))
            );
            // Neither as a session.
            Assert.Equal(
                HttpStatusCode.Unauthorized,
                await StatusAsync(HttpMethod.Get, path, "Cookie", $"__Host-studio.session={key.Text}")
            );
        }
        Assert.Equal(
            HttpStatusCode.Forbidden,
            await StatusAsync(HttpMethod.Post, "/api/crm/lead-win", "Authorization", $"Bearer {key.Text}")
        );
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            await StatusAsync(HttpMethod.Post, "/api/admin/contract-reload", "X-Admin", key.Text)
        );
        Assert.Empty(_system.Forwarded);

        async Task<HttpStatusCode> StatusAsync(HttpMethod method, string path, string header, string value)
        {
            using var request = new HttpRequestMessage(method, path);
            request.Headers.Add(header, value);
            using var answer = await client.SendAsync(request, Now);
            return answer.StatusCode;
        }
    }

    [Fact]
    public async Task ASessionOrAKeyOfAProgramDoesNotOpenTheAddressForAgents()
    {
        var person = await _system.AddPersonAsync("admin", "sales_manager");
        var browser = await _system.SignInAsync(person);

        using var withCookie = await browser.SendAsync(HttpMethod.Post, Address, new { });
        using var withToken = await browser.SendAsync(
            HttpMethod.Post,
            Address,
            new { },
            ("Authorization", $"Bearer {browser.Token}")
        );
        using var withHash = await _system
            .OpenBrowser()
            .SendAsync(
                HttpMethod.Post,
                Address,
                new { },
                ("X-Session-Hash", Convert.ToHexStringLower(person.TokenHash))
            );
        using var listening = await browser.SendAsync(HttpMethod.Get, Address);
        using var signingIn = await browser.SendAsync(HttpMethod.Get, "/.well-known/oauth-protected-resource");

        Assert.Equal(HttpStatusCode.Unauthorized, withCookie.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, withToken.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, withHash.StatusCode);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, listening.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, signingIn.StatusCode);
        Assert.Empty(_system.Forwarded);
    }

    [Fact]
    public async Task ABlockedPersonHasNoAgentFromTheNextRequest()
    {
        var anna = await _system.AddPersonAsync("sales");
        await using var agent = await ConnectAsync(await database.AddPersonalKeyAsync(anna));
        await ReadAsync(agent, "who_am_i");
        await using var admin = await database.OpenAsync("postgres");
        await admin.ActAsAsync(anna.Id);

        await admin.ExecuteAsync("update auth.users set is_active = false where id = @id", new { id = anna.Id });

        await Assert.ThrowsAnyAsync<Exception>(async () => await CallAsync(agent, "who_am_i"));
    }

    [Fact]
    public async Task ServicesGetOnlyTheHashAndNothingLogsTheKey()
    {
        var anna = await _system.AddPersonAsync("sales");
        var key = await database.AddPersonalKeyAsync(anna);
        await using var agent = await ConnectAsync(key);

        await CallAsync(agent, "crm_companies_list", ("q", "a very private question"));

        Assert.NotEmpty(_system.Forwarded);
        Assert.All(_system.Forwarded, request =>
        {
            Assert.Null(request.Headers.Authorization);
            Assert.Equal([Convert.ToHexStringLower(key.Hash)], request.Headers.GetValues("X-Session-Hash"));
        });
        var log = string.Join('\n', _system.Log);
        Assert.Contains("An agent used crm_companies_list, with the answer 200", log, StringComparison.Ordinal);
        Assert.DoesNotContain(key.Text[4..], log, StringComparison.Ordinal);
        Assert.DoesNotContain(Convert.ToHexString(key.Hash), log, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task WithoutOneServiceTheToolsOfTheOthersWork()
    {
        await using var system = new StudioSystem(database, silent: "billing");
        var person = await system.AddPersonAsync("sales", "accountant");
        await using var agent = await ConnectAsync(await database.AddPersonalKeyAsync(person), system);

        var names = NamesOf(await agent.ListToolsAsync(cancellationToken: Now));

        Assert.Contains("crm_leads_list", names);
        Assert.DoesNotContain("billing_invoices_list", names);
    }

    private static CancellationToken Now => TestContext.Current.CancellationToken;

    private Task<McpClient> ConnectAsync(TestKey key, StudioSystem? system = null) =>
        McpClient.CreateAsync(
            new HttpClientTransport(
                new HttpClientTransportOptions
                {
                    Endpoint = new Uri($"https://localhost{Address}"),
                    TransportMode = HttpTransportMode.StreamableHttp,
                    AdditionalHeaders = new Dictionary<string, string> { ["Authorization"] = $"Bearer {key.Text}" },
                },
                (system ?? _system).OpenClient(),
                ownsHttpClient: true
            ),
            cancellationToken: Now
        );

    private async Task<Guid> AddLeadAsync(Person person, string title)
    {
        var browser = await _system.SignInAsync(person);
        var company = await CreateAsync(
            browser,
            "company-create",
            new { name = $"Company {Guid.NewGuid():N}", countryCode = "PL" }
        );
        return await CreateAsync(
            browser,
            "lead-create",
            new
            {
                companyId = company,
                title,
                estimatedValue = 1000,
                currencyCode = "PLN",
            }
        );
    }

    private static async Task<Guid> CreateAsync(Browser browser, string procedure, object body)
    {
        using var answer = await browser.SendAsync(HttpMethod.Post, $"/api/crm/{procedure}", body);
        var text = await answer.Content.ReadAsStringAsync(Now);
        Assert.True(answer.IsSuccessStatusCode, text);
        return JsonElement.Parse(text).GetProperty("id").GetGuid();
    }

    private static string[] NamesOf(IEnumerable<McpClientTool> tools) =>
        [.. tools.Select(tool => tool.Name).Order(StringComparer.Ordinal)];

    private static async Task<CallToolResult> CallAsync(
        McpClient agent,
        string tool,
        params (string Name, object? Value)[] arguments
    ) =>
        await agent.CallToolAsync(
            tool,
            arguments.ToDictionary(argument => argument.Name, argument => argument.Value),
            cancellationToken: Now
        );

    private static async Task<JsonElement> ReadAsync(
        McpClient agent,
        string tool,
        params (string Name, object? Value)[] arguments
    )
    {
        var result = await CallAsync(agent, tool, arguments);
        Assert.True(result.IsError is not true, TextOf(result));
        return JsonElement.Parse(TextOf(result));
    }

    private static string TextOf(CallToolResult result) =>
        Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text;
}
