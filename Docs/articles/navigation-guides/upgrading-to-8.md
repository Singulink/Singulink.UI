<div class="article">

# Upgrading to 8.0

This guide covers upgrading an app from 7.x to 8.0. Version 8.0 moves the navigation packages to Uno Platform 7. Apart from the package versions, nothing changes for an app: the API and its behavior are the same as in 7.x.

## Moving to Uno Platform 7

The major version of the navigation packages follows Uno Platform's:

| Navigation packages | Uno Platform | WinAppSDK |
|---|---|---|
| 8.x | 7 | 2.5+ |
| 7.x | 6.5+ | 1.7+ |

To upgrade, move the app to Uno Platform 7, then update `Singulink.UI.Navigation`, `Singulink.UI.Navigation.WinUI` and `Singulink.UI.Navigation.Testing` to 8.x together. The navigation packages share a version, so keep all three on the same one. An app that stays on Uno Platform 6.5 stays on 7.x.

## Other Toolkit Packages

The other WinUI packages of the toolkit moved to Uno Platform 7 at the same time, with new major versions of their own:

| Package | For Uno Platform 7 | For Uno Platform 6.5+ |
|---|---|---|
| `Singulink.UI.Xaml.WinUI` | 4.x | 3.x |
| `Singulink.UI.Icons.WinUI` | 2.x | 1.x |

The base `Singulink.UI.Icons` package and the WPF, Avalonia and .NET MAUI icon packages are not tied to Uno Platform and stay on 1.x (see [Packages](../icon-guides/getting-started.md#packages)).

</div>
