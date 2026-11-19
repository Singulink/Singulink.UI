<div class="article">

# Routed View Models and Lifecycle

A routed view model is any class that implements <xref:Singulink.UI.Navigation.IRoutedViewModel> (no parameter) or <xref:Singulink.UI.Navigation.IRoutedViewModel`1> (with a parameter). When the app navigates to a matching route, the navigator creates the view model with constructor dependency injection.

## Base Interface

<xref:Singulink.UI.Navigation.IRoutedViewModelBase> defines the lifecycle hooks that all routed view models inherit. Every member has a default implementation that does nothing, so you only implement the hooks you need:

```csharp
public interface IRoutedViewModelBase
{
    bool CanBeCached => false;
    bool CanBePinned => CanBeCached;

    Task OnNavigatedToAsync(NavigationArgs args);
    Task OnRouteNavigatedAsync(NavigationArgs args);
    Task OnNavigatingAwayAsync(NavigatingArgs args);
    Task OnRouteNavigatingAsync(NavigatingArgs args);
    Task OnNavigatedAwayAsync();
}
```

The two properties keep a view model alive between visits; see [Keeping View Models Alive](caching-and-pinning.md).

## Declaring a View Model

#### No parameters

```csharp
using CommunityToolkit.Mvvm.ComponentModel;
using Singulink.UI.Navigation;

public partial class HomePageViewModel(IUserService userService)
    : ObservableObject, IRoutedViewModel
{
    public async Task OnNavigatedToAsync(NavigationArgs args)
    {
        CurrentUser = await userService.GetCurrentUserAsync();
    }

    [ObservableProperty]
    public partial User? CurrentUser { get; private set; }
}
```

#### With a parameter

Implement <xref:Singulink.UI.Navigation.IRoutedViewModel`1> and read the parameter through `this.Parameter`:

```csharp
public partial class DocumentPageViewModel(IDocumentService documents)
    : ObservableObject, IRoutedViewModel<long>
{
    public long DocumentId => this.Parameter;

    public async Task OnNavigatedToAsync(NavigationArgs args)
    {
        Document = await documents.GetAsync(DocumentId);
    }

    [ObservableProperty]
    public partial Document? Document { get; private set; }
}
```

#### With a params model

```csharp
public partial class EditEntryViewModel(IEntryService entries)
    : ObservableObject, IRoutedViewModel<EditEntryParams>
{
    public long EntryId => this.Parameter.EntryId;
    public Guid? RevisionId => this.Parameter.RevisionId;

    public Task OnNavigatedToAsync(NavigationArgs args) { ... }
}
```

See [Defining Routes](defining-routes.md) and [Route Parameters and Query Strings](route-parameters.md) for how parameter types are declared on the route side.

## Navigator and TaskRunner Accessors

Routed view models do not store the navigator themselves. Extension members give them access to it:

```csharp
[RelayCommand]
private async Task ReloadAsync()
{
    await this.Navigator.ShowMessageDialogAsync("Reloading...");

    await this.TaskRunner.RunAsBusyAsync(async () => {
        await SomeLongRunningOperationAsync();
    });
}
```

`this.Navigator` returns the <xref:Singulink.UI.Navigation.INavigator> associated with the view model, and `this.TaskRunner` returns its <xref:Singulink.UI.Tasks.ITaskRunner>. Both can be used any time, including in the view model's constructor.

The <xref:Singulink.UI.Tasks.ITaskRunner> is tied to the navigator's busy state, so the UI disables itself while long-running tasks are in flight. See [Busy State and Background Work](task-runner.md) for details and patterns.

> [!TIP]
> Lifecycle methods already run as busy tasks: the UI is disabled until the returned task completes, and child view models wait for it. To let work continue in the background from a lifecycle method, see [Break Out of the Busy Navigation Event](task-runner.md#break-out-of-the-busy-navigation-event).

## Lifecycle Methods

The navigator drives view models through a fixed set of lifecycle methods. Knowing when each one fires is the key to writing correct navigation logic. [Lifecycle Rules](#lifecycle-rules) below gives the exact rules.

#### OnNavigatedToAsync

<xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatedToAsync*> is called when the view model **becomes active** in the current route. Use it to load initial state, subscribe to events or do one-time setup. It can request a redirect by setting <xref:Singulink.UI.Navigation.NavigationArgs.Redirect> (see [Guarding and Redirecting Navigations](guards-and-redirects.md)).

#### OnRouteNavigatedAsync

<xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnRouteNavigatedAsync*> is called **every time the current route changes while this view model is active**. It fires right after <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatedToAsync*> on activation. It fires again each time a child route changes under a parent view model, the route is refreshed or its parameters update.

This is the right hook for a parent view model that reacts to child route changes, e.g. to update a breadcrumb or a highlighted menu item:

```csharp
public partial class MainViewModel : ObservableObject, IRoutedViewModel
{
    public Task OnRouteNavigatedAsync(NavigationArgs args)
    {
        // Update navigation UI based on the new route
        UpdateSelectedMenuItem();
        return Task.CompletedTask;
    }
}
```

Leaf view models (with no children) typically only use <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatedToAsync*>, since the two usually fire together for them. A parent that shows a default child when the navigation stops at it also uses this hook (see [Default Child Redirect Pattern](guards-and-redirects.md#default-child-redirect-pattern)).

#### OnNavigatingAwayAsync

<xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatingAwayAsync*> is called **before** the view model is navigated away from, and can cancel the navigation. This is where you prompt the user about unsaved changes:

```csharp
public async Task OnNavigatingAwayAsync(NavigatingArgs args)
{
    if (!IsDirty)
        return;

    int choice = await this.Navigator.ShowMessageDialogAsync(
        "You have unsaved changes. Save before leaving?",
        "Unsaved Changes",
        DialogButtonLabels.YesNoCancel);

    if (choice is 0) // Yes
    {
        if (!await SaveAsync())
            args.Cancel = true;
    }
    else if (choice is 2) // Cancel
    {
        args.Cancel = true;
    }
}
```

Set <xref:Singulink.UI.Navigation.NavigatingArgs.Cancel> to `true` to abort the navigation. The method may `await` asynchronous work, including dialogs.

> [!NOTE]
> On WebAssembly, an async guard behaves differently when the user closes the tab, refreshes the page or navigates to an external URL. See [Running in the Browser](webassembly.md#closing-the-tab-refreshing-and-leaving-the-site).

#### OnRouteNavigatingAsync

<xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnRouteNavigatingAsync*> is called when the current route is about to change, **including when this view model stays active** in the new route (e.g. a parent view model whose children are being swapped). It is rarely needed: use it to guard a route change that doesn't unmount the view model. The same WebAssembly caveat as for <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatingAwayAsync*> applies.

#### OnNavigatedAwayAsync

<xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatedAwayAsync*> is called when the view model is navigated away from, after the guards have completed and the navigation was not cancelled. Use it to release resources, cancel outstanding work and unhook events:

```csharp
public async Task OnNavigatedAwayAsync()
{
    _cancellationTokenSource?.Cancel();
    _cancellationTokenSource?.Dispose();
    _cancellationTokenSource = null;

    if (_hubConnection is not null)
        await _hubConnection.DisposeAsync();
}
```

## Lifecycle Rules

| Method | Called | Can cancel | Can redirect | Can show dialogs |
|---|---|---|---|---|
| <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatedToAsync*> | Once per activation. Called again on the same instance when a cached or pinned view model is navigated to again. Always paired with a later <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatedAwayAsync*>. | No | Yes | Yes, if they are closed before the task completes or <xref:Singulink.UI.Navigation.NavigationArgs.HasChildNavigation> is `false` |
| <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnRouteNavigatedAsync*> | After <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatedToAsync*>, and again each time the route changes while the view model stays active | No | Yes | Same as <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatedToAsync*> |
| <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatingAwayAsync*> | Before the view model is navigated away from | Yes | No | Yes, if they are closed before the task completes |
| <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnRouteNavigatingAsync*> | Before any new route while the view model is active, even if it stays active. After <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatingAwayAsync*> when it does not. | Yes | No | Yes, if they are closed before the task completes |
| <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatedAwayAsync*> | After the view model is navigated away from. Always paired with an earlier <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatedToAsync*>. | No | No | No |

The navigator checks a guard's <xref:Singulink.UI.Navigation.NavigatingArgs.Cancel> when the guard's task completes. It performs a redirect set in <xref:Singulink.UI.Navigation.NavigationArgs.Redirect> when the method's task completes, and cancels the rest of the current navigation:

| Redirect set in | Then |
|---|---|
| <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatedToAsync*> | <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnRouteNavigatedAsync*> is not called for this navigation, and <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatedToAsync*> is not called again if the view model is still active in the redirected route. |
| <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnRouteNavigatedAsync*> | <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnRouteNavigatedAsync*> is called again if the view model is still active in the redirected route. |

### Lifecycle Order

```text
A leaf route is navigated to:
  OnNavigatedToAsync       the view model becomes active
  OnRouteNavigatedAsync    right after it, on the same navigation

...later, the user navigates somewhere else:
  OnNavigatingAwayAsync    can cancel
  OnRouteNavigatingAsync   can cancel
  OnNavigatedAwayAsync     cleanup

A parent's child route changes and the parent stays active:
  OnRouteNavigatingAsync   (parent) can cancel
  OnRouteNavigatedAsync    (parent) after the child has swapped
```

</div>
