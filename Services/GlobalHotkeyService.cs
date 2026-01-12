using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace PostItNotes.Services
{
    public class GlobalHotkeyService : IDisposable
    {
        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private const int WM_HOTKEY = 0x0312;
        private const int HOTKEY_ID = 9000;

        private HwndSource? _hwndSource;
        private IntPtr _windowHandle;
        private bool _isRegistered;

        public event Action? HotkeyPressed;

        public uint CurrentModifiers { get; private set; }
        public uint CurrentKey { get; private set; }

        public void Initialize()
        {
            var parameters = new HwndSourceParameters("HotkeyWindow")
            {
                Width = 0,
                Height = 0,
                WindowStyle = 0x800000 // WS_POPUP
            };

            _hwndSource = new HwndSource(parameters);
            _hwndSource.AddHook(WndProc);
            _windowHandle = _hwndSource.Handle;
        }

        public bool RegisterHotkey(uint modifiers, uint key)
        {
            if (_windowHandle == IntPtr.Zero) return false;

            UnregisterCurrentHotkey();

            if (RegisterHotKey(_windowHandle, HOTKEY_ID, modifiers, key))
            {
                _isRegistered = true;
                CurrentModifiers = modifiers;
                CurrentKey = key;
                return true;
            }

            return false;
        }

        public void UnregisterCurrentHotkey()
        {
            if (_isRegistered && _windowHandle != IntPtr.Zero)
            {
                UnregisterHotKey(_windowHandle, HOTKEY_ID);
                _isRegistered = false;
            }
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_HOTKEY && wParam.ToInt32() == HOTKEY_ID)
            {
                HotkeyPressed?.Invoke();
                handled = true;
            }
            return IntPtr.Zero;
        }

        public void Dispose()
        {
            UnregisterCurrentHotkey();
            _hwndSource?.RemoveHook(WndProc);
            _hwndSource?.Dispose();
        }
    }

    [Flags]
    public enum KeyModifiers : uint
    {
        None = 0,
        Alt = 1,
        Control = 2,
        Shift = 4,
        Win = 8
    }
}
