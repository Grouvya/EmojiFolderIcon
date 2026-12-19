using System;
using System.Collections.Generic;
using System.Windows.Media;

namespace EmojiFolderIcon.Core
{
    public class ThemeColors
    {
        public string Name { get; set; } = "";
        public Color Background { get; set; }
        public Color Surface { get; set; }
        public Color Text { get; set; }
        public Color TextSecondary { get; set; }
        public Color Border { get; set; }
        public Color Accent { get; set; }
        public Color Success { get; set; }
        public Color Danger { get; set; }
        public Color Warning { get; set; }
    }

    public class ThemeManager
    {
        private static readonly ThemeManager _instance = new();
        private string _currentTheme = "Dark";
        
        private readonly Dictionary<string, ThemeColors> _themes = new()
        {
            {
                "Dark", new ThemeColors
                {
                    Name = "Dark",
                    Background = Color.FromRgb(0x1e, 0x1e, 0x2d),
                    Surface = Color.FromRgb(0x2d, 0x2d, 0x3d),
                    Text = Color.FromRgb(0xff, 0xff, 0xff),
                    TextSecondary = Color.FromRgb(0xb0, 0xb0, 0xb0),
                    Border = Color.FromRgb(0x3d, 0x3d, 0x3d),
                    Accent = Color.FromRgb(0x34, 0x98, 0xdb),
                    Success = Color.FromRgb(0x00, 0xc8, 0x53),
                    Danger = Color.FromRgb(0xe6, 0x39, 0x46),
                    Warning = Color.FromRgb(0xff, 0xaa, 0x00)
                }
            },
            {
                "Light", new ThemeColors
                {
                    Name = "Light",
                    Background = Color.FromRgb(0xf5, 0xf5, 0xf5),
                    Surface = Color.FromRgb(0xff, 0xff, 0xff),
                    Text = Color.FromRgb(0x00, 0x00, 0x00),
                    TextSecondary = Color.FromRgb(0x5f, 0x63, 0x68),
                    Border = Color.FromRgb(0xe0, 0xe0, 0xe0),
                    Accent = Color.FromRgb(0x29, 0x80, 0xb9),
                    Success = Color.FromRgb(0x2e, 0x7d, 0x32),
                    Danger = Color.FromRgb(0xd3, 0x2f, 0x2f),
                    Warning = Color.FromRgb(0xf5, 0x7c, 0x00)
                }
            },
            {
                "Neon Night", new ThemeColors
                {
                    Name = "Neon Night",
                    Background = Color.FromRgb(0x0f, 0x0c, 0x29),
                    Surface = Color.FromRgb(0x1a, 0x1a, 0x2e),
                    Text = Color.FromRgb(0xe0, 0xe0, 0xe0),
                    TextSecondary = Color.FromRgb(0x9a, 0x9a, 0xe0),
                    Border = Color.FromRgb(0x30, 0x2b, 0x63),
                    Accent = Color.FromRgb(0x62, 0x00, 0xea),
                    Success = Color.FromRgb(0x00, 0xff, 0xcc),
                    Danger = Color.FromRgb(0xff, 0x00, 0x7f),
                    Warning = Color.FromRgb(0xff, 0xea, 0x00)
                }
            },
            {
                "Nordic Forest", new ThemeColors
                {
                    Name = "Nordic Forest",
                    Background = Color.FromRgb(0x2e, 0x34, 0x40),
                    Surface = Color.FromRgb(0x3b, 0x42, 0x52),
                    Text = Color.FromRgb(0xec, 0xef, 0xf4),
                    TextSecondary = Color.FromRgb(0xd8, 0xde, 0xe9),
                    Border = Color.FromRgb(0x4c, 0x56, 0x6a),
                    Accent = Color.FromRgb(0x81, 0xa1, 0xc1),
                    Success = Color.FromRgb(0xa3, 0xbe, 0x8c),
                    Danger = Color.FromRgb(0xbf, 0x61, 0x6a),
                    Warning = Color.FromRgb(0xeb, 0xcb, 0x8b)
                }
            },
            {
                "Pride", new ThemeColors
                {
                    Name = "Pride",
                    Background = Color.FromRgb(0x12, 0x12, 0x12),
                    Surface = Color.FromRgb(0x1e, 0x1e, 0x1e),
                    Text = Color.FromRgb(0xff, 0xff, 0xff),
                    TextSecondary = Color.FromRgb(0xa0, 0xa0, 0xa0),
                    Border = Color.FromRgb(0x73, 0x29, 0x82),
                    Accent = Color.FromRgb(0xe4, 0x03, 0x03),
                    Success = Color.FromRgb(0x00, 0x80, 0x26),
                    Danger = Color.FromRgb(0xe4, 0x03, 0x03),
                    Warning = Color.FromRgb(0xff, 0xed, 0x00)
                }
            },
            {
                "Pastel Dream", new ThemeColors
                {
                    Name = "Pastel Dream",
                    Background = Color.FromRgb(0xff, 0xb3, 0xba),
                    Surface = Color.FromRgb(0xff, 0xdf, 0xba),
                    Text = Color.FromRgb(0x55, 0x55, 0x55),
                    TextSecondary = Color.FromRgb(0x77, 0x77, 0x77),
                    Border = Color.FromRgb(0xff, 0xff, 0xba),
                    Accent = Color.FromRgb(0xff, 0xb3, 0xba),
                    Success = Color.FromRgb(0xba, 0xff, 0xc9),
                    Danger = Color.FromRgb(0xff, 0xb3, 0xba),
                    Warning = Color.FromRgb(0xff, 0xff, 0xba)
                }
            }
        };

        public static ThemeManager Instance => _instance;

        public string CurrentTheme
        {
            get => _currentTheme;
            set
            {
                if (_themes.ContainsKey(value))
                    _currentTheme = value;
            }
        }

        public ThemeColors GetCurrentTheme()
        {
            return _themes.TryGetValue(_currentTheme, out var theme) ? theme : _themes["Dark"];
        }

        public List<string> GetThemeNames()
        {
            return new List<string>(_themes.Keys);
        }

        public ThemeColors GetTheme(string name)
        {
            return _themes.TryGetValue(name, out var theme) ? theme : _themes["Dark"];
        }
    }
}
