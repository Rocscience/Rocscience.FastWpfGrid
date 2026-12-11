using System;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using NUnit.Framework;

namespace CodingConnected.FastWpfGrid.Tests
{
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    [NonParallelizable]
    public class DpiScalingTests
    {
        private sealed class TestModel : FastGridModelBase
        {
            public override int RowCount => 20;
            public override int ColumnCount => 6;
            public override string GetCellText(int row, int column) => $"Col{column}_Row{row}_Value";
            public override string GetColumnHeaderText(int column) => $"Header {column}";
        }

        private Window _window;

        [TearDown]
        public void TearDown()
        {
            _window?.Close();
            _window = null;
            DpiDetector.Reset();
            LetterGlyphTool.ClearCache();
        }

        [Test]
        public void GrayScaleSpaceGlyph_ScalesWithDpi()
        {
            var typeface = new Typeface("Arial");
            Assert.That(typeface.TryGetGlyphTypeface(out var glyphTypeface), Is.True);

            var spaceAt100 = GrayScaleLetterGlyph.CreateGlyph(typeface, glyphTypeface, 11, ' ', 1.0, 1.0);
            var spaceAt200 = GrayScaleLetterGlyph.CreateGlyph(typeface, glyphTypeface, 11, ' ', 2.0, 2.0);

            Assert.That(spaceAt100, Is.Not.Null);
            Assert.That(spaceAt200, Is.Not.Null);
            Assert.That(spaceAt200.Width, Is.EqualTo(spaceAt100.Width * 2).Within(1));
            Assert.That(spaceAt200.Height, Is.EqualTo(spaceAt100.Height * 2).Within(1));
        }

        [Test]
        public void FontCache_KeysByDpi_AllowsDifferentDpisSimultaneously()
        {
            LetterGlyphTool.ClearCache();
            DpiDetector.SetKoefs(1.0, 1.0);

            var font100 = LetterGlyphTool.GetFont(new PortableFontDesc("Arial", 11, false, false, true, 1.0, 1.0));
            var font200 = LetterGlyphTool.GetFont(new PortableFontDesc("Arial", 11, false, false, true, 2.0, 2.0));

            Assert.That(ReferenceEquals(font100, font200), Is.False);
            Assert.That(font200.TextHeight, Is.EqualTo(font100.TextHeight * 2).Within(1));
            Assert.That(font200.GetTextWidth("MMMM"), Is.EqualTo(font100.GetTextWidth("MMMM") * 2).Within(4));
        }

        [Test]
        public void Crop_PreservesSourceBitmapDpi()
        {
            DpiDetector.SetKoefs(1.0, 1.0);
            var source = BitmapFactory.New(100, 100, 192.0, 192.0);

            var cropped = source.Crop(0, 0, 50, 50);

            Assert.That(cropped.DpiX, Is.EqualTo(192.0).Within(0.1));
            Assert.That(cropped.DpiY, Is.EqualTo(192.0).Within(0.1));
        }

        [Test]
        public void OnDpiChanged_MultipleGrids_BothRebuildIndependentOfStaticDpi()
        {
            var grid1 = CreateGrid();
            var grid2 = CreateGrid();
            var panel = new Grid();
            panel.ColumnDefinitions.Add(new ColumnDefinition());
            panel.ColumnDefinitions.Add(new ColumnDefinition());
            Grid.SetColumn(grid2, 1);
            panel.Children.Add(grid1);
            panel.Children.Add(grid2);

            ShowInWindow(panel);

            var initialDpi = VisualTreeHelper.GetDpi(grid1);
            var targetScale = initialDpi.DpiScaleX * 2.0;
            var newDpi = new DpiScale(targetScale, targetScale);

            var initialRowHeight1 = GetDefaultRowSize(grid1);
            var initialRowHeight2 = GetDefaultRowSize(grid2);

            InvokeOnDpiChanged(grid1, initialDpi, newDpi);
            InvokeOnDpiChanged(grid2, initialDpi, newDpi);
            Pump(4);

            var buffer1 = GetDrawBuffer(grid1);
            var buffer2 = GetDrawBuffer(grid2);

            Assert.That(buffer1, Is.Not.Null);
            Assert.That(buffer2, Is.Not.Null);
            Assert.That(buffer1.DpiX, Is.EqualTo(targetScale * 96.0).Within(0.1));
            Assert.That(buffer2.DpiX, Is.EqualTo(targetScale * 96.0).Within(0.1));
            Assert.That(GetDefaultRowSize(grid1), Is.GreaterThan(initialRowHeight1));
            Assert.That(GetDefaultRowSize(grid2), Is.GreaterThan(initialRowHeight2));
            Assert.That(grid2.GetFont(false, false).DpiXKoef, Is.EqualTo(targetScale).Within(0.001));
        }

        [Test]
        public void OnDpiChanged_WhenGridIsCollapsed_StillRecalculatesCellSizes()
        {
            var grid = CreateGrid();
            grid.Visibility = Visibility.Collapsed;
            ShowInWindow(new Grid { Children = { grid } });

            var initialDpi = VisualTreeHelper.GetDpi(grid);
            var targetScale = initialDpi.DpiScaleX * 2.0;
            var newDpi = new DpiScale(targetScale, targetScale);
            var initialRowHeight = GetDefaultRowSize(grid);

            InvokeOnDpiChanged(grid, initialDpi, newDpi);
            Pump(2);

            Assert.That(GetDrawBuffer(grid), Is.Null);
            Assert.That(GetDefaultRowSize(grid), Is.GreaterThan(initialRowHeight));
            Assert.That(grid.GetFont(false, false).DpiXKoef, Is.EqualTo(targetScale).Within(0.001));
        }

        [Test]
        public void OnDpiChanged_RecountsAutoColumnsAndRescalesDraggedColumns()
        {
            var grid = CreateGrid();
            grid.AllowFlexibleRows = true;
            ShowInWindow(new Grid { Children = { grid } });

            var initialDpi = VisualTreeHelper.GetDpi(grid);
            var targetScale = initialDpi.DpiScaleX * 2.0;
            var newDpi = new DpiScale(targetScale, targetScale);

            var columnSizes = (SeriesSizes)GetField(grid, "_columnSizes");
            var rowSizes = (SeriesSizes)GetField(grid, "_rowSizes");

            var autoColWidthBefore = columnSizes.GetSizeByRealIndex(1);
            var rowHeightBefore = rowSizes.GetSizeByRealIndex(0);

            columnSizes.Resize(2, 150);
            Assert.That(columnSizes.GetSizeByRealIndex(2), Is.EqualTo(150));

            InvokeOnDpiChanged(grid, initialDpi, newDpi);
            Pump(4);

            Assert.That(columnSizes.GetSizeByRealIndex(2), Is.EqualTo(300), "dragged column width should scale proportionally with DPI");
            Assert.That(columnSizes.GetSizeByRealIndex(1), Is.GreaterThan((int)(autoColWidthBefore * 1.5)), "auto-sized column width should recount at the new DPI");
            Assert.That(rowSizes.GetSizeByRealIndex(0), Is.GreaterThan(rowHeightBefore), "flexible row height should recount at the new DPI");
        }

        private static FastGridControl CreateGrid()
        {
            return new FastGridControl
            {
                IsReadOnly = true,
                CellPaddingHorizontal = 5,
                Model = new TestModel(),
            };
        }

        private void ShowInWindow(UIElement content)
        {
            _window = new Window
            {
                Width = 900,
                Height = 650,
                Left = -4000,
                Top = -4000,
                ShowInTaskbar = false,
                WindowStyle = WindowStyle.None,
                Content = content,
            };
            _window.Show();
            Pump(6);
        }

        private static void InvokeOnDpiChanged(FastGridControl grid, DpiScale oldDpi, DpiScale newDpi)
        {
            var method = typeof(FastGridControl).GetMethod("OnDpiChanged", BindingFlags.Instance | BindingFlags.NonPublic);
            method.Invoke(grid, new object[] { oldDpi, newDpi });
        }

        private static WriteableBitmap GetDrawBuffer(FastGridControl grid)
        {
            return (WriteableBitmap)GetField(grid, "_drawBuffer");
        }

        private static int GetDefaultRowSize(FastGridControl grid)
        {
            var rowSizes = (SeriesSizes)GetField(grid, "_rowSizes");
            return rowSizes.DefaultSize;
        }

        private static object GetField(object instance, string name)
        {
            return instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(instance);
        }

        private static void Pump(int frames)
        {
            for (var i = 0; i < frames; i++)
            {
                var frame = new DispatcherFrame();
                Dispatcher.CurrentDispatcher.BeginInvoke(
                    DispatcherPriority.Background,
                    (Action)(() => frame.Continue = false));
                Dispatcher.PushFrame(frame);
            }
        }
    }
}
