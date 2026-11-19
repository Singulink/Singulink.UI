<div class="article">

# Route Parameters and Query Strings

A view model takes at most one parameter, which the navigator fills from the URL. This page covers every kind of parameter beyond the single value shown in [Defining Routes](defining-routes.md#single-parameter): params models, query strings, optional values, route groups and lists.

## Choosing a Parameter Type

| Parameter type | Use it when | Route template |
|---|---|---|
| A parsable type, such as `int`, `long`, `Guid` or `string` | The route has one value in its path | `$"doc/{id}"` |
| A [params model](#params-models) | The route has several values, or mixes path values and query values | `$"doc/{p.DocumentId}/v/{p.VersionId}"` |
| <xref:Singulink.UI.Navigation.RouteQuery> | The view model takes arbitrary query values with no fixed structure | `"search"` |
| <xref:Singulink.UI.Navigation.OptionalPathParam`1> | One value that some patterns of a [route group](#route-groups) leave out of the path | `"doc"` and `$"doc/{id}"` |
| <xref:Singulink.UI.Navigation.ValueList`1> | A [list of values](#lists-of-values) wherever one parsable value is expected | `$"batch/{ids}"` |
| <xref:Singulink.UI.Navigation.Base64Bytes> | The value is binary data, such as a hash or a key. It is written as Base64, which the navigator escapes, so it is safe in a path and in a query | `$"file/{hash}"` |

A parsable type is any type that implements <xref:System.IParsable`1>. Values are parsed and formatted with the invariant culture.

## Params Models

When a route has several parameters, or combines path and query values, use a **params model**: a record annotated with <xref:Singulink.UI.Navigation.RouteParamsModelAttribute>.

```csharp
using Singulink.UI.Navigation;

[RouteParamsModel]
public partial record DocumentParams
{
    public required long DocumentId { get; init; }      // a path value
    public required long VersionId { get; init; }       // a path value
    public RouteQuery Query { get; init; }              // any other query values
}
```

The `[RouteParamsModel]` source generator implements <xref:Singulink.UI.Navigation.IRouteParamsModel`1> on the record, which converts the record to a URL and back. The route template refers to the model's properties:

```csharp
public static ChildRoutePart<RepoViewModel, DocumentViewModel, DocumentParams> DocumentChild { get; } =
    Route.Build((DocumentParams p) => $"document/{p.DocumentId}/v/{p.VersionId}")
         .Child<RepoViewModel, DocumentViewModel>();
```

The view model receives the whole model through `this.Parameter`:

```csharp
public partial class DocumentViewModel : ObservableObject, IRoutedViewModel<DocumentParams>
{
    public long DocumentId => this.Parameter.DocumentId;
    public long VersionId => this.Parameter.VersionId;
}
```

#### Optional Properties

A nullable property is a value that may or may not be present. The navigator fills it from a query string value (on a [leaf view model](#query-strings-and-leaf-view-models)), or from a path hole that only some patterns of a [route group](#route-groups) contain.

#### RouteQuery Property

A params model may have one <xref:Singulink.UI.Navigation.RouteQuery> property. It is optional, can have any name (`Query`, `Rest`, `Extras`, ...) and receives the query string values that match no other property of the model.

#### Rules

The generator checks each params model at compile time and reports each broken rule as an error:

| ID | Rule |
|---|---|
| SUIN001 | The type must be declared `partial`. |
| SUIN002 | The type must be a `record`. |
| SUIN003 | Each property must have an `init` accessor and no `set` accessor. |
| SUIN004 | Each non-nullable property must be `required`, or be a parameter of the primary constructor. Use a nullable type for an optional value. |
| SUIN005 | The <xref:Singulink.UI.Navigation.RouteQuery> property must not be nullable. Its default value is an empty query. |
| SUIN006 | There is at most one <xref:Singulink.UI.Navigation.RouteQuery> property. |
| SUIN007 | Each property's type must be a parsable type, a nullable of one, or <xref:Singulink.UI.Navigation.RouteQuery>. |
| SUIN008 | The type must not declare instance fields. |
| SUIN009 | Each property must be a plain auto-property, with no bodies on its accessors and no expression body. |

A property with no setter at all, such as a computed one, is not part of the model and is not checked.

## Query Strings

A query string is a <xref:Singulink.UI.Navigation.RouteQuery>: an immutable, insertion-ordered collection of keys and values. It reaches a view model in one of two ways:

- **As the parameter itself,** for arbitrary query values with no fixed structure.
- **As a property of a params model,** for a view model that has fixed properties and also takes any other query values.

> [!IMPORTANT]
> Only a **leaf view model**, one with no child routes registered under it, receives query string values. See [Query Strings and Leaf View Models](#query-strings-and-leaf-view-models).

#### RouteQuery Parameter

The parameter does not appear in the path, so the route template is a plain string:

```csharp
public static ChildRoutePart<MainViewModel, SearchViewModel, RouteQuery> SearchChild { get; } =
    Route.Build<RouteQuery>("search").Child<MainViewModel, SearchViewModel>();
```

```csharp
public partial class SearchViewModel : ObservableObject, IRoutedViewModel<RouteQuery>
{
    public Task OnNavigatedToAsync(NavigationArgs args)
    {
        if (this.Parameter.TryGetValue("q", out string? term))
        {
            // ...
        }

        return Task.CompletedTask;
    }
}
```

#### Routes Without Path Parameters

A route whose parameter does not appear in its path takes its template as a plain string, passed to <xref:Singulink.UI.Navigation.Route.Build*> or <xref:Singulink.UI.Navigation.Route.BuildGroup``1>, instead of a lambda. That is the case for:

- a view model with no parameter;
- a <xref:Singulink.UI.Navigation.RouteQuery> parameter;
- a pattern of a params model that puts none of its properties in the path: each one is a query value, or a nullable property that this pattern leaves out.

```csharp
Route.Build("/settings").Root<SettingsViewModel>();                    // no parameter

Route.Build<RouteQuery>("search").Child<MainViewModel, SearchViewModel>(); // query values only

Route.BuildGroup<DocumentParams>()
    .Add("document")                                                   // no path holes in this pattern
    .Add(p => $"document/{p.DocumentId}")
    .Child<RepoViewModel, DocumentViewModel>();
```

#### Reading Values

A <xref:Singulink.UI.Navigation.RouteQuery> stores its values as strings and parses them when they are read, with the same invariant-culture formatting as path parameters:

```csharp
public Task OnNavigatedToAsync(NavigationArgs args)
{
    if (this.Parameter.TryGetValue("q", out string? term))         // found and parsed
    {
        // ...
    }

    if (this.Parameter.TryGetValue("page", out int page))          // false if missing or not an int
    {
        CurrentPage = page;
    }

    int requiredId = this.Parameter.GetValue<int>("id");           // KeyNotFoundException if missing, FormatException if not an int

    if (this.Parameter.ContainsKey("debug"))                       // checks the key without parsing
    {
        // ...
    }

    return Task.CompletedTask;
}
```

Other overloads of <xref:Singulink.UI.Navigation.RouteQuery.TryGetValue*> tell a missing key apart from a parse failure, or throw on a parse error instead of returning `false`. The throwing overload is useful when a missing value is fine but a malformed one should be loud.

A <xref:Singulink.UI.Navigation.RouteQuery> is enumerable, yielding `(string Key, string Value)` tuples, and has a <xref:Singulink.UI.Navigation.RouteQuery.Count>.

#### Building a Query

For values known when the code is written, the <xref:Singulink.UI.Navigation.RouteQuery> constructor takes keys and values that are already formatted as strings:

```csharp
var query = new RouteQuery(("q", "hello"), ("page", "2"));
```

<xref:Singulink.UI.Navigation.RouteQueryBuilder> formats typed values for you:

```csharp
var query = new RouteQueryBuilder()
    .Add("q", "hello")                                     // string
    .Add("page", 2)                                        // int, formatted with the invariant culture
    .Add("since", DateOnly.FromDateTime(DateTime.UtcNow))
    .ToQuery();
```

| Member | Does |
|---|---|
| <xref:Singulink.UI.Navigation.RouteQueryBuilder.Add*> | Adds a value. Throws if the key is already there. |
| <xref:Singulink.UI.Navigation.RouteQueryBuilder.Set*> | Adds a value or overwrites the existing one. |
| <xref:Singulink.UI.Navigation.RouteQueryBuilder.Remove*> | Removes a key. |
| <xref:Singulink.UI.Navigation.RouteQueryBuilder.ContainsKey(System.String)> | Checks for a key. |
| <xref:Singulink.UI.Navigation.RouteQueryBuilder.TryGetValue*> | Reads a value back. |

To start a builder from an existing query, call <xref:Singulink.UI.Navigation.RouteQuery.ToBuilder> on the query.

#### Navigating with a Query

When the parameter is a <xref:Singulink.UI.Navigation.RouteQuery>, pass the query to <xref:Singulink.UI.Navigation.RootRoutePart`2.ToConcrete*>:

```csharp
public static RootRoutePart<SearchViewModel, RouteQuery> SearchRoot { get; } =
    Route.Build<RouteQuery>("/search").Root<SearchViewModel>();

var query = new RouteQueryBuilder().Add("q", "hello").Add("page", 2).ToQuery();
await this.Navigator.NavigateAsync(Routes.SearchRoot.ToConcrete(query));   // URL: /search?q=hello&page=2
```

When the parameter is a params model, put the query on its <xref:Singulink.UI.Navigation.RouteQuery> property:

```csharp
[RouteParamsModel]
public partial record SearchParams
{
    public required string Term { get; init; }
    public RouteQuery Filters { get; init; }
}

await this.Navigator.NavigateAsync(Routes.SearchRoot.ToConcrete(new SearchParams
{
    Term = "hello",
    Filters = new RouteQueryBuilder().Add("category", "books").Add("inStock", true).ToQuery(),
}));
```

### Query Strings and Leaf View Models

When a URL matches, the navigator can fill any property of a params model, required or optional, from a path hole or from a query string value. But the whole query string goes to the deepest view model of the route, the leaf. A view model with registered child routes never receives query string values.

So a view model with registered children must get all of its required properties from path holes. Its optional properties can only come from additional patterns of a [route group](#route-groups) that put the value in a path hole. The navigator checks this when it is built and throws if:

- a route to a view model with registered children does not put all required properties in path holes;
- a view model with registered children has a <xref:Singulink.UI.Navigation.RouteQuery> parameter, or a params model with a <xref:Singulink.UI.Navigation.RouteQuery> property.

> [!TIP]
> If a parent view model needs query string values that only its leaf child receives, have the parent implement an interface and let the child pass the values up through it. See [Sharing Services Between View Models](dependency-injection.md) for the presenter interface pattern and for injecting an ancestor by its interface.

## Route Groups

A route group maps several URL patterns to the same view model and parameter type. Call <xref:Singulink.UI.Navigation.Route.BuildGroup``1> and add each pattern with `Add(...)`:

```csharp
[RouteParamsModel]
public partial record DocumentParams
{
    public required long DocumentId { get; init; }
    public long? VersionId { get; init; }
}

public static ChildRoutePart<RepoViewModel, DocumentViewModel, DocumentParams> DocumentChild { get; } =
    Route.BuildGroup<DocumentParams>()
        .Add(p => $"document/{p.DocumentId}")                      // /document/42    -> VersionId = null
        .Add(p => $"document/{p.DocumentId}/v/{p.VersionId}")      // /document/42/v/7 -> VersionId = 7
        .Child<RepoViewModel, DocumentViewModel>();
```

Nullable properties may appear in some patterns and not in others. A required property must appear as a path hole in every pattern of a non-leaf view model. On a leaf view model, a required property that a pattern leaves out of the path can still come from the query string (see [Query Strings and Leaf View Models](#query-strings-and-leaf-view-models)).

| When the navigator | It picks the pattern that |
|---|---|
| Matches an incoming URL | Is the first, in declared order, whose path structure matches and whose values parse. List more specific patterns before more general ones. |
| Generates a URL from a parameter, as with <xref:Singulink.UI.Navigation.RootRoutePart`2.ToConcrete*> | Places the most properties in path holes. Properties that it does not place in the path become query string values. |

#### Optional Single Parameters

When the parameter is a single parsable type rather than a params model, and some patterns of a route group put it in the path while others don't, wrap the type in <xref:Singulink.UI.Navigation.OptionalPathParam`1>:

```csharp
public partial class DocumentViewModel : ObservableObject, IRoutedViewModel<OptionalPathParam<long>>
{
    public long? DocumentId => this.Parameter.ToNullable();
}

public static ChildRoutePart<MainViewModel, DocumentViewModel, OptionalPathParam<long>> DocumentChild { get; } =
    Route.BuildGroup<OptionalPathParam<long>>()
        .Add("document")
        .Add(id => $"document/{id}")
        .Child<MainViewModel, DocumentViewModel>();
```

Parameter types are constrained to `notnull`, for AOT safety and because the nullability of a reference type (`T?` on a class) cannot be seen at runtime. <xref:Singulink.UI.Navigation.OptionalPathParam`1> is a wrapper like <xref:System.Nullable`1> that works for value types and reference types alike, satisfies the `notnull` constraint and keeps parsing AOT compatible. Call <xref:Singulink.UI.Navigation.OptionalPathParamValueExtensions.ToNullable*> on the parameter to get a plain nullable value.

Params models don't need the wrapper: they use nullable property types (see [Optional Properties](#optional-properties)).

## Lists of Values

<xref:Singulink.UI.Navigation.ValueList`1> is a list of parsable values that can go anywhere a single parsable value can: a path parameter, a query value or a property of a params model. It implements <xref:System.IParsable`1> itself, so it also works with the <xref:Singulink.UI.Navigation.RouteQuery> accessors.

```csharp
[RouteParamsModel]
public partial record FilterParams
{
    public required ValueList<long> Ids { get; init; }
    public ValueList<string>? Tags { get; init; }
}

public static RootRoutePart<BatchViewModel, ValueList<long>> BatchRoot { get; } =
    Route.Build((ValueList<long> ids) => $"batch/{ids}").Root<BatchViewModel>();   // also works in a path hole
```

Build one from items:

```csharp
ValueList<long> ids = new(1L, 2L, 3L);
ValueList<string> tags = ImmutableArray.Create("a", "b");      // implicit conversion
ValueList<long> fromList = new(someEnumerable);
```

Read one from a <xref:Singulink.UI.Navigation.RouteQuery> like any other parsable type:

```csharp
if (this.Parameter.TryGetValue("ids", out ValueList<long> ids))
{
    foreach (long id in ids) { ... }
}
```

<xref:Singulink.UI.Navigation.ValueList`1> implements <xref:System.Collections.Generic.IReadOnlyList`1>. It converts implicitly from <xref:System.Collections.Immutable.ImmutableArray`1>, and to <xref:System.Collections.Immutable.ImmutableArray`1>, <xref:System.ReadOnlySpan`1> and <xref:System.ReadOnlyMemory`1> without copying. It also has <xref:Singulink.UI.Navigation.ValueList`1.AsSpan>, <xref:Singulink.UI.Navigation.ValueList`1.AsMemory> and <xref:Singulink.UI.Navigation.ValueList`1.ToArray>.

> [!NOTE]
> The list's string form is URI-safe and round-trips. It is tilde-separated (`~1~2~3`) when no value contains a tilde, and length-prefixed (`5~hello5~world`) when a value contains one, or as a safe fallback. You normally never build or parse it yourself.

</div>
