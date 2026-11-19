<div class="article">

# WinUI / Uno Setup

This guide covers the host-side configuration needed to wire a <xref:Singulink.UI.Navigation.WinUI.Navigator> into a WinUI or Uno Platform application. [Getting Started](getting-started.md#installing-the-packages) lists the packages to install and which version goes with which Uno Platform version.

## Creating the Navigator

The typical place to create the navigator is the constructor of your main window, or of any other window that hosts navigable content. The simplest setup passes the window directly to the navigator, which installs a control that hosts the navigated views:

```csharp
using Microsoft.UI.Xaml;
using Singulink.UI.Navigation;
using Singulink.UI.Navigation.WinUI;

public sealed partial class MainWindow : Window
{
    public Navigator Navigator { get; }

    public MainWindow()
    {
        Navigator = new Navigator(this, ConfigureNavigator);
        Navigator.HookWindowActivatedEvent(this, InitialNavigateAsync, OnInitialNavigationFailedAsync);
        Navigator.HookSystemNavigationRequests();
        Navigator.HookWindowClosedEvents(this);
    }

    private static void ConfigureNavigator(NavigatorBuilder builder)
    {
        builder.Services = ((App)Application.Current).Services;

        // Routes
        builder.MapRoutedView<MainViewModel, MainPage>();
        builder.MapRoutedView<HomeViewModel, HomePage>();
        builder.MapRoutedView<RepoViewModel, RepoPage>();
        builder.MapRoutedView<DocumentViewModel, DocumentPage>();

        // Dialogs
        builder.MapDialog<ConfirmDeleteDialogViewModel, ConfirmDeleteDialog>();

        // Register route definitions (see Defining Routes)
        Routes.AddAllRoutes(builder);

        // Optional: tune stack sizes and caching (see Keeping View Models Alive)
        builder.ConfigureNavigationStacks(maxSize: 30, maxBackCachedDepth: 10, maxForwardCachedDepth: 5);
    }

    private static Task InitialNavigateAsync(Navigator navigator)
    {
#if __WASM__
        return navigator.NavigateAsync(Navigator.GetBrowserRoute());
#else
        return navigator.NavigateAsync("/");
#endif
    }

    private static async Task OnInitialNavigationFailedAsync(Navigator navigator, NavigationRouteException ex)
    {
        await navigator.ShowMessageDialogAsync(ex.Message, "Navigation Error");
        await navigator.NavigateAsync("/");
    }
}
```

On WebAssembly the initial route comes from the browser's address bar. See [Running in the Browser](webassembly.md) for deep links, hosting under a sub-folder and what happens when the tab is closed.

#### Navigator Constructor Overloads

| Constructor | Use it when |
|---|---|
| <xref:Singulink.UI.Navigation.WinUI.Navigator.%23ctor(Microsoft.UI.Xaml.Window,System.Action{Singulink.UI.Navigation.WinUI.NavigatorBuilder})> | Recommended for typical apps. The navigator manages the window's content and uses it to host views. |
| <xref:Singulink.UI.Navigation.WinUI.Navigator.%23ctor(Microsoft.UI.Xaml.Controls.ContentControl,System.Action{Singulink.UI.Navigation.WinUI.NavigatorBuilder})> | You want custom XAML chrome around the navigator, such as a navigation rail or status bar, with only part of the window hosting navigated views. Place your own `ContentControl` where navigated content should appear. |
| <xref:Singulink.UI.Navigation.WinUI.Navigator.%23ctor(Singulink.UI.Navigation.WinUI.ViewNavigator,System.Action{Singulink.UI.Navigation.WinUI.NavigatorBuilder})> | Advanced scenarios where the host control is customized: pass a pre-built <xref:Singulink.UI.Navigation.WinUI.ViewNavigator>. |

#### More Than One Window

Each window has its own navigator. Create it in the window's constructor, in the same way as for the main window:

```csharp
public sealed partial class DocumentWindow : Window
{
    public Navigator Navigator { get; }

    public DocumentWindow()
    {
        Navigator = new Navigator(this, ConfigureNavigator);      // this window's own navigator
        Navigator.HookWindowActivatedEvent(this, InitialNavigateAsync, OnInitialNavigationFailedAsync);
        Navigator.HookWindowClosedEvents(this);
    }

    private static void ConfigureNavigator(NavigatorBuilder builder)
    {
        builder.Services = ((App)Application.Current).Services;   // the same root services as the main window

        builder.MapRoutedView<DocumentViewModel, DocumentPage>();  // the views and routes that this window shows
        // ...
    }

    // InitialNavigateAsync and OnInitialNavigationFailedAsync as in the main window
}
```

Each navigator keeps its own route, history, busy state and dialogs, so the windows navigate independently. What they share is what you give them: assign the same service provider to <xref:Singulink.UI.Navigation.INavigatorBuilder.Services> in each window, and a singleton registered there is the same instance in every window (see [Sharing Services Between View Models](dependency-injection.md#registering-root-services)).

## Mapping Views and Dialogs

| Method | Maps |
|---|---|
| <xref:Singulink.UI.Navigation.WinUI.NavigatorBuilder.MapRoutedView``2> | A routed view model to a view, typically a `UserControl`. Parent view types must implement <xref:Singulink.UI.Navigation.WinUI.IParentView> (see [Parent Views and Child Navigation](parent-views.md)). |
| <xref:Singulink.UI.Navigation.WinUI.NavigatorBuilder.MapDialog``2> | A dialog view model to a `ContentDialog` (see [Showing Dialogs](dialogs.md)). |

The view type of both must have a public parameterless constructor, which the compiler checks. If the view of a view model used as a parent doesn't implement <xref:Singulink.UI.Navigation.WinUI.IParentView>, the builder throws at startup, before the first navigation happens.

> [!IMPORTANT]
> Use `UserControl`, not `Page`, as the base type of views mapped with <xref:Singulink.UI.Navigation.WinUI.NavigatorBuilder.MapRoutedView``2>. The `Page` events `OnNavigatedTo` and `OnNavigatedFrom` never fire for them.

The framework hosts views inside a `ContentControl` (or another <xref:Singulink.UI.Navigation.WinUI.ViewNavigator> host), not inside a `Frame`, which is why the `Page` navigation events don't fire. The lifecycle methods of <xref:Singulink.UI.Navigation.IRoutedViewModel> replace anything you would otherwise hook on `Page`.

## Hooking System Events

Three optional hooks connect the navigator to the operating system and the window's lifetime. Most applications want all three in their main window:

| Hook | Does |
|---|---|
| <xref:Singulink.UI.Navigation.WinUI.Navigator.HookWindowActivatedEvent*> | Runs the initial navigation when the window is first activated, and sends a failed deep link to a fallback action |
| <xref:Singulink.UI.Navigation.WinUI.Navigator.HookSystemNavigationRequests> | Turns system back gestures into back requests (see [System Back and Forward](#system-back-and-forward)) |
| <xref:Singulink.UI.Navigation.WinUI.Navigator.HookWindowClosedEvents*> | Asks the active view models before the window closes (see [Graceful Shutdown](#graceful-shutdown)) |

#### Initial Navigation

<xref:Singulink.UI.Navigation.WinUI.Navigator.HookWindowActivatedEvent*> defers the initial navigation until the window is first activated. That is the right point in the WinUI and Uno lifecycle to navigate: the XAML root is ready and dispatcher work runs reliably. The hook runs the initial navigation only once. If the initial action throws a <xref:Singulink.UI.Navigation.NavigationRouteException>, the hook passes it to the fallback action, which can show an error and fall back to a known-good route when a deep link can't be resolved.

> [!IMPORTANT]
> Call it **before** the window is activated. Navigating from the window constructor, or with `_ = SomeAsync()` fire-and-forget, is unreliable; use this hook instead.

#### System Navigation Requests

<xref:Singulink.UI.Navigation.WinUI.Navigator.HookSystemNavigationRequests> subscribes to `SystemNavigationManager.BackRequested` on platforms that provide it (Uno mobile, WASM), and turns system back gestures into <xref:Singulink.UI.Navigation.NavigatorCore.HandleSystemBackRequest> calls on the navigator. On Windows it does nothing, since Windows has no system back button.

#### Window Closing

<xref:Singulink.UI.Navigation.WinUI.Navigator.HookWindowClosedEvents*> intercepts the window's close event and runs <xref:Singulink.UI.Navigation.NavigatorCore.TryShutDownAsync> before letting the window close. This gives the active view models a chance to cancel, e.g. with an unsaved changes prompt. On WebAssembly it also installs a browser `beforeunload` guard, so that closing the tab, refreshing the page or navigating to an external URL still asks the active route's guards. Asynchronous guards fall back to the browser's native "Leave Site?" prompt there; see [Closing the Tab, Refreshing and Leaving the Site](webassembly.md#closing-the-tab-refreshing-and-leaving-the-site).

#### Mouse Back and Forward Buttons

The navigator handles the thumb buttons on most mice (XButton1 and XButton2) automatically, with no configuration. They call <xref:Singulink.UI.Navigation.NavigatorCore.HandleSystemBackRequest> and <xref:Singulink.UI.Navigation.NavigatorCore.HandleSystemForwardRequest> respectively.

## System Back and Forward

On platforms where the OS or the browser has back and forward gestures (Android, iOS, WASM, some desktops), hook them with <xref:Singulink.UI.Navigation.WinUI.Navigator.HookSystemNavigationRequests> (see above). The concrete navigator handles them with <xref:Singulink.UI.Navigation.NavigatorCore.HandleSystemBackRequest> and <xref:Singulink.UI.Navigation.NavigatorCore.HandleSystemForwardRequest>. These are host operations, so they are deliberately not part of <xref:Singulink.UI.Navigation.INavigator>, which view models use:

```csharp
bool handled = _navigator.HandleSystemBackRequest();
bool handled = _navigator.HandleSystemForwardRequest();
```

A back request returns `true` if any of these happened:

- a dialog was dismissed;
- a light-dismiss popup was closed;
- a navigation is in progress;
- a back navigation was started.

This follows the convention the OS expects: returning `false` lets the OS take its default action, such as closing the app.

## Graceful Shutdown

<xref:Singulink.UI.Navigation.NavigatorCore.TryShutDownAsync> tries to close the navigator gracefully by asking each active view model whether it is ready to unload, through the same guard methods as a navigation:

```csharp
if (await _navigator.TryShutDownAsync())
{
    // safe to close the window
}
else
{
    // a view model requested cancellation (e.g. unsaved changes prompt)
}
```

<xref:Singulink.UI.Navigation.WinUI.Navigator.HookWindowClosedEvents*> calls it for you when the user closes the window (see [Window Closing](#window-closing)).

</div>
