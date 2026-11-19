<div class="article">

# Showing Dialogs

Dialogs are modal view models for short interactions such as confirmations, forms, pickers and alerts. The framework shows them, waits for them to close, returns their results and handles system back and the escape key.

## Mapping a Dialog

When you build the navigator, map each dialog view model to a `ContentDialog` subclass, as you do for routed views:

```csharp
builder.MapDialog<ConfirmDeleteDialogViewModel, ConfirmDeleteDialog>();
builder.MapDialog<RegisterDialogViewModel, RegisterDialog>();
builder.MapDialog<SelectItemDialogViewModel, SelectItemDialog>();
```

The dialog view type must extend `ContentDialog` and have a public parameterless constructor. The view model type can be any class that implements <xref:Singulink.UI.Navigation.IDialogViewModel>.

## Dialog Interfaces

There are four dialog interfaces you can implement:

| Interface | Use case |
|---|---|
| <xref:Singulink.UI.Navigation.IDialogViewModel> | Dialogs that don't return a result. |
| <xref:Singulink.UI.Navigation.IDialogViewModel`1> | Dialogs that produce a typed result (e.g. the picked item). |
| <xref:Singulink.UI.Navigation.IDismissibleDialogViewModel> | Dialogs that handle system back and dismiss requests (see [Dismissible Dialogs](dialog-buttons.md#dismissible-dialogs)). |
| <xref:Singulink.UI.Navigation.IDismissibleDialogViewModel`1> | Combination of the above two. |

All of them inherit <xref:Singulink.UI.Navigation.IDialogViewModel.OnDialogShownAsync> from the base interface. Implement it to do initialization when the dialog appears (see [Initialization on Show](#initialization-on-show)).

## Simple Dialog (no result)

```csharp
using CommunityToolkit.Mvvm.ComponentModel;
using Singulink.UI.Navigation;

public partial class InfoDialogViewModel(string message)
    : ObservableObject, IDialogViewModel
{
    public string Message => message;
}
```

From a routed view model:

```csharp
await this.Navigator.ShowDialogAsync(new InfoDialogViewModel("Saved."));
```

`this.Navigator` on a dialog view model returns an <xref:Singulink.UI.Navigation.IDialogNavigator>, which exposes <xref:Singulink.UI.Navigation.IDialogNavigator.Close*>, <xref:Singulink.UI.Navigation.IDialogPresenter.TaskRunner>, <xref:Singulink.UI.Navigation.IDialogPresenter.CreateDialogViewModel*> and <xref:Singulink.UI.Navigation.IDialogPresenter.ShowDialogAsync*> for nesting more dialogs (see [Nested Dialogs](#nested-dialogs)).

## Dialog with a Result

Implement <xref:Singulink.UI.Navigation.IDialogViewModel`1> and provide the result in the <xref:Singulink.UI.Navigation.IDialogViewModel`1.Result> property:

```csharp
public partial class PickNumberDialogViewModel : ObservableObject, IDialogViewModel<int?>
{
    [ObservableProperty]
    public partial int? SelectedNumber { get; private set; }

    int? IDialogViewModel<int?>.Result => SelectedNumber;

    [RelayCommand]
    private void Pick(int number)
    {
        SelectedNumber = number;
        this.Navigator.Close();
    }
}
```

Callers receive the result directly from <xref:Singulink.UI.Navigation.IDialogPresenter.ShowDialogAsync*>:

```csharp
int? picked = await this.Navigator.ShowDialogAsync(new PickNumberDialogViewModel());

if (picked is int n)
    ApplyNumber(n);
```

## Buttons, Escape and Back

The dialog's buttons are driven by commands: a button with only text closes the dialog, and a button with a command runs it and follows its `CanExecute`. [Dialog Buttons, Escape and Back](dialog-buttons.md) has the rules for each button, the escape key and system back, and a complete confirmation dialog.

## Message Dialogs

For simple "OK" or "Yes / No / Cancel" prompts there's no need to define a view model. The <xref:Singulink.UI.Navigation.DialogPresenterExtensions.ShowMessageDialogAsync*> extension methods on <xref:Singulink.UI.Navigation.IDialogPresenter> wrap a built-in <xref:Singulink.UI.Navigation.MessageDialogViewModel>:

```csharp
// Simple OK prompt
await this.Navigator.ShowMessageDialogAsync("File saved.");

// Titled OK prompt
await this.Navigator.ShowMessageDialogAsync("File saved.", "Success");

// Custom buttons; returns the index of the clicked button
int result = await this.Navigator.ShowMessageDialogAsync(
    "Discard unsaved changes?",
    "Unsaved Changes",
    DialogButtonLabels.YesNoCancel);

if (result is 0) { ... }            // Yes
else if (result is 1) { ... }       // No
else if (result is 2) { ... }       // Cancel
```

<xref:Singulink.UI.Navigation.DialogButtonLabels> provides common button-label combinations (`OK`, `YesNo`, `YesNoCancel`, `OKCancel`, ...). For full control use <xref:Singulink.UI.Navigation.MessageDialogOptions>:

```csharp
var options = new MessageDialogOptions(
    "An error occurred: " + ex.Message,
    buttonLabels: ["Retry", "Cancel"])
{
    Title = "Error",
    DefaultButtonIndex = 0,
    CancelButtonIndex = 1,
};

int choice = await this.Navigator.ShowMessageDialogAsync(options);
```

The default <xref:Singulink.UI.Navigation.MessageDialogViewModel> is mapped to a built-in `ContentDialog` automatically; no <xref:Singulink.UI.Navigation.WinUI.NavigatorBuilder.MapDialog``2> call is needed.

## Creating Dialog View Models

A presenter can create a dialog view model with <xref:Singulink.UI.Navigation.IDialogPresenter.CreateDialogViewModel*>, or the caller can construct it. Either way, show it with <xref:Singulink.UI.Navigation.IDialogPresenter.ShowDialogAsync*>:

```csharp
// Created by the presenter: the remaining constructor parameters are injected
var injected = this.Navigator.CreateDialogViewModel<EditItemDialogViewModel>(item);

// Constructed by the caller: every constructor argument is passed in
var constructed = new EditItemDialogViewModel(item, itemService, filePickerService);

// Either one is shown the same way
bool saved = await this.Navigator.ShowDialogAsync(injected);
```

| | Created with <xref:Singulink.UI.Navigation.IDialogPresenter.CreateDialogViewModel*> | Constructed by the caller (e.g. with `new`) |
|---|---|---|
| Constructor arguments | Explicit arguments, and the rest injected (see [Constructor Injection](#constructor-injection)) | All passed by the caller |
| `this.Navigator` and `this.TaskRunner` | Available in the constructor | Available once shown, immediately before <xref:Singulink.UI.Navigation.IDialogViewModel.OnDialogShownAsync> fires |
| Can be shown by | Only the presenter that created it | Any presenter on the same navigator |

> [!CAUTION]
> A dialog view model constructed by the caller gets its navigator only when it is shown, so `this.Navigator` and `this.TaskRunner` throw in its constructor. Defer work that needs them to <xref:Singulink.UI.Navigation.IDialogViewModel.OnDialogShownAsync> or to a command that runs after the dialog is shown.

## Constructor Injection

<xref:Singulink.UI.Navigation.IDialogPresenter.CreateDialogViewModel*> creates a dialog view model with constructor injection, the same way the navigator creates routed view models:

```csharp
public partial class EditItemDialogViewModel(Item item, IItemService items, IFilePickerService filePicker) : IDialogViewModel<bool>
{
    // ...
}

[RelayCommand]
private async Task EditAsync(Item item)
{
    var dialog = this.Navigator.CreateDialogViewModel<EditItemDialogViewModel>(item);

    if (await this.Navigator.ShowDialogAsync(dialog))
        await ReloadAsync();
}
```

The presenter matches explicit arguments to constructor parameters by type, and by position among parameters of the same type; they must not be `null`. It injects the remaining parameters from the view models of the dialogs that the presenter is nested in, then from the active route's view models, then from <xref:Singulink.UI.Navigation.IDialogPresenter.RootServices>. [Resolution Order](dependency-injection.md#resolution-order) gives the exact order and how each view model provides a service.

The view model's `Navigator` is available inside its constructor, just like a routed view model's. The dialog receives the view model as its data context only once the constructor has finished, so the dialog's `DataContextChanged` handlers always see a fully constructed view model.

### Child services for nested dialogs

Dialog view models can register child services with `this.SetChildService(...)` in their constructor or in <xref:Singulink.UI.Navigation.IDialogViewModel.OnDialogShownAsync>. Nested dialogs created through the dialog's `Navigator` receive them, so an editor can share its working state with a picker it opens without passing it explicitly. As with a routed view model, a dialog view model that implements a parameter's type supplies itself to nested dialogs, and one that implements <xref:System.IServiceProvider> can supply them any service.

### Rules

- A dialog view model created by a presenter can only be shown by that presenter. Its services were resolved in that presenter's scope, so showing it from another level would give it the wrong services. Showing it from a different presenter throws.
- If any service came from a view model that is no longer active when the dialog is shown (for example, the app navigated away from the page in the meantime), showing it throws. Create dialog view models immediately before showing them.
- Dialog view models constructed with `new` are unaffected by these rules; they receive their `Navigator` when shown and can be shown by any presenter on the same navigator.

## Initialization on Show

Implement <xref:Singulink.UI.Navigation.IDialogViewModel.OnDialogShownAsync> for initialization work that should happen when the dialog appears:

```csharp
public partial class LoadUsersDialogViewModel(IUserService userService)
    : ObservableObject, IDialogViewModel<User?>
{
    [ObservableProperty]
    public partial IReadOnlyList<User>? Users { get; private set; }

    public async Task OnDialogShownAsync()
    {
        Users = await userService.GetAllAsync();
    }
}
```

<xref:Singulink.UI.Navigation.IDialogViewModel.OnDialogShownAsync> fires exactly once per <xref:Singulink.UI.Navigation.IDialogPresenter.ShowDialogAsync*> call. It is not called again when a nested dialog closes.

## Nested Dialogs

A dialog can show another dialog from any method or command with the same <xref:Singulink.UI.Navigation.IDialogPresenter.ShowDialogAsync*> API. There is no limit on nesting depth.

```csharp
[RelayCommand]
private async Task CreateNewItemAsync()
{
    var editDialog = this.Navigator.CreateDialogViewModel<EditItemDialogViewModel>();
    var edited = await this.Navigator.ShowDialogAsync(editDialog);

    if (edited is not null)
    {
        Items.Add(edited);
    }
}
```

The parent dialog stays visible underneath the nested dialog, dimmed and non-interactive. It keeps its state, and focus returns to it when the nested dialog closes.

While a nested dialog covers the parent, the parent is never shown as disabled, even if it is busy (for example, because it showed the nested dialog from inside a busy scope). The nested dialog already blocks interaction with it. The parent's busy state applies again as soon as the nested dialog closes.

## Dialog Restrictions

- Dialogs shown from <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatedToAsync*> or <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnRouteNavigatedAsync*> must be closed before the task completes, **or** the navigation must have no child (<xref:Singulink.UI.Navigation.NavigationArgs.HasChildNavigation> is `false`). See [Lifecycle Rules](view-models.md#lifecycle-rules) for the other lifecycle methods.
- Dialogs cannot be shown from <xref:Singulink.UI.Navigation.IRoutedViewModelBase.OnNavigatedAwayAsync>.
- Nested dialogs must be shown using the top dialog's `Navigator`. Use <xref:Singulink.UI.Navigation.IDialogPresenter.CanShowDialog> to check whether a presenter is currently allowed to show a dialog (e.g. before showing a dialog in response to a background event).
- Only the top dialog can be closed. Closing a dialog while it has a nested dialog showing throws <xref:System.InvalidOperationException>.

</div>
