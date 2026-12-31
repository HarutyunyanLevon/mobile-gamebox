using System;
using UnityEngine.UI;

namespace Gamebox.Core
{
    // The one way to say what a button does. Everything a press has in common, such as its sound and its line in the log, comes first.
    public static class Buttons
    {
        public static Action<Button> Pressed { get; set; } // Windows sets it

        public static void Bind(this Button button, Action run) => BindSilently(button, () =>
        {
            Pressed?.Invoke(button);
            run();
        });

        // For the cheats, which are not part of the game.
        public static void BindSilently(this Button button, Action run) => button.onClick.AddListener(() => run());
    }
}
