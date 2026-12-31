namespace Studio.Delivery.Tests;

public sealed class PermissionsTests(TestDatabase database)
{
    /// <summary>A sales manager sees projects, but does not change them.</summary>
    [Theory]
    [InlineData("sales_manager")]
    [InlineData("sales")]
    [InlineData("admin")]
    public async Task WithoutThePermissionNothingIsWritten(string role)
    {
        await using var person = await ProjectPerson.StartAsync(database, role);
        // Every procedure, so a new one cannot forget the question.
        var procedures = await person.Delivery.RowsAsync<string>(
            """
            select format('call delivery_app.%I(%s)', p.proname,
                          (select string_agg('null::' || format_type(t, null), ', ')
                           from unnest(coalesce(p.proallargtypes, p.proargtypes::oid[])) t))
            from pg_proc p where p.pronamespace = 'delivery_app'::regnamespace and p.prokind = 'p' order by p.proname
            """
        );

        Assert.Equal(9, procedures.Count);
        foreach (var procedure in procedures)
        {
            await person.Delivery.AssertRefusedAsync("U1300", procedure);
        }
    }
}
