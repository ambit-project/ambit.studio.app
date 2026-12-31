namespace Studio.Billing.Tests;

public sealed class PermissionsTests(TestDatabase database)
{
    /// <summary>A sales manager sees invoices, but does not change them.</summary>
    [Theory]
    [InlineData("sales_manager")]
    [InlineData("sales")]
    [InlineData("admin")]
    public async Task WithoutThePermissionNothingIsWritten(string role)
    {
        await using var person = await Accountant.StartAsync(database, role);
        // Every procedure, so a new one cannot forget the question.
        var procedures = await person.Billing.RowsAsync<string>(
            """
            select format('call billing_app.%I(%s)', p.proname,
                          (select string_agg('null::' || format_type(t, null), ', ')
                           from unnest(coalesce(p.proallargtypes, p.proargtypes::oid[])) t))
            from pg_proc p where p.pronamespace = 'billing_app'::regnamespace and p.prokind = 'p' order by p.proname
            """
        );

        Assert.Equal(13, procedures.Count);
        foreach (var procedure in procedures)
        {
            await person.Billing.AssertRefusedAsync("U1300", procedure);
        }
    }
}
