#pragma warning disable SA1402 // File may only contain a single type
#pragma warning disable SA1649 // File name should match first type name

namespace Singulink.UI.Navigation.Testing;

/// <summary>
/// Base type for the events recorded by <see cref="TestNavigator.Events"/>, in the order they occurred.
/// </summary>
public abstract record NavigatorEvent;

/// <summary>
/// A navigation started.
/// </summary>
/// <param name="NavigationType">The type of the navigation.</param>
/// <param name="Route">The route being navigated to.</param>
public sealed record NavigationStartedEvent(NavigationType NavigationType, NavigatorRoute Route) : NavigatorEvent;

/// <summary>
/// A navigation completed with the specified result.
/// </summary>
/// <param name="NavigationType">The type of the navigation.</param>
/// <param name="Route">The route that was navigated to.</param>
/// <param name="Result">The result of the navigation.</param>
public sealed record NavigationCompletedEvent(NavigationType NavigationType, NavigatorRoute Route, NavigationResult Result) : NavigatorEvent;

/// <summary>
/// A view model requested a redirect during navigation. The redirect is executed immediately after this event.
/// </summary>
/// <param name="ViewModel">The view model that requested the redirect.</param>
/// <param name="Redirect">The requested redirect.</param>
public sealed record NavigationRedirectedEvent(IRoutedViewModelBase ViewModel, Redirect Redirect) : NavigatorEvent;

/// <summary>
/// A routed view model was created for a route.
/// </summary>
/// <param name="ViewModel">The view model that was created.</param>
public sealed record ViewModelCreatedEvent(IRoutedViewModelBase ViewModel) : NavigatorEvent;

/// <summary>
/// A routed view model became the active view model at its level of the view hierarchy.
/// </summary>
/// <param name="ViewModel">The view model that became active.</param>
public sealed record ViewModelActivatedEvent(IRoutedViewModelBase ViewModel) : NavigatorEvent;

/// <summary>
/// A routed view model stopped being the active view model at its level of the view hierarchy.
/// </summary>
/// <param name="ViewModel">The view model that stopped being active.</param>
public sealed record ViewModelDeactivatedEvent(IRoutedViewModelBase ViewModel) : NavigatorEvent;

/// <summary>
/// A lifecycle method is about to be invoked on a routed view model.
/// </summary>
/// <param name="ViewModel">The view model whose lifecycle method is about to be invoked.</param>
/// <param name="Stage">The lifecycle method that is about to be invoked.</param>
public sealed record ViewModelLifecycleEvent(IRoutedViewModelBase ViewModel, ViewModelLifecycleStage Stage) : NavigatorEvent;

/// <summary>
/// A dialog was shown. <see cref="ParentViewModel"/> is the dialog it was shown from, or <see langword="null"/> for a top-level dialog.
/// </summary>
/// <param name="ViewModel">The view model of the dialog that was shown.</param>
/// <param name="ParentViewModel">The view model of the dialog it was shown from, or <see langword="null"/> for a top-level dialog.</param>
public sealed record DialogShownEvent(IDialogViewModel ViewModel, IDialogViewModel? ParentViewModel) : NavigatorEvent;

/// <summary>
/// A dialog was closed. The result (if any) is available through the dialog view model and the task returned by <c>ShowDialogAsync</c>.
/// </summary>
/// <param name="ViewModel">The view model of the dialog that was closed.</param>
public sealed record DialogClosedEvent(IDialogViewModel ViewModel) : NavigatorEvent;

/// <summary>
/// A dismiss request (equivalent to the escape key or system back) was delivered to the top dialog.
/// </summary>
/// <param name="ViewModel">The view model of the dialog that received the dismiss request.</param>
public sealed record DialogDismissRequestedEvent(IDialogViewModel ViewModel) : NavigatorEvent;

/// <summary>
/// A layer became covered by a dialog shown above it, or was uncovered when that dialog closed. <see cref="ViewModel"/> is the covered dialog, or
/// <see langword="null"/> for the root view.
/// </summary>
/// <param name="ViewModel">The view model of the covered dialog, or <see langword="null"/> for the root view.</param>
/// <param name="IsCovered"><see langword="true"/> if the layer became covered; <see langword="false"/> if it was uncovered.</param>
public sealed record LayerCoveredEvent(IDialogViewModel? ViewModel, bool IsCovered) : NavigatorEvent;

/// <summary>
/// Focus was restored to a dialog after a dialog above it closed.
/// </summary>
/// <param name="ViewModel">The view model of the dialog that focus was restored to.</param>
public sealed record DialogFocusRestoredEvent(IDialogViewModel ViewModel) : NavigatorEvent;

/// <summary>
/// The busy state of a task runner changed. <see cref="DialogViewModel"/> identifies the dialog whose task runner changed, or <see langword="null"/>
/// for the navigator's root task runner.
/// </summary>
/// <param name="DialogViewModel">The view model of the dialog whose task runner changed, or <see langword="null"/> for the root task runner.</param>
/// <param name="IsBusy"><see langword="true"/> if the task runner became busy; <see langword="false"/> if it stopped being busy.</param>
public sealed record BusyChangedEvent(IDialogViewModel? DialogViewModel, bool IsBusy) : NavigatorEvent;
