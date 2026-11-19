<div class="article">

# Keeping View Models Alive

By default, the navigator disposes a view model along with its view when the app navigates away from it. Navigating to the route again, including by going back, creates a fresh instance. There are two ways to keep a view model alive while it is inactive:

| | Caching | Pinning |
|---|---|---|
| Turned on by | The view model, with <xref:Singulink.UI.Navigation.IRoutedViewModelBase.CanBeCached> | The app, with <xref:Singulink.UI.Navigation.INavigator.PinCurrentRoute> before leaving the view |
| Keeps the instance | While its entry is within the cache depth of the back or forward stack | Until the pin is disposed, regardless of caching settings and history |
| Typical use | Instant back navigation that keeps a list's scroll position | A half-filled form that survives a detour to reference material |

Both have the same cost: later navigations to the route reuse the **same instance** of the view model.

> [!CAUTION]
> A cached or pinned view model gets <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatedToAsync*> again on the same instance. It has to skip work that was already done and must not subscribe to events twice. Forgetting this fails silently, so only opt in for view models that are written for it.

## Caching

To keep a view model alive while it is inactive, so that returning to it is instant and keeps its state, return `true` from <xref:Singulink.UI.Navigation.IRoutedViewModelBase.CanBeCached>:

```csharp
public partial class FolderPageViewModel : ObservableObject, IRoutedViewModel<long>
{
    public bool CanBeCached => true;
}
```

Caching is opt-in because of the repeated <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatedToAsync*> calls (see the caution above).

- Cached entries are kept up to a configured depth in the back and forward stacks (see [Cache Depth](#cache-depth)).
- If a parent view model that provided a service to a child is evicted from the cache, all of its children are evicted too.
- If a view model implements <xref:System.IDisposable> or <xref:System.IAsyncDisposable>, the navigator calls <xref:System.IDisposable.Dispose> or <xref:System.IAsyncDisposable.DisposeAsync> automatically when it evicts the view model.

### Cache Depth

Cached view models are kept in memory along with their views for a limited number of back-stack and forward-stack entries. Past that depth, navigating to them again recreates them. The defaults are constants on <xref:Singulink.UI.Navigation.INavigatorBuilder>: <xref:Singulink.UI.Navigation.INavigatorBuilder.DefaultNavigationStacksSize>, <xref:Singulink.UI.Navigation.INavigatorBuilder.DefaultMaxBackStackCachedDepth> and <xref:Singulink.UI.Navigation.INavigatorBuilder.DefaultMaxForwardStackCachedDepth>. Override them when building the navigator:

```csharp
builder.ConfigureNavigationStacks(
    maxSize: 30,               // max entries in each stack
    maxBackCachedDepth: 10,    // keep the 10 most-recent back entries materialized
    maxForwardCachedDepth: 5);
```

Entries within the cached depth keep their view and view model instances. Entries beyond it release those instances but stay in the stack (by URL). Navigating to one of them materializes it again with fresh view model instances. See <xref:Singulink.UI.Navigation.INavigatorBuilder.ConfigureNavigationStacks(System.Int32,System.Int32,System.Int32)> for full details.

## Pinning a Route

Sometimes a user needs to leave a view and come back to it with its state intact, for example to look up reference material while filling out a form. Caching alone does not guarantee that:

- a view model that opts out of caching is disposed as soon as the app navigates away from it;
- a cached one is released once it falls outside the cache depth, or when its route drops out of the navigation stacks (e.g. when a new navigation clears the forward stack).

<xref:Singulink.UI.Navigation.INavigator.PinCurrentRoute> returns a <xref:Singulink.UI.Navigation.RoutePin> that keeps the current route's leaf view and view model materialized until it is disposed, regardless of caching settings or navigation history. Navigate back to the route with <xref:Singulink.UI.Navigation.INavigator.NavigateAsync(Singulink.UI.Navigation.NavigatorRoute)>, and the retained instances are reused:

```csharp
// Before leaving the form
_formPin = this.Navigator.PinCurrentRoute();
await this.Navigator.NavigateAsync(referenceRoute);

// Later, from anywhere in the app
await this.Navigator.NavigateAsync(_formPin.Route);   // same view model instance, state intact
_formPin.Dispose();
```

### Which view models can be pinned

A pinned view model must handle repeated <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatedToAsync*> calls the way a cached one does. <xref:Singulink.UI.Navigation.IRoutedViewModelBase.CanBePinned> controls this and defaults to <xref:Singulink.UI.Navigation.IRoutedViewModelBase.CanBeCached>. So a view model that opts out of caching keeps its guarantee of a fresh instance per activation, unless it explicitly opts into pinning:

```csharp
public partial class FormViewModel : ObservableObject, IRoutedViewModel<long>
{
    public bool CanBeCached => false;   // fresh instance per activation...
    public bool CanBePinned => true;    // ...except when pinned, which OnNavigatedToAsync handles

    public async Task OnNavigatedToAsync(NavigationArgs args)
    {
        if (Entry is not null)
            return; // Returning to the pinned form: state is intact, nothing to load.

        Entry = await LoadEntryAsync(this.Parameter);
    }

    [ObservableProperty]
    public partial Entry? Entry { get; private set; }
}
```

<xref:Singulink.UI.Navigation.INavigator.PinCurrentRoute> throws if the current leaf view model is not pinnable.

### Ancestors

The pin also retains each ancestor of the leaf, up to the first one that is not pinnable. Ancestors from that point up follow the normal caching rules, so the app is responsible for keeping them active while the pin matters (typically with a guard, see below). If such an ancestor is evicted and the pinned view models depended on services it provided, they are evicted with it and <xref:Singulink.UI.Navigation.RoutePin.IsPinned> becomes `false`. Navigating to the route afterwards creates fresh instances.

An app that needs a pinned view to survive leaving its parent context can make the parent pinnable (cacheable parents are pinnable by default). The pin then retains the parent too, regardless of cache depth.

### Points to keep in mind

| Topic | What happens |
|---|---|
| Returning to the pinned route | It is an ordinary new navigation: it pushes a new history entry and fires the usual lifecycle events. |
| <xref:Singulink.UI.Navigation.RoutePin.Route> | It is the live route entry that was pinned (see [Current Route](navigating.md#current-route)), so in-place updates made while it is still current are reflected in it. |
| Disposing the pin | Releases the retained instances on the next navigation, unless they are cached or active by then. |
| Shutting down | The navigator releases all pins automatically. |
| Leaving the reference material | Pinning a route does not stop the user from going elsewhere. To keep them from leaving without returning to (or discarding) the pinned view, use a guard that inspects <xref:Singulink.UI.Navigation.NavigatingArgs.TargetRoute> (see [Guarding and Redirecting Navigations](guards-and-redirects.md)). |

> [!WARNING]
> Always dispose pins. The navigator does not keep them alive: a pin dropped without being disposed holds its instances until it is garbage collected, and a pin that was never stored anywhere can be collected while the app still expects its route to be retained. Debug builds report undisposed pins.

</div>
