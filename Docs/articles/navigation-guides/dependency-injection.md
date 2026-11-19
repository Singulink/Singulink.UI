<div class="article">

# Sharing Services Between View Models

View models get their dependencies through standard constructor injection. This guide shows how services are wired, how a view model can provide services to the view models below it, and the presenter interface pattern for view-specific services.

## Registering Root Services

Assign any <xref:System.IServiceProvider> to <xref:Singulink.UI.Navigation.INavigatorBuilder.Services> when configuring the navigator. Services registered there are available to all routed view models, and to dialog view models created with <xref:Singulink.UI.Navigation.IDialogPresenter.CreateDialogViewModel*>:

```csharp
public App()
{
    var services = new ServiceCollection();

    services.AddSingleton<IUserService, UserService>();
    services.AddSingleton<IDocumentService, DocumentService>();
    services.AddTransient<ISaveManager, SaveManager>();

    Services = services.BuildServiceProvider();
}

public IServiceProvider Services { get; }
```

```csharp
void ConfigureNavigator(NavigatorBuilder builder)
{
    builder.Services = ((App)Application.Current).Services;

    builder.MapRoutedView<HomeViewModel, HomePage>();
    // ...
}
```

Any registered service can then be injected:

```csharp
public partial class HomeViewModel(IUserService userService, IDocumentService documentService)
    : ObservableObject, IRoutedViewModel
{
    // ...
}
```

## Child Services

Sometimes an ancestor view model needs to provide a service instance to its descendants, such as a loaded document, an edit session or an async pipeline. Call `this.SetChildService<T>(service)` in the ancestor's lifecycle method, and take `T` as a constructor parameter in the descendant:

```csharp
public partial class RepoViewModel(IRepoService repoService)
    : ObservableObject, IRoutedViewModel<string>
{
    public string RepoName => this.Parameter;

    public async Task OnNavigatedToAsync(NavigationArgs args)
    {
        var repo = await repoService.LoadAsync(RepoName);
        this.SetChildService(repo);
    }
}

public partial class DocumentViewModel(Repo repo, IDocumentService docService)
    : ObservableObject, IRoutedViewModel<int>
{
    // 'repo' was provided by RepoViewModel via SetChildService<Repo>()
}
```

An ancestor can also provide services without `SetChildService`:

- **By implementing an interface.** If a parent view hosts a breadcrumb trail and its view model implements `IBreadcrumbConfig`, child view models can take `IBreadcrumbConfig` as a constructor parameter, and the navigator injects the ancestor view model itself.
- **By implementing <xref:System.IServiceProvider>.** The navigator calls the ancestor's <xref:System.IServiceProvider.GetService(System.Type)> to resolve its descendants' dependencies, which lets a parent bring an arbitrary DI container (e.g. a per-document scope) into the chain.

Guidelines:

- Call `SetChildService` from <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatedToAsync*> or <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnRouteNavigatedAsync*>, **before** any child is activated. By the time a child view model is constructed, the ancestor's <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatedToAsync*> has completed.
- Child services are scoped to the lifetime of the ancestor view model. When the ancestor is unmounted, the child services registered on it become unavailable.
- Register each type at most once per view model. Calling `SetChildService` twice with the same type replaces the previous registration.
- A descendant can declare a child service parameter as nullable (e.g. `Repo? repo`) if an ancestor may or may not provide it. When nothing provides it, the navigator injects `null` instead of throwing.

> [!IMPORTANT]
> `SetChildService` does **not** manage the lifetime of the provided instance. If the service is disposable, the view model that created it must dispose it, by implementing <xref:System.IDisposable> or <xref:System.IAsyncDisposable>.

```csharp
public partial class RepoViewModel(IRepoService repoService)
    : ObservableObject, IRoutedViewModel<string>, IAsyncDisposable
{
    private Repo? _repo;

    public async Task OnNavigatedToAsync(NavigationArgs args)
    {
        if (_repo is not null)          // Skip the fetch on repeat navigations of a cached view model
            return;

        _repo = await repoService.LoadAsync(this.Parameter);
        this.SetChildService(_repo);
    }

    public async ValueTask DisposeAsync()
    {
        if (_repo is not null)
            await _repo.DisposeAsync();
    }
}
```

## Presenter Interface Pattern

View models often need to drive UI behavior that cannot be expressed in XAML, such as focusing a text box, scrolling to an item or playing an animation. Define a presenter interface in the view model project, register an implementation from the parent view as a child service, and inject it into descendant view models.

Step 1: define the interface in the view model project:

```csharp
public interface IDocumentPresenter
{
    void ScrollToLine(int lineNumber);
}
```

Step 2: register an implementation from the parent view onto its parent view model:

```csharp
public sealed partial class RepoPage : UserControl, IParentView, IDocumentPresenter
{
    public RepoViewModel Model => (RepoViewModel)DataContext;

    public RepoPage()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Model.SetChildService<IDocumentPresenter>(this);
    }

    public ViewNavigator CreateChildViewNavigator() => ViewNavigator.Create(MainContent);

    public void ScrollToLine(int lineNumber) => Editor.ScrollToLine(lineNumber);
}
```

Step 3: inject the presenter into descendant view models:

```csharp
public partial class DocumentViewModel(IDocumentPresenter presenter)
    : ObservableObject, IRoutedViewModel<int>
{
    [RelayCommand]
    private void JumpToError(CompileError error) => presenter.ScrollToLine(error.Line);
}
```

The descendant view model stays platform-agnostic and testable, and the parent view supplies the XAML-specific behavior through a strongly-typed interface.

## Resolution Order

This section gives the exact order in which constructor parameters are resolved. Most apps never need more than the sections above.

#### How a View Model Provides a Service

Each view model that is asked for a dependency provides it through the first of these that applies:

| Order | Source |
|---|---|
| 1 | A matching `SetChildService` registration on that view model |
| 2 | The service returned by its <xref:System.IServiceProvider.GetService(System.Type)>, if it implements <xref:System.IServiceProvider> and returns one |
| 3 | The view model itself, if it implements or derives from the dependency's type |

So a registration on a view model takes precedence over the view model itself.

#### Routed View Models

| Order | Where the navigator looks |
|---|---|
| 1 | Each ancestor view model, one at a time, starting with the parent. The first one that provides the dependency supplies it. |
| 2 | <xref:Singulink.UI.Navigation.INavigatorBuilder.Services> |
| 3 | The parameter's default value, or `null` for a nullable parameter |

Because the nearest ancestor wins, a nearer ancestor that implements an interface shadows a farther ancestor's registration of it, and a child service shadows a root service of the same type. If nothing provides a required parameter, the navigator throws.

#### Dialog View Models

For a dialog view model created with <xref:Singulink.UI.Navigation.IDialogPresenter.CreateDialogViewModel*>, the presenter matches explicit arguments first (see [Constructor Injection](dialogs.md#constructor-injection)). It resolves the remaining parameters in this order:

| Order | Where the presenter looks |
|---|---|
| 1 | The view models of the dialogs that the presenter is nested in, nearest first |
| 2 | The active route's view models, from the leaf to the root |
| 3 | <xref:Singulink.UI.Navigation.IDialogPresenter.RootServices> |
| 4 | The parameter's default value, or `null` for a nullable parameter |

The first view model that provides the service supplies it, so a dialog that takes an interface implemented by several view models in the active route receives the deepest of them.

</div>
