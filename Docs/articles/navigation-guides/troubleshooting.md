<div class="article">

# Fixing Common Problems

Each heading on this page is a symptom. Under it are the cause, the fix and a link to the page that covers it. Most of the navigator's checks run when the navigator is created, so many mistakes show up as an exception at startup rather than later.

## The Navigator Throws When It Is Created

The navigator checks the routes and mappings in its build action when it is constructed, and throws an <xref:System.InvalidOperationException> with one of these messages:

| Message starts with | Cause | Fix |
|---|---|---|
| `Parent view type '...' must implement 'Singulink.UI.Navigation.WinUI.IParentView'` | A view model has child routes, but its view does not host children | Implement <xref:Singulink.UI.Navigation.WinUI.IParentView> on the view (see [Parent Views and Child Navigation](parent-views.md)) |
| `Parent view model type '...' does not have any routes added yet` | A child route was added before its parent's route | Add parent routes before child routes (see [Registering Routes](defining-routes.md#registering-routes)) |
| `View model type '...' must be mapped via MapViewType<>() before adding routes` | A route was added for a view model that has no view mapped yet | Call <xref:Singulink.UI.Navigation.WinUI.NavigatorBuilder.MapRoutedView``2> before adding its routes |
| `View model type '...' is mapped but has no routes` | A view model is mapped to a view, but no route leads to it | Add a route for it, or remove the mapping |
| `View model type '...' has multiple public constructors`, or `does not have any public constructors` | The navigator creates view models with constructor injection, and needs exactly one public constructor | Give the view model a single public constructor |
| `Required parameter '...' is not a path hole in the route` | A view model with child routes gets a required parameter from the query string | Put every required parameter of a parent route in its path (see [Query Strings and Leaf View Models](route-parameters.md#query-strings-and-leaf-view-models)) |

A view model with child routes also cannot take a <xref:Singulink.UI.Navigation.RouteQuery> parameter, or a params model with a <xref:Singulink.UI.Navigation.RouteQuery> property, since only the leaf receives the query string.

## A View Model Cannot Be Created

```text
Cannot resolve required constructor parameter 'repo' of type 'Repo' for view model type 'DocumentViewModel'.
```

Nothing provides a constructor parameter: no ancestor view model provides it, and the root services don't have it.

- Register the service in <xref:Singulink.UI.Navigation.INavigatorBuilder.Services>, or provide it from an ancestor with `this.SetChildService(...)`.
- Call `SetChildService` in the ancestor's <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatedToAsync*> or <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnRouteNavigatedAsync*>, before its children are activated.
- If the service is optional, make the parameter nullable or give it a default value.

See [Sharing Services Between View Models](dependency-injection.md). <xref:Singulink.UI.Navigation.IDialogPresenter.CreateDialogViewModel*> reports the same problem for a dialog view model.

## My View's OnNavigatedTo Never Fires

The view derives from `Page`. The navigator hosts views in a `ContentControl`, not in a `Frame`, so the `Page` navigation events never fire. Derive views from `UserControl`, and put the logic in the view model's lifecycle methods (see [Mapping Views and Dialogs](winui-setup.md#mapping-views-and-dialogs) and [Routed View Models and Lifecycle](view-models.md)).

## The First Navigation Does Nothing or Fails

The app navigates from the window constructor, or starts the navigation with `_ = SomeAsync()`. Both are unreliable, because the XAML root is not ready yet. Run the initial navigation with <xref:Singulink.UI.Navigation.WinUI.Navigator.HookWindowActivatedEvent*>, called before the window is activated (see [Initial Navigation](winui-setup.md#initial-navigation)).

## A Deep Link Throws NavigationRouteException

Navigating to a URL string throws <xref:Singulink.UI.Navigation.NavigationRouteException> when the URL is malformed or matches no registered route. For the initial navigation, pass a fallback action to <xref:Singulink.UI.Navigation.WinUI.Navigator.HookWindowActivatedEvent*>. The fallback action receives the exception, and can show an error and navigate to a known-good route (see [Creating the Navigator](winui-setup.md#creating-the-navigator)). Elsewhere, wrap string navigations in try/catch (see [Navigating from a URL String](navigating.md#navigating-from-a-url-string)).

## OnNavigatedToAsync Runs Twice on the Same Instance

The view model is cached (<xref:Singulink.UI.Navigation.IRoutedViewModelBase.CanBeCached> returns `true`) or pinned, so returning to it calls <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatedToAsync*> again on the same instance. Skip work that was already done, and don't subscribe to events twice. Or stop caching it, if it doesn't need to keep its state (see [Keeping View Models Alive](caching-and-pinning.md)).

## The Navigator Throws in a Dialog View Model's Constructor

```text
View model is not associated with a dialog navigator.
```

The dialog view model was constructed with `new`, so it gets its navigator only when it is shown. Create it with <xref:Singulink.UI.Navigation.IDialogPresenter.CreateDialogViewModel*> to use `this.Navigator` in its constructor, or move that work to <xref:Singulink.UI.Navigation.IDialogViewModel.OnDialogShownAsync> (see [Creating Dialog View Models](dialogs.md#creating-dialog-view-models)).

## Showing a Dialog Throws

| Cause | Fix |
|---|---|
| A dialog shown from <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatedToAsync*> or <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnRouteNavigatedAsync*> is still open when the method completes, and the navigation continues to a child | Close the dialog before the method returns (see [Lifecycle Rules](view-models.md#lifecycle-rules)) |
| A dialog shown from a guard is still open when the guard completes | Await the dialog inside the guard |
| A dialog is shown while dialogs are blocked, such as from <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatedAwayAsync*> | Show it from another lifecycle method or a command. Check <xref:Singulink.UI.Navigation.IDialogPresenter.CanShowDialog> first when showing one from a background event. |
| The dialog view model was created by a different presenter, or a view model that provided one of its services is no longer active | Create the dialog view model with the presenter that shows it, immediately before showing it (see [Rules](dialogs.md#rules)) |
| A nested dialog is shown, or a dialog is closed, through a presenter that is not the top dialog | Use the top dialog's `Navigator` (see [Dialog Restrictions](dialogs.md#dialog-restrictions)) |

## The Navigator Throws From a Background Thread

```text
Navigator can only be accessed from the UI thread.
```

The navigator was used from a background thread, for example inside `Task.Run`. Move the call to the UI thread with <xref:Singulink.UI.Tasks.TaskRunner.SendAsync*> or <xref:Singulink.UI.Tasks.TaskRunner.Post(System.Action)> (see [Update the UI from a Background Thread](task-runner.md#update-the-ui-from-a-background-thread)).

## A Params Model Does Not Compile

The `[RouteParamsModel]` generator reports errors SUIN001 to SUIN009 when a params model breaks one of its rules, such as a missing `partial` or `required`. See the [rules table](route-parameters.md#rules) for each ID and its fix.

</div>
