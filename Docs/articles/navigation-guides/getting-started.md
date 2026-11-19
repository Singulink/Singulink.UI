<div class="article">

# Getting Started

**Singulink.UI.Navigation** is a navigation framework for MVVM applications with an emphasis on maintainability, compile-time safety, testability, and full deep-linking support. It is designed for applications with hierarchical, route-based navigation where URLs map to a tree of view models and views. This page installs it and builds a two-page app.

### Packages

The framework is split into three NuGet packages:

| Package | Reference it from | Contents |
|---|---|---|
| **Singulink.UI.Navigation** | Your view model project | The UI framework-agnostic core |
| **Singulink.UI.Navigation.WinUI** | Your client (UI) project | The WinUI and Uno Platform implementation |
| **Singulink.UI.Navigation.Testing** | Your test projects | An in-memory navigator for testing view models without a UI framework (see [Testing View Models](testing.md)) |

This separation means view models never depend on WinUI types, which keeps them testable without any UI framework.

## Installing the Packages

`Singulink.UI.Navigation.WinUI` brings in `Singulink.UI.Navigation` transitively, so the client project needs only that one, and the view model project needs only the core package:

```xml
<!-- In your client project (WinUI / Uno app): -->
<PackageReference Include="Singulink.UI.Navigation.WinUI" Version="..." />

<!-- In your view model project: -->
<PackageReference Include="Singulink.UI.Navigation" Version="..." />
```

Pick the major version that matches your Uno Platform version:

| Navigation packages | Uno Platform | WinAppSDK |
|---|---|---|
| 8.x | 7 | 2.5+ |
| 7.x | 6.5+ | 1.7+ |

> [!IMPORTANT]
> The navigation packages share a version. Keep `Singulink.UI.Navigation` and `Singulink.UI.Navigation.Testing` on the same version as `Singulink.UI.Navigation.WinUI`.

### Recommended Project Layout

A typical solution has at least two projects:

```
MyApp.ViewModels      <-- references Singulink.UI.Navigation
MyApp.Client          <-- references Singulink.UI.Navigation.WinUI (and MyApp.ViewModels)
```

The view model project defines routes and view models. The client project defines views, maps views to view models and constructs the navigator.

> [!NOTE]
> The examples use [CommunityToolkit.Mvvm](https://learn.microsoft.com/dotnet/communitytoolkit/mvvm/) for `ObservableObject` and `[RelayCommand]`. The framework itself only needs its own interfaces on your view models, so any MVVM library works.

## Minimal Example

#### 1. Define the view models

In `MyApp.ViewModels`, a home page and a document page that takes the document's ID as its parameter:

```csharp
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Singulink.UI.Navigation;

namespace MyApp.ViewModels;

public partial class HomeViewModel : ObservableObject, IRoutedViewModel
{
    [RelayCommand]
    private async Task OpenDocumentAsync()
    {
        await this.Navigator.NavigateAsync(Routes.DocumentRoot.ToConcrete(42));    // navigates to /doc/42
    }
}

public partial class DocumentViewModel : ObservableObject, IRoutedViewModel<long>
{
    public long DocumentId => this.Parameter;                                      // 42, parsed from the URL

    public Task OnNavigatedToAsync(NavigationArgs args)
    {
        // Load data, set up state, etc.
        return Task.CompletedTask;
    }
}
```

#### 2. Define the routes

In `MyApp.ViewModels/Routes.cs`:

```csharp
using Singulink.UI.Navigation;

namespace MyApp.ViewModels;

public static class Routes
{
    public static RootRoutePart<HomeViewModel> HomeRoot { get; } =
        Route.Build("/").Root<HomeViewModel>();

    public static RootRoutePart<DocumentViewModel, long> DocumentRoot { get; } =
        Route.Build((long id) => $"doc/{id}").Root<DocumentViewModel>();          // {id} becomes the parameter

    public static void AddAllRoutes(this INavigatorBuilder builder)
    {
        builder.AddRoute(HomeRoot);
        builder.AddRoute(DocumentRoot);
    }
}
```

#### 3. Create the views

In `MyApp.Client/Views`, one `UserControl` for each view model. `HomePage.xaml`:

```xml
<UserControl x:Class="MyApp.Client.Views.HomePage"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <Button Content="Open document 42" Command="{x:Bind Model.OpenDocumentCommand}" />
</UserControl>
```

`HomePage.xaml.cs`:

```csharp
using Microsoft.UI.Xaml.Controls;
using MyApp.ViewModels;

namespace MyApp.Client.Views;

public sealed partial class HomePage : UserControl
{
    public HomeViewModel Model => (HomeViewModel)DataContext;      // the navigator sets the data context

    public HomePage() => InitializeComponent();
}
```

`DocumentPage.xaml` and `DocumentPage.xaml.cs` follow the same pattern:

```xml
<UserControl x:Class="MyApp.Client.Views.DocumentPage"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <TextBlock Text="{x:Bind Model.DocumentId}" />
</UserControl>
```

```csharp
public sealed partial class DocumentPage : UserControl
{
    public DocumentViewModel Model => (DocumentViewModel)DataContext;

    public DocumentPage() => InitializeComponent();
}
```

#### 4. Configure the navigator and start navigating

In the main application window:

```csharp
using Microsoft.UI.Xaml;
using MyApp.Client.Views;
using MyApp.ViewModels;
using Singulink.UI.Navigation.WinUI;

namespace MyApp.Client;

public class AppWindow : Window
{
    private readonly Navigator _navigator;

    public AppWindow()
    {
        _navigator = new Navigator(this, builder => {
            builder.MapRoutedView<HomeViewModel, HomePage>();              // map each view model to its view...
            builder.MapRoutedView<DocumentViewModel, DocumentPage>();
            builder.AddAllRoutes();                                        // ...then add the routes
        });

        _navigator.HookWindowActivatedEvent(this, n => n.NavigateAsync(Routes.HomeRoot));  // first navigation
        _navigator.HookSystemNavigationRequests();                                          // system back gestures
        _navigator.HookWindowClosedEvents(this);                                            // guards on window close
    }
}
```

That's the complete loop: routes define structure, view models define behavior, views render state, and the <xref:Singulink.UI.Navigation.WinUI.Navigator> ties them together. Clicking the button navigates to `/doc/42`, creates a `DocumentViewModel` with `DocumentId` set to 42 and shows `DocumentPage`.

## Next Steps

Here is where most readers go next:

- [How Navigation Fits Together](how-it-fits-together.md): the model behind routes, view models and views, in a few minutes.
- [Defining Routes](defining-routes.md): child routes, the `Routes` class pattern and parameters.
- [Parent Views and Child Navigation](parent-views.md): pages that host other pages.
- [WinUI / Uno Setup](winui-setup.md): the full navigator configuration and the system hooks.

The [Playground](https://github.com/Singulink/Singulink.UI/tree/main/Playground) project is a runnable sample that exercises most of the framework.

</div>
