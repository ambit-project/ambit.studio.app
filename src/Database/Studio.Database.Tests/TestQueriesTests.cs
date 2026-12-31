using System.Data;
using Npgsql;
using Xunit.Sdk;

namespace Studio.Database.Tests;

/// <summary>What the other tests use to ask the database. A mistake here could let them pass without checking anything.</summary>
public sealed class TestQueriesTests(TestDatabase database) : IAsyncLifetime
{
    private NpgsqlConnection _db = null!;

    public async ValueTask InitializeAsync()
    {
        _db = await database.OpenAsync("postgres");
        // They disappear together with the connection.
        await _db.ExecuteAsync(
            """
            create procedure pg_temp.thing_add(p_name text, out p_id uuid, p_size int default null) language plpgsql as $$
            begin
                if p_name is null then
                    raise exception 'Enter a name.' using errcode = 'U1001', column = 'name';
                end if;
                p_id := '00000000-0000-0000-0000-00000000000' || coalesce(p_size, 0);
            end $$;
            create procedure pg_temp.thing_change(p_name text, inout p_row_version bigint, out p_number text) language plpgsql as $$
            begin
                p_row_version := p_row_version + 1;
                p_number := p_name;
            end $$;
            create procedure pg_temp.thing_forget(inout p_row_version bigint) language plpgsql as $$
            begin
                p_row_version := null;
            end $$;
            create procedure pg_temp.thing_touch(p_name text) language plpgsql as $$ begin end $$;
            """
        );
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task AProcedureGetsArgumentsByNameFromAnObjectOrADictionary()
    {
        Assert.Equal(Id(0), await _db.CreateAsync("pg_temp.thing_add", new { name = "a" }));
        Assert.Equal(Id(7), await _db.CreateAsync("pg_temp.thing_add", new { size = 7, name = "a" }));
        Assert.Equal(
            Id(0),
            await _db.CreateAsync(
                "pg_temp.thing_add",
                new Dictionary<string, object?> { ["name"] = "a", ["size"] = null }
            )
        );

        static Guid Id(int last) => Guid.Parse($"00000000-0000-0000-0000-00000000000{last}");
    }

    [Fact]
    public async Task AnAnswerHasEveryResultUnderItsName()
    {
        var answer = await _db.CallAsync("pg_temp.thing_change", new { name = "N/1", row_version = 5L }, "number");

        Assert.Equal("N/1", answer.Get<string>("number"));
        Assert.Equal(6, answer.Get<long>("row_version"));
        Assert.Contains(
            "p_row_version, p_number",
            Assert.Throws<InvalidOperationException>(() => answer.Get<long>("version")).Message
        );
        Assert.Contains(
            "Int64, not String",
            Assert.Throws<InvalidOperationException>(() => answer.Get<string>("row_version")).Message
        );
        // A procedure may give back nothing.
        var nothing = await _db.CallAsync("pg_temp.thing_touch", new { name = "a" });
        Assert.Throws<InvalidOperationException>(() => nothing.Get<Guid>("id"));
    }

    [Fact]
    public async Task ANullIsAnAnswerOnlyWhenTheTypeAllowsIt()
    {
        var forgotten = await _db.CallAsync("pg_temp.thing_forget", new { row_version = 1L });
        Assert.Null(forgotten.Get<long?>("row_version"));
        Assert.Throws<InvalidOperationException>(() => forgotten.Get<long>("row_version"));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _db.ChangeAsync("pg_temp.thing_forget", new { row_version = 1L })
        );

        Assert.Null(await _db.OneAsync<Guid?>("select null::uuid"));
        Assert.Equal([1, null], await _db.RowsAsync<int?>("select * from (values (1), (null)) as t (n)"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _db.OneAsync<string>("select null::text"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _db.RowsAsync<string>("select null::text"));
        await Assert.ThrowsAnyAsync<DataException>(() => _db.OneAsync<Guid>("select null::uuid"));
        await Assert.ThrowsAnyAsync<DataException>(() => _db.RowsAsync<long>("select null::bigint"));
    }

    [Fact]
    public async Task OneMeansExactlyOneRow()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => _db.OneAsync<int>("select 1 where false"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _db.OneAsync<int?>("select 1 where false"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _db.OneAsync<int>("select generate_series(1, 2)"));
        Assert.Empty(await _db.RowsAsync<int>("select 1 where false"));
    }

    [Fact]
    public async Task ValuesComeInTheTypesThatTestsUse()
    {
        var id = Guid.NewGuid();
        var at = new DateTime(2026, 12, 30, 9, 0, 0, DateTimeKind.Utc);
        var day = new DateOnly(2026, 12, 30);

        Assert.Equal(id, await _db.OneAsync<Guid>("select @id", new { id }));
        Assert.Equal(at, await _db.OneAsync<DateTime>("select @at", new { at }));
        Assert.Equal(day, await _db.OneAsync<DateOnly>("select @day", new { day }));
        Assert.Equal(12.50m, await _db.OneAsync<decimal>("select @price", new { price = 12.50m }));
        Assert.True(await _db.OneAsync<bool>("select @text = 'it''s'", new { text = "it's" }));
        Assert.Equal(["b", "a"], await _db.RowsAsync<string>("select unnest(@all)", new { all = new[] { "b", "a" } }));
    }

    [Fact]
    public async Task ARefusalIsCheckedWithItsCodeAndColumn()
    {
        await RefusedAsync("U1001", "name", null);

        await Assert.ThrowsAnyAsync<XunitException>(() => RefusedAsync("U1002", "name", null));
        await Assert.ThrowsAnyAsync<XunitException>(() => RefusedAsync("U1001", null, null));
        await Assert.ThrowsAnyAsync<XunitException>(() => RefusedAsync("U1001", "name", "not refused"));

        Task RefusedAsync(string code, string? column, string? name) =>
            _db.AssertCallRefusedAsync(code, column, "pg_temp.thing_add", new { name }, "id");
    }
}
