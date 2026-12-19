using System;
using System.ComponentModel;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using System.IO;
using System.Windows.Forms;
using System.Windows.Media;
using System.Windows.Threading;
using EmojiFolderIcon.Core;


namespace EmojiFolderIcon.UI
{
    public partial class MainWindow : Window
    {
        private readonly List<string> _selectedFolders = new();
        private string _selectedEmoji = "🚀";
        private string _selectedImage = "";
        private readonly EmojiConverter _converter = new();
        private readonly ShellManager _shellManager = new();
        private readonly FolderBrowserDialog _folderDialog = new();
        private readonly SettingsService _settingsService;
        private UserSettings _settings = new();
        private bool _initializing = true;
        private bool _settingsAvailable = true;
        private EmojiItemWithImage[] _allEmojiItems = Array.Empty<EmojiItemWithImage>();
        private string _selectedCategory = "";
        private bool _updatingEmojiList;
        private bool _updatingBackground;
        private CustomImageBackground _lastPreviewBackground = CustomImageBackground.Keep;
        private readonly DispatcherTimer _previewTimer = new() { Interval = TimeSpan.FromMilliseconds(180) };

        public MainWindow() : this(new SettingsService()) { }

        public MainWindow(SettingsService settingsService)
        {
            _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
            try { _settings = _settingsService.Load(); }
            catch (Exception ex)
            {
                _settingsAvailable = false;
                System.Windows.MessageBox.Show($"Could not load preferences. They will not be overwritten: {ex.Message}",
                    "Emoji Folder Icon", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            if (!string.IsNullOrEmpty(_settings.SelectedEmoji) && EmojiLibrary.All.Contains(_settings.SelectedEmoji))
                _selectedEmoji = _settings.SelectedEmoji;
            InitializeComponent();
            _previewTimer.Tick += (_, _) => { _previewTimer.Stop(); RefreshEditedPreview(); };
            LoadEmojis();
            LoadCategories();
            IconPreview.Source = _converter.RenderBitmapSource(_selectedEmoji, 128);
            TxtPreview.Text = "Selected emoji";
            TxtIconName.Text = EmojiSearch.GetName(_selectedEmoji);
            ThemeSelector.ItemsSource = ThemeManager.Instance.GetThemeNames();
            ThemeSelector.SelectedItem = ThemeManager.Instance.GetThemeNames().Contains(_settings.Theme) ? _settings.Theme : "Light";
            PortableIcons.IsChecked = _settings.PortableMode;
            PreviewBackgroundSelector.SelectedIndex = _settings.BackgroundPreview switch { "White" => 1, "Black" => 2, _ => 0 };
            PreviewBackgroundChanged(PreviewBackgroundSelector, null!);
            UpdateFavoriteButton();
            _initializing = false;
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
            if (!_initializing)
            {
                _settings.Theme = name;
                SaveSettings();
            }
        }

        private void LoadCategories()
        {
            var categories = EmojiLibrary.Categories.Select(c => c.Item1).Distinct().ToList();
            categories.InsertRange(0, new[] { "All", "Favorites", "Recent" });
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
            if (category is "Favorites" or "Recent")
            {
                var ordering = category == "Favorites" ? _settings.Favorites : _settings.RecentEmojis;
                var lookup = _allEmojiItems.GroupBy(item => item.Emoji).ToDictionary(group => group.Key, group => group.First());
                filtered = ordering.Where(lookup.ContainsKey).Select(emoji => lookup[emoji]).ToArray();
            }
            else if (!string.IsNullOrEmpty(category) && category != "All")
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

        private void FocusSearch_Executed(object sender, System.Windows.Input.ExecutedRoutedEventArgs e)
        {
            TxtSearch.Focus();
            TxtSearch.SelectAll();
            e.Handled = true;
        }

        private void BtnClearSearch_Click(object sender, RoutedEventArgs e)
        {
            TxtSearch.Clear();
            TxtSearch.Focus();
        }

        private void BtnResetGallery_Click(object sender, RoutedEventArgs e)
        {
            CategoryTabs.SelectedItem = "All";
            TxtSearch.Clear();
            TxtSearch.Focus();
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
                _previewTimer.Stop();
                BackgroundSelector.IsEnabled = false;
                ImageEditor.IsEnabled = false;
                ImageEditor.IsExpanded = false;
                TxtSelectedImage.Text = "Drop an image here";
                IconPreview.Source = preview;
                TxtPreview.Text = "Selected emoji";
                TxtIconName.Text = item.Keyword;
                _settings.SelectedEmoji = item.Emoji;
                _settings.AddRecentEmoji(item.Emoji);
                UpdateFavoriteButton();
                SaveSettings();
            }
        }

        private void BtnFavorite_Click(object? sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_selectedEmoji))
                return;
            if (!_settings.RemoveFavorite(_selectedEmoji))
                _settings.AddFavorite(_selectedEmoji);
            UpdateFavoriteButton();
            SaveSettings();
            if (_selectedCategory == "Favorites")
                LoadEmojis(TxtSearch.Text.Trim(), _selectedCategory);
        }

        private void UpdateFavoriteButton()
        {
            BtnFavorite.IsEnabled = !string.IsNullOrEmpty(_selectedEmoji);
            BtnFavorite.Content = _settings.Favorites.Contains(_selectedEmoji) ? "Remove favorite" : "Add favorite";
        }

        private void PortableIconsChanged(object sender, RoutedEventArgs e)
        {
            if (_initializing || PortableIcons == null)
                return;
            _settings.PortableMode = PortableIcons.IsChecked == true;
            SaveSettings();
        }

        private void SaveSettings()
        {
            if (_initializing || !_settingsAvailable)
                return;
            try { _settingsService.Save(_settings); }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Could not save preferences: {ex.Message}",
                    "Emoji Folder Icon", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnSelectFolder_Click(object? sender, RoutedEventArgs e)
        {
            if (_folderDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                _selectedFolders.Clear();
                _selectedFolders.Add(_folderDialog.SelectedPath);
                UpdateFolderSummary();
            }
        }

        private void BtnAddFolder_Click(object? sender, RoutedEventArgs e)
        {
            if (_folderDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK &&
                !_selectedFolders.Contains(_folderDialog.SelectedPath, StringComparer.OrdinalIgnoreCase))
            {
                _selectedFolders.Add(_folderDialog.SelectedPath);
                UpdateFolderSummary();
            }
        }

        private void BtnManageFolders_Click(object? sender, RoutedEventArgs e)
        {
            var dialog = new Window
            {
                Title = "Selected folders", Owner = this, Width = 600, Height = 350,
                MinWidth = 350, MinHeight = 200, WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Background = (System.Windows.Media.Brush)FindResource("SurfaceBrush")
            };
            var layout = new DockPanel { Margin = new Thickness(12) };
            var actions = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, HorizontalAlignment = System.Windows.HorizontalAlignment.Right };
            var remove = new System.Windows.Controls.Button { Content = "Remove selected", Margin = new Thickness(0, 0, 8, 0), Padding = new Thickness(12, 6, 12, 6) };
            var clear = new System.Windows.Controls.Button { Content = "Clear all", Margin = new Thickness(0, 0, 8, 0), Padding = new Thickness(12, 6, 12, 6) };
            var close = new System.Windows.Controls.Button { Content = "Done", Padding = new Thickness(12, 6, 12, 6) };
            var folders = new System.Windows.Controls.ListBox { ItemsSource = _selectedFolders, Margin = new Thickness(0, 0, 0, 10) };
            remove.Click += (_, _) =>
            {
                if (folders.SelectedItem is string folder)
                {
                    _selectedFolders.Remove(folder);
                    folders.Items.Refresh();
                    UpdateFolderSummary();
                }
            };
            clear.Click += (_, _) => { _selectedFolders.Clear(); folders.Items.Refresh(); UpdateFolderSummary(); };
            close.Click += (_, _) => dialog.Close();
            actions.Children.Add(remove);
            actions.Children.Add(clear);
            actions.Children.Add(close);
            DockPanel.SetDock(actions, Dock.Bottom);
            layout.Children.Add(actions);
            layout.Children.Add(folders);
            dialog.Content = layout;
            dialog.ShowDialog();
        }

        private void UpdateFolderSummary()
        {
            TxtSelectedFolder.Text = _selectedFolders.Count switch
            {
                0 => "No folder selected",
                1 => FolderName(_selectedFolders[0]),
                _ => $"{_selectedFolders.Count} folders selected"
            };
            TxtSelectedFolder.ToolTip = string.Join(Environment.NewLine, _selectedFolders);
            TxtActionHint.Text = _selectedFolders.Count switch
            {
                0 => "Choose a folder to continue",
                1 => "Ready to apply to 1 folder",
                _ => $"Ready to apply to {_selectedFolders.Count} folders"
            };

            static string FolderName(string path)
            {
                string name = Path.GetFileName(Path.TrimEndingDirectorySeparator(path));
                return string.IsNullOrEmpty(name) ? path : name;
            }
        }

        private void ImageEditorLayoutChanged(object sender, RoutedEventArgs e)
        {
            if (WorkArea != null && ImageEditor != null)
                WorkArea.MinHeight = ImageEditor.IsExpanded ? 970 : 680;
        }

        private void PreviewBackgroundChanged(object sender, SelectionChangedEventArgs e)
        {
            if (PreviewBackground == null || PreviewBackgroundSelector == null)
                return;
            PreviewBackground.Background = PreviewBackgroundSelector.SelectedIndex switch
            {
                1 => System.Windows.Media.Brushes.White,
                2 => System.Windows.Media.Brushes.Black,
                _ => (System.Windows.Media.Brush)FindResource("TransparencyBrush")
            };
            if (!_initializing)
            {
                _settings.BackgroundPreview = PreviewBackgroundSelector.SelectedIndex switch { 1 => "White", 2 => "Black", _ => "Keep" };
                SaveSettings();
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
                    SelectImage(openFileDialog.FileName);
                }

                catch (Exception ex)
                {
                    System.Windows.Forms.MessageBox.Show($"Could not load the image: {ex.Message}");
                }
            }
        }

        private void SelectImage(string path, bool autoDetect = true)
        {
            int previousBackground = BackgroundSelector.SelectedIndex;
            if (autoDetect)
            {
                _updatingBackground = true;
                try { BackgroundSelector.SelectedIndex = (int)CustomImageBackground.Auto; }
                finally { _updatingBackground = false; }
            }
            System.Windows.Media.Imaging.BitmapSource preview;
            try { preview = RenderEditedPreview(path); }
            catch
            {
                _updatingBackground = true;
                try { BackgroundSelector.SelectedIndex = previousBackground; }
                finally { _updatingBackground = false; }
                throw;
            }
            _selectedImage = path;
            _selectedEmoji = "";
            EmojiGrid.SelectedItem = null;
            BackgroundSelector.IsEnabled = true;
            ImageEditor.IsEnabled = true;
            _lastPreviewBackground = (CustomImageBackground)BackgroundSelector.SelectedIndex;
            TxtSelectedImage.Text = Path.GetFileName(path);
            IconPreview.Source = preview;
            TxtPreview.Text = "Custom image";
            TxtIconName.Text = autoDetect ? Path.GetFileName(path) : "Saved image preset";
            UpdateFavoriteButton();
        }

        private void BackgroundSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_updatingBackground || string.IsNullOrEmpty(_selectedImage))
                return;

            var background = (CustomImageBackground)BackgroundSelector.SelectedIndex;
            try
            {
                IconPreview.Source = RenderEditedPreview(_selectedImage);
                _lastPreviewBackground = background;
            }
            catch (Exception ex)
            {
                _updatingBackground = true;
                try { BackgroundSelector.SelectedIndex = (int)_lastPreviewBackground; }
                finally { _updatingBackground = false; }
                IconPreview.Source = null;
                TxtPreview.Text = "Preview unavailable";
                System.Windows.Forms.MessageBox.Show($"Could not update the image preview: {ex.Message}");
            }
        }

        private CustomImageEditOptions GetImageOptions(string path)
        {
            using var stream = File.OpenRead(path);
            using var codec = SkiaSharp.SKCodec.Create(stream)
                ?? throw new InvalidOperationException("Failed to decode the image.");
            double width = codec.Info.Width, height = codec.Info.Height;
            double zoom = ZoomSlider.Value;
            double cropWidth, cropHeight;
            if (CropSelector.SelectedIndex == 1)
            {
                double side = Math.Min(width, height) / zoom;
                cropWidth = side / width;
                cropHeight = side / height;
            }
            else
            {
                double side = Math.Max(width, height) / zoom;
                cropWidth = Math.Min(1, side / width);
                cropHeight = Math.Min(1, side / height);
            }

            static float Position(float size, double position)
            {
                float start = (float)((1d - size) * position);
                return (double)start + size > 1 ? MathF.BitDecrement(start) : start;
            }
            float w = (float)cropWidth, h = (float)cropHeight;
            return new CustomImageEditOptions((CustomImageBackground)BackgroundSelector.SelectedIndex,
                (int)ToleranceSlider.Value, Position(w, CropXSlider.Value), Position(h, CropYSlider.Value), w, h,
                compositeKeepOnWhite: true);
        }

        private System.Windows.Media.Imaging.BitmapSource RenderEditedPreview(string path)
            => _converter.RenderCustomImagePreview(path, GetImageOptions(path));

        private void ImageOptionsChanged(object sender, RoutedEventArgs e)
        {
            if (_initializing || string.IsNullOrEmpty(_selectedImage))
                return;
            _previewTimer.Stop();
            _previewTimer.Start();
        }

        private void RefreshEditedPreview()
        {
            if (string.IsNullOrEmpty(_selectedImage))
                return;
            try
            {
                IconPreview.Source = RenderEditedPreview(_selectedImage);
                TxtPreview.Text = "Custom image";
            }
            catch (Exception ex)
            {
                IconPreview.Source = null;
                TxtPreview.Text = "Preview unavailable";
                System.Windows.MessageBox.Show($"Could not update the image preview: {ex.Message}",
                    "Emoji Folder Icon", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnApply_Click(object? sender, RoutedEventArgs e)
        {
            if (_selectedFolders.Count == 0)
            {
                System.Windows.Forms.MessageBox.Show("Please select a folder first.");
                return;
            }

            if (string.IsNullOrEmpty(_selectedEmoji) && string.IsNullOrEmpty(_selectedImage))
            {
                System.Windows.Forms.MessageBox.Show("Please select an emoji or image.");
                return;
            }

            var (applied, failures) = ApplySelectedFolders();
            ShowBatchResult("Applied icons", applied, failures);
        }

        private (int applied, List<string> failures) ApplySelectedFolders()
        {
            var failures = new List<string>();
            int applied = 0;
            foreach (string folder in _selectedFolders)
            {
                try
                {
                    string iconPath = PortableIcons.IsChecked == true
                        ? Path.Combine(folder, $"EmojiFolderIcon_{Guid.NewGuid():N}.ico")
                        : IconStorage.CreateIconPath();
                    if (!string.IsNullOrEmpty(_selectedImage))
                        _converter.ConvertImageToIcon(_selectedImage, iconPath, GetImageOptions(_selectedImage));
                    else
                        _converter.ConvertToIcon(_selectedEmoji, iconPath);

                    _shellManager.SetFolderIcon(folder, iconPath, PortableIcons.IsChecked == true);
                    applied++;
                }
                catch (Exception ex)
                {
                    failures.Add($"{folder}: {ex.Message}");
                }
            }
            return (applied, failures);
        }

        private void BtnRemove_Click(object? sender, RoutedEventArgs e)
            => RunFolderRestore(false);

        private void BtnUndo_Click(object? sender, RoutedEventArgs e)
            => RunFolderRestore(true);

        private void RunFolderRestore(bool undo)
        {
            if (_selectedFolders.Count == 0)
            {
                System.Windows.Forms.MessageBox.Show("Please select a folder first.");
                return;
            }

            var failures = new List<string>();
            int restored = 0;
            var skipped = new List<string>();
            foreach (string folder in _selectedFolders)
            {
                try
                {
                    if (undo ? _shellManager.UndoFolderIcon(folder) : _shellManager.RemoveFolderIcon(folder))
                        restored++;
                    else
                        skipped.Add(folder);
                }
                catch (Exception ex) { failures.Add($"{folder}: {ex.Message}"); }
            }
            ShowBatchResult(undo ? "Undid last change" : "Restored original icons", restored, failures, skipped);
        }

        private void BtnRefresh_Click(object? sender, RoutedEventArgs e)
        {
            if (_selectedFolders.Count == 0)
            {
                System.Windows.Forms.MessageBox.Show("Please select a folder first.");
                return;
            }

            var failures = new List<string>();
            int refreshed = 0;
            foreach (string folder in _selectedFolders)
            {
                try
                {
                    _shellManager.RefreshCache(folder);
                    refreshed++;
                }
                catch (Exception ex) { failures.Add($"{folder}: {ex.Message}"); }
            }
            ShowBatchResult("Refreshed folders", refreshed, failures);
        }

        private static void ShowBatchResult(string action, int succeeded, List<string> failures, List<string>? skipped = null)
        {
            string message = $"{action}: {succeeded}.";
            if (skipped?.Count > 0)
                message += $"{Environment.NewLine}{Environment.NewLine}No saved state:{Environment.NewLine}{string.Join(Environment.NewLine, skipped)}";
            if (failures.Count > 0)
                message += $"{Environment.NewLine}{Environment.NewLine}Failed:{Environment.NewLine}{string.Join(Environment.NewLine, failures)}";
            System.Windows.Forms.MessageBox.Show(message, "Emoji Folder Icon",
                System.Windows.Forms.MessageBoxButtons.OK,
                failures.Count == 0 ? System.Windows.Forms.MessageBoxIcon.Information : System.Windows.Forms.MessageBoxIcon.Warning);
        }
    }

    public class EmojiItem
    {
        public string Emoji { get; set; } = "";
        public string Keyword { get; set; } = "";
        public string Category { get; set; } = "";
    }
}