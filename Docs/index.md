<div class="article">

# Singulink UI Toolkit

**UI Toolkit** provides a variety of complementary MVVM and XAML-based components that help streamline complex UI development scenarios. It currently focuses on WinUI and Uno-based applications, but some components are UI framework-agnostic. Details of each component are provided below.

This package is part of our **Singulink Libraries** collection. Visit https://github.com/Singulink to see our full list of publicly available libraries and other open-source projects.

### Which Part Do I Need?

The toolkit is made up of several independent libraries. Most readers need only one of them:

| Part | For | Start here |
|---|---|---|
| **Navigation** (`Singulink.UI.Navigation` and its WinUI and testing packages) | MVVM apps on WinUI or Uno Platform with route-based, deep-linked navigation | [Navigation: Getting Started](articles/navigation-guides/getting-started.md) |
| **Icons** (`Singulink.UI.Icons`, its framework packages and Icon Pack Builder) | Any .NET UI app that wants Fluent icons: WinUI, Uno Platform, WPF, Avalonia, .NET MAUI, Windows Forms, Blazor and web apps | [Icons: Getting Started](articles/icon-guides/getting-started.md) |
| **Tasks** (`Singulink.UI.Tasks`) | Busy state and fire-and-forget tasks in any UI framework. Navigation uses it already. | [Busy State and Background Work](articles/navigation-guides/task-runner.md) |
| **XAML extensions** (`Singulink.UI.Xaml.WinUI`) | Converters, behaviors and layout helpers for WinUI and Uno Platform | The API documentation (see below) |

## Components

### Singulink.UI.Icons

Provides the base types used by **Icon Pack Builder**, a tool in this repository that generates trimmed, strongly-typed font icon packs from Microsoft's Fluent UI System Icons (via the Seagull Fluent Icons font). Companion packages (`Singulink.UI.Icons.WinUI`, `.Wpf`, `.Avalonia` and `.Maui`) display the correct glyph for the current flow direction, so directional icons mirror automatically in right-to-left layouts. See the [Icons guides](articles/icon-guides/getting-started.md).

**Supported Platforms**: .NET 8.0+, any UI framework that renders text (Windows Forms, Blazor and others need only the base package); framework packages for WinUI 3 / Uno Platform, WPF, Avalonia 11.3+ and .NET MAUI

### Singulink.UI.Navigation

Designed for MVVM-based applications with complex deep-linked navigation, with a strong emphasis on maintainability, separation of concerns and full testability of view models. The base library is not tied to any particular UI framework, so framework-agnostic view model projects can reference it. The actual navigation and routing in the UI app layer is currently provided only for WinUI and Uno, by the `Singulink.UI.Navigation.WinUI` package. See the [Navigation guides](articles/navigation-guides/getting-started.md).

**Supported Platforms**: .NET 10.0+. Version 8.x supports Uno Platform 7 and WinAppSDK 2.5+, and 7.x supports Uno Platform 6.5+ and WinAppSDK 1.7+.

### Singulink.UI.Xaml.WinUI

Contains useful XAML extensions (behaviors, converters, static convert methods for use with `x:Bind`) for WinUI and Uno-based applications. Its documentation is the API reference of its namespaces: <xref:Singulink.UI.Xaml.Converters>, <xref:Singulink.UI.Xaml.Behaviors> and <xref:Singulink.UI.Xaml.Layout>.

**Supported Platforms**: .NET 10.0+. Version 4.x supports Uno Platform 7 and WinAppSDK 2.5+, and 3.x supports Uno Platform 6.5+ and WinAppSDK 1.7+.

### Singulink.UI.Tasks

Provides a DI-friendly and UI framework-agnostic task runner/dispatcher with integrated support for managing UI busy-state while tasks are running. Supports running "fire-and-forget" tasks that can be tracked and fully tested, with their exceptions propagated back to the UI thread. This avoids frowned-upon `async void` methods for things like event handlers. See [Busy State and Background Work](articles/navigation-guides/task-runner.md).

**Supported Platforms**: .NET 8.0+, any UI framework (i.e. UWP/WinUI, Uno Platform, Avalonia, WPF, etc)

## Information and Links

Here are some additional links to get you started:

<!-- Keep the API link as api/index.html, even though docfx warns "Invalid file link:(~/api/index.html)": it opens the API landing page with all the
     namespaces listed and collapsed, which suits an API spread over several namespaces. Never link the API index as api/index.md (in toc.yml it drops
     the landing page's API sidebar, a known docfx issue) or as api/ (docfx leaves that as a bare folder link). -->

- [Navigation: Getting Started](articles/navigation-guides/getting-started.md) - Visit here first for a quick walkthrough of the navigation framework and the entry point to its guides.
- [Icons: Getting Started](articles/icon-guides/getting-started.md) - Building icon packs with Icon Pack Builder and using them in each UI framework.
- [API Documentation](api/index.html) - Browse the fully documented API here.
- [Chat on Discord](https://discord.gg/EkQhJFsBu6) - Have questions or want to discuss the library? This is the place for all Singulink project discussions.
- [Github Repo](https://github.com/Singulink/Singulink.UI) - File issues, contribute pull requests or check out the code for yourself!

</div>
