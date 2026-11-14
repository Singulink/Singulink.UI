using Windows.Foundation;

namespace Singulink.UI.Xaml.Layout;

#pragma warning disable CA1010 // Generic interface should also be implemented

/// <summary>
/// Panel that arranges its children in rows from left to right, starting a new row when the next child doesn't fit in the remaining width, or in columns
/// from top to bottom when <see cref="Orientation"/> is <see cref="Orientation.Vertical"/>.
/// </summary>
/// <remarks>
/// <para>
/// It lays out its children like the Windows Community Toolkit's <c>WrapPanel</c> does for the properties both have, so it can replace it. Each child is
/// measured with the panel's available size less its padding and keeps its desired width in its row. It is arranged with the height of the tallest child
/// in its row, so its <see cref="FrameworkElement.VerticalAlignment"/> applies within the row. A vertical panel does the same with columns, widths and
/// heights swapped. Collapsed children take up no space and add no spacing.
/// </para>
/// <para>
/// Unlike the toolkit's panel, the spacing after the last child of a row isn't part of the panel's desired size, and a child that doesn't fit in an empty
/// row stays in that row instead of starting the panel with an empty row.
/// </para>
/// </remarks>
public sealed partial class WrapPanel : Panel
{
    /// <summary>
    /// Identifies the <see cref="HorizontalSpacing"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty HorizontalSpacingProperty = DependencyProperty.Register(
        nameof(HorizontalSpacing),
        typeof(double),
        typeof(WrapPanel),
        new PropertyMetadata(0d, OnLayoutPropertyChanged));

    /// <summary>
    /// Identifies the <see cref="VerticalSpacing"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty VerticalSpacingProperty = DependencyProperty.Register(
        nameof(VerticalSpacing),
        typeof(double),
        typeof(WrapPanel),
        new PropertyMetadata(0d, OnLayoutPropertyChanged));

    /// <summary>
    /// Identifies the <see cref="Orientation"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
        nameof(Orientation),
        typeof(Orientation),
        typeof(WrapPanel),
        new PropertyMetadata(Orientation.Horizontal, OnLayoutPropertyChanged));

    /// <summary>
    /// Identifies the <see cref="Padding"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty PaddingProperty = DependencyProperty.Register(
        nameof(Padding),
        typeof(Thickness),
        typeof(WrapPanel),
        new PropertyMetadata(default(Thickness), OnLayoutPropertyChanged));

    private readonly List<Item> _items = [];
    private readonly List<Line> _lines = [];

    private Size _measuredSize;

    /// <summary>
    /// Gets or sets the space between the children in a row, or between the columns of a vertical panel. Default is 0.
    /// </summary>
    public double HorizontalSpacing
    {
        get => (double)GetValue(HorizontalSpacingProperty);
        set => SetValue(HorizontalSpacingProperty, value);
    }

    /// <summary>
    /// Gets or sets the space between the rows, or between the children in a column of a vertical panel. Default is 0.
    /// </summary>
    public double VerticalSpacing
    {
        get => (double)GetValue(VerticalSpacingProperty);
        set => SetValue(VerticalSpacingProperty, value);
    }

    /// <summary>
    /// Gets or sets whether the children are arranged in rows (<see cref="Orientation.Horizontal"/>) or in columns (<see cref="Orientation.Vertical"/>).
    /// Default is <see cref="Orientation.Horizontal"/>.
    /// </summary>
    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    /// <summary>
    /// Gets or sets the space between the panel's edges and its children.
    /// </summary>
    public Thickness Padding
    {
        get => (Thickness)GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        var padding = Padding;
        var childAvailableSize = new Size(
            Math.Max(availableSize.Width - padding.Left - padding.Right, 0),
            Math.Max(availableSize.Height - padding.Top - padding.Bottom, 0));

        foreach (var child in Children)
            child.Measure(childAvailableSize);

        return _measuredSize = LayOutLines(availableSize);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        bool isHorizontal = Orientation == Orientation.Horizontal;

        // The lines were laid out for the available size. Less space than the panel asked for means some lines must wrap sooner.
        if (isHorizontal ? finalSize.Width < _measuredSize.Width : finalSize.Height < _measuredSize.Height)
            LayOutLines(finalSize);

        foreach (var item in _items)
        {
            var line = _lines[item.LineIndex];

            item.Child.Arrange(isHorizontal ?
                new Rect(item.Offset, line.Offset, item.Length, line.Thickness) :
                new Rect(line.Offset, item.Offset, line.Thickness, item.Length));
        }

        return finalSize;
    }

    private static void OnLayoutPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((WrapPanel)d).InvalidateMeasure();

    /// <summary>
    /// Places the visible children in lines that fit in the specified size, and returns the size that the lines need, padding included. The length of a
    /// line goes along the orientation (the width of a row) and its thickness across it.
    /// </summary>
    private Size LayOutLines(Size size)
    {
        _items.Clear();
        _lines.Clear();

        bool isHorizontal = Orientation == Orientation.Horizontal;
        var padding = Padding;

        double lineStart = isHorizontal ? padding.Left : padding.Top;
        double lineEndPadding = isHorizontal ? padding.Right : padding.Bottom;
        double lineSpaceEnd = (isHorizontal ? size.Width : size.Height) - lineEndPadding;
        double itemSpacing = isHorizontal ? HorizontalSpacing : VerticalSpacing;
        double lineSpacing = isHorizontal ? VerticalSpacing : HorizontalSpacing;

        double itemOffset = lineStart;
        double lineOffset = isHorizontal ? padding.Top : padding.Left;
        double lineThickness = 0;
        double maxLineEnd = 0;

        foreach (var child in Children)
        {
            if (child.Visibility == Visibility.Collapsed)
                continue;

            var desiredSize = child.DesiredSize;
            double length = isHorizontal ? desiredSize.Width : desiredSize.Height;

            if (_items.Count > 0 && itemOffset + length > lineSpaceEnd)
            {
                _lines.Add(new(lineOffset, lineThickness));
                lineOffset += lineThickness + lineSpacing;
                lineThickness = 0;
                itemOffset = lineStart;
            }

            _items.Add(new(child, itemOffset, length, _lines.Count));
            lineThickness = Math.Max(lineThickness, isHorizontal ? desiredSize.Height : desiredSize.Width);
            maxLineEnd = Math.Max(maxLineEnd, itemOffset + length);
            itemOffset += length + itemSpacing;
        }

        if (_items.Count is 0)
            return new Size(padding.Left + padding.Right, padding.Top + padding.Bottom);

        _lines.Add(new(lineOffset, lineThickness));

        double totalLength = maxLineEnd + lineEndPadding;
        double totalThickness = lineOffset + lineThickness + (isHorizontal ? padding.Bottom : padding.Right);

        return isHorizontal ? new Size(totalLength, totalThickness) : new Size(totalThickness, totalLength);
    }

    private readonly record struct Item(UIElement Child, double Offset, double Length, int LineIndex);

    private readonly record struct Line(double Offset, double Thickness);
}
