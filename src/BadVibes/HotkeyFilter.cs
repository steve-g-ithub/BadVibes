using System;
using System.Windows.Forms;

namespace BadVibes
{
    /// <summary>
    /// Watches for the BadVibes hotkey in every vatSys window on the user interface thread,
    /// including the OzStrips window. The filter does not stop other key presses.
    /// </summary>
    internal sealed class HotkeyFilter : IMessageFilter
    {
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_SYSKEYDOWN = 0x0104;

        private readonly Keys _hotkey;
        private readonly Action _onHotkey;

        public HotkeyFilter(Keys hotkey, Action onHotkey)
        {
            _hotkey = hotkey;
            _onHotkey = onHotkey;
        }

        public bool PreFilterMessage(ref Message m)
        {
            if (_hotkey == Keys.None || (m.Msg != WM_KEYDOWN && m.Msg != WM_SYSKEYDOWN))
            {
                return false;
            }

            Keys key = (Keys)(int)m.WParam & Keys.KeyCode;
            Keys pressed = key | Control.ModifierKeys;
            if (pressed != _hotkey)
            {
                return false;
            }

            _onHotkey();
            return true; // BadVibes used the key press. vatSys does not get it.
        }
    }
}
