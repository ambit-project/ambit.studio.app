namespace App.SqlContract.Catalog;

/// <summary>Makes the contract from the catalog, or says everything that is wrong with it.</summary>
internal sealed class ContractBuilder
{
    private static readonly string[] Paging = ["page", "pageSize", "after", "sort", "desc"];

    private readonly RawCatalog _raw;
    private readonly List<string> _problems = [];

    private ContractBuilder(RawCatalog raw) => _raw = raw;

    public static IReadOnlyList<ContractObject> Build(RawCatalog raw, IEnumerable<SqlContractModule> modules)
    {
        var builder = new ContractBuilder(raw);
        List<ContractObject> objects = [.. modules.SelectMany(builder.BuildModule)];
        return builder._problems.Count == 0 ? objects : throw new InvalidContractException(builder._problems);
    }

    private IEnumerable<ContractObject> BuildModule(SqlContractModule module)
    {
        if (!_raw.Schemas.Contains(module.Schema))
        {
            _problems.Add($"{module.Schema}: there is no such schema.");
        }
        // Sorted here, because each database may sort in its own way.
        foreach (
            var named in _raw
                .Objects.Where(found => found.Schema == module.Schema)
                .GroupBy(found => found.Name)
                .OrderBy(named => named.Key, StringComparer.Ordinal)
        )
        {
            var found = named.First();
            Require(named.Count() == 1, found, "there are more objects with this name. Drop the old signature.");
            Require(
                !found.OwnerSkipsRowSecurity,
                found,
                $"it belongs to {found.Owner}, who skips row-level security, and so would everybody who uses it."
            );
            Require(found.IsUsable, found, "this service has no right to use it.");
            var built = found.Kind == 'v' ? BuildView(module, found) : BuildRoutine(module, found);
            Require(
                !built.IsTool || built.Description is not null,
                found,
                "a tool needs a sentence after @tool, because an agent chooses by it."
            );
            yield return built;
        }
    }

    private ContractObject BuildView(SqlContractModule module, RawObject found)
    {
        var origins = ViewTree.Origins(found.ViewTree);
        List<ContractColumn> columns =
        [
            .. _raw.Columns[found.Id]
                .Select(
                    (column, index) =>
                        new ContractColumn(
                            column.Name,
                            TypeOf(column.Type, column.Modifier),
                            IsNullable: !(
                                origins.TryGetValue(index + 1, out var origin) && _raw.NotNullColumns.Contains(origin)
                            ),
                            column.Comment
                        )
                ),
        ];
        RequireSupported(found, columns);
        foreach (var column in columns.Where(column => column.IsSearched || column.HasContains))
        {
            Require(column.Type.IsText, found, $"{column.Name} is not a text, so it cannot be searched.");
        }
        var view = new ContractObject(module, found.Name, ContractKind.View, columns, [], found.Comment);
        foreach (
            var (key, _) in view
                .Filters.Select(filter => filter.Key)
                .Concat(Paging)
                .CountBy(key => key)
                .Where(key => key.Value > 1)
        )
        {
            _problems.Add($"{Describe(found)}: two filters would have the name {key}. Rename a column.");
        }
        return view;
    }

    private ContractObject BuildRoutine(SqlContractModule module, RawObject found)
    {
        var signature = _raw.Signatures[found.Id];
        var modes = signature.Modes ?? [.. signature.Types.Select(_ => 'i')];
        var inputsLeft = modes.Count(mode => mode is 'i' or 'b' or 'v');
        List<ContractColumn> columns = [];
        List<ContractParameter> parameters = [];
        for (var i = 0; i < modes.Length; i++)
        {
            var name = signature.Names?[i] ?? "";
            var type = TypeOf(signature.Types[i], modifier: -1);
            if (modes[i] == 't')
            {
                columns.Add(new(name, type, IsNullable: true));
                continue;
            }
            var isInput = modes[i] != 'o';
            var parameter = new ContractParameter(
                name,
                type,
                isInput,
                IsOutput: modes[i] is 'o' or 'b',
                HasDefault: isInput && inputsLeft-- <= signature.Defaults
            );
            parameters.Add(parameter);
            Require(modes[i] != 'v', found, $"{name} is variadic. Use an array.");
            Require(
                name.StartsWith(ContractParameter.Prefix, StringComparison.Ordinal),
                found,
                $"the parameter '{name}' has to start with {ContractParameter.Prefix}."
            );
            Require(
                type.IsSupported(isInput) && (!parameter.IsOutput || type.IsSupported(false)),
                found,
                NotSupported(name, type)
            );
        }
        RequireSupported(found, columns);
        if (found.Kind == 'p')
        {
            return new(module, found.Name, ContractKind.Procedure, [], parameters, found.Comment);
        }
        Require(
            found.ReturnsTable && columns.Count > 0 && parameters.All(parameter => !parameter.IsOutput),
            found,
            "a function has to return a table. Keep other functions in another schema."
        );
        Require(!found.IsVolatile, found, "a function only reads, so it has to be stable.");
        return new(module, found.Name, ContractKind.Function, columns, parameters, found.Comment);
    }

    private PgType TypeOf(long id, int modifier)
    {
        var type = _raw.Types[id];
        if (type.Kind == 'd')
        {
            return TypeOf(type.Base, type.Modifier >= 0 ? type.Modifier : modifier);
        }
        if (type.IsArray)
        {
            return new(type.Name, Element: TypeOf(type.Element, modifier));
        }
        if (type.Kind == 'c')
        {
            // The columns of a type from another schema are not read, so such a type is not supported.
            var attributes = _raw.Columns[type.Relation];
            return new(
                type.Name,
                Composite: new(
                    $"{Naming.Quote(type.Schema)}.{Naming.Quote(type.Name)}",
                    [
                        .. attributes.Select(each => new ContractColumn(
                            each.Name,
                            TypeOf(each.Type, each.Modifier),
                            true
                        )),
                    ]
                )
            );
        }
        // PostgreSQL adds the four bytes of a header to the length.
        return new(type.Name, Length: type.Name is "varchar" or "bpchar" && modifier > 4 ? modifier - 4 : 0);
    }

    private void RequireSupported(RawObject found, IEnumerable<ContractColumn> columns)
    {
        foreach (var column in columns)
        {
            Require(column.Type.IsSupported(isInput: false), found, NotSupported(column.Name, column.Type));
        }
    }

    private void Require(bool isRight, RawObject found, string problem)
    {
        if (!isRight)
        {
            _problems.Add($"{Describe(found)}: {problem}");
        }
    }

    private static string NotSupported(string name, PgType type) =>
        $"{name} has the type {type.Name}, which is not supported.";

    private static string Describe(RawObject found) => $"{found.Schema}.{found.Name}";
}
