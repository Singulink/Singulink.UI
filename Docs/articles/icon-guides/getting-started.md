<div class="article">

# Getting Started

**Icon Pack Builder** creates trimmed, strongly-typed font icon packs for your application from the [Seagull Fluent Icons](https://github.com/davidxuang/FluentIcons) font, a single-font build of Microsoft's [Fluent UI System Icons](https://github.com/microsoft/fluentui-system-icons). You pick the icons and variants your app uses, and the builder exports a small font and a C# class to use them by name. This page gets a first icon on screen.

![Icon Pack Builder](../../images/icon-pack-builder.png)

### How It Works

An export of the builder contains:

| File | What it is |
|---|---|
| A **subset font** (`.otf`) | Only the glyphs you selected, typically a few tens of kilobytes instead of over a megabyte |
| A **generated C# class** | A static member per icon, so icons are referenced by name and the compiler catches typos |
| A **CSS stylesheet** and a **JavaScript module** (with TypeScript declarations) | The same pack for web apps (see [Web Apps and Blazor](web-apps.md)) |

Right-to-left versions of directional icons are included automatically (see [Right-to-Left Support](rtl-support.md)), and the small **Singulink.UI.Icons** support packages display the correct glyph for the current flow direction in each UI framework.

### Packages

| Package | Purpose |
| --- | --- |
| **Singulink.UI.Icons** | Base types used by generated packs (<xref:Singulink.UI.Icons.IIconGlyph>, <xref:Singulink.UI.Icons.IconGlyph>, <xref:Singulink.UI.Icons.IconWithRtlGlyph>). Framework-agnostic; sufficient on its own for Windows Forms or any framework that renders text. |
| **Singulink.UI.Icons.WinUI** | Flow direction aware font icons for WinUI 3 and Uno Platform. |
| **Singulink.UI.Icons.Wpf** | Flow direction aware font icons for WPF. |
| **Singulink.UI.Icons.Avalonia** | Flow direction aware font icons for Avalonia. |
| **Singulink.UI.Icons.Maui** | Flow direction aware font icons for .NET MAUI. |

Reference the base package from projects that only need to refer to icons (for example a view model project) and the framework package from the UI project.

Each package has its own version. The base package's major version is Icon Pack Builder's output format: any 1.x Icon Pack Builder generates code for any 1.x base package. A framework package's major version follows its framework, such as Uno Platform for **Singulink.UI.Icons.WinUI** (see [WinUI and Uno Platform](winui.md)). Every framework package depends on base package 1.x.

## Your First Icon

#### 1. Build a pack

Open the **[browser version](https://iconpackbuilder.singulink.com/)** of Icon Pack Builder, which needs nothing installed. Create a project named `MyApp.FontIcons`, search for an icon such as "save", tick the **Regular** variant and export. The download is a zip with the font, the generated files and the project file.

[Building an Icon Pack](building-a-pack.md) covers the other ways to run the builder and everything the editor can do.

#### 2. Add the pack to your app

1. Add the font file to the UI project as an asset (the exact mechanism depends on the framework; see the framework guides).
2. Add the generated `.cs` file to a project that references **Singulink.UI.Icons**. A shared project works well if view models need to pick icons.
3. Refer to the font by its family name, **Seagull Fluent Icons**. Subsetting does not change the family name.

#### 3. Show the icon

With **Singulink.UI.Icons.WinUI**, for example, and a font family resource named `IconFont` (see [Font Setup](winui.md#font-setup)):

```xml
<!-- xmlns:sui="using:Singulink.UI.Icons.WinUI" and xmlns:icons="using:MyApp" -->
<sui:AutoDirectionFontIcon Glyph="{x:Bind icons:FontIcons.Save}" FontFamily="{StaticResource IconFont}" />
```

If your app never runs right-to-left, the base package is all you need. Every generated member converts to its regular glyph string through `ToString()`, so bind it to any text or glyph property, such as `FontIcon.Glyph`, `TextBlock.Text` or `Label.Text`, with the icon font applied. Bindings do the conversion; a direct `x:Static` assignment to a string property does not. The framework packages add one thing on top: the right-to-left glyph when the element's flow direction is right-to-left (see [Right-to-Left Support](rtl-support.md)).

#### 4. Follow the guide for your UI framework

| Framework | Guide |
|---|---|
| WinUI 3 and Uno Platform | [WinUI and Uno Platform](winui.md) |
| WPF | [WPF](wpf.md) |
| Avalonia | [Avalonia](avalonia.md) |
| .NET MAUI | [.NET MAUI](maui.md) |
| Web apps and Blazor | [Web Apps and Blazor](web-apps.md) |
| Windows Forms and anything else that draws text | [Windows Forms and Other Platforms](other-platforms.md) |

## If an Icon Shows as a Box

| Cause | Fix |
|---|---|
| The font is referred to by another name, such as the file name | Use the family name **Seagull Fluent Icons**, which subsetting does not change. Each framework guide shows the font setup. |
| Windows Forms on an older system, which does not draw the glyphs' surrogate pairs | Use compatible text rendering (see [Rendering Notes](other-platforms.md#rendering-notes)) |

## Next Steps

Here are the pages most readers need next:

- [Building an Icon Pack](building-a-pack.md): the builder's editor, the generated class, updating a pack and exporting in CI.
- [Right-to-Left Support](rtl-support.md): how directional icons mirror.
- [WinUI and Uno Platform](winui.md), or the guide for your framework from the table above.

</div>
