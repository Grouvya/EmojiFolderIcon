using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using EmojiFolderIcon.Core;
using EmojiFolderIcon.UI;
using SkiaSharp;

class Program
{
    [STAThread]
    static void Main()
    {
        foreach (var emoji in EmojiLibrary.All)
        {
            if (EmojiSearch.GetName(emoji) == emoji)
                throw new Exception($"Missing search name for {emoji}");
        }
        CheckSearch("🐰", "Animals & Nature", "flower", false);
        CheckSearch("🌷", "Animals & Nature", "flower", true);
        CheckSearch("🍕", "Food & Drink", "PIZZA", true);
        CheckSearch("🍋", "Food & Drink", "pizza", false);
        CheckSearch("☕", "Food & Drink", "coffee", true);
        CheckSearch("🚀", "Travel & Places", "rocket", true);
        CheckSearch("❤️", "Symbols", "red heart", true);
        CheckSearch("♈", "Symbols", "heart", false);
        CheckSearch("🐻‍❄️", "Animals & Nature", "polar bear", true);
        CheckSearch("🐱", "Animals & Nature", "animals cat", true);
        CheckSearch("🐰", "Animals & Nature", "animals cat", false);
        CheckSearch("🐻‍❄️", "Animals & Nature", "🐻‍❄", true);
        CheckSearch("1️⃣", "Symbols", "1⃣", true);
        CheckSearch("🐰", "Animals & Nature", "\uFE0F", false);
        CheckSearch("🐰", "Animals & Nature", "animals", true);
        CheckSearch("🐰", "Animals & Nature", "no-such-emoji-zzz", false);

        foreach (var emoji in new[] { "😀", "👀", "👁️", "🐻‍❄️", "❤️‍🔥", "1️⃣", "■" })
        {
            var pixels = RenderPixels(emoji);
            bool colorful = false;
            for (int y = 0; y < 90; y++)
            for (int x = 0; x < 90; x++)
            {
                int i = (y * 90 + x) * 4;
                if ((x == 0 || y == 0 || x == 89 || y == 89) && pixels[i + 3] != 0)
                    throw new Exception($"{emoji} touches the edge of its preview");
                if (pixels[i + 3] > 0 && (pixels[i] != pixels[i + 1] || pixels[i + 1] != pixels[i + 2]))
                    colorful = true;
            }
            if (!colorful)
                throw new Exception($"{emoji} is blank or monochrome");
        }

        static void CheckSearch(string emoji, string category, string query, bool expected)
        {
            if (EmojiSearch.Matches(emoji, category, query) != expected)
                throw new Exception($"Search mismatch for {emoji} and '{query}'");
        }

        if (RenderPixels("🐻").SequenceEqual(RenderPixels("🐻‍❄️")) ||
            RenderPixels("❤️").SequenceEqual(RenderPixels("❤️‍🔥")))
            throw new Exception("A combined emoji rendered identically to its base emoji");

        var converter = new EmojiConverter();
        foreach (var emoji in new[] { "🚀", "🐻‍❄️", "❤️‍🔥", "■" })
        {
            string path = Path.Combine(Path.GetTempPath(), $"EmojiFolderIcon-preview-{Guid.NewGuid():N}.png");
            try
            {
                var preview = converter.RenderBitmapSource(emoji, 128);
                byte[] colorCheck = new byte[128 * 128 * 4];
                preview.CopyPixels(colorCheck, 128 * 4, 0);
                if (!Enumerable.Range(0, 128 * 128).Any(i => colorCheck[i * 4 + 3] > 16 &&
                        (colorCheck[i * 4] != colorCheck[i * 4 + 1] || colorCheck[i * 4 + 1] != colorCheck[i * 4 + 2])))
                    throw new Exception($"{emoji} generated preview is blank or monochrome");
                converter.RenderPng(emoji, path, 128);
                var png = new BitmapImage();
                png.BeginInit();
                png.CacheOption = BitmapCacheOption.OnLoad;
                png.UriSource = new Uri(path);
                png.EndInit();
                var decoded = new FormatConvertedBitmap(png, PixelFormats.Pbgra32, null, 0);
                byte[] previewPixels = new byte[128 * 128 * 4];
                byte[] pngPixels = new byte[previewPixels.Length];
                preview.CopyPixels(previewPixels, 128 * 4, 0);
                decoded.CopyPixels(pngPixels, 128 * 4, 0);
                if (!previewPixels.Where((value, i) => Math.Abs(value - pngPixels[i]) > 2).Any())
                    continue;
                throw new Exception($"{emoji} preview does not match the generated image");
            }
            finally
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
        }

        CheckCustomImage(converter, CustomImageBackground.White);
        CheckCustomImage(converter, CustomImageBackground.Black);
        Console.WriteLine("Emoji and custom-image rendering checks passed.");
    }

    static byte[] RenderPixels(string emoji)
    {
        var bitmap = new FormatConvertedBitmap(
            EmojiRenderer.RenderEmojiToImage(emoji), PixelFormats.Bgra32, null, 0);
        var pixels = new byte[90 * 90 * 4];
        bitmap.CopyPixels(pixels, 90 * 4, 0);
        return pixels;
    }

    static void CheckCustomImage(EmojiConverter converter, CustomImageBackground mode)
    {
        string image = Path.Combine(Path.GetTempPath(), $"EmojiFolderIcon-image-{Guid.NewGuid():N}.png");
        string icon = Path.Combine(Path.GetTempPath(), $"EmojiFolderIcon-image-{Guid.NewGuid():N}.ico");
        try
        {
            SKColor background = mode == CustomImageBackground.White ? SKColors.White : SKColors.Black;
            using (var bitmap = new SKBitmap(16, 16))
            {
                bitmap.Erase(background);
                for (int y = 4; y < 12; y++)
                for (int x = 4; x < 12; x++)
                    bitmap.SetPixel(x, y, SKColors.Red);
                for (int y = 6; y < 10; y++)
                for (int x = 6; x < 10; x++)
                    bitmap.SetPixel(x, y, background);
                bitmap.SetPixel(0, 0, SKColors.Transparent);
                bitmap.SetPixel(2, 2, mode == CustomImageBackground.White
                    ? new SKColor(248, 248, 248) : new SKColor(8, 8, 8));
                for (int y = 4; y <= 6; y++)
                for (int x = 4; x <= 6; x++)
                    bitmap.SetPixel(x, y, new SKColor(0, 200, 0, 128));
                using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
                using var output = File.Create(image);
                data.SaveTo(output);
            }

            var keep = converter.RenderCustomImagePreview(image);
            byte[] keepPixels = Pixels(keep);
            if (AlphaAt(keepPixels, 0, 0) != 255 || AlphaAt(keepPixels, 2, 2) != 255)
                throw new Exception($"{mode}: keeping the background must preserve the existing opaque canvas.");
            converter.ConvertImageToIcon(image, icon);
            CheckIconMatches(keepPixels, icon, $"{mode}: keeping the background");

            var opposite = mode == CustomImageBackground.White ? CustomImageBackground.Black : CustomImageBackground.White;
            if (AlphaAt(Pixels(converter.RenderCustomImagePreview(image, opposite)), 2, 2) != 255)
                throw new Exception($"{mode}: the opposite background color must not be removed.");

            var preview = converter.RenderCustomImagePreview(image, mode);
            byte[] previewPixels = Pixels(preview);
            if (AlphaAt(previewPixels, 0, 0) != 0 || AlphaAt(previewPixels, 2, 2) != 0)
                throw new Exception($"{mode}: transparent and near-background edge pixels must be transparent.");
            if (AlphaAt(previewPixels, 8, 8) != 255)
                throw new Exception($"{mode}: enclosed matching details must be retained.");
            if (Math.Abs(AlphaAt(previewPixels, 5, 5) - 128) > 4)
                throw new Exception($"{mode}: pre-existing partial transparency must be retained.");

            converter.ConvertImageToIcon(image, icon, mode);
            CheckIconMatches(previewPixels, icon, mode.ToString());
            if (mode == CustomImageBackground.White)
                CheckWindowSelection(image);
        }
        finally
        {
            if (File.Exists(image)) File.Delete(image);
            if (File.Exists(icon))
            {
                File.SetAttributes(icon, FileAttributes.Normal);
                File.Delete(icon);
            }
        }

        static void CheckWindowSelection(string image)
        {
            string root = Path.Combine(Path.GetTempPath(), "EmojiFolderIcon-ui-settings-" + Guid.NewGuid().ToString("N"));
            var service = new SettingsService(Path.Combine(root, "settings.json"));
            var window = new MainWindow(service);
            try
            {
                var selector = (ComboBox)window.FindName("BackgroundSelector");
                var grid = (ListBox)window.FindName("EmojiGrid");
                var preview = (Image)window.FindName("IconPreview");
                var search = (TextBox)window.FindName("TxtSearch");
                var actionHint = (TextBlock)window.FindName("TxtActionHint");
                if (actionHint.Text != "Choose a folder to continue" ||
                    string.IsNullOrWhiteSpace(((TextBlock)window.FindName("TxtIconName")).Text))
                    throw new Exception("The initial workflow must show the selected icon and next step.");
                search.Text = "no-such-emoji-zzz";
                if (grid.Items.Count != 0) throw new Exception("The empty search state was not reached.");
                ((ListBox)window.FindName("CategoryTabs")).SelectedItem = "Animals & Nature";
                ((Button)window.FindName("BtnResetGallery")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if (search.Text != "" || grid.Items.Count == 0 ||
                    !Equals(((ListBox)window.FindName("CategoryTabs")).SelectedItem, "All"))
                    throw new Exception("Show all emojis must reset the search and category.");
                search.Text = "rocket";
                ((Button)window.FindName("BtnClearSearch")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if (search.Text != "") throw new Exception("Clear search must remove the search text.");
                if (preview.Width < 128 || preview.Height < 128)
                    throw new Exception("The main preview must remain large enough to inspect.");
                var headerIcon = (Image)window.FindName("HeaderAppIcon");
                if (headerIcon.Width < 64 || headerIcon.Height < 64 ||
                    headerIcon.Source is not BitmapSource headerBitmap ||
                    headerBitmap.PixelWidth < 256 || headerBitmap.PixelHeight < 256)
                    throw new Exception("The header icon must use the larger, high-resolution image.");
                if (selector.IsEnabled || selector.SelectedIndex != 0)
                    throw new Exception("Background controls must initially be disabled with the original background selected.");
                typeof(MainWindow).GetField("_selectedImage", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .SetValue(window, image);
                selector.IsEnabled = true;
                selector.SelectedIndex = 1;
                var pixels = new byte[128 * 128 * 4];
                ((BitmapSource)preview.Source).CopyPixels(pixels, 128 * 4, 0);
                if (pixels[((2 * 8 + 4) * 128 + 2 * 8 + 4) * 4 + 3] != 0)
                    throw new Exception("Changing the background selection must update the preview.");
                ((ComboBox)window.FindName("CropSelector")).SelectedIndex = 1;
                ((Slider)window.FindName("ZoomSlider")).Value = 2;
                ((Slider)window.FindName("CropXSlider")).Value = 0;
                ((Slider)window.FindName("CropYSlider")).Value = 1;
                var options = (CustomImageEditOptions)typeof(MainWindow)
                    .GetMethod("GetImageOptions", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(window, new object[] { image })!;
                if (options.CropWidth != .5f || options.CropHeight != .5f || options.CropLeft != 0 || options.CropTop != .5f)
                    throw new Exception("Image controls must map zoom and crop position to the selected source area.");
                typeof(MainWindow).GetMethod("RefreshEditedPreview", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(window, null);
                var edited = (BitmapSource)preview.Source;
                byte[] editedPixels = new byte[128 * 128 * 4];
                edited.CopyPixels(editedPixels, 128 * 4, 0);
                if (pixels.SequenceEqual(editedPixels))
                    throw new Exception("Crop and zoom controls must update the image preview.");
                grid.SelectedIndex = 0;
                if (selector.IsEnabled || ((TextBlock)window.FindName("TxtPreview")).Text != "Selected emoji")
                    throw new Exception("Selecting an emoji must disable custom-image background controls.");
                var selected = ((EmojiItemWithImage)grid.SelectedItem).Emoji;
                ((Button)window.FindName("BtnFavorite")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                ((ComboBox)window.FindName("ThemeSelector")).SelectedItem = "Dark";
                ((CheckBox)window.FindName("PortableIcons")).IsChecked = true;
                ((ComboBox)window.FindName("PreviewBackgroundSelector")).SelectedIndex = 2;
                var settings = service.Load();
                if (!settings.Favorites.Contains(selected) || settings.RecentEmojis.FirstOrDefault() != selected ||
                    settings.Theme != "Dark" || !settings.PortableMode || settings.BackgroundPreview != "Black" ||
                    settings.SelectedEmoji != selected)
                    throw new Exception("UI changes must persist favorites, recent selection, theme and preferences.");
                var categories = (ListBox)window.FindName("CategoryTabs");
                categories.SelectedItem = "Favorites";
                if (grid.Items.Count != 1 || ((EmojiItemWithImage)grid.Items[0]).Emoji != selected)
                    throw new Exception("Favorites category must show the saved emoji.");
                categories.SelectedItem = "Recent";
                if (grid.Items.Count == 0 || ((EmojiItemWithImage)grid.Items[0]).Emoji != selected)
                    throw new Exception("Recent category must show the selected emoji first.");

                var imagePreset = new UserSettings.IconPreset
                {
                    Name = "Image", Image = File.ReadAllBytes(image), Background = 1,
                    Crop = 1, Zoom = 2, CropX = 0, CropY = 1, Tolerance = 30
                };
                var preferences = (UserSettings)typeof(MainWindow)
                    .GetField("_settings", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(window)!;
                preferences.Presets.Add(imagePreset);
                string pack = Path.Combine(root, "pack.json");
                string settingsFile = Path.Combine(root, "export.json");
                var write = typeof(MainWindow).GetMethod("WriteTransfer", BindingFlags.Instance | BindingFlags.NonPublic)!;
                var read = typeof(MainWindow).GetMethod("ReadTransfer", BindingFlags.Static | BindingFlags.NonPublic)!;
                write.Invoke(window, new object[] { pack, true });
                write.Invoke(window, new object[] { settingsFile, false });
                var importedPack = (UserSettings)read.Invoke(null, new object[] { pack, true })!;
                var importedSettings = (UserSettings)read.Invoke(null, new object[] { settingsFile, false })!;
                if (!importedPack.Presets.Single().Image!.SequenceEqual(imagePreset.Image!) ||
                    !importedSettings.Favorites.Contains(selected) || importedSettings.Presets.Count != 1)
                    throw new Exception("Exports must preserve preset images and settings.");
                try
                {
                    read.Invoke(null, new object[] { pack, false });
                    throw new Exception("A preset pack must not be accepted as a settings export.");
                }
                catch (TargetInvocationException ex) when (ex.InnerException is InvalidDataException) { }
                typeof(MainWindow).GetMethod("ApplyPreset", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .Invoke(window, new object[] { imagePreset });
                if (!selector.IsEnabled || selector.SelectedIndex != 1 ||
                    ((Slider)window.FindName("ZoomSlider")).Value != 2 ||
                    ((TextBlock)window.FindName("TxtPreview")).Text != "Custom image")
                    throw new Exception("An image preset must restore the source and editing controls.");
                typeof(MainWindow).GetMethod("ApplyPreset", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .Invoke(window, new object[] { new UserSettings.IconPreset { Name = "Emoji", Emoji = selected } });
                if (selector.IsEnabled || ((TextBlock)window.FindName("TxtPreview")).Text != "Selected emoji")
                    throw new Exception("An emoji preset must select the emoji and disable image controls.");

                string first = Path.Combine(root, "first");
                string second = Path.Combine(root, "second");
                Directory.CreateDirectory(first);
                Directory.CreateDirectory(second);
                var folders = (System.Collections.Generic.List<string>)typeof(MainWindow)
                    .GetField("_selectedFolders", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(window)!;
                typeof(MainWindow).GetMethod("SelectStartupFolder", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .Invoke(window, new object[] { first });
                typeof(MainWindow).GetMethod("HandleDroppedPaths", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .Invoke(window, new object[] { new[] { first, first, image } });
                if (folders.Count != 1 || folders[0] != first || !selector.IsEnabled ||
                    selector.SelectedIndex != (int)CustomImageBackground.Auto)
                    throw new Exception("Dropping folders and an image must select the image and deduplicate folders.");
                if (actionHint.Text != "Ready to apply to 1 folder" ||
                    ((TextBlock)window.FindName("TxtSelectedFolder")).Text != "first" ||
                    ((TextBlock)window.FindName("TxtIconName")).Text != Path.GetFileName(image))
                    throw new Exception("The workflow summary must identify the selected image and destination.");
                typeof(MainWindow).GetMethod("ApplyPreset", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .Invoke(window, new object[] { new UserSettings.IconPreset { Name = "Emoji", Emoji = selected } });
                folders.Add(Path.Combine(root, "missing"));
                typeof(MainWindow).GetMethod("SelectStartupFolder", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .Invoke(window, new object[] { second });
                if (actionHint.Text != "Ready to apply to 3 folders" ||
                    ((TextBlock)window.FindName("TxtSelectedFolder")).Text != "3 folders selected")
                    throw new Exception("The workflow summary must reflect multiple selected folders.");
                var batch = ((int applied, System.Collections.Generic.List<string> failures))typeof(MainWindow)
                    .GetMethod("ApplySelectedFolders", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(window, null)!;
                if (batch.applied != 2 || batch.failures.Count != 1 ||
                    !File.Exists(Path.Combine(first, "desktop.ini")) || !File.Exists(Path.Combine(second, "desktop.ini")) ||
                    !File.ReadAllText(Path.Combine(first, "desktop.ini")).Contains("IconFile=EmojiFolderIcon_"))
                    throw new Exception("Batch application must continue after a folder error and use portable references.");
                folders.Remove(Path.Combine(root, "missing"));
                string unused = Path.Combine(first, $"EmojiFolderIcon_{Guid.NewGuid():N}.ico");
                File.Copy(image, unused);
                var candidates = (System.Collections.Generic.List<string>)typeof(MainWindow)
                    .GetMethod("FindReviewCandidates", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(window, null)!;
                string usedName = File.ReadAllText(Path.Combine(first, "desktop.ini")).Split('\n')
                    .First(line => line.StartsWith("IconFile=")).Trim().Substring("IconFile=".Length);
                if (!candidates.Contains(unused) || candidates.Contains(Path.Combine(first, usedName)))
                    throw new Exception("Review must show unreferenced generated files but exclude selected-folder references.");
                var shell = new ShellManager();
                if (!shell.RemoveFolderIcon(first) || !shell.RemoveFolderIcon(second))
                    throw new Exception("Batch-created icons must be restorable.");
                folders.Clear();
                typeof(MainWindow).GetMethod("UpdateFolderSummary", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .Invoke(window, null);
                if (actionHint.Text != "Choose a folder to continue")
                    throw new Exception("Clearing folders must restore the next-step hint.");

                window.Width = 760;
                window.Height = 550;
                window.Show();
                window.UpdateLayout();
                CheckLayout(window, "BtnApply");
                CheckLayout(window, "BtnDonate");
                CheckLayout(window, "TxtActionHint");
                CheckWithin(window, "TxtIconName", "PreviewCard");
                CheckWithin(window, "PreviewBackground", "PreviewStack");
                CheckVerticalSeparation(window, "PreviewBackground", "DestinationCard", "PreviewCard");
                var hint = (FrameworkElement)window.FindName("TxtActionHint");
                if (hint.ActualWidth < 110)
                    throw new Exception("The next-step hint must remain readable at the minimum window width.");
                typeof(MainWindow).GetMethod("ApplyPreset", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .Invoke(window, new object[] { imagePreset });
                ((Expander)window.FindName("ImageEditor")).IsExpanded = true;
                window.UpdateLayout();
                CheckLayout(window, "BtnApply");
                CheckLayout(window, "BtnDonate");
                CheckLayout(window, "PreviewBackgroundSelector");

                window.Close();
                var reopened = new MainWindow(service);
                try
                {
                    if ((string)((ComboBox)reopened.FindName("ThemeSelector")).SelectedItem != "Dark" ||
                        ((CheckBox)reopened.FindName("PortableIcons")).IsChecked != true ||
                        ((ComboBox)reopened.FindName("PreviewBackgroundSelector")).SelectedIndex != 2 ||
                        ((Image)reopened.FindName("IconPreview")).Source == null)
                        throw new Exception("Saved preferences must be restored when reopening the app.");
                }
                finally { reopened.Close(); }
            }
            finally
            {
                window.Close();
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        static void CheckLayout(MainWindow window, string name)
        {
            var area = (FrameworkElement)window.FindName("WorkArea");
            var control = (FrameworkElement)window.FindName(name);
            var origin = control.TransformToAncestor(area).Transform(new Point(0, 0));
            if (origin.X < -0.5 || origin.Y < -0.5 ||
                origin.X + control.ActualWidth > area.ActualWidth + 0.5 ||
                origin.Y + control.ActualHeight > area.ActualHeight + 0.5)
                throw new Exception($"{name} must remain reachable within the scrollable layout at the minimum window size.");
        }

        static void CheckWithin(MainWindow window, string name, string containerName)
        {
            var container = (FrameworkElement)window.FindName(containerName);
            var element = (FrameworkElement)window.FindName(name);
            var position = element.TransformToAncestor(container).Transform(new Point(0, 0));
            if (position.X < 0 || position.Y < 0 ||
                position.X + element.ActualWidth > container.ActualWidth ||
                position.Y + element.ActualHeight > container.ActualHeight)
                throw new Exception($"{name} must remain visible within {containerName}.");
        }

        static void CheckVerticalSeparation(MainWindow window, string upperName, string lowerName, string containerName)
        {
            var container = (FrameworkElement)window.FindName(containerName);
            var upper = (FrameworkElement)window.FindName(upperName);
            var lower = (FrameworkElement)window.FindName(lowerName);
            double upperBottom = upper.TransformToAncestor(container).Transform(new Point(0, upper.ActualHeight)).Y;
            double lowerTop = lower.TransformToAncestor(container).Transform(new Point(0, 0)).Y;
            if (upperBottom > lowerTop + 0.5)
                throw new Exception($"{upperName} overlaps {lowerName}: {upperBottom} > {lowerTop}.");
        }

        static byte[] Pixels(BitmapSource source)
        {
            var converted = new FormatConvertedBitmap(source, PixelFormats.Pbgra32, null, 0);
            var pixels = new byte[128 * 128 * 4];
            converted.CopyPixels(pixels, 128 * 4, 0);
            return pixels;
        }

        static void CheckIconMatches(byte[] expected, string path, string label)
        {
            using var stream = File.OpenRead(path);
            var decoder = new IconBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            byte[] actual = Pixels(decoder.Frames.First(frame => frame.PixelWidth == 128));
            if (expected.Where((value, i) => Math.Abs(value - actual[i]) > 2).Any())
                throw new Exception($"{label}: preview does not match the generated icon.");
        }

        static byte AlphaAt(byte[] pixels, int x, int y) => pixels[((y * 8 + 4) * 128 + x * 8 + 4) * 4 + 3];
    }
}
