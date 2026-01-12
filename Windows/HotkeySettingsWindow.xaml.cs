using System.Windows;
using System.Windows.Input;
using PostItNotes.Services;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using MessageBox = System.Windows.MessageBox;

namespace PostItNotes.Windows
{
    public partial class HotkeySettingsWindow : Window
    {
        private uint _modifiers;
        private uint _key;

        public uint ResultModifiers { get; private set; }
        public uint ResultKey { get; private set; }
        public bool ResultEnabled { get; private set; }
        public bool Saved { get; private set; }

        public HotkeySettingsWindow(uint currentModifiers, uint currentKey, bool enabled)
        {
            InitializeComponent();

            _modifiers = currentModifiers;
            _key = currentKey;
            EnabledCheckBox.IsChecked = enabled;

            UpdateHotkeyDisplay();
        }

        private void HotkeyTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            e.Handled = true;

            var key = e.Key == Key.System ? e.SystemKey : e.Key;

            if (key == Key.LeftCtrl || key == Key.RightCtrl ||
                key == Key.LeftAlt || key == Key.RightAlt ||
                key == Key.LeftShift || key == Key.RightShift ||
                key == Key.LWin || key == Key.RWin)
            {
                return;
            }

            uint modifiers = 0;
            if (Keyboard.Modifiers.HasFlag(ModifierKeys.Alt))
                modifiers |= (uint)KeyModifiers.Alt;
            if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
                modifiers |= (uint)KeyModifiers.Control;
            if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
                modifiers |= (uint)KeyModifiers.Shift;
            if (Keyboard.Modifiers.HasFlag(ModifierKeys.Windows))
                modifiers |= (uint)KeyModifiers.Win;

            if (modifiers == 0)
            {
                MessageBox.Show("Please use at least one modifier key (Ctrl, Alt, Shift, or Win).",
                    "Invalid Hotkey", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _modifiers = modifiers;
            _key = (uint)KeyInterop.VirtualKeyFromKey(key);

            UpdateHotkeyDisplay();
        }

        private void UpdateHotkeyDisplay()
        {
            var parts = new System.Collections.Generic.List<string>();

            if ((_modifiers & (uint)KeyModifiers.Control) != 0)
                parts.Add("Ctrl");
            if ((_modifiers & (uint)KeyModifiers.Alt) != 0)
                parts.Add("Alt");
            if ((_modifiers & (uint)KeyModifiers.Shift) != 0)
                parts.Add("Shift");
            if ((_modifiers & (uint)KeyModifiers.Win) != 0)
                parts.Add("Win");

            var key = KeyInterop.KeyFromVirtualKey((int)_key);
            parts.Add(key.ToString());

            HotkeyTextBox.Text = string.Join(" + ", parts);
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            ResultModifiers = _modifiers;
            ResultKey = _key;
            ResultEnabled = EnabledCheckBox.IsChecked ?? false;
            Saved = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            Saved = false;
            Close();
        }
    }
}
