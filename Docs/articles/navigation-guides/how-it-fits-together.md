<div class="article">

# How Navigation Fits Together

You write three things: **routes**, **view models** and **views**. The **navigator** ties them together. This page shows how they relate, what happens during a navigation, and the two ideas that the rest of the guides build on: busy state and services that flow down the tree.

## One Tree, Three Views of It

A route is a path through a tree. Each part of the path has a route part, a view model and a view. Take the URL `/r/my-repo/doc/42`, with routes defined as in [Routes Class Pattern](defining-routes.md#routes-class-pattern):

| URL segment | Route part | View model | View |
|---|---|---|---|
| `r/my-repo` | `Routes.RepoRoot`, a root route part with the parameter `"my-repo"` | `RepoViewModel` | `RepoPage`, a parent view with a content host for its child |
| `doc/42` | `Routes.Repo.DocumentPage`, a child route part with the parameter `42` | `DocumentPageViewModel` | `DocumentPage`, shown inside `RepoPage`'s content host |

So the route tree, the view model tree and the nesting of the views are the same tree. A child route part names its parent view model in its type, so the compiler stops you from putting a child under the wrong parent:

```csharp
// The child of RepoViewModel, with a long parameter, shown by DocumentPageViewModel
ChildRoutePart<RepoViewModel, DocumentPageViewModel, long> DocumentPage { get; } =
    Route.Build((long id) => $"doc/{id}").Child<RepoViewModel, DocumentPageViewModel>();
```

Switching between children of the same parent swaps only the child: `RepoPage` and `RepoViewModel` stay as they are. See [Parent Views and Child Navigation](parent-views.md).

## What Happens When You Navigate

```csharp
await this.Navigator.NavigateAsync(
    Routes.RepoRoot.ToConcrete("my-repo")
        .Then(Routes.Repo.DocumentPage.ToConcrete(42)));
```

The navigator compares the new route with the current one, keeps the view models that both share, and then:

1. **Asks the guards,** from the leaf up. Each active view model that is leaving gets <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatingAwayAsync*>, and every active view model gets <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnRouteNavigatingAsync*>. Any of them can cancel, for example to ask about unsaved changes.
2. **Leaves the old view models.** Each one that is not in the new route gets <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatedAwayAsync*>, and is released unless it is [cached or pinned](caching-and-pinning.md).
3. **Creates the new ones,** from the top of the tree down: each view model with constructor injection, and its view.
4. **Activates each one.** It gets <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatedToAsync*> and <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnRouteNavigatedAsync*>, and can redirect the navigation elsewhere, for example to a login page.
5. **Moves on to the child** once the parent's methods have completed, and repeats steps 3 and 4 down to the leaf.

[Lifecycle Rules](view-models.md#lifecycle-rules) has the exact rules for each method.

## Everything Is a Busy Task

Every navigation, and every lifecycle method it calls, runs as a busy task on the navigator's <xref:Singulink.UI.Tasks.ITaskRunner>. While a busy task runs, the navigator disables the root content, so the user cannot click anything halfway through a navigation. Your own commands use the same runner:

```csharp
[RelayCommand]
private async Task SaveAsync()
{
    await this.TaskRunner.RunAsBusyAsync(async () => {     // the UI is disabled until this completes
        await _api.SaveAsync(Document);
    });
}
```

> [!TIP]
> You rarely manage busy state by hand. Navigations and lifecycle methods are busy already; wrap your own long-running commands in the task runner and the UI follows. See [Busy State and Background Work](task-runner.md).

## Services Flow Down the Tree

View models get their dependencies through constructor injection. To find each one, the navigator looks first at the view models above the new one, then at the app's root services:

```csharp
this.SetChildService(repo);                                     // in RepoViewModel: offer 'repo' to its children

public partial class DocumentPageViewModel(Repo repo) { ... }   // a child receives it in its constructor
```

So a parent can load something once and share it with every page under it. See [Sharing Services Between View Models](dependency-injection.md).

## Next Steps

Here are the pages most readers need next:

- [Defining Routes](defining-routes.md): building the route tree.
- [Routed View Models and Lifecycle](view-models.md): what to do in each lifecycle method.
- [Showing Dialogs](dialogs.md): confirmations, forms and message boxes.
- [Guarding and Redirecting Navigations](guards-and-redirects.md): unsaved changes and default child pages.

</div>
