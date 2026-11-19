<div class="article">

# Dialog Buttons, Escape and Back

`ContentDialog` has three built-in buttons, **primary**, **secondary** and **close**, but its default behavior is awkward to drive from a view model. Clicking a button closes the dialog, a command's `CanExecute` does not reach the button's enabled state, and intercepting a click usually means a code-behind event handler. The library changes this so that a dialog can be driven entirely with commands, and almost never needs an event handler.

This page assumes the dialog is mapped and shown as described in [Showing Dialogs](dialogs.md).

## What Each Button Does

The same rules apply to all three buttons:

| The button has | Clicking it | Its enabled state |
|---|---|---|
| Text and no command | Closes the dialog. For the close button on a [dismissible dialog](#dismissible-dialogs), it raises a dismiss request instead. | Unchanged |
| A command | Runs the command. The dialog stays open: the command closes it by calling <xref:Singulink.UI.Navigation.IDialogNavigator.Close> on `this.Navigator`. | Follows the command's `CanExecute` |

So a simple "OK" or "Cancel" button needs only its text. And a command can intercept any click, including one on the close button, for example to ask "Discard changes?" first.

#### Primary and Secondary Buttons

The command's `CanExecute` is synchronized with the button's enabled state, so no `IsPrimaryButtonEnabled` or `IsSecondaryButtonEnabled` setup is needed. A dialog can still set or bind one of those properties itself, in XAML (including with `x:Bind`) or in code before it loads. The library then skips the synchronization for that button and uses the dialog's own value.

#### Close Button

`ContentDialog` has no property for the close button's enabled state, so the library sets `IsEnabled` on the template's `CloseButton` part once the dialog has loaded. Custom templates must keep that part name, which WinUI and Uno require anyway. The escape key and the hardware back button follow the same rules: when the command's `CanExecute` returns `false`, nothing happens.

#### Event Handlers

Existing event handlers still work. A `Click` handler wired in addition to a command can set `args.Cancel = true` to suppress the command for that click.

## Escape and System Back

The close button is also the target of the **escape key**, and the default place where dismiss requests come in. Pressing escape clicks the close button, so escape follows the same rules as a click. **System back**, such as the back gesture on a phone or the browser's back button, works differently:

| Input | Close button hidden (`CloseButtonText` empty) | Close button with no command | Close button with a command |
|---|---|---|---|
| Escape key | Ignored | Closes the dialog, or raises a dismiss request on a dismissible dialog | Runs the command |
| System back | Raises a dismiss request on a dismissible dialog, otherwise ignored | Same | Same |

A **dismissible dialog** is one whose view model implements <xref:Singulink.UI.Navigation.IDismissibleDialogViewModel>. A dismiss request calls its <xref:Singulink.UI.Navigation.IDismissibleDialogViewModel.OnDismissRequestedAsync>, which decides whether to close the dialog or keep it open. Implementing the interface is the only way to handle system back, and unlike escape it works even when the close button is hidden.

#### Usual Cancellable Dialog

Set `CloseButtonText` and implement <xref:Singulink.UI.Navigation.IDismissibleDialogViewModel>, with no command on the close button. Then every way of cancelling ends up in one method:

```text
Close button click  ->  OnDismissRequestedAsync
Escape key          ->  OnDismissRequestedAsync   (it clicks the close button)
System back         ->  OnDismissRequestedAsync
```

To handle the close button and escape differently from system back, wire a command to the close button **and** implement <xref:Singulink.UI.Navigation.IDismissibleDialogViewModel>:

```text
Close button click  ->  the close button's command
Escape key          ->  the close button's command
System back         ->  OnDismissRequestedAsync
```

## Example: Confirmation Dialog

View model:

```csharp
public partial class ConfirmDeleteDialogViewModel(string itemName)
    : ObservableObject, IDialogViewModel<bool>
{
    public string ItemName => itemName;
    public bool Confirmed { get; private set; }
    bool IDialogViewModel<bool>.Result => Confirmed;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    public partial bool ConfirmationChecked { get; set; }

    [RelayCommand(CanExecute = nameof(ConfirmationChecked))]
    private void Delete()
    {
        Confirmed = true;
        this.Navigator.Close();
    }
}
```

XAML, with no event handlers, no `IsPrimaryButtonEnabled` and no `Hide()` calls:

```xml
<ContentDialog x:Class="MyApp.Dialogs.ConfirmDeleteDialog"
               xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
               xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
               Title="Delete Item"
               PrimaryButtonText="Delete"
               PrimaryButtonCommand="{x:Bind Model.DeleteCommand}"
               CloseButtonText="Cancel">
    <StackPanel Spacing="12">
        <TextBlock Text="{x:Bind Model.ItemName}" />
        <CheckBox Content="I understand this cannot be undone."
                  IsChecked="{x:Bind Model.ConfirmationChecked, Mode=TwoWay}" />
    </StackPanel>
</ContentDialog>
```

```csharp
public sealed partial class ConfirmDeleteDialog : ContentDialog
{
    public ConfirmDeleteDialogViewModel Model => (ConfirmDeleteDialogViewModel)DataContext;

    public ConfirmDeleteDialog() => InitializeComponent();
}
```

The primary button stays disabled until the checkbox is checked, because `DeleteCommand.CanExecute` is `false` until then. Clicking it runs the command, which sets the result and closes the dialog. Clicking "Cancel" closes the dialog with `Confirmed = false`.

## Dismissible Dialogs

By default a showing dialog ignores system back, and escape acts like a click on the close button. To handle system back, and to handle the close button and escape in one place, implement <xref:Singulink.UI.Navigation.IDismissibleDialogViewModel>:

```csharp
public partial class ConfirmActionDialogViewModel(string prompt)
    : ObservableObject, IDismissibleDialogViewModel<bool>
{
    public bool Confirmed { get; private set; }
    bool IDialogViewModel<bool>.Result => Confirmed;

    [RelayCommand]
    private void Confirm()
    {
        Confirmed = true;
        this.Navigator.Close();
    }

    Task IDismissibleDialogViewModel.OnDismissRequestedAsync()
    {
        this.Navigator.Close();      // or ask "Discard changes?" first and return without closing
        return Task.CompletedTask;
    }
}
```

System back calls <xref:Singulink.UI.Navigation.IDismissibleDialogViewModel.OnDismissRequestedAsync>, and so does a click on the close button (including escape) when the close button has no command. See [Escape and System Back](#escape-and-system-back) for the full set of cases.

> [!NOTE]
> If the close button is hidden (`CloseButtonText` is empty), escape is ignored even on a dismissible dialog. Only system back raises <xref:Singulink.UI.Navigation.IDismissibleDialogViewModel.OnDismissRequestedAsync> then.

</div>
