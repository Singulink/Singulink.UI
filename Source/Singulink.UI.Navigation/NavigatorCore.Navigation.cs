using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace Singulink.UI.Navigation;

/// <content>
/// Provides navigation related implementations for the navigator.
/// </content>
partial class NavigatorCore
{
    /// <inheritdoc cref="INavigator.NavigateAsync(string)"/>
    public async Task<NavigationResult> NavigateAsync(string route)
    {
        EnsureThreadAccess();

        string? anchor = null;
        int anchorIndex = route.IndexOf('#');

        if (anchorIndex >= 0)
        {
            anchor = Uri.UnescapeDataString(route[(anchorIndex + 1)..]);
            route = route[..anchorIndex];
        }

        RouteQuery query = RouteQuery.Empty;
        int queryIndex = route.IndexOf('?');

        if (queryIndex >= 0)
        {
            query = RouteQuery.Parse(route[(queryIndex + 1)..]);
            route = route[..queryIndex];
        }

        if (!TryMatchRoute(route, query, out var routeItems))
            throw new NavigationRouteException($"No route found for '{route}'.");

        return await NavigateNewAsyncCore(routeItems, anchor);
    }

    /// <inheritdoc cref="INavigator.NavigateAsync(IConcreteRootRoutePart, string?)"/>
    public async Task<NavigationResult> NavigateAsync(IConcreteRootRoutePart rootRoutePart, string? anchor = null)
    {
        EnsureThreadAccess();
        return await NavigateNewWithRouteCheckAsync([rootRoutePart], anchor);
    }

    /// <inheritdoc cref="INavigator.NavigateAsync(ConcreteRoute, string?)"/>
    public async Task<NavigationResult> NavigateAsync(ConcreteRoute route, string? anchor = null)
    {
        EnsureThreadAccess();
        return await NavigateNewWithRouteCheckAsync([.. route.RouteParts], anchor);
    }

    /// <inheritdoc cref="INavigator.NavigateAsync(NavigatorRoute)"/>
    public async Task<NavigationResult> NavigateAsync(NavigatorRoute route)
    {
        EnsureThreadAccess();

        if (route.IsEmpty)
            throw new ArgumentException("Cannot navigate to an empty route.", nameof(route));

        return await NavigateNewWithRouteCheckAsync([.. route.Parts], route.Anchor);
    }

    /// <inheritdoc cref="INavigator.NavigatePartialAsync(string?)"/>
    public async Task<NavigationResult> NavigatePartialAsync(string? anchor)
    {
        EnsureThreadAccess();
        return await NavigateNewAsyncCore(null, anchor);
    }

    /// <inheritdoc cref="INavigator.NavigatePartialAsync{TParentViewModel}(IConcreteChildRoutePart{TParentViewModel}, string?)"/>
    public async Task<NavigationResult> NavigatePartialAsync<TParentViewModel>(
        IConcreteChildRoutePart<TParentViewModel> childRoutePart,
        string? anchor = null)
        where TParentViewModel : class
    {
        return await NavigatePartialAsync(typeof(TParentViewModel), [childRoutePart], anchor);
    }

    /// <inheritdoc cref="INavigator.NavigatePartialAsync{TParentViewModel}(ConcretePartialRoute{TParentViewModel}, string?)"/>
    public async Task<NavigationResult> NavigatePartialAsync<TParentViewModel>(
        ConcretePartialRoute<TParentViewModel> route,
        string? anchor = null)
        where TParentViewModel : class
    {
        return await NavigatePartialAsync(typeof(TParentViewModel), [.. route.ChildRouteParts], anchor);
    }

    private async Task<NavigationResult> NavigatePartialAsync(Type parentViewModelType, List<IConcreteRoutePart> requestedChildRoutes, string? anchor)
    {
        var routeParts = GetCurrentRoutePartsToParent(parentViewModelType)
            .Concat(requestedChildRoutes)
            .ToList();

        return await NavigateNewWithRouteCheckAsync(routeParts, anchor);
    }

    /// <inheritdoc cref="INavigator.NavigateToParentAsync{TParentViewModel}(string?)"/>
    public Task<NavigationResult> NavigateToParentAsync<TParentViewModel>(string? anchor = null)
        where TParentViewModel : class
    {
        EnsureThreadAccess();
        return NavigateToParentAsync(typeof(TParentViewModel), anchor);
    }

    private async Task<NavigationResult> NavigateToParentAsync(Type parentViewModelType, string? anchor = null)
    {
        return await NavigateNewAsyncCore(GetParentRouteParts(parentViewModelType), anchor);
    }

    /// <inheritdoc cref="INavigator.GetPartialRoute{TParentViewModel}(IConcreteChildRoutePart{TParentViewModel}, string?)"/>
    public string GetPartialRoute<TParentViewModel>(IConcreteChildRoutePart<TParentViewModel> childRoutePart, string? anchor = null)
        where TParentViewModel : class
    {
        EnsureThreadAccess();
        return Route.GetRoute(GetCurrentRoutePartsToParent(typeof(TParentViewModel)).Append(childRoutePart), anchor);
    }

    /// <inheritdoc cref="INavigator.GetPartialRoute{TParentViewModel}(ConcretePartialRoute{TParentViewModel}, string?)"/>
    public string GetPartialRoute<TParentViewModel>(ConcretePartialRoute<TParentViewModel> route, string? anchor = null)
        where TParentViewModel : class
    {
        EnsureThreadAccess();
        return Route.GetRoute(GetCurrentRoutePartsToParent(typeof(TParentViewModel)).Concat(route.ChildRouteParts), anchor);
    }

    /// <inheritdoc cref="INavigator.GetParentRoute{TParentViewModel}(string?)"/>
    public string GetParentRoute<TParentViewModel>(string? anchor = null)
        where TParentViewModel : class
    {
        EnsureThreadAccess();
        return Route.GetRoute(GetParentRouteParts(typeof(TParentViewModel)), anchor);
    }

    /// <summary>
    /// Gets the current route parts up to the nearest parent with the specified view model type, not counting the current view itself.
    /// </summary>
    private List<IConcreteRoutePart> GetParentRouteParts(Type parentViewModelType)
    {
        var currentRoute = CurrentRouteCore ?? throw new InvalidOperationException("Cannot navigate to parent before the navigator has a route.");

        var routeParts = currentRoute.Items
            .Take(currentRoute.Items.Count - 1)
            .Select(ri => ri.ConcreteRoutePart)
            .ToList();

        int parentIndex = routeParts.FindLastIndex(rp => rp.RoutePart.ViewModelType == parentViewModelType);

        if (parentIndex < 0)
            throw new NavigationRouteException($"Current route does not contain a parent view model of type '{parentViewModelType}'.");

        return routeParts[..(parentIndex + 1)];
    }

    /// <inheritdoc cref="INavigator.GoBackAsync()"/>
    public async Task<NavigationResult> GoBackAsync()
    {
        EnsureThreadAccess();

        if (!HasBackHistory)
            throw new InvalidOperationException("Cannot navigate back when the back history is empty.");

        var route = _routeStack[_currentRouteIndex - 1];

        return await NavigateAsyncCore(NavigationType.Back, route, () => {
            _currentRouteIndex--;
            return null;
        });
    }

    /// <inheritdoc cref="INavigator.GoForwardAsync"/>
    public async Task<NavigationResult> GoForwardAsync()
    {
        EnsureThreadAccess();

        if (!HasForwardHistory)
            throw new InvalidOperationException("Cannot navigate forward when the forward history is empty.");

        var route = _routeStack[_currentRouteIndex + 1];

        return await NavigateAsyncCore(NavigationType.Forward, route, () => {
            _currentRouteIndex++;
            return null;
        });
    }

    /// <inheritdoc cref="INavigator.RefreshAsync"/>
    public async Task<NavigationResult> RefreshAsync()
    {
        EnsureThreadAccess();

        var route = CurrentRouteCore ?? throw new InvalidOperationException("Cannot refresh before the navigator has a route.");
        return await NavigateAsyncCore(NavigationType.Refresh, route, null);
    }

    /// <summary>
    /// Handles a system back request, such as when the user presses the back button on a mobile device, a hardware back button on a desktop or the back button
    /// in a web browser. Returns <see langword="true"/> if there is a dialog showing, a light dismiss popup was closed, a navigation is currently in progress
    /// or if a back navigation was initiated; otherwise <see langword="false"/> (meaning there was no back history).
    /// </summary>
    /// <remarks>
    /// If a dialog is showing and it implements <see cref="IDismissibleDialogViewModel"/>, the <see
    /// cref="IDismissibleDialogViewModel.OnDismissRequestedAsync"/> method will be called to allow the dialog to handle the back request. If the dialog is not
    /// dismissible or if a navigation is currently in progress then the back request will still be marked as handled but the request will be ignored and no
    /// navigation will occur.
    /// </remarks>
    public bool HandleSystemBackRequest()
    {
        EnsureThreadAccess();

        if (CloseLightDismissPopups() || _isNavigating)
            return true;

        if (IsShowingDialogCore)
        {
            TryDismissTopDialog();
            return true;
        }

        if (_currentRouteIndex <= 0)
            return false;

        TaskRunner.RunAndForget(GoBackAsync());

        return true;
    }

    /// <summary>
    /// Handles a system forward request, such as when the user presses the forward button on a mobile device, a hardware forward button on a desktop or the
    /// forward button in a web browser. Returns <see langword="true"/> if there is a dialog showing, a navigation is currently in progress or if a forward
    /// navigation was initiated; otherwise <see langword="false"/> (meaning there was no forward history).
    /// </summary>
    /// <remarks>
    /// If a dialog is showing or if a navigation is currently in progress then the forward request will still be marked as handled but the request will be
    /// ignored and no navigation will occur.
    /// </remarks>
    public bool HandleSystemForwardRequest()
    {
        EnsureThreadAccess();

        if (IsShowingDialogCore || _isNavigating)
            return true;

        if (_currentRouteIndex >= _routeStack.Count - 1)
            return false;

        TaskRunner.RunAndForget(GoForwardAsync());

        return true;
    }

    /// <inheritdoc cref="INavigator.UpdateCurrentRoute(string?)"/>
    public void UpdateCurrentRoute(string? anchor)
    {
        EnsureThreadAccess();

        var currentRoute = CurrentRouteCore ?? throw new InvalidOperationException("Cannot update route options before the navigator has a route.");

        if (currentRoute.Anchor == anchor)
            return;

        using var notifier = new PropertyChangedNotifier(this);
        currentRoute.Update(anchor);
    }

    /// <inheritdoc cref="INavigator.UpdateCurrentRoute(IConcreteRoutePart, string?)"/>
    public void UpdateCurrentRoute(IConcreteRoutePart concreteRoutePart, string? anchor = null)
    {
        EnsureThreadAccess();

        var currentRoute = CurrentRouteCore ?? throw new InvalidOperationException("Cannot update the current route before the navigator has a route.");

        var lastItem = currentRoute.Items[^1];

        if (concreteRoutePart.RoutePart.ViewModelType != lastItem.ViewModelType)
        {
            throw new ArgumentException(
                $"The view model type '{concreteRoutePart.RoutePart.ViewModelType}' of the specified route part does not match " +
                $"the view model type '{lastItem.ViewModelType}' of the last route part in the current route.",
                nameof(concreteRoutePart));
        }

        if (lastItem.ConcreteRoutePart.Equals(concreteRoutePart) && currentRoute.Anchor == anchor)
            return;

        using var notifier = new PropertyChangedNotifier(this);
        currentRoute.Update(concreteRoutePart, anchor);
    }

    /// <inheritdoc cref="INavigator.PinCurrentRoute"/>
    public RoutePin PinCurrentRoute()
    {
        EnsureThreadAccess();

        var currentRoute = CurrentRouteCore ?? throw new InvalidOperationException("Cannot pin the current route before the navigator has a route.");

        var leafItem = currentRoute.Items[^1];

        if (!leafItem.ViewModel!.CanBePinned)
        {
            throw new InvalidOperationException(
                $"The current route cannot be pinned because its view model of type '{leafItem.ViewModel.GetType()}' is not pinnable " +
                $"(see {nameof(IRoutedViewModelBase)}.{nameof(IRoutedViewModelBase.CanBePinned)}).");
        }

        // Pin the leaf and its contiguous pinnable ancestors. Ancestors above the first non-pinnable one are left to the normal caching rules, since if that
        // ancestor is evicted then everything beneath it that depends on it is evicted as well.

        var pinnedItems = new List<NavigationItem>();

        for (int i = currentRoute.Items.Count - 1; i >= 0 && currentRoute.Items[i].ViewModel!.CanBePinned; i--)
            pinnedItems.Add(currentRoute.Items[i]);

        var pin = new RoutePin(this, currentRoute);
        _pins.Add(new PinEntry(new WeakReference<RoutePin>(pin), currentRoute, pinnedItems));

        return pin;
    }

    /// <summary>
    /// Stops retaining the specified pin's route. Its materialized components are released by the next trim (i.e. on the next navigation) unless they are
    /// still cached, pinned or active by then.
    /// </summary>
    internal void ReleasePin(RoutePin pin)
    {
        EnsureThreadAccess();

        int index = _pins.FindIndex(e => e.IsPin(pin));

        if (index >= 0)
        {
            _releasedPinRoutes.Add(_pins[index].Route);
            _pins.RemoveAt(index);
        }
    }

    /// <summary>
    /// Releases all pins so that a subsequent trim disposes their routes' materialized components.
    /// </summary>
    private void ReleaseAllPins()
    {
        foreach (var entry in _pins)
        {
            entry.InvalidatePin();
            _releasedPinRoutes.Add(entry.Route);
        }

        _pins.Clear();
    }

    /// <inheritdoc cref="INavigator.ClearHistoryAsync"/>
    public async ValueTask ClearHistoryAsync()
    {
        EnsureThreadAccess();

        if (_routeStack.Count is 0)
            return;

        var currentRoute = _routeStack[_currentRouteIndex];
        var removedRoutes = _routeStack;

        using (EnterNavigationGuard(blockDialogs: true))
        {
            using (new PropertyChangedNotifier(this))
            {
                removedRoutes.RemoveAt(_currentRouteIndex);
                _routeStack = [currentRoute];
                _currentRouteIndex = 0;
            }

            await TrimRoutesAndCacheAsync(removedRoutes);
        }
    }

    /// <inheritdoc cref="INavigator.GetBackStack"/>
    public IReadOnlyList<NavigatorRoute> GetBackStack()
    {
        EnsureThreadAccess();

        if (_currentRouteIndex <= 0)
            return [];

        var stack = _routeStack[.._currentRouteIndex];
        stack.Reverse();

        return stack;
    }

    /// <inheritdoc cref="INavigator.GetForwardStack"/>
    public IReadOnlyList<NavigatorRoute> GetForwardStack()
    {
        EnsureThreadAccess();

        if (_currentRouteIndex >= _routeStack.Count - 1)
            return [];

        return _routeStack[(_currentRouteIndex + 1)..];
    }

    /// <inheritdoc cref="INavigator.CurrentRouteHasParent{TViewModel}"/>
    public bool CurrentRouteHasParent<TViewModel>()
    {
        EnsureThreadAccess();

        var currentRoute = CurrentRouteCore;

        if (currentRoute is null)
            return false;

        return currentRoute.Items
            .Take(currentRoute.Items.Count - 1)
            .Any(ri => ri.ConcreteRoutePart.RoutePart.ViewModelType == typeof(TViewModel));
    }

    /// <inheritdoc cref="INavigator.GetCurrentRoutePartsToParent(Type)"/>
    public IEnumerable<IConcreteRoutePart> GetCurrentRoutePartsToParent(Type parentViewModelType)
    {
        EnsureThreadAccess();

        var currentRoute = CurrentRouteCore ?? throw new InvalidOperationException("Cannot perform partial routing operations before the navigator has a route.");

        int parentRouteItemIndex = -1;

        for (int i = currentRoute.Items.Count - 1; i >= 0; i--)
        {
            if (currentRoute.Items[i].ViewModelType == parentViewModelType)
            {
                parentRouteItemIndex = i;
                break;
            }
        }

        if (parentRouteItemIndex < 0)
            throw new NavigationRouteException($"Current route does not contain a parent view model of type '{parentViewModelType}'.");

        return currentRoute.Items
            .Take(parentRouteItemIndex + 1)
            .Select(ri => ri.ConcreteRoutePart);
    }

    /// <inheritdoc cref="INavigator.CurrentPathStartsWith(IConcreteRootRoutePart)"/>
    public bool CurrentPathStartsWith(IConcreteRootRoutePart rootRoutePart)
    {
        EnsureThreadAccess();
        return CurrentPathStartsWith([rootRoutePart]);
    }

    /// <inheritdoc cref="INavigator.CurrentPathStartsWith(ConcreteRoute)"/>
    public bool CurrentPathStartsWith(ConcreteRoute route)
    {
        EnsureThreadAccess();
        return CurrentPathStartsWith([.. route.RouteParts]);
    }

    private bool CurrentPathStartsWith(List<IConcreteRoutePart> routeParts)
    {
        string? current = CurrentRouteCore?.Path;

        if (current is null)
            return false;

        string partial = Route.GetRoute(routeParts);

        if (!current.StartsWith(partial, StringComparison.OrdinalIgnoreCase))
            return false;

        return partial.Length == current.Length || current[partial.Length] is '/';
    }

    /// <summary>
    /// Shuts down the navigator by releasing all views and view model resources. Returns <see langword="false"/> if shutdown, navigation or busy tasks are in
    /// progress, dialogs are showing, or any view models are preventing navigating away from the current view; otherwise returns <see langword="true"/> after
    /// successfully shutting down.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This method should only be called when the navigator is no longer needed (e.g. when the window hosting it is being closed) to ensure that all resources
    /// are properly released. This is important in multi-window applications to prevent memory leaks but is not strictly necessary in single-window
    /// applications since all resources should be released when the application exits. Navigating or showing dialogs is blocked after the shutdown completes
    /// and attempting to do so will result in an <see cref="InvalidOperationException"/> being thrown.</para>
    /// <para>
    /// It may still be beneficial to call this method in single-window applications when the window should be prevented from being closed when dialogs are
    /// showing or navigating away from the current view is blocked by a view model (e.g. if the user has unsaved changes). The navigator queries active view
    /// models to see if they allow navigating away by calling <see cref="IRoutedViewModelBase.OnNavigatingAwayAsync(NavigatingArgs)"/>.</para>
    /// <para>
    /// If the shutdown process is aborted and the method returns <see langword="false"/> then closing the window should be cancelled.</para>
    /// </remarks>
    public async Task<bool> TryShutDownAsync()
    {
        EnsureThreadAccess();

        if (_isNavigating || IsShowingDialogCore || TaskRunner.IsBusy)
            return false;

        using var notifier = new PropertyChangedNotifier(this);

        _isNavigating = true;

        try
        {
            CloseLightDismissPopups();
            notifier.Update();

            bool navigatedAway = await TaskRunner.RunAsBusyAsync(
                NavigateAwayAsyncCore(NavigationType.New, targetRoute: null, numRouteItemsToKeep: 0, notifier, () => {
                    var removedRoutes = _routeStack.ToList();
                    _routeStack.Clear();
                    _currentRouteIndex = -1;
                    ReleaseAllPins();

                    return removedRoutes;
                }));

            if (!navigatedAway)
                return false;

            PropertyChanged = null;
            _blockDialogs = true;
            _blockNavigation = true;

            OnShutDown();

            await TaskRunner.WaitForIdleAsync(waitForNonBusyTasks: false);
            return true;
        }
        finally
        {
            _isNavigating = false;
        }
    }

    /// <summary>
    /// Runs only the cancellable "navigating away" voting phase of a full shutdown by invoking <c>OnNavigatingAwayAsync</c> / <c>OnRouteNavigatingAsync</c>
    /// on each currently navigated-to route item. Returns <see langword="true"/> if no view model cancelled, otherwise <see langword="false"/>. Performs no
    /// teardown so it is safe to use as a non-destructive probe (e.g. for the WebAssembly <c>beforeunload</c> event). Returns a faulted/false task without
    /// starting any work if <see cref="CanMaybeShutDownNow"/> is <see langword="false"/>. The navigator is marked busy synchronously and unmarked when the
    /// returned task completes, regardless of whether the caller awaits it, so it is safe to call from synchronous host event handlers.
    /// </summary>
    protected Task<bool> TryShutDownProbeAsync()
    {
        EnsureThreadAccess();

        if (!CanMaybeShutDownNow)
            return Task.FromResult(false);

        var notifier = new PropertyChangedNotifier(this);
        _isNavigating = true;
        notifier.Update();

        var task = TaskRunner.RunAsBusyAsync(() => ProbeNavigateAwayAsync(NavigationType.New, targetRoute: null, numRouteItemsToKeep: 0, notifier));

        // Reset the busy flag and dispose the notifier on the UI thread when the probe finishes, regardless of whether the caller awaits the task. This
        // ensures the navigator self-heals if the probe stays async (e.g. a view model awaits an unsaved-changes dialog) and the caller cannot await us
        // (browser beforeunload listeners are synchronous).
        _ = task.ContinueWith(
            _ => {
                _isNavigating = false;
                notifier.Dispose();
            },
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.FromCurrentSynchronizationContext());

        return task;
    }

    private Task<NavigationResult> NavigateNewWithRouteCheckAsync(IReadOnlyList<IConcreteRoutePart> routeParts, string? anchor)
    {
        EnsureNonLeafPartsHaveNoQuery(routeParts);
        EnsureRoutePartsResolveToExpectedRoute(routeParts);
        return NavigateNewAsyncCore(routeParts, anchor);
    }

    private async Task<NavigationResult> NavigateNewAsyncCore(IReadOnlyList<IConcreteRoutePart>? routeParts, string? anchor)
    {
        var currentRoute = CurrentRouteCore;
        var routeItems = routeParts is not null
            ? BuildRouteItems(routeParts)
            : currentRoute?.Items ?? throw new InvalidOperationException("Cannot perform partial routing operations before the navigator has a route.");

        var route = currentRoute is not null && routeItems.SequenceEqual(currentRoute.Items) && anchor == currentRoute.Anchor
            ? currentRoute
            : new NavigatorRoute(routeItems, anchor);

        return await NavigateAsyncCore(NavigationType.New, route, () => {
            List<NavigatorRoute>? removedRoutes = null;

            if (_currentRouteIndex < _routeStack.Count - 1)
            {
                removedRoutes = _routeStack.Skip(_currentRouteIndex + 1).ToList();
                _routeStack.RemoveRange(_currentRouteIndex + 1, removedRoutes.Count);
            }

            if (_isRedirecting && _currentRouteIndex > 0)
            {
                (removedRoutes ??= []).Add(_routeStack[_currentRouteIndex]);
                _routeStack[_currentRouteIndex] = route;
            }
            else if (route != CurrentRouteCore)
            {
                _routeStack.Add(route);
                _currentRouteIndex = _routeStack.Count - 1;
            }

            return removedRoutes;
        });

        IReadOnlyList<NavigationItem> BuildRouteItems(IReadOnlyList<IConcreteRoutePart> routeParts)
        {
            // Pinned routes are candidates too so that their retained items are reused even after they have left the navigation stacks, which also
            // maintains the invariant that equal route parts always map to the same item instances among the routes the navigator holds.

            var commonRouteCandidates = _pins.Count is 0 ? _routeStack : [.. _routeStack, .. _pins.Select(e => e.Route)];
            int i; // number of common route parts

            for (i = 0; i < routeParts.Count; i++)
            {
                var newCandidates = commonRouteCandidates
                    .Where(ri => i < ri.Items.Count && ri.Items[i].ConcreteRoutePart.Equals(routeParts[i]))
                    .ToList();

                if (newCandidates.Count is 0)
                    break;

                commonRouteCandidates = newCandidates;
            }

            var routeItems = new List<NavigationItem>(routeParts.Count);

            // Copy common items

            if (i > 0)
                routeItems.AddRange(commonRouteCandidates[0].Items.Take(i));

            // Create remaining items

            for (; i < routeParts.Count; i++)
            {
                var parentRouteItem = i > 0 ? routeItems[i - 1] : null;
                var routePart = routeParts[i];
                var viewModelType = routePart.RoutePart.ViewModelType;

                routeItems.Add(new(parentRouteItem, routePart, viewModelType));
            }

            return routeItems;
        }
    }

    private async Task<NavigationResult> NavigateAsyncCore(
        NavigationType navigationType, NavigatorRoute route, Func<List<NavigatorRoute>?>? updateRouteStackAndGetRemovedRoutes)
    {
        if (IsShowingDialogCore)
            throw new InvalidOperationException("Cannot navigate while a dialog is shown.");

        if (_blockNavigation)
            throw new InvalidOperationException("Navigation requested at an invalid time while navigation is blocked.");

        using var notifier = new PropertyChangedNotifier(this);

        bool wasNavigating = _isNavigating;
        _isNavigating = true;

        object? navigationStartingState = OnNavigationStarting(navigationType, route);
        var result = NavigationResult.Cancelled;

        try
        {
            CloseLightDismissPopups();
            notifier.Update();

            result = await TaskRunner.RunAsBusyAsync(DoNavigateAsync);
            return result;
        }
        finally
        {
            _isNavigating = wasNavigating;

            try
            {
                OnNavigationCompleted(navigationType, route, result, navigationStartingState);
            }
            catch
            {
                // Don't mask any in-flight exception from the navigation itself.
            }
        }

        async Task<NavigationResult> DoNavigateAsync()
        {
            var currentRoute = CurrentRouteCore ?? EmptyRoute;

            int numRouteItemsToKeep = currentRoute.Items.Zip(route.Items)
                .TakeWhile(pair => pair.First == pair.Second)
                .Count();

            if (!await NavigateAwayAsyncCore(navigationType, route, numRouteItemsToKeep, notifier, updateRouteStackAndGetRemovedRoutes))
                return NavigationResult.Cancelled;

            object? viewNavigator = _rootViewNavigator;

            for (int i = 0; i < route.Items.Count; i++)
            {
                var routeItem = route.Items[i];
                bool hasChildNavigation = i < route.Items.Count - 1;

                if (viewNavigator is null)
                {
                    throw new InvalidOperationException(
                        $"Cannot navigate to view model of type '{routeItem.ViewModelType}' because the parent view navigator is null " +
                        $"(view model '{route.Items[i - 1].ViewModelType}').");
                }

                using (EnterNavigationGuard(blockDialogs: true))
                {
                    EnsureMaterialized(routeItem);
                    SetActiveView(viewNavigator, routeItem.View);
                }

                var args = new NavigationArgs(this, navigationType, hasChildNavigation);

                using (EnterNavigationGuard(blockDialogs: false))
                {
                    void EnsureDialogsClosed()
                    {
                        if (hasChildNavigation && IsShowingDialogCore)
                        {
                            throw new InvalidOperationException(
                                $"All dialogs must be closed before completing navigated event tasks with child navigations " +
                                $"(view model '{routeItem.ViewModel.GetType()}').");
                        }
                    }

                    if (!routeItem.AlreadyNavigatedTo)
                    {
                        routeItem.AlreadyNavigatedTo = true;
                        OnViewModelLifecycleInvoking(routeItem.ViewModel!, ViewModelLifecycleStage.NavigatedTo);
                        await routeItem.ViewModel!.OnNavigatedToAsync(args);
                        EnsureDialogsClosed();
                    }

                    if (args.Redirect is null)
                    {
                        OnViewModelLifecycleInvoking(routeItem.ViewModel, ViewModelLifecycleStage.RouteNavigated);
                        await routeItem.ViewModel.OnRouteNavigatedAsync(args);
                        EnsureDialogsClosed();
                    }
                }

                if (args.Redirect is not null)
                {
                    bool wasRedirecting = _isRedirecting;

                    try
                    {
                        OnNavigationRedirecting(routeItem.ViewModel, args.Redirect);
                        _isRedirecting = true;
                        return await args.Redirect.ExecuteAsync(this);
                    }
                    finally
                    {
                        _isRedirecting = wasRedirecting;
                    }
                }

                viewNavigator = routeItem.ChildViewNavigator;
            }

            return NavigationResult.Success;
        }
    }

    private async Task<bool> NavigateAwayAsyncCore(
        NavigationType navigationType,
        NavigatorRoute? targetRoute,
        int numRouteItemsToKeep,
        PropertyChangedNotifier notifier,
        Func<List<NavigatorRoute>?>? updateRouteStackAndGetRemovedRoutes)
    {
        var currentRoute = CurrentRouteCore;

        if (!await ProbeNavigateAwayAsync(navigationType, targetRoute, numRouteItemsToKeep, notifier))
            return false;

        using (EnterNavigationGuard(blockDialogs: true))
        {
            if (currentRoute is not null)
            {
                // Clear child view navigators for items being navigated away from
                for (int i = Math.Max(0, numRouteItemsToKeep - 1); i < currentRoute.Items.Count; i++)
                {
                    if (currentRoute.Items[i].ChildViewNavigator is { } childNavigator)
                        SetActiveView(childNavigator, null);
                }

                if (numRouteItemsToKeep is 0)
                    SetActiveView(_rootViewNavigator, null);

                foreach (var routeItem in currentRoute.Items.Skip(numRouteItemsToKeep).Reverse())
                {
                    if (routeItem.AlreadyNavigatedTo)
                    {
                        routeItem.AlreadyNavigatedTo = false;
                        OnViewModelLifecycleInvoking(routeItem.ViewModel, ViewModelLifecycleStage.NavigatedAway);
                        await routeItem.ViewModel.OnNavigatedAwayAsync();
                    }
                }
            }

            if (updateRouteStackAndGetRemovedRoutes is not null)
            {
                var removedRoutes = updateRouteStackAndGetRemovedRoutes.Invoke();
                await TrimRoutesAndCacheAsync(removedRoutes);
            }

            notifier.Update();
        }

        return true;
    }

    /// <summary>
    /// Runs only the cancellable "navigating away" voting phase of <see cref="NavigateAwayAsyncCore"/> by invoking <c>OnNavigatingAwayAsync</c> /
    /// <c>OnRouteNavigatingAsync</c> on each currently navigated-to route item and observing <see cref="NavigatingArgs.Cancel"/>. Returns <see
    /// langword="true"/> if no view model cancelled, otherwise <see langword="false"/>. This phase performs no teardown so it is safe to use as a
    /// non-destructive probe (e.g. for <c>beforeunload</c> on the browser).
    /// </summary>
    private async Task<bool> ProbeNavigateAwayAsync(
        NavigationType navigationType, NavigatorRoute? targetRoute, int numRouteItemsToKeep, PropertyChangedNotifier notifier)
    {
        var currentRoute = CurrentRouteCore;

        if (_isRedirecting || currentRoute is null)
            return true;

        using (EnterNavigationGuard(blockDialogs: false))
        {
            notifier.Update();

            for (int i = currentRoute.Items.Count - 1; i >= 0; i--)
            {
                var routeItem = currentRoute.Items[i];

                if (routeItem.AlreadyNavigatedTo)
                {
                    bool willNavigateAway = i >= numRouteItemsToKeep;
                    var args = new NavigatingArgs(this, navigationType, targetRoute);

                    void EnsureDialogsClosed()
                    {
                        if (IsShowingDialogCore)
                        {
                            throw new InvalidOperationException(
                                $"All dialogs must be closed before completing navigating event tasks " +
                                $"(view model '{routeItem.ViewModel.GetType()}').");
                        }
                    }

                    if (willNavigateAway)
                    {
                        OnViewModelLifecycleInvoking(routeItem.ViewModel, ViewModelLifecycleStage.NavigatingAway);
                        await routeItem.ViewModel.OnNavigatingAwayAsync(args);
                        EnsureDialogsClosed();

                        if (args.Cancel)
                            return false;
                    }

                    OnViewModelLifecycleInvoking(routeItem.ViewModel, ViewModelLifecycleStage.RouteNavigating);
                    await routeItem.ViewModel.OnRouteNavigatingAsync(args);
                    EnsureDialogsClosed();

                    if (args.Cancel)
                        return false;
                }
            }
        }

        return true;
    }

    private async ValueTask TrimRoutesAndCacheAsync(List<NavigatorRoute>? removedRoutes)
    {
        if (_routeStack.Count > _maxStackSize)
        {
            int trimCount = _routeStack.Count - _maxStackSize;
            _routeStack.RemoveRange(0, trimCount);
            _currentRouteIndex -= trimCount;
        }

        var keepMaterialized = new HashSet<NavigationItem>(_routeStack.Count * 3);

        int cachedStartIndex = Math.Max(0, _currentRouteIndex - _maxBackStackCachedDepth);
        int cachedEndIndex = Math.Min(_routeStack.Count - 1, _currentRouteIndex + _maxForwardStackCachedDepth);

        // Keep all materialized components on route items that can be cached within the cached range

        for (int j = cachedStartIndex; j <= cachedEndIndex; j++)
        {
            var route = _routeStack[j];

            foreach (var item in route.Items)
            {
                // Always keep items from the current route

                if (item.IsMaterialized && (j == _currentRouteIndex || item.ViewModel.CanBeCached))
                    keepMaterialized.Add(item);
            }
        }

        // Pins that were dropped without being disposed are released here once they have been garbage collected, so that they don't retain their routes
        // forever.

        _pins.RemoveAll(entry => {
            if (entry.IsAlive)
                return false;

            _releasedPinRoutes.Add(entry.Route);
            return true;
        });

        // Keep all materialized components that pins retain, whether or not their routes are still in the stack

        foreach (var entry in _pins)
        {
            foreach (var item in entry.Items)
            {
                if (item.IsMaterialized)
                    keepMaterialized.Add(item);
            }
        }

        // Determine the materialized items to dispose across every route the navigator holds: the stack, routes removed from it, routes released from pins
        // since the last trim (which may no longer be in the stack) and pinned routes (so that evicting an ancestor that pinned items depend on evicts them
        // too). Routes list their items from root to leaf and items are shared between routes, so visiting each route's items in order sees an item's parent
        // (in this or an earlier route) before the item itself, which lets the dependent-children cascade be resolved in a single pass.

        var routes = _routeStack.AsEnumerable();

        if (removedRoutes is not null)
            routes = routes.Concat(removedRoutes);

        if (_releasedPinRoutes.Count > 0)
        {
            routes = routes.Concat(_releasedPinRoutes.ToList());
            _releasedPinRoutes.Clear();
        }

        if (_pins.Count > 0)
            routes = routes.Concat(_pins.Select(e => e.Route));

        var disposeItems = new List<NavigationItem>();
        var disposeSet = new HashSet<NavigationItem>();

        foreach (var route in routes)
        {
            foreach (var item in route.Items)
            {
                if (!item.IsMaterialized || disposeSet.Contains(item))
                    continue;

                // If a disposed item has dependent children, its children must be disposed as well since they may hold references to the disposed parent or
                // disposed services that the parent provided.

                bool parentDisposed = item.ParentItem is { } parent && disposeSet.Contains(parent) && parent.HasDependentChildren;

                if (parentDisposed || !keepMaterialized.Contains(item))
                {
                    disposeSet.Add(item);
                    disposeItems.Add(item);
                }
            }
        }

        if (disposeItems.Count is 0)
            return;

        // Pins whose retained items are being disposed (because an ancestor they depend on was evicted) no longer hold anything.

        _pins.RemoveAll(entry => {
            if (!entry.Items.Any(disposeSet.Contains))
                return false;

            entry.InvalidatePin();
            return true;
        });

        foreach (var item in disposeItems)
            await item.DisposeMaterializedComponents();
    }

    private bool TryMatchRoute(string routeString, RouteQuery query, [MaybeNullWhen(false)] out List<IConcreteRoutePart> routeParts)
    {
        routeParts = [];

        if (TryMatchRoute(routeString, query, null, routeParts, out _))
        {
            routeParts.Reverse();
            return true;
        }

        return false;
    }

    private bool TryMatchRoute(ReadOnlySpan<char> routeString, RouteQuery query, Type? parentViewModelType, List<IConcreteRoutePart> routeParts, out ReadOnlySpan<char> rest)
    {
        foreach (var routePart in _routeParts)
        {
            if (routePart.ParentViewModelType != parentViewModelType)
                continue;

            var partQuery = _viewModelTypesWithChildren.Contains(routePart.ViewModelType) ? RouteQuery.Empty : query;

            if (!routePart.TryMatch(routeString, partQuery, out var concreteRoute, out rest))
                continue;

            if (rest.Length is 0 || TryMatchRoute(rest, query, routePart.ViewModelType, routeParts, out rest))
            {
                routeParts.Add(concreteRoute);
                return true;
            }
        }

        rest = routeString;
        return false;
    }

    private void EnsureNonLeafPartsHaveNoQuery(IReadOnlyList<IConcreteRoutePart> routeParts)
    {
        foreach (var routePart in routeParts)
        {
            if (routePart.Query.Count > 0 && _viewModelTypesWithChildren.Contains(routePart.RoutePart.ViewModelType))
            {
                throw new ArgumentException(
                    $"Route part '{routePart}' for view model '{routePart.RoutePart.ViewModelType}' has registered child routes but its route contains " +
                    $"query parameters ('{routePart.Query}'). Non-leaf route parts cannot have query parameters. This can happen when a " +
                    $"parameter model has optional properties that are not path holes in the route, or when a route group does not have a " +
                    $"candidate whose path holes cover all supplied parameters, causing extra values to overflow into the query string.");
            }
        }
    }

    private void EnsureRoutePartsResolveToExpectedRoute(IReadOnlyList<IConcreteRoutePart> routeParts)
    {
        string pathString = string.Join("/", routeParts.Select(p => p.Path).Where(p => p.Length > 0));
        var query = routeParts.Count > 0 ? routeParts[^1].Query : RouteQuery.Empty;

        if (!TryMatchRoute(pathString, query, out var foundRouteItems))
            throw new NavigationRouteException($"No route found for '{pathString}'.");

        if (!foundRouteItems.SequenceEqual(routeParts))
        {
            throw new NavigationRouteException(
                $"Route '{pathString}' matched a different route than what was specified. " +
                $"Routes may be misconfigured, missing or specified in an incorrect order.");
        }
    }

    private void EnsureMaterialized(NavigationItem item)
    {
        if (item.IsMaterialized)
            return;

        var mappingInfo = _viewModelTypeToMappingInfo[item.ViewModelType];
        object view = mappingInfo.CreateView();
        var viewModel = mappingInfo.CreateViewModel(this, item);

        WireView(view, viewModel, out object? childViewNavigator);

        item.ViewModel = viewModel;
        item.View = view;
        item.ChildViewNavigator = childViewNavigator;
    }
}
