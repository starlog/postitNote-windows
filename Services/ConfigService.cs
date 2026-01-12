using System;
using System.IO;
using System.Text.Json;

namespace PostItNotes.Services
{
    public class HotkeyConfig
    {
        public uint Modifiers { get; set; } = (uint)KeyModifiers.Control | (uint)KeyModifiers.Shift;
        public uint Key { get; set; } = 0x4E; // 'N' key
        public bool Enabled { get; set; } = true;
    }

    public class AppConfig
    {
        public string DataDirectory { get; set; } = string.Empty;
        public HotkeyConfig ToggleHotkey { get; set; } = new HotkeyConfig();
    }

    public class ConfigService
    {
        private readonly string _configFilePath;
        private AppConfig _config;

        public ConfigService()
        {
            var appDataPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "PostItNotes");

            Directory.CreateDirectory(appDataPath);
            _configFilePath = Path.Combine(appDataPath, "config.json");
            _config = Load();
        }

        public string GetDataDirectory()
        {
            if (string.IsNullOrEmpty(_config.DataDirectory))
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "PostItNotes");
            }
            return _config.DataDirectory;
        }

        public void SetDataDirectory(string path)
        {
            _config.DataDirectory = path;
            Save();
        }

        public HotkeyConfig GetHotkeyConfig()
        {
            return _config.ToggleHotkey;
        }

        public void SetHotkeyConfig(uint modifiers, uint key, bool enabled)
        {
            _config.ToggleHotkey.Modifiers = modifiers;
            _config.ToggleHotkey.Key = key;
            _config.ToggleHotkey.Enabled = enabled;
            Save();
        }

        private AppConfig Load()
        {
            if (File.Exists(_configFilePath))
            {
                try
                {
                    var json = File.ReadAllText(_configFilePath);
                    return JsonSerializer.Deserialize<AppConfig>(json) ?? new AppConfig();
                }
                catch
                {
                    return new AppConfig();
                }
            }
            return new AppConfig();
        }

        private void Save()
        {
            var json = JsonSerializer.Serialize(_config, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            File.WriteAllText(_configFilePath, json);
        }
    }
}
