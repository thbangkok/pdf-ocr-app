using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Docnet.Core;
using Docnet.Core.Models;
using Microsoft.Win32;
using PdfOcrApp.Core.Models;

namespace PdfOcrApp.Gui.Views;

public partial class TemplateDesignerWindow : Window
{
    public OcrTemplate Template { get; private set; }

    private Point _dragStart;
    private Rectangle? _dragRect;
    private TemplateField? _activeField;
    private BitmapSource? _pageImage;
    private double _imgW, _imgH;

    private readonly List<(Rectangle Rect, TemplateField Field)> _zoneRects = [];

    private static readonly Color[] ZoneColors =
    [
        Colors.CornflowerBlue, Colors.Tomato, Colors.SeaGreen,
        Colors.DarkOrange, Colors.MediumPurple, Colors.Teal
    ];

    public TemplateDesignerWindow(OcrTemplate template)
    {
        Template = template;
        InitializeComponent();
        FieldList.ItemsSource = Template.Fields;
        if (Template.Fields.Any()) FieldList.SelectedIndex = 0;
    }

    private void LoadPdf_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "PDF Files|*.pdf" };
        if (dlg.ShowDialog() != true) return;

        using var lib = DocLib.Instance;
        using var doc = lib.GetDocReader(dlg.FileName, new PageDimensions(1080, 1400));
        using var page = doc.GetPageReader(0);

        var rawBytes = page.GetImage();
        var width = page.GetPageWidth();
        var height = page.GetPageHeight();

        _imgW = width;
        _imgH = height;

        var bitmap = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);
        bitmap.WritePixels(new Int32Rect(0, 0, width, height), rawBytes, width * 4, 0);
        bitmap.Freeze();

        _pageImage = bitmap;
        PdfImage.Source = bitmap;
        PdfCanvas.Width = width;
        PdfCanvas.Height = height;

        RedrawZones();
    }

    private void FieldList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _activeField = FieldList.SelectedItem as TemplateField;
    }

    private void Canvas_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (_activeField == null || _pageImage == null) return;
        _dragStart = e.GetPosition(PdfCanvas);
        _dragRect = new Rectangle
        {
            Stroke = Brushes.Red,
            StrokeThickness = 2,
            StrokeDashArray = [4, 2],
            Fill = new SolidColorBrush(Color.FromArgb(40, 255, 0, 0))
        };
        Canvas.SetLeft(_dragRect, _dragStart.X);
        Canvas.SetTop(_dragRect, _dragStart.Y);
        PdfCanvas.Children.Add(_dragRect);
        PdfCanvas.CaptureMouse();
    }

    private void Canvas_MouseMove(object sender, MouseEventArgs e)
    {
        if (_dragRect == null) return;
        var pos = e.GetPosition(PdfCanvas);
        var x = Math.Min(pos.X, _dragStart.X);
        var y = Math.Min(pos.Y, _dragStart.Y);
        var w = Math.Abs(pos.X - _dragStart.X);
        var h = Math.Abs(pos.Y - _dragStart.Y);
        Canvas.SetLeft(_dragRect, x);
        Canvas.SetTop(_dragRect, y);
        _dragRect.Width = w;
        _dragRect.Height = h;
    }

    private void Canvas_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (_dragRect == null || _activeField == null) return;
        PdfCanvas.ReleaseMouseCapture();

        // Convert pixel coords to relative (0–1)
        var rx = Canvas.GetLeft(_dragRect) / _imgW;
        var ry = Canvas.GetTop(_dragRect) / _imgH;
        var rw = _dragRect.Width / _imgW;
        var rh = _dragRect.Height / _imgH;

        if (rw < 0.005 || rh < 0.005)
        {
            PdfCanvas.Children.Remove(_dragRect);
            _dragRect = null;
            return;
        }

        _activeField.Zone = new OcrZone { X = rx, Y = ry, W = rw, H = rh };

        PdfCanvas.Children.Remove(_dragRect);
        _dragRect = null;
        RedrawZones();
    }

    private void RedrawZones()
    {
        foreach (var (rect, _) in _zoneRects) PdfCanvas.Children.Remove(rect);
        _zoneRects.Clear();

        for (int i = 0; i < Template.Fields.Count; i++)
        {
            var field = Template.Fields[i];
            if (field.Zone.W == 0 || field.Zone.H == 0) continue;

            var color = ZoneColors[i % ZoneColors.Length];
            var rect = new Rectangle
            {
                Stroke = new SolidColorBrush(color),
                StrokeThickness = 2,
                Fill = new SolidColorBrush(Color.FromArgb(40, color.R, color.G, color.B)),
                ToolTip = field.Name
            };

            Canvas.SetLeft(rect, field.Zone.X * _imgW);
            Canvas.SetTop(rect, field.Zone.Y * _imgH);
            rect.Width = field.Zone.W * _imgW;
            rect.Height = field.Zone.H * _imgH;

            PdfCanvas.Children.Add(rect);
            _zoneRects.Add((rect, field));

            // label
            var label = new TextBlock
            {
                Text = field.Name,
                Foreground = new SolidColorBrush(color),
                FontSize = 11,
                Background = Brushes.White
            };
            Canvas.SetLeft(label, field.Zone.X * _imgW + 2);
            Canvas.SetTop(label, field.Zone.Y * _imgH + 2);
            PdfCanvas.Children.Add(label);
        }
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
