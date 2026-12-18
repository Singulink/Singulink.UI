using Windows.Foundation;

namespace Singulink.UI.Xaml.Layout;

#pragma warning disable CA1010 // Generic interface should also be implemented

/// <summary>
/// Panel that takes up all the available space in the directions set by <see cref="Mode"/>.
/// </summary>
/// <remarks>
/// <para>
/// In each direction that <see cref="Mode"/> includes, the panel asks for all of the available size, if that size is finite. If its container offers
/// unlimited space in a direction, such as the height in a vertical <see cref="StackPanel"/> or a vertically scrolling <see cref="ScrollViewer"/>, the
/// panel doesn't push in that direction. In the other directions it asks for the size of its largest child, or zero if it has no children.
/// </para>
/// <para>
/// The default <see cref="Mode"/> is <see cref="PushBoundsMode.Both"/>, so a panel with children fills the available height as well as the width. Set
/// <see cref="Mode"/> to <see cref="PushBoundsMode.Horizontal"/> to fill only the width and keep the height of the content.
/// </para>
/// <para>
/// Children are laid out like the children of a <see cref="Grid"/> with one cell: each child is measured with the size available to the panel and placed
/// in the panel's whole area, so the child's own alignment and margin decide where it sits. <see cref="FrameworkElement.MaxWidth"/>,
/// <see cref="FrameworkElement.MaxHeight"/> and the other size properties on the panel limit the space it takes up, so in the directions it pushes, its
/// size doesn't change when its content changes.
/// </para>
/// <para>
/// A panel without children still takes up the space in the same way. Placed in a <see cref="Grid"/> next to the grid's other children, spanning all of
/// its rows and columns, or as a child of a vertical <see cref="StackPanel"/>, it makes the container take up the available space in the same directions
/// (only the width in a vertical <see cref="StackPanel"/>).
/// </para>
/// <para>
/// The panel has no background by default, so pointer input goes to its children and to elements behind it, not to the panel itself. It isn't a tab stop
/// by default.
/// </para>
/// </remarks>
public sealed partial class PushBounds : Panel
{
    /// <summary>
    /// Identifies the <see cref="Mode"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty ModeProperty = DependencyProperty.Register(
        nameof(Mode),
        typeof(PushBoundsMode),
        typeof(PushBounds),
        new PropertyMetadata(PushBoundsMode.Both, OnModeChanged));

    /// <summary>
    /// Gets or sets the directions in which the panel takes up all the available space. Default is <see cref="PushBoundsMode.Both"/>.
    /// </summary>
    public PushBoundsMode Mode
    {
        get => (PushBoundsMode)GetValue(ModeProperty);
        set => SetValue(ModeProperty, value);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="PushBounds"/> class.
    /// </summary>
    public PushBounds()
    {
        IsTabStop = false;
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        double childrenWidth = 0;
        double childrenHeight = 0;

        foreach (var child in Children)
        {
            child.Measure(availableSize);

            var childSize = child.DesiredSize;
            childrenWidth = Math.Max(childrenWidth, childSize.Width);
            childrenHeight = Math.Max(childrenHeight, childSize.Height);
        }

        var mode = Mode;
        bool pushWidth = mode is PushBoundsMode.Both or PushBoundsMode.Horizontal && double.IsFinite(availableSize.Width);
        bool pushHeight = mode is PushBoundsMode.Both or PushBoundsMode.Vertical && double.IsFinite(availableSize.Height);

        return new Size(pushWidth ? availableSize.Width : childrenWidth, pushHeight ? availableSize.Height : childrenHeight);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var rect = new Rect(0, 0, finalSize.Width, finalSize.Height);

        foreach (var child in Children)
            child.Arrange(rect);

        return finalSize;
    }

    private static void OnModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var newValue = (PushBoundsMode)e.NewValue;
        var pb = (PushBounds)d;

        if ((uint)newValue > (uint)PushBoundsMode.Both)
        {
            pb.Mode = (PushBoundsMode)e.OldValue;
            throw new ArgumentException("Invalid mode.");
        }

        pb.InvalidateMeasure();
    }
}
