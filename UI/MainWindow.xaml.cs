using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using System.IO;
using System.Windows.Forms;
using System.Windows.Media;
using EmojiFolderIcon.Core;


namespace EmojiFolderIcon.UI
{
    public partial class MainWindow : Window
    {
        private string _selectedFolder = "";
        private string _selectedEmoji = "🚀";
        private string _selectedImage = "";
        private readonly EmojiConverter _converter = new();
        private readonly ShellManager _shellManager = new();
        private readonly FolderBrowserDialog _folderDialog = new();
        private EmojiItemWithImage[] _allEmojiItems = Array.Empty<EmojiItemWithImage>();
        private string _selectedCategory = "";
        private bool _updatingEmojiList;
        private bool _updatingBackground;
        private CustomImageBackground _lastPreviewBackground = CustomImageBackground.Keep;

        public MainWindow()
        {
            InitializeComponent();
            LoadEmojis();
            LoadCategories();
            IconPreview.Source = _converter.RenderBitmapSource(_selectedEmoji, 128);
            TxtPreview.Text = "Selected emoji";
            ThemeSelector.ItemsSource = ThemeManager.Instance.GetThemeNames();
            ThemeSelector.SelectedItem = "Light";
        }

        private void ThemeSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ThemeSelector.SelectedItem is not string name)
                return;

            var manager = ThemeManager.Instance;
            manager.CurrentTheme = name;
            var theme = manager.GetCurrentTheme();
            Resources["AppBackground"] = new SolidColorBrush(theme.Background);
            Resources["SurfaceBrush"] = new SolidColorBrush(theme.Surface);
            Resources["TextBrush"] = new SolidColorBrush(theme.Text);
            Resources["SecondaryTextBrush"] = new SolidColorBrush(theme.TextSecondary);
            Resources["OutlineBrush"] = new SolidColorBrush(theme.Border);
            Resources["AccentBrush"] = new SolidColorBrush(theme.Accent);
            static double Linear(byte value)
            {
                double component = value / 255.0;
                return component <= 0.04045 ? component / 12.92 : Math.Pow((component + 0.055) / 1.055, 2.4);
            }
            double luminance = 0.2126 * Linear(theme.Accent.R) + 0.7152 * Linear(theme.Accent.G) + 0.0722 * Linear(theme.Accent.B);
            Resources["AccentTextBrush"] = luminance > 0.179 ? System.Windows.Media.Brushes.Black : System.Windows.Media.Brushes.White;
        }

        private void LoadCategories()
        {
            var categories = EmojiLibrary.Categories.Select(c => c.Item1).Distinct().ToList();
            categories.Insert(0, "All");
            CategoryTabs.ItemsSource = categories;
            CategoryTabs.SelectedItem = "All";
        }

        private void BtnQuit_Click(object? sender, RoutedEventArgs e)
        {
            System.Windows.Application.Current.Shutdown();
        }

        private void CreatorLink_RequestNavigate(object sender, RequestNavigateEventArgs e)
        {
            OpenLink(e.Uri.AbsoluteUri);
            e.Handled = true;
        }

        private void BtnDonate_Click(object sender, RoutedEventArgs e)
        {
            OpenLink("https://revolut.me/grouvya");
        }

        private static void OpenLink(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
            {
                System.Windows.MessageBox.Show($"Could not open the link: {ex.Message}", "Emoji Folder Icon",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadEmojis(string? filter = "", string? category = "")
        {
            // Build complete emoji list with colorful images
            if (_allEmojiItems.Length == 0)
            {
                var items = new System.Collections.Generic.List<EmojiItemWithImage>();
                
                foreach (var (cat, emojis, _) in EmojiLibrary.Categories)
                {
                    for (int i = 0; i < emojis.Length; i++)
                    {
                        var emojiImage = EmojiRenderer.RenderEmojiToImage(emojis[i], 90);
                        items.Add(new EmojiItemWithImage 
                        { 
                            Emoji = emojis[i], 
                            Keyword = EmojiSearch.GetName(emojis[i]),
                            Category = cat,
                            ColorfulImage = emojiImage
                        });
                    }
                }
                
                _allEmojiItems = items.ToArray();
            }

            // Filter by category
            var filtered = _allEmojiItems;
            if (!string.IsNullOrEmpty(category) && category != "All")
            {
                filtered = filtered.Where(e => e.Category == category).ToArray();
            }

            // Filter emojis by search term
            if (!string.IsNullOrEmpty(filter))
            {
                filtered = filtered
                    .Where(e => EmojiSearch.Matches(e.Emoji, e.Category, filter))
                    .ToArray();
            }

            // Bind to grid and update counter
            _updatingEmojiList = true;
            try
            {
                EmojiGrid.ItemsSource = filtered;
                EmojiGrid.SelectedItem = string.IsNullOrEmpty(_selectedImage)
                    ? filtered.FirstOrDefault(item => item.Emoji == _selectedEmoji)
                    : null;
            }
            finally { _updatingEmojiList = false; }
            EmojiCount.Text = $"{filtered.Length} {(filtered.Length == 1 ? "emoji" : "emojis")}";
        }

        private void TxtSearch_TextChanged(object? sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            LoadEmojis(TxtSearch.Text?.Trim(), _selectedCategory);
        }

        private void CategoryTabs_SelectionChanged(object? sender, SelectionChangedEventArgs e)
        {
            if (CategoryTabs.SelectedItem is string category && TxtSearch != null)
            {
                _selectedCategory = category;
                LoadEmojis(TxtSearch.Text.Trim(), category);
            }
        }

        private void EmojiGrid_SelectionChanged(object? sender, SelectionChangedEventArgs e)
        {
            if (!_updatingEmojiList && EmojiGrid.SelectedItem is EmojiItemWithImage item)
            {
                var preview = _converter.RenderBitmapSource(item.Emoji, 128);
                _selectedEmoji = item.Emoji;
                _selectedImage = "";
                BackgroundSelector.IsEnabled = false;
                TxtSelectedImage.Text = "No image selected";
                IconPreview.Source = preview;
                TxtPreview.Text = "Selected emoji";
            }
        }

        private void BtnSelectFolder_Click(object? sender, RoutedEventArgs e)
        {
            if (_folderDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                _selectedFolder = _folderDialog.SelectedPath;
                TxtSelectedFolder.Text = _selectedFolder;
            }
        }

        private void BtnSelectImage_Click(object? sender, RoutedEventArgs e)
        {
            var openFileDialog = new System.Windows.Forms.OpenFileDialog
            {
                Title = "Select an image for folder icon",
                Filter = "Image Files (*.png;*.jpg;*.jpeg;*.bmp;*.ico)|*.png;*.jpg;*.jpeg;*.bmp;*.ico|All Files (*.*)|*.*",
                CheckFileExists = true
            };

            if (openFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                try
                {
                    var background = (CustomImageBackground)BackgroundSelector.SelectedIndex;
                    var preview = _converter.RenderCustomImagePreview(openFileDialog.FileName, background);

                    _selectedImage = openFileDialog.FileName;
                    _selectedEmoji = "";
                    EmojiGrid.SelectedItem = null;
                    BackgroundSelector.IsEnabled = true;
                    _lastPreviewBackground = background;
                    TxtSelectedImage.Text = Path.GetFileName(_selectedImage);
                    IconPreview.Source = preview;
                    TxtPreview.Text = "Custom image";
                }
                catch (Exception ex)
                {
                    System.Windows.Forms.MessageBox.Show($"Could not load the image: {ex.Message}");
                }
            }
        }

        private void BackgroundSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_updatingBackground || string.IsNullOrEmpty(_selectedImage))
                return;

            var background = (CustomImageBackground)BackgroundSelector.SelectedIndex;
            try
            {
                IconPreview.Source = _converter.RenderCustomImagePreview(_selectedImage, background);
                _lastPreviewBackground = background;
            }
            catch (Exception ex)
            {
                _updatingBackground = true;
                try { BackgroundSelector.SelectedIndex = (int)_lastPreviewBackground; }
                finally { _updatingBackground = false; }
                System.Windows.Forms.MessageBox.Show($"Could not update the image preview: {ex.Message}");
            }
        }

        private void BtnApply_Click(object? sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_selectedFolder))
            {
                System.Windows.Forms.MessageBox.Show("Please select a folder first.");
                return;
            }

            if (string.IsNullOrEmpty(_selectedEmoji) && string.IsNullOrEmpty(_selectedImage))
            {
                System.Windows.Forms.MessageBox.Show("Please select an emoji or image.");
                return;
            }

            try
            {
                string iconPath = IconStorage.CreateIconPath();
                
                if (!string.IsNullOrEmpty(_selectedImage))
                {
                    // Convert custom image to ICO
                    _converter.ConvertImageToIcon(_selectedImage, iconPath, (CustomImageBackground)BackgroundSelector.SelectedIndex);
                }
                else
                {
                    // Convert emoji to ICO
                    _converter.ConvertToIcon(_selectedEmoji, iconPath);
                }
                
                _shellManager.SetFolderIcon(_selectedFolder, iconPath);
                System.Windows.Forms.MessageBox.Show("Icon applied successfully!");
            }
            catch (Exception ex)
            {
                System.Windows.Forms.MessageBox.Show($"Error: {ex.Message}");
            }
        }

        private void BtnRemove_Click(object? sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_selectedFolder))
            {
                System.Windows.Forms.MessageBox.Show("Please select a folder first.");
                return;
            }

            try
            {
                _shellManager.RemoveFolderIcon(_selectedFolder);
                System.Windows.Forms.MessageBox.Show("Icon removed successfully!");
            }
            catch (Exception ex)
            {
                System.Windows.Forms.MessageBox.Show($"Error: {ex.Message}");
            }
        }

        private void BtnRefresh_Click(object? sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_selectedFolder))
            {
                System.Windows.Forms.MessageBox.Show("Please select a folder first.");
                return;
            }

            try
            {
                _shellManager.RefreshCache(_selectedFolder);
                System.Windows.Forms.MessageBox.Show("Icon cache refresh initiated. (Note: Windows may take a few seconds to update.)");
            }
            catch (Exception ex)
            {
                System.Windows.Forms.MessageBox.Show($"Error: {ex.Message}");
            }
        }
    }

    public class EmojiItem
    {
        public string Emoji { get; set; } = "";
        public string Keyword { get; set; } = "";
        public string Category { get; set; } = "";
    }
}