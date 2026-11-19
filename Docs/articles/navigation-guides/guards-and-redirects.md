<div class="article">

# Guarding and Redirecting Navigations

Routed view models can veto navigations away from them, or redirect navigations to them. This guide covers the guard and redirect APIs, and the common patterns: confirming unsaved changes, sending a signed-out user to the login page and redirecting a parent to its default child.

## Cancelling a Navigation

A view model guards a navigation by setting <xref:Singulink.UI.Navigation.NavigatingArgs.Cancel> to `true` in one of its two guard methods:

```csharp
public async Task OnNavigatingAwayAsync(NavigatingArgs args)
{
    if (!HasUnsavedChanges)
        return;

    int result = await this.Navigator.ShowMessageDialogAsync(
        "You have unsaved changes. Discard them?",
        "Unsaved Changes",
        DialogButtonLabels.YesNo);

    if (result != 0)            // anything but "Yes" keeps the user here
        args.Cancel = true;
}
```

| Guard method | Fires |
|---|---|
| <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatingAwayAsync(Singulink.UI.Navigation.NavigatingArgs)> | Only when **this** view model is being unmounted (its route part is changing) |
| <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnRouteNavigatingAsync(Singulink.UI.Navigation.NavigatingArgs)> | For **any** navigation away from the current route, including a swap of sibling children. Use it on a parent view model to guard the whole subtree. |

Both may `await` work, including dialogs.

#### Deciding by the Kind of Navigation

<xref:Singulink.UI.Navigation.NavigatingArgs.NavigationType> says whether the navigation is a `New`, `Back`, `Forward` or `Refresh` operation (see <xref:Singulink.UI.Navigation.NavigationType>). Use it to let back and forward bypass the guard, if that suits the app:

```csharp
if (args.NavigationType == NavigationType.New && HasUnsavedChanges)
{
    // only guard new navigations, not back, forward or refresh
}
```

#### Deciding by the Destination

<xref:Singulink.UI.Navigation.NavigatingArgs.TargetRoute> is the route being navigated to, so a guard can decide by the destination rather than just the kind of navigation. It is `null` when the navigator is shutting down (e.g. the window is closing or the browser tab is unloading), since there is no destination then:

```csharp
public async Task OnRouteNavigatingAsync(NavigatingArgs args)
{
    // Allow moving between the pages of the same wizard without prompting
    if (args.TargetRoute?.Parts[^1].RoutePart is { } target && WizardPages.Contains(target))
        return;

    if (HasUnsavedChanges && !await ConfirmDiscardAsync())
        args.Cancel = true;
}
```

> [!NOTE]
> In a browser, closing the tab or refreshing the page cannot wait for an async guard, so a guard that awaits shows the browser's own "Leave Site?" prompt instead. See [Running in the Browser](webassembly.md#closing-the-tab-refreshing-and-leaving-the-site).

## Redirecting a Navigation

<xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatedToAsync(Singulink.UI.Navigation.NavigationArgs)> and <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnRouteNavigatedAsync(Singulink.UI.Navigation.NavigationArgs)> run after the view model has been materialized, but before the user can interact with it. Setting <xref:Singulink.UI.Navigation.NavigationArgs.Redirect> makes the navigator cancel the rest of the navigation and perform a different one once the method's task completes. The cancelled navigation does not appear in the history.

```csharp
public Task OnNavigatedToAsync(NavigationArgs args)
{
    if (!_session.IsAuthenticated)
    {
        args.Redirect = Redirect.Navigate(Routes.LoginRoot);
    }

    return Task.CompletedTask;
}
```

The <xref:Singulink.UI.Navigation.Redirect> class has static factory methods that mirror the navigator's own APIs:

| Factory | Equivalent |
|---|---|
| <xref:Singulink.UI.Navigation.Redirect.Navigate(System.String)> | <xref:Singulink.UI.Navigation.INavigator.NavigateAsync*> (string) |
| <xref:Singulink.UI.Navigation.Redirect.Navigate*> with a route part or chained route | <xref:Singulink.UI.Navigation.INavigator.NavigateAsync*> with a route part or chained route |
| <xref:Singulink.UI.Navigation.Redirect.NavigatePartial*> | <xref:Singulink.UI.Navigation.INavigator.NavigatePartialAsync*> |
| <xref:Singulink.UI.Navigation.Redirect.NavigateToParent``1(System.String)> | <xref:Singulink.UI.Navigation.INavigator.NavigateToParentAsync*> |
| <xref:Singulink.UI.Navigation.Redirect.GoBack> | <xref:Singulink.UI.Navigation.INavigator.GoBackAsync> |

## Default Child Redirect Pattern

A parent view model usually wants to show a default child when the user navigates to the parent alone. Do it in <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnRouteNavigatedAsync*>:

```csharp
public Task OnRouteNavigatedAsync(NavigationArgs args)
{
    // Only redirect when the navigation stops at this parent (no child specified).
    if (!args.HasChildNavigation)
    {
        args.Redirect = Redirect.NavigatePartial(Routes.Repo.HomePage);
    }

    return Task.CompletedTask;
}
```

<xref:Singulink.UI.Navigation.NavigationArgs.HasChildNavigation> is `true` when the navigation continues to a child of this view model. Skipping the redirect then keeps the user's intended destination.

> [!TIP]
> Use <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnRouteNavigatedAsync*> for this, not <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatedToAsync*>. The parent may already be active when the user navigates to it alone, for example from one of its children. Only <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnRouteNavigatedAsync*> runs again then.

## Guards on Shutdown

The navigator also calls the guard methods when it shuts down with <xref:Singulink.UI.Navigation.NavigatorCore.TryShutDownAsync>. The WinUI navigator's <xref:Singulink.UI.Navigation.WinUI.Navigator.HookWindowClosedEvents*> ties this to the window:

```csharp
var navigator = new Navigator(MainContent, ConfigureNavigator);
navigator.HookWindowClosedEvents(this);   // 'this' is the Window
```

When the user closes the window, the navigator intercepts the close, runs <xref:Singulink.UI.Navigation.NavigatorCore.TryShutDownAsync> (which calls the guards of each active view model), and closes the window only if all of them allow it. So your unsaved-changes prompts also run when the user closes the window, with no extra wiring. See [Graceful Shutdown](winui-setup.md#graceful-shutdown).

</div>
