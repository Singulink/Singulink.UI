<div class="article">

# Parent Views and Child Navigation

A parent route doesn't just "contain" its children conceptually; in WinUI/Uno it **hosts** them. The parent view stays mounted while child routes swap in and out of a child content host. This guide shows how to set up parent views correctly.

## IParentView Interface

Any view that serves as a parent in the route hierarchy must implement <xref:Singulink.UI.Navigation.WinUI.IParentView>:

```csharp
using Microsoft.UI.Xaml.Controls;
using Singulink.UI.Navigation.WinUI;

namespace MyApp.Client.Views;

public sealed partial class RepoPage : UserControl, IParentView
{
    public RepoViewModel Model => (RepoViewModel)DataContext;

    public RepoPage() => InitializeComponent();

    public ViewNavigator CreateChildViewNavigator() => ViewNavigator.Create(MainContent);
}
```

<xref:Singulink.UI.Navigation.WinUI.IParentView.CreateChildViewNavigator> returns a <xref:Singulink.UI.Navigation.WinUI.ViewNavigator> built around the content control that will host the child view. The navigator calls this method each time it materializes the parent view, typically the first time the app navigates to the parent.

At startup, the builder checks that the view of every view model registered as a parent implements <xref:Singulink.UI.Navigation.WinUI.IParentView>, so you cannot forget to implement it.

## Parent View's XAML

A parent view's XAML typically reserves a named container for child content, alongside any parent-level chrome (navigation bars, headers, etc.):

```xml
<UserControl
    x:Class="MyApp.Client.Views.RepoPage"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:vm="using:MyApp.ViewModels">

    <Grid>
        <Grid.RowDefinitions>
            <RowDefinition Height="Auto" />
            <RowDefinition Height="*" />
        </Grid.RowDefinitions>

        <!-- Header / navigation chrome -->
        <Grid Grid.Row="0" Padding="20,10">
            <StackPanel Orientation="Horizontal" Spacing="10">
                <Button Content="Home"
                        Command="{x:Bind Model.NavigateToCommand}"
                        CommandParameter="{x:Bind vm:Routes.Repo.HomePage}" />
                <Button Content="Settings"
                        Command="{x:Bind Model.NavigateToCommand}"
                        CommandParameter="{x:Bind vm:Routes.Repo.SettingsPage}" />
            </StackPanel>
        </Grid>

        <!-- Child view host -->
        <ContentControl x:Name="MainContent"
                        Grid.Row="1"
                        HorizontalContentAlignment="Stretch"
                        VerticalContentAlignment="Stretch" />
    </Grid>
</UserControl>
```

The child host is typically a `ContentControl` with stretched content alignment, but any control that <xref:Singulink.UI.Navigation.WinUI.ViewNavigator.Create*> accepts works.

## How Child Navigation Works

When the app navigates to a child route, the navigator:

1. Materializes the parent view and its view model (if not already active).
2. Calls <xref:Singulink.UI.Navigation.WinUI.IParentView.CreateChildViewNavigator> on the parent view to get the child host.
3. Materializes the child view and view model.
4. Sets the child view as the active view inside the parent's child navigator.

When the app navigates between sibling child routes under the same parent, only steps 3 and 4 happen. The parent view stays mounted, and the parent view model receives <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnRouteNavigatedAsync*> notifications (see [Routed View Models and Lifecycle](view-models.md)).

## Multi-Level Parents

The same pattern composes recursively. A child view can itself be a parent by implementing <xref:Singulink.UI.Navigation.WinUI.IParentView>. Its <xref:Singulink.UI.Navigation.WinUI.IParentView.CreateChildViewNavigator> returns a view navigator for its own content host, which shows the grandchild. There is no depth limit; each level participates in the same materialize-once-and-swap-children lifecycle.

## Navigation Commands from the Parent

A common convention is for the parent view model to expose a `NavigateToCommand` that accepts a child route part from XAML:

```csharp
public partial class RepoViewModel : ObservableObject, IRoutedViewModel<string>
{
    [RelayCommand]
    private async Task NavigateToAsync(IConcreteChildRoutePart<RepoViewModel> childRoutePart)
        => await this.Navigator.NavigatePartialAsync(childRoutePart);
}
```

Combined with the [Routes class pattern](defining-routes.md#routes-class-pattern), this gives you strongly-typed navigation buttons throughout the parent view without any magic strings. See <xref:Singulink.UI.Navigation.IConcreteChildRoutePart`1> and <xref:Singulink.UI.Navigation.INavigator.NavigatePartialAsync*> for details.

</div>
