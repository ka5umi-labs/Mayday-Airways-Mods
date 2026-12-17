using System;
using UnityEngine.InputSystem;

namespace Mayday.Mods.Common
{
    public static class ModInput
    {
        public static bool TryParseKey(string keyName, out Key key)
        {
            if (!string.IsNullOrWhiteSpace(keyName) &&
                Enum.TryParse(keyName.Trim(), true, out key) &&
                key != Key.None)
            {
                return true;
            }

            key = Key.None;
            return false;
        }

        public static bool WasKeyPressedThisFrame(string keyName)
        {
            if (Mayday.UIState.TextInputFocused)
                return false;

            if (!TryParseKey(keyName, out var key))
                return false;

            try
            {
                var kb = Keyboard.current;
                if (kb == null)
                    return false;

                var ctrl = kb[key];
                return ctrl != null && ctrl.wasPressedThisFrame;
            }
            catch
            {
                return false;
            }
        }
    }
}
