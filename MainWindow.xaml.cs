using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using MessageBox = System.Windows.MessageBox;
using SaveFileDialog = System.Windows.Forms.SaveFileDialog;

namespace BannerCreator
{
    public partial class MainWindow : Window
    {
        private BitmapImage currentImage;
        private string currentImagePath;

        public MainWindow()
        {
            InitializeComponent();
            InitializeFontList();
            UpdatePreview();
        }

        private void InitializeFontList()
        {
            // 获取系统字体列表
            var fontFamilies = Fonts.SystemFontFamilies.Where(p=>p.Source.ToLower().StartsWith("ali")).OrderBy(f => f.Source).ToList();
            FontFamilyComboBox.ItemsSource = fontFamilies;
            FontFamilyComboBox.SelectedItem = fontFamilies.FirstOrDefault(f => f.Source.Contains("Microsoft YaHei")) ?? fontFamilies.First();
        }

        private void SelectImageButton_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new System.Windows.Forms.OpenFileDialog
            {
                Filter = "图片文件|*.jpg;*.jpeg;*.png;*.bmp;*.gif|所有文件|*.*",
                Title = "选择底图"
            };

            if (openFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                try
                {
                    currentImagePath = openFileDialog.FileName;
                    currentImage = new BitmapImage();
                    currentImage.BeginInit();
                    currentImage.UriSource = new Uri(currentImagePath);
                    currentImage.EndInit();

                    BaseImage.Source = currentImage;
                    ImagePathTextBlock.Text = Path.GetFileName(currentImagePath);

                    UpdatePreview();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"加载图片失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void TextContentTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (OverlayText!=null)
            {
                OverlayText.FontWeight = FontWeights.Bold;
                OverlayText.Text = TextContentTextBox.Text;
                UpdatePreview();
            }
        }

        private void FontFamilyComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (FontFamilyComboBox.SelectedItem is System.Windows.Media.FontFamily fontFamily)
            {
                OverlayText.FontFamily = fontFamily;
                UpdatePreview();
            }
        }

        private void FontSizeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (OverlayText != null)
            {
                OverlayText.FontSize = FontSizeSlider.Value;
                UpdatePreview();
            }
        }

        private void XPositionSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            UpdateTextPosition();
        }

        private void YPositionSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            UpdateTextPosition();
        }

        private void TextColorButton_Click(object sender, RoutedEventArgs e)
        {
            //OverlayText.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(255, 255, 255, 255));
            //OverlayText.FontWeight = FontWeights.Bold;
            var colorDialog = new ColorDialog();
            if (colorDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                var color = System.Drawing.Color.FromArgb(colorDialog.Color.ToArgb());
                var brush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(color.A, color.R, color.G, color.B));

                OverlayText.Foreground = brush;
                TextColorButton.Background = brush;
                UpdatePreview();
            }
        }

        private void UpdateTextPosition()
        {
            if (PreviewCanvas != null && OverlayText != null && BaseImage.Source != null)
            {
                var canvasWidth = PreviewCanvas.ActualWidth;
                var canvasHeight = PreviewCanvas.ActualHeight;

                if (canvasWidth > 0 && canvasHeight > 0)
                {
                    var x = (XPositionSlider.Value / 100.0) * canvasWidth;
                    var y = (YPositionSlider.Value / 100.0) * canvasHeight;

                    Canvas.SetLeft(OverlayText, x);
                    Canvas.SetTop(OverlayText, y);
                }
            }
        }

        private void UpdatePreview()
        {
            if (BaseImage.Source != null)
            {
                // 设置Canvas大小以匹配图片
                PreviewCanvas.Width = BaseImage.ActualWidth > 0 ? BaseImage.ActualWidth : currentImage?.PixelWidth ?? 800;
                PreviewCanvas.Height = BaseImage.ActualHeight > 0 ? BaseImage.ActualHeight : currentImage?.PixelHeight ?? 600;

                UpdateTextPosition();
            }
        }

        private void ExportButton_Click(object sender, RoutedEventArgs e)
        {
            if (currentImage == null)
            {
                MessageBox.Show("请先选择底图", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var saveFileDialog = new SaveFileDialog
            {
                Filter = "PNG文件|*.png|JPEG文件|*.jpg|所有文件|*.*",
                Title = "保存图片",
                FileName = "生成的图片.png"
            };

            if (saveFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                try
                {
                    ExportImage(saveFileDialog.FileName);
                    MessageBox.Show("图片导出成功！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"导出失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ExportImage(string filePath)
        {
            // 创建合成图片
            var originalWidth = currentImage.PixelWidth;
            var originalHeight = currentImage.PixelHeight;

            using (var bitmap = new Bitmap(originalWidth, originalHeight))
            using (var graphics = Graphics.FromImage(bitmap))
            {
                // 设置高质量渲染
                graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;

                // 绘制底图
                using (var baseImg = new Bitmap(currentImagePath))
                {
                    graphics.DrawImage(baseImg, 0, 0, originalWidth, originalHeight);
                }

                // 绘制文字
                if (!string.IsNullOrEmpty(OverlayText.Text))
                {
                    var fontFamily =  new System.Drawing.FontFamily(OverlayText.FontFamily.Source);
                    var fontSize = (float)(OverlayText.FontSize * 72.0 / 96.0); // WPF to GDI+ 字体大小转换
                    var font = new System.Drawing.Font(fontFamily, fontSize, System.Drawing.FontStyle.Regular);

                    var textBrush = new SolidBrush(System.Drawing.Color.FromArgb(
                        ((SolidColorBrush)OverlayText.Foreground).Color.A,
                        ((SolidColorBrush)OverlayText.Foreground).Color.R,
                        ((SolidColorBrush)OverlayText.Foreground).Color.G,
                        ((SolidColorBrush)OverlayText.Foreground).Color.B));

                    var x = (float)((XPositionSlider.Value / 100.0) * originalWidth);
                    var y = (float)((YPositionSlider.Value / 100.0) * originalHeight);

                    graphics.DrawString(OverlayText.Text, font, textBrush, x, y);

                    font.Dispose();
                    textBrush.Dispose();
                }

                // 保存图片
                var format = Path.GetExtension(filePath).ToLower() == ".png" ? ImageFormat.Png : ImageFormat.Jpeg;
                bitmap.Save(filePath, format);
            }
        }

        private void PreviewCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdatePreview();
        }
    }
}