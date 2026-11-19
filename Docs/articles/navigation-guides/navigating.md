<div class="article">

# Navigating

Routed view models reach the navigator through `this.Navigator`, and the host (a window or top-level control) holds the `Navigator` instance directly. This guide covers the navigation APIs you'll use day-to-day.

## Navigating to a Concrete Route

You can navigate to a parameterless root route directly:

```csharp
await this.Navigator.NavigateAsync(Routes.LoginRoot);
```

Parameterized routes need a concrete instance, created with <xref:Singulink.UI.Navigation.RootRoutePart`2.ToConcrete*>:

```csharp
await this.Navigator.NavigateAsync(Routes.RepoRoot.ToConcrete("my-repo"));
```

Multi-level routes are composed by chaining child route parts onto a root route part with <xref:Singulink.UI.Navigation.ConcreteRouteExtensions.Then*>. Each child must belong to the view model of the part before it, and the compiler enforces this. There is no limit on depth:

```csharp
await this.Navigator.NavigateAsync(
    Routes.RepoRoot.ToConcrete("my-repo")
        .Then(Routes.Repo.DocumentPage.ToConcrete(new DocumentParams { DocumentId = 42 })));

await this.Navigator.NavigateAsync(
    Routes.MainRoot
        .Then(Routes.Main.Details)
        .Then(Routes.Main.Details.History));
```

Parameterless route parts are used directly; only parameterized parts need <xref:Singulink.UI.Navigation.RootRoutePart`2.ToConcrete*>.

All <xref:Singulink.UI.Navigation.INavigator.NavigateAsync*> overloads accept an optional <xref:Singulink.UI.Navigation.NavigatorRoute.Anchor> argument for URL fragments:

```csharp
await this.Navigator.NavigateAsync(Routes.HomeRoot, anchor: "about");
```

## Navigating from a URL String

The navigator also accepts raw URL strings. Use them to handle deep links from browsers, command-line arguments and saved links:

```csharp
await _navigator.NavigateAsync("/r/my-repo/document/42");
```

If the URL is malformed or doesn't match any registered route, the navigator throws a <xref:Singulink.UI.Navigation.NavigationRouteException>. Wrap string-based navigation calls in try/catch to react to malformed URLs.

## Partial Navigation

<xref:Singulink.UI.Navigation.INavigator.NavigatePartialAsync*> swaps child routes without navigating the parent again. This is the preferred way to switch between pages that share the same parent:

```csharp
[RelayCommand]
private async Task ShowHomeAsync()
{
    await this.Navigator.NavigatePartialAsync(Routes.Repo.HomePage);
}
```

Deeper partial routes chain child route parts with <xref:Singulink.UI.Navigation.ConcreteRouteExtensions.Then*>, starting from the child of the parent view model:

```csharp
await this.Navigator.NavigatePartialAsync(
    Routes.Repo.DocumentPage.ToConcrete(documentParams)
        .Then(Routes.Repo.DocumentPage.History));
```

The route's generic parameters name the parent view model the child is registered under, so the parent type is inferred and never needs to be given. The navigator checks at runtime that the current route contains that parent, and throws an <xref:System.InvalidOperationException> if it doesn't.

The [NavigatePartialAsync(string? anchor)](xref:Singulink.UI.Navigation.INavigator.NavigatePartialAsync(System.String)) overload changes only the anchor of the current route. It fires the usual lifecycle events, so view models that react to route changes see the new anchor. To change the anchor without firing them, see [Anchor-Only Update](#anchor-only-update).

## Back, Forward, Refresh

```csharp
await this.Navigator.GoBackAsync();
await this.Navigator.GoForwardAsync();
await this.Navigator.RefreshAsync();
```

Each of these returns a <xref:Singulink.UI.Navigation.NavigationResult> (see [Navigation Results](#navigation-results)). For each method, one property reports whether it can run now (for binding to the UI) and another whether there is any history at all:

| Method | Can run now | Has history |
|---|---|---|
| <xref:Singulink.UI.Navigation.INavigator.GoBackAsync> | <xref:Singulink.UI.Navigation.INavigator.CanGoBack> | <xref:Singulink.UI.Navigation.INavigator.HasBackHistory> |
| <xref:Singulink.UI.Navigation.INavigator.GoForwardAsync> | <xref:Singulink.UI.Navigation.INavigator.CanGoForward> | <xref:Singulink.UI.Navigation.INavigator.HasForwardHistory> |
| <xref:Singulink.UI.Navigation.INavigator.RefreshAsync> | <xref:Singulink.UI.Navigation.INavigator.CanRefresh> | |

The "has history" properties are `true` whenever there is back or forward history, regardless of the current navigation state.

```xml
<Button Content="Back"
        Command="{x:Bind Model.GoBackCommand}"
        IsEnabled="{x:Bind Model.Navigator.CanGoBack, Mode=OneWay}" />
```

## Navigation Results

Navigation methods return a <xref:Singulink.UI.Navigation.NavigationResult>:

- <xref:Singulink.UI.Navigation.NavigationResult.Success>: the navigation completed successfully.
- <xref:Singulink.UI.Navigation.NavigationResult.Cancelled>: the navigation was cancelled (e.g. by a view model's <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatingAwayAsync*> setting <xref:Singulink.UI.Navigation.NavigatingArgs.Cancel> to `true`).

Callers rarely need to inspect the result. It is useful when chaining navigations, or when the caller needs to know whether a guard prevented a navigation.

## Current Route

<xref:Singulink.UI.Navigation.INavigator.CurrentRoute> returns a <xref:Singulink.UI.Navigation.NavigatorRoute> describing the current navigation state:

```csharp
NavigatorRoute current = this.Navigator.CurrentRoute;

string path = current.Path;                                  // e.g. "r/my-repo/home"
IReadOnlyList<IConcreteRoutePart> parts = current.Parts;
string? anchor = current.Anchor;

string full = current.ToString();                            // path + query + anchor
```

<xref:Singulink.UI.Navigation.NavigatorRoute.ToString> is particularly useful for building shareable URLs:

```csharp
string shareUrl = $"{Hosts.AppBaseUrl}/{this.Navigator.CurrentRoute}";
```

Routes obtained from the navigator are **live views** of its route entries, not snapshots. If the app later changes the current route in place (see [Updating the Current Route In-Place](#updating-the-current-route-in-place)), a previously obtained <xref:Singulink.UI.Navigation.NavigatorRoute> shows the new parts and anchor. Call <xref:Singulink.UI.Navigation.NavigatorRoute.ToString> to capture the route at a point in time.

## Ancestor-Aware Checks

These methods branch on which view models are in the current route:

```csharp
if (this.Navigator.CurrentRouteHasParent<RepoViewModel>())     // walks up the active route tree
{
    // currently inside a repository
}

bool inRepo = this.Navigator.CurrentPathStartsWith(Routes.RepoRoot.ToConcrete("my-repo"));

bool inRepoHome = this.Navigator.CurrentPathStartsWith(
    Routes.RepoRoot.ToConcrete("my-repo")
        .Then(Routes.Repo.HomePage));
```

<xref:Singulink.UI.Navigation.INavigator.CurrentRouteHasParent``1> checks the active route tree for a view model type. <xref:Singulink.UI.Navigation.INavigator.CurrentPathStartsWith*> only compares paths; it does not require the current view model or view instances to match. That makes it useful for highlighting navigation items however the route was reached.

<xref:Singulink.UI.Navigation.INavigator.GetCurrentRoutePartsToParent(System.Type)> enumerates route parts up to a specific ancestor, which is handy for breadcrumbs:

```csharp
foreach (var part in this.Navigator.GetCurrentRoutePartsToParent(typeof(MainViewModel)))
{
    // ...
}
```

## Navigation History

```csharp
IReadOnlyList<NavigatorRoute> backStack = this.Navigator.GetBackStack();
IReadOnlyList<NavigatorRoute> forwardStack = this.Navigator.GetForwardStack();
await this.Navigator.ClearHistoryAsync();
```

The stacks returned by <xref:Singulink.UI.Navigation.INavigator.GetBackStack> and <xref:Singulink.UI.Navigation.INavigator.GetForwardStack> **do not include the current route** and are ordered most recent first. <xref:Singulink.UI.Navigation.INavigator.ClearHistoryAsync> wipes both stacks. Stack sizes and cache depth are configured on the navigator builder (see [Cache Depth](caching-and-pinning.md#cache-depth)).

## Updating the Current Route In-Place

Sometimes the URL has to show a change without a navigation. Two <xref:Singulink.UI.Navigation.INavigator.UpdateCurrentRoute*> overloads do this, and neither fires any lifecycle method.

#### Anchor-Only Update

```csharp
this.Navigator.UpdateCurrentRoute(anchor: "section-2");
```

This is useful for following UI state, such as the item currently selected in a scrolling list. It differs from the anchor overload of <xref:Singulink.UI.Navigation.INavigator.NavigatePartialAsync*> in one way only:

| Method | Fires <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnRouteNavigatingAsync*> and <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnRouteNavigatedAsync*> | Use when |
|---|---|---|
| <xref:Singulink.UI.Navigation.INavigator.UpdateCurrentRoute(System.String)> | No | The anchor change is cosmetic and view models should not see it |
| [NavigatePartialAsync(string? anchor)](xref:Singulink.UI.Navigation.INavigator.NavigatePartialAsync(System.String)) | Yes | View models should react to the new anchor |

#### Replacing the Leaf Route Part

```csharp
// After the server assigns an ID to a newly-saved entry, update the URL from
// /entries/new to /entries/{id} without navigating the view model again.
this.Navigator.UpdateCurrentRoute(
    Routes.Repo.EntryPage.ToConcrete(newEntryId));
```

<xref:Singulink.UI.Navigation.INavigator.UpdateCurrentRoute(Singulink.UI.Navigation.IConcreteRoutePart,System.String)> requires the new leaf route part to map to the same view model type as the current leaf, or it throws an <xref:System.ArgumentException>. The view model and view stay mounted while the URL updates.

## Keeping a View Alive While Navigating Away

To come back to a view with its state intact, for example to a half-filled form after looking something up, cache its view model or pin its route. See [Keeping View Models Alive](caching-and-pinning.md).

## Host Operations

The host handles system back and forward requests and graceful shutdown, not the view models. See [System Back and Forward](winui-setup.md#system-back-and-forward) and [Graceful Shutdown](winui-setup.md#graceful-shutdown).

</div>
