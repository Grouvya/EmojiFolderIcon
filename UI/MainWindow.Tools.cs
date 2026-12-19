using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using EmojiFolderIcon.Core;
using Microsoft.Win32;
using Forms = System.Windows.Forms;
using IconPreset = EmojiFolderIcon.Core.UserSettings.IconPreset;
using Panel = System.Windows.Controls.Panel;
using Orientation = System.Windows.Controls.Orientation;

namespace EmojiFolderIcon.UI;

public partial class MainWindow
{
    private const string TransferMarker = "EmojiFolderIconTransfer";
    internal void SelectStartupFolder(string path)
    {
        if (!Directory.Exists(path))
        {
            System.Windows.MessageBox.Show("The selected folder does not exist.", "Emoji Folder Icon");
            return;
        }
        AddFolder(path);
    }

    private void AddFolder(string path)
    {
        path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        if (!_selectedFolders.Contains(path, StringComparer.OrdinalIgnoreCase))
            _selectedFolders.Add(path);
        UpdateFolderSummary();
    }

    private void Window_DragOver(object sender, System.Windows.DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop)
            ? System.Windows.DragDropEffects.Copy : System.Windows.DragDropEffects.None;
        e.Handled = true;
    }

    private void Window_Drop(object sender, System.Windows.DragEventArgs e)
    {
        if (e.Data.GetData(System.Windows.DataFormats.FileDrop) is not string[] paths) return;
        HandleDroppedPaths(paths);
        e.Handled = true;
    }

    private void HandleDroppedPaths(string[] paths)
    {
        var images = new List<string>();
        var invalid = new List<string>();
        foreach (string path in paths)
        {
            if (Directory.Exists(path)) AddFolder(path);
            else if (File.Exists(path) && new[] { ".png", ".jpg", ".jpeg", ".bmp", ".ico" }
                         .Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
                images.Add(path);
            else invalid.Add(path);
        }
        if (images.Count == 1)
        {
            try { SelectImage(images[0]); }
            catch (Exception ex) { System.Windows.MessageBox.Show($"Could not load the image: {ex.Message}"); }
        }
        else if (images.Count > 1)
            System.Windows.MessageBox.Show("Drop only one image at a time. Folders were added.");
        if (invalid.Count > 0)
            System.Windows.MessageBox.Show("Unsupported or missing items:\n" + string.Join("\n", invalid));
    }

    private void BtnTools_Click(object sender, RoutedEventArgs e)
    {
        var dialog = CreateDialog("Tools", 600, 680);
        var list = new StackPanel { Margin = new Thickness(20) };
        list.Children.Add(new TextBlock { Text = "Your creative toolkit", FontSize = 21, FontWeight = FontWeights.SemiBold, Foreground = (System.Windows.Media.Brush)FindResource("TextBrush") });
        list.Children.Add(new TextBlock { Text = "Save your favorites, preview your work, and manage your app.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 18), Foreground = (System.Windows.Media.Brush)FindResource("SecondaryTextBrush") });
        var presets = AddToolGroup(list, "Presets & packs", "Keep your favorite looks and share them.");
        AddAction(presets, "Save current preset", () => SavePreset());
        AddAction(presets, "Manage presets", () => ManagePresets());
        AddAction(presets, "Export pack", () => ExportData(true));
        AddAction(presets, "Import pack", () => ImportData(true));
        var appearance = AddToolGroup(list, "Appearance", "See how your icon looks in Explorer.");
        AddAction(appearance, "Preview Explorer sizes", () => PreviewSizes());
        AddAction(appearance, "Change desktop icons", () => ChangeDesktopIcons());
        var settings = AddToolGroup(list, "Settings & maintenance", "Manage integration, files, and preferences.");
        AddAction(settings, "Review icon files", () => ReviewIconFiles());
        AddAction(settings, "Enable Explorer menu", () => SetExplorerIntegration(true));
        AddAction(settings, "Disable Explorer menu", () => SetExplorerIntegration(false));
        AddAction(settings, "Export settings", () => ExportData(false));
        AddAction(settings, "Import settings", () => ImportData(false));
        dialog.Content = new ScrollViewer { Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        dialog.ShowDialog();
    }

    private void ChangeDesktopIcons()
    {
        var dialog = CreateDialog("Windows desktop icons", 540, 360);
        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(new TextBlock
        {
            Text = "Choose a desktop icon, then apply the emoji or image selected in the main window. Changes affect only your Windows account. Some Windows icons cannot be customized here.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 14)
        });
        var targets = new System.Windows.Controls.ComboBox
        {
            ItemsSource = DesktopIconManager.Targets.Select(target => target.Name).ToArray(), SelectedIndex = 0,
            Margin = new Thickness(0, 0, 0, 14), MinHeight = 32,
            Style = (Style)FindResource(typeof(System.Windows.Controls.ComboBox))
        };
        targets.Resources[typeof(System.Windows.Controls.ComboBoxItem)] = FindResource(typeof(System.Windows.Controls.ComboBoxItem));
        System.Windows.Automation.AutomationProperties.SetName(targets, "Desktop icon");
        panel.Children.Add(targets);
        var actions = new WrapPanel();
        var manager = new DesktopIconManager();
        AddAction(actions, "Apply selected icon", () =>
        {
            if (targets.SelectedIndex < 0)
                throw new InvalidOperationException("Select a desktop icon first.");
            var target = DesktopIconManager.Targets[targets.SelectedIndex];
            if (string.IsNullOrEmpty(_selectedEmoji) && string.IsNullOrEmpty(_selectedImage))
                throw new InvalidOperationException("Select an emoji or image in the main window first.");
            string path = Path.Combine(Path.GetDirectoryName(IconStorage.CreateIconPath())!, $"DesktopIcon_{Guid.NewGuid():N}.ico");
            if (!string.IsNullOrEmpty(_selectedImage))
                _converter.ConvertImageToIcon(_selectedImage, path, GetImageOptions(_selectedImage));
            else
                _converter.ConvertToIcon(_selectedEmoji, path);
            File.SetAttributes(path, File.GetAttributes(path) | FileAttributes.Hidden);
            manager.Apply(target, path);
            System.Windows.MessageBox.Show("Desktop icon updated. Explorer may take a moment to refresh.",
                "Emoji Folder Icon", MessageBoxButton.OK, MessageBoxImage.Information);
        });
        AddAction(actions, "Restore original", () =>
        {
            if (targets.SelectedIndex < 0)
                throw new InvalidOperationException("Select a desktop icon first.");
            var target = DesktopIconManager.Targets[targets.SelectedIndex];
            string message = manager.Restore(target) ? "Original desktop icon restored." : "This app has no saved original for that icon.";
            System.Windows.MessageBox.Show(message, "Emoji Folder Icon", MessageBoxButton.OK, MessageBoxImage.Information);
        });
        panel.Children.Add(actions);
        panel.Children.Add(new TextBlock
        {
            Text = "Restore returns to the icon that was in place before this app first changed it. If another program changes it, restore stops rather than overwrite that change.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0),
            Foreground = (System.Windows.Media.Brush)FindResource("SecondaryTextBrush")
        });
        dialog.Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        dialog.ShowDialog();
    }

    private WrapPanel AddToolGroup(Panel container, string title, string description)
    {
        var card = new Border
        {
            Style = (Style)FindResource("CardStyle"),
            Padding = new Thickness(16),
            Margin = new Thickness(0, 0, 0, 12)
        };
        var content = new StackPanel();
        content.Children.Add(new TextBlock { Text = title, FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = (System.Windows.Media.Brush)FindResource("TextBrush") });
        content.Children.Add(new TextBlock { Text = description, TextWrapping = TextWrapping.Wrap, FontSize = 11, Margin = new Thickness(0, 4, 0, 12), Foreground = (System.Windows.Media.Brush)FindResource("SecondaryTextBrush") });
        var actions = new WrapPanel();
        content.Children.Add(actions);
        card.Child = content;
        container.Children.Add(card);
        return actions;
    }

    private Window CreateDialog(string title, double width, double height)
    {
        var dialog = new Window
        {
            Title = title, Owner = this, Width = width, Height = height, MinWidth = 350,
            MinHeight = 250, WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = (System.Windows.Media.Brush)FindResource("AppBackground"),
            Foreground = (System.Windows.Media.Brush)FindResource("TextBrush"),
            FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
        };
        foreach (string key in new[] { "AppBackground", "SurfaceBrush", "TextBrush", "SecondaryTextBrush", "OutlineBrush", "AccentBrush", "AccentTextBrush" })
            dialog.Resources[key] = FindResource(key);
        return dialog;
    }

    private void AddAction(Panel panel, string label, Action action)
    {
        var button = new System.Windows.Controls.Button
        {
            Content = label, Padding = new Thickness(12, 7, 12, 7), Margin = new Thickness(0, 0, 7, 7),
            Style = (Style)FindResource("ActionButtonStyle")
        };
        button.Click += (_, _) =>
        {
            try { action(); }
            catch (Exception ex) { System.Windows.MessageBox.Show(ex.Message, "Emoji Folder Icon", MessageBoxButton.OK, MessageBoxImage.Error); }
        };
        panel.Children.Add(button);
    }

    private string? AskName()
    {
        var dialog = CreateDialog("Preset name", 400, 180);
        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(new TextBlock { Text = "Enter a unique preset name:", Margin = new Thickness(0, 0, 0, 8) });
        var text = new System.Windows.Controls.TextBox { MaxLength = 100 };
        panel.Children.Add(text);
        var save = new System.Windows.Controls.Button { Content = "Save", Margin = new Thickness(0, 12, 0, 0), IsDefault = true, Padding = new Thickness(10, 5, 10, 5) };
        save.Click += (_, _) => { dialog.DialogResult = true; };
        panel.Children.Add(save);
        dialog.Content = panel;
        return dialog.ShowDialog() == true ? text.Text.Trim() : null;
    }

    private void SavePreset()
    {
        if (!_settingsAvailable) throw new InvalidOperationException("Preferences are unavailable; presets cannot be saved.");
        string? name = AskName();
        if (name == null) return;
        if (string.IsNullOrWhiteSpace(name)) throw new InvalidOperationException("A preset name is required.");
        if (_settings.Presets.Any(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("A preset with that name already exists.");
        byte[]? image = null;
        if (!string.IsNullOrEmpty(_selectedImage))
        {
            if (new FileInfo(_selectedImage).Length > 10 * 1024 * 1024)
                throw new InvalidOperationException("Preset images must be 10 MB or smaller.");
            image = File.ReadAllBytes(_selectedImage);
        }
        if (image == null && string.IsNullOrEmpty(_selectedEmoji))
            throw new InvalidOperationException("Choose an emoji or image first.");
        var preset = new IconPreset
        {
            Name = name, Emoji = image == null ? _selectedEmoji : null, Image = image,
            Background = BackgroundSelector.SelectedIndex, Crop = CropSelector.SelectedIndex,
            Zoom = ZoomSlider.Value, CropX = CropXSlider.Value, CropY = CropYSlider.Value,
            Tolerance = (int)ToleranceSlider.Value
        };
        _settings.Presets.Add(preset);
        try { _settingsService.Save(_settings); }
        catch { _settings.Presets.Remove(preset); throw; }
    }

    private void ManagePresets()
    {
        var dialog = CreateDialog("Icon presets", 500, 400);
        var panel = new DockPanel { Margin = new Thickness(14) };
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        DockPanel.SetDock(actions, Dock.Bottom);
        var list = new System.Windows.Controls.ListBox { ItemsSource = _settings.Presets, DisplayMemberPath = "Name" };
        AddAction(actions, "Apply preset", () =>
        {
            if (list.SelectedItem is not IconPreset preset) throw new InvalidOperationException("Select a preset first.");
            ApplyPreset(preset);
            dialog.Close();
        });
        AddAction(actions, "Remove preset", () =>
        {
            if (list.SelectedItem is not IconPreset preset) throw new InvalidOperationException("Select a preset first.");
            if (System.Windows.MessageBox.Show($"Remove preset '{preset.Name}'?", "Emoji Folder Icon", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            int index = _settings.Presets.IndexOf(preset);
            _settings.Presets.RemoveAt(index);
            try { _settingsService.Save(_settings); }
            catch { _settings.Presets.Insert(index, preset); throw; }
            list.Items.Refresh();
        });
        panel.Children.Add(actions);
        panel.Children.Add(list);
        dialog.Content = panel;
        dialog.ShowDialog();
    }

    private void ApplyPreset(IconPreset preset)
    {
        if (preset.Image != null)
        {
            string directory = Path.Combine(Path.GetDirectoryName(_settingsService.FilePath)!, "preset-images");
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(preset.Image)) + ".image");
            if (!File.Exists(path)) File.WriteAllBytes(path, preset.Image);
            if (!File.ReadAllBytes(path).AsSpan().SequenceEqual(preset.Image))
                throw new IOException("The cached preset image does not match the saved preset.");
            _previewTimer.Stop();
            _updatingBackground = true;
            try { BackgroundSelector.SelectedIndex = preset.Background; }
            finally { _updatingBackground = false; }
            CropSelector.SelectedIndex = preset.Crop;
            ZoomSlider.Value = preset.Zoom;
            CropXSlider.Value = preset.CropX;
            CropYSlider.Value = preset.CropY;
            ToleranceSlider.Value = preset.Tolerance;
            _previewTimer.Stop();
            SelectImage(path, autoDetect: false);
        }
        else
        {
            var item = _allEmojiItems.FirstOrDefault(x => x.Emoji == preset.Emoji)
                ?? throw new InvalidOperationException("The preset emoji is not available in this version.");
            _selectedImage = "";
            CategoryTabs.SelectedItem = "All";
            TxtSearch.Text = "";
            EmojiGrid.SelectedItem = item;
        }
    }

    private void ExportData(bool presetsOnly)
    {
        using var dialog = new Forms.SaveFileDialog { Filter = "JSON files (*.json)|*.json", FileName = presetsOnly ? "emoji-icon-pack.json" : "emoji-folder-settings.json" };
        if (dialog.ShowDialog() != Forms.DialogResult.OK) return;
        if (string.Equals(Path.GetFullPath(dialog.FileName), _settingsService.FilePath, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Choose a different file from the active settings.");
        WriteTransfer(dialog.FileName, presetsOnly);
    }

    private void WriteTransfer(string path, bool presetsOnly)
    {
        var export = presetsOnly ? new UserSettings { Presets = _settings.Presets.ToList() }
            : JsonSerializer.Deserialize<UserSettings>(JsonSerializer.Serialize(_settings))!;
        export.AdditionalProperties ??= new();
        export.AdditionalProperties[TransferMarker] = JsonSerializer.SerializeToElement(presetsOnly ? "preset-pack-v1" : "settings-v1");
        new SettingsService(path).Save(export);
    }

    private static UserSettings ReadTransfer(string path, bool presetsOnly)
    {
        var imported = new SettingsService(path).Load();
        if (imported.AdditionalProperties == null ||
            !imported.AdditionalProperties.TryGetValue(TransferMarker, out var marker) ||
            marker.ValueKind != JsonValueKind.String ||
            marker.GetString() != (presetsOnly ? "preset-pack-v1" : "settings-v1"))
            throw new InvalidDataException(presetsOnly ? "This is not an Emoji Folder Icon preset pack." : "This is not an Emoji Folder Icon settings export.");
        imported.AdditionalProperties.Remove(TransferMarker);
        return imported;
    }

    private void ImportData(bool presetsOnly)
    {
        if (!_settingsAvailable) throw new InvalidOperationException("Preferences are unavailable; import is disabled.");
        using var dialog = new Forms.OpenFileDialog { Filter = "JSON files (*.json)|*.json", CheckFileExists = true };
        if (dialog.ShowDialog() != Forms.DialogResult.OK) return;
        var imported = ReadTransfer(dialog.FileName, presetsOnly);
        if (presetsOnly)
        {
            if (imported.Presets.Any(p => _settings.Presets.Any(existing => string.Equals(existing.Name, p.Name, StringComparison.OrdinalIgnoreCase))))
                throw new InvalidOperationException("A preset in this pack already exists. Remove the existing preset before importing.");
            var combined = _settings.Presets.Concat(imported.Presets).ToList();
            var previous = _settings.Presets;
            _settings.Presets = combined;
            try { _settingsService.Save(_settings); }
            catch { _settings.Presets = previous; throw; }
        }
        else
        {
            if (System.Windows.MessageBox.Show("Replace current settings and presets with the imported file?", "Import settings", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            _settingsService.Save(imported);
            _settings = imported;
            _initializing = true;
            try
            {
                ThemeSelector.SelectedItem = ThemeManager.Instance.GetThemeNames().Contains(_settings.Theme) ? _settings.Theme : "Light";
                PortableIcons.IsChecked = _settings.PortableMode;
                PreviewBackgroundSelector.SelectedIndex = _settings.BackgroundPreview switch { "White" => 1, "Black" => 2, _ => 0 };
                if (_settings.SelectedEmoji != null && _allEmojiItems.Any(x => x.Emoji == _settings.SelectedEmoji))
                    ApplyPreset(new IconPreset { Name = "Imported", Emoji = _settings.SelectedEmoji });
                UpdateFavoriteButton();
                LoadEmojis(TxtSearch.Text.Trim(), _selectedCategory);
            }
            finally { _initializing = false; }
        }
    }

    private void PreviewSizes()
    {
        string path = Path.Combine(Path.GetTempPath(), "EmojiFolderIcon-preview-" + Guid.NewGuid().ToString("N") + ".ico");
        try
        {
            if (!string.IsNullOrEmpty(_selectedImage)) _converter.ConvertImageToIcon(_selectedImage, path, GetImageOptions(_selectedImage));
            else if (!string.IsNullOrEmpty(_selectedEmoji)) _converter.ConvertToIcon(_selectedEmoji, path);
            else throw new InvalidOperationException("Choose an emoji or image first.");
            var bytes = File.ReadAllBytes(path);
            using var stream = new MemoryStream(bytes);
            var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            var dialog = CreateDialog("Explorer icon sizes", 650, 400);
            var panel = new WrapPanel { Margin = new Thickness(15) };
            foreach (var frame in decoder.Frames.OrderBy(f => f.PixelWidth))
            {
                var cell = new StackPanel { Margin = new Thickness(10) };
                cell.Children.Add(new TextBlock { Text = $"{frame.PixelWidth} x {frame.PixelHeight}", HorizontalAlignment = System.Windows.HorizontalAlignment.Center });
                cell.Children.Add(new System.Windows.Controls.Image { Source = frame, Width = frame.PixelWidth, Height = frame.PixelHeight, Stretch = Stretch.None });
                panel.Children.Add(cell);
            }
            dialog.Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            dialog.ShowDialog();
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }

    private List<string> FindReviewCandidates()
    {
        if (_selectedFolders.Count == 0)
            throw new InvalidOperationException("Select the folders whose icon references you want to check first.");
        var sources = new List<byte[]>();
        foreach (string folder in _selectedFolders)
        {
            if (!Directory.Exists(folder)) throw new DirectoryNotFoundException(folder);
            string ini = Path.Combine(folder, "desktop.ini");
            if (File.Exists(ini)) sources.Add(File.ReadAllBytes(ini));
            string record = Path.Combine(folder, ".EmojiFolderIcon.restore.json");
            if (File.Exists(record))
            {
                using var json = JsonDocument.Parse(File.ReadAllBytes(record));
                CollectEncodedBytes(json.RootElement, sources);
            }
        }
        string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var directories = _selectedFolders.ToList();
        if (!string.IsNullOrEmpty(documents))
        {
            string central = Path.Combine(documents, "EmojiFolderIcon");
            if (Directory.Exists(central)) directories.Add(central);
        }
        return directories.Distinct(StringComparer.OrdinalIgnoreCase)
            .SelectMany(folder => Directory.EnumerateFiles(folder, "EmojiFolderIcon_*.ico", SearchOption.TopDirectoryOnly))
            .Where(file => Guid.TryParseExact(Path.GetFileNameWithoutExtension(file).Substring("EmojiFolderIcon_".Length), "N", out _))
            .Where(file => !sources.Any(data => ContainsName(data, Path.GetFileName(file))))
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(file => file, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static void CollectEncodedBytes(JsonElement element, List<byte[]> result)
    {
        if (element.ValueKind == JsonValueKind.Object)
            foreach (var item in element.EnumerateObject()) CollectEncodedBytes(item.Value, result);
        else if (element.ValueKind == JsonValueKind.Array)
            foreach (var item in element.EnumerateArray()) CollectEncodedBytes(item, result);
        else if (element.ValueKind == JsonValueKind.String && element.TryGetBytesFromBase64(out byte[]? bytes) && bytes != null)
            result.Add(bytes);
    }

    private static bool ContainsName(byte[] data, string name) =>
        Encoding.UTF8.GetString(data).Contains(name, StringComparison.OrdinalIgnoreCase) ||
        Encoding.Unicode.GetString(data).Contains(name, StringComparison.OrdinalIgnoreCase) ||
        Encoding.BigEndianUnicode.GetString(data).Contains(name, StringComparison.OrdinalIgnoreCase);

    private void ReviewIconFiles()
    {
        var dialog = CreateDialog("Review potentially unused icons", 760, 500);
        var panel = new DockPanel { Margin = new Thickness(14) };
        var warning = new TextBlock
        {
            Text = "Only selected folders and their restore records were checked. Other folders or apps may still use these files. Verify each file before deletion; this cannot be undone.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10)
        };
        DockPanel.SetDock(warning, Dock.Top);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        DockPanel.SetDock(actions, Dock.Bottom);
        var list = new System.Windows.Controls.ListBox { ItemsSource = FindReviewCandidates() };
        AddAction(actions, "Delete selected file", () =>
        {
            if (list.SelectedItem is not string path) throw new InvalidOperationException("Select a file first.");
            if (System.Windows.MessageBox.Show($"Permanently delete this file?\n\n{path}\n\nOther folders or apps may still use it.",
                    "Confirm deletion", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            if (!FindReviewCandidates().Contains(path, StringComparer.OrdinalIgnoreCase))
                throw new IOException("The file is no longer a review candidate.");
            FileAttributes attributes = File.GetAttributes(path);
            try
            {
                if ((attributes & FileAttributes.ReadOnly) != 0)
                    File.SetAttributes(path, attributes & ~FileAttributes.ReadOnly);
                File.Delete(path);
            }
            catch
            {
                if (File.Exists(path)) File.SetAttributes(path, attributes);
                throw;
            }
            list.ItemsSource = FindReviewCandidates();
        });
        panel.Children.Add(warning);
        panel.Children.Add(actions);
        panel.Children.Add(list);
        dialog.Content = panel;
        dialog.ShowDialog();
    }

    private void SetExplorerIntegration(bool enable)
    {
        const string keyPath = @"Software\Classes\Directory\shell\EmojiFolderIcon";
        string? exe = Environment.ProcessPath;
        if (exe == null || !string.Equals(Path.GetFileName(exe), "EmojiFolderIcon.UI.exe", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Explorer integration requires the app executable, not dotnet.exe.");
        string command = $"\"{exe}\" --folder \"%1\"";
        using var existing = Registry.CurrentUser.OpenSubKey(keyPath);
        if (enable)
        {
            if (existing != null)
                throw new InvalidOperationException("The menu entry already exists. Disable it first to change the executable path.");
            using var key = Registry.CurrentUser.CreateSubKey(keyPath);
            key.SetValue("", "Customize with Emoji Folder Icon");
            key.SetValue("Icon", exe);
            using var subkey = key.CreateSubKey("command");
            subkey.SetValue("", command);
        }
        else
        {
            if (existing == null) { System.Windows.MessageBox.Show("The Explorer menu is not enabled."); return; }
            using var subkey = existing.OpenSubKey("command");
            if (subkey?.GetValue("") is not string registered ||
                !registered.EndsWith("\" --folder \"%1\"", StringComparison.OrdinalIgnoreCase) ||
                !registered.StartsWith("\"", StringComparison.Ordinal) ||
                registered.Length <= 1 + "\" --folder \"%1\"".Length ||
                !string.Equals(Path.GetFileName(registered.Substring(1, registered.Length - 1 - "\" --folder \"%1\"".Length)), "EmojiFolderIcon.UI.exe", StringComparison.OrdinalIgnoreCase) ||
                existing.GetSubKeyNames().Except(new[] { "command" }, StringComparer.OrdinalIgnoreCase).Any() ||
                existing.GetValueNames().Except(new[] { "", "Icon" }, StringComparer.OrdinalIgnoreCase).Any() ||
                !string.Equals(existing.GetValue("") as string, "Customize with Emoji Folder Icon", StringComparison.Ordinal) ||
                !string.Equals(existing.GetValue("Icon") as string,
                    registered.Substring(1, registered.Length - 1 - "\" --folder \"%1\"".Length), StringComparison.OrdinalIgnoreCase) ||
                subkey.GetSubKeyNames().Length != 0 || subkey.GetValueNames().Except(new[] { "" }).Any())
                throw new InvalidOperationException("The existing menu entry was modified and will not be removed.");
            Registry.CurrentUser.DeleteSubKeyTree(keyPath);
        }
        System.Windows.MessageBox.Show(enable ? "Explorer menu enabled for this Windows user." : "Explorer menu disabled.", "Emoji Folder Icon");
    }
}
