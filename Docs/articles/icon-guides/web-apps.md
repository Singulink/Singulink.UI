<div class="article">

# Web Apps and Blazor

Every export also writes a stylesheet and a JavaScript module for the pack, so web apps use the same icons and the same names as the .NET code. Copy the font, `<Class>.css` and, if needed, `<Class>.js` with `<Class>.d.ts` into the app's static assets. Keep the font next to the stylesheet, since the `@font-face` rule refers to it by file name.

## CSS Classes

The stylesheet declares the font, a base class named after the pack's class in kebab-case, and one class per icon that renders the glyph in a `::before` pseudo-element. Member names map to class names the same way, so `FontIcons.SaveFilled` in C# is `font-icons-save-filled` in CSS:

```html
<link rel="stylesheet" href="icons/FontIcons.css" />

<button><i class="font-icons font-icons-save-filled" aria-hidden="true"></i> Save</button>
```

Icons with a distinct right-to-left glyph get a second rule that applies it when the element's directionality is right-to-left, so a document (or subtree) with `dir="rtl"` mirrors them automatically:

```css
.font-icons-back::before { content: "\F0048"; }
.font-icons-back:dir(rtl)::before { content: "\100048"; }
```

## JavaScript and TypeScript

The module exports an object with the same members as the C# class. Each member carries the icon's CSS class name (for frameworks that render class names) and its glyphs (for rendering the icon font directly, canvas text, tooltips and so on). The module is plain JavaScript that runs in any browser or bundler, and the declaration file next to it gives TypeScript projects full typing without a build step:

```js
import { FontIcons, getGlyph } from "./icons/FontIcons.js";

button.innerHTML = `<i class="font-icons ${FontIcons.SaveFilled.className}"></i> Save`;
context.fillText(getGlyph(FontIcons.Back, document.dir === "rtl"), x, y);
```

## Blazor

Blazor apps can use the stylesheet classes as above, or render the glyph from the exported C# class directly, picking the right-to-left glyph when the document (or an ancestor) is `dir="rtl"`:

```razor
<span class="font-icons" aria-hidden="true">@FontIcons.Back.GetGlyph(IsRightToLeft)</span>

@code {
    [CascadingParameter] public bool IsRightToLeft { get; set; }
}
```

</div>
