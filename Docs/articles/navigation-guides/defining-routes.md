<div class="article">

# Defining Routes

Routes describe the hierarchy of your application as a tree of strongly-typed route parts. Each route part maps to a view model, and together they form the URL structure of your app.

## Route Parts

There are two kinds of route parts:

| Kind | What it is | Examples |
|---|---|---|
| **Root route part** | A top-level route with no parent | `/login`, `/`, `/r/{repoId}` |
| **Child route part** | A route under a specific parent view model | `home` under a repository root |

Both are built with the <xref:Singulink.UI.Navigation.Route.Build*> fluent API:

```csharp
using Singulink.UI.Navigation;

public static RootRoutePart<LoginViewModel> LoginRoot { get; } =
    Route.Build("/login").Root<LoginViewModel>();

public static ChildRoutePart<MainViewModel, HomeViewModel> HomeChild { get; } =
    Route.Build("home").Child<MainViewModel, HomeViewModel>();
```

The generic arguments make these strongly typed: a <xref:Singulink.UI.Navigation.ChildRoutePart`2> can only be registered under a parent route that maps to `MainViewModel`.

## Single Parameter

A view model can take one **parameter**, which the navigator fills from the URL. The simplest case is a single value parsed from the path:

```csharp
public static RootRoutePart<RepoViewModel, string> RepoRoot { get; } =
    Route.Build((string repoId) => $"r/{repoId}").Root<RepoViewModel>();

public static ChildRoutePart<RepoViewModel, DocumentViewModel, long> DocumentChild { get; } =
    Route.Build((long documentId) => $"document/{documentId}").Child<RepoViewModel, DocumentViewModel>();
```

The lambda describes the URL template with string interpolation. Its parameter stands for the path segment: when a URL matches, the navigator parses the segment into the declared type.

The view model declares the parameter type with <xref:Singulink.UI.Navigation.IRoutedViewModel`1> and reads it through `this.Parameter`:

```csharp
public partial class DocumentViewModel : ObservableObject, IRoutedViewModel<long>
{
    public long DocumentId => this.Parameter;

    public Task OnNavigatedToAsync(NavigationArgs args) { ... }
}
```

> [!NOTE]
> `this.Parameter` can be accessed any time, even in the view model's constructor. You do not need to wait until a navigation event fires.

A route can also take several values, a query string, optional values or a list. [Route Parameters and Query Strings](route-parameters.md) covers each of them, starting with a table to choose from.

## Routes Class Pattern

A conventional `Routes` class in the view model project keeps the route definitions in one place and provides an `AddAllRoutes` extension method that the navigator configuration calls:

```csharp
using System.ComponentModel;
using Singulink.UI.Navigation;

namespace MyApp.ViewModels;

public static class Routes
{
    public static RootRoutePart<LoginViewModel> LoginRoot { get; } =
        Route.Build("/login").Root<LoginViewModel>();

    public static RootRoutePart<MainViewModel> MainRoot { get; } =
        Route.Build("/").Root<MainViewModel>();

    public static RootRoutePart<RepoViewModel, string> RepoRoot { get; } =
        Route.Build((string repoId) => $"r/{repoId}").Root<RepoViewModel>();

    public static RepoRoutes Repo { get; } = new();

    public class RepoRoutes
    {
        public ChildRoutePart<RepoViewModel, HomePageViewModel> HomePage { get; } =
            Route.Build("home").Child<RepoViewModel, HomePageViewModel>();

        public ChildRoutePart<RepoViewModel, SettingsPageViewModel> SettingsPage { get; } =
            Route.Build("settings").Child<RepoViewModel, SettingsPageViewModel>();

        public ChildRoutePart<RepoViewModel, DocumentPageViewModel, long> DocumentPage { get; } =
            Route.Build((long id) => $"doc/{id}").Child<RepoViewModel, DocumentPageViewModel>();
    }

    public static void AddAllRoutes(this INavigatorBuilder builder)
    {
        builder.AddRoute(LoginRoot);
        builder.AddRoute(MainRoot);
        builder.AddRoute(RepoRoot);

        builder.AddRoute(Repo.HomePage);
        builder.AddRoute(Repo.SettingsPage);
        builder.AddRoute(Repo.DocumentPage);
    }
}
```

##### Why a nested instance class (RepoRoutes)?

XAML `{x:Bind}` can follow a chain from a static property to an instance property, such as `Routes.Repo.HomePage`. The WinUI XAML dialect cannot follow a static property on a static nested type, so `Routes.Repo.HomePage` works only when `Repo` is a static property that returns an instance of `RepoRoutes`, not when `Repo` is a nested static class. Exposing child routes as instance properties on a small nested class lets XAML bind to them directly:

```xml
<Button Content="Home"
        Command="{x:Bind Model.NavigateToCommand}"
        CommandParameter="{x:Bind vm:Routes.Repo.HomePage}" />
```

A flat class with a different naming convention (e.g. `Routes.RepoHomePage`, `Routes.RepoSettingsPage`, etc) also works. If you don't need to `{x:Bind}` directly to routes, normal nested static classes are fine.

### Registering Routes

Every route must be registered with the navigator builder via <xref:Singulink.UI.Navigation.INavigatorBuilder.AddRoute(Singulink.UI.Navigation.RoutePart)>. Parent routes must be added before their children. The `AddAllRoutes` extension shown above keeps the registration order in one place and is called from the navigator build action:

```csharp
_navigator = new Navigator(rootContent, builder => {
    builder.MapRoutedView<LoginViewModel, LoginPage>();
    builder.MapRoutedView<MainViewModel, MainPage>();
    builder.MapRoutedView<RepoViewModel, RepoPage>();
    builder.MapRoutedView<HomePageViewModel, HomePageView>();
    // ...

    builder.AddAllRoutes();
});
```

See [WinUI / Uno Setup](winui-setup.md) for full navigator configuration and [Routed View Models and Lifecycle](view-models.md) for authoring the view models themselves.

</div>
