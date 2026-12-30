using Studio.Seed.Database;
using Studio.Seed.Samples;

namespace Studio.Seed.Steps;

/// <summary>Projects with services. One project is one transaction, and one that is already there is left alone.</summary>
internal sealed class ProjectsSeed(DateTime now) : ISeedStep
{
    public string Name => "Projects with services";

    public async Task<(int Added, int Existing)> RunAsync(SeedDatabase database)
    {
        var (added, existing) = (0, 0);
        foreach (var project in SampleProjects.Make(now))
        {
            var company = SampleCompanies.All[project.Company];
            await database.WriteAsync(SeedDatabase.Auth, Guid.Empty, async work =>
            {
                var actor = await work.OneAsync<Guid>(
                    "select id from auth.users where login = @Login",
                    AccountsSeed.Delivery
                );
                await work.ActAsync(SeedDatabase.Crm, actor);
                // By the number, because a person could have changed the name.
                var client = await work.OneAsync<Guid>(
                    "select id from crm_app.companies where tax_id = @TaxId and country_code = @Country",
                    company
                );
                await work.BecomeAsync(SeedDatabase.Delivery);
                switch (await FindAsync(work, client, project))
                {
                    case "client":
                        await AddAsync(work, client, project, company.Domain);
                        added++;
                        break;
                    case "project":
                        existing++;
                        break;
                }
            });
        }
        return (added, existing);
    }

    private static Task<string> FindAsync(SeedDatabase database, Guid client, SampleProject project) =>
        database.OneAsync<string>(
            """
            select case
                when exists (select from delivery_app.projects where client_id = @client and name = @Name) then 'project'
                when exists (select from delivery_app.clients where id = @client and is_active) then 'client'
                else 'nothing' end
            """,
            new { client, project.Name }
        );

    private async Task AddAsync(SeedDatabase database, Guid client, SampleProject project, string domain)
    {
        var id = await database.CallAsync<Guid>(
            """
            call delivery_app.project_create(p_client_id => @client, p_name => @Name, p_id => null, p_starts_on => @from,
                                             p_ends_on => @to)
            """,
            new
            {
                client,
                project.Name,
                from = DateOnly.FromDateTime(project.Created),
                to = DateOnly.FromDateTime(project.Created.AddDays(project.Days)),
            }
        );
        foreach (var service in project.Services)
        {
            await AddServiceAsync(database, id, service, project, domain);
        }

        var version = await database.OneAsync<long>(
            "select row_version from delivery_app.projects where id = @id",
            new { id }
        );
        foreach (var (status, _) in project.Moves)
        {
            version = await database.CallAsync<long>(
                "call delivery_app.project_change_status(p_id => @id, p_status => @status, p_row_version => @version)",
                new
                {
                    id,
                    status,
                    version,
                }
            );
        }

        DateTime[] times = [project.Created, .. project.Moves.Select(move => move.At)];
        await database.MoveToPastAsync(SeedDatabase.Delivery, "delivery.projects", id, times);
        await database.MoveStagesToPastAsync("delivery.project_status_history", "project_id", id, times);
        foreach (
            var service in await database.AllAsync<Guid>(
                "select id from delivery_app.project_services where project_id = @id",
                new { id }
            )
        )
        {
            // The second time is only for those that have ended together with the project.
            await database.MoveToPastAsync(
                SeedDatabase.Delivery,
                "delivery.project_services",
                service,
                [project.Created, times[^1]]
            );
        }
        // A period is charged when the service is added, and work when it is finished. That was just before the project ended.
        await database.ExecuteAsync(
            """
            update delivery.charges c
            set created_at = case when c.period is null then @last else @first end,
                period = case when s.billing = 'monthly'
                              then daterange(@from, (@from + interval '1 month')::date) else c.period end
            from delivery.project_services s where s.id = c.service_id and s.project_id = @id
            """,
            new
            {
                id,
                first = times[0],
                last = times[^1],
                // The first month begins with the project, and not just before the next renewal.
                from = DateOnly.FromDateTime(times[0]),
            }
        );
    }

    private async Task AddServiceAsync(
        SeedDatabase database,
        Guid project,
        SampleService service,
        SampleProject whole,
        string domain
    )
    {
        var id = await database.CallAsync<Guid>(
            """
            call delivery_app.service_add(p_project_id => @project, p_kind => @Kind, p_name => @Name, p_net_price => @Price,
                                          p_billing => @Billing, p_id => null, p_domain_name => @domain, p_renews_on => @renewsOn)
            """,
            new
            {
                project,
                service.Kind,
                service.Name,
                service.Price,
                service.Billing,
                domain = service.IsDomain ? domain : null,
                renewsOn = service.RenewsIn is { } days ? DateOnly.FromDateTime(now.AddDays(days)) : (DateOnly?)null,
            }
        );
        // Cancelling the project does it by itself.
        if (service.Billing == "one_time" && whole is { Moves: [.., { Stage: "done" }] })
        {
            var version = await database.OneAsync<long>(
                "select row_version from delivery_app.project_services where id = @id",
                new { id }
            );
            await database.ExecuteAsync("call delivery_app.service_finish(@id, @version)", new { id, version });
        }
    }
}
