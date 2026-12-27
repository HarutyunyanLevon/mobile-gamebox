using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;

namespace Gamebox.PlayTests
{
    // A mouse and a keyboard for a test.
    public sealed class Hands : IDisposable
    {
        const int DragFrames = 8;

        readonly Mouse _mouse;
        readonly Keyboard _keyboard;
        readonly InputSettings.BackgroundBehavior _background;
        readonly InputSettings.EditorInputBehaviorInPlayMode _editor;

        public Hands()
        {
            (_background, _editor) = (InputSystem.settings.backgroundBehavior, InputSystem.settings.editorInputBehaviorInPlayMode);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; // a batch run has no focus
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            (_mouse, _keyboard) = (InputSystem.AddDevice<Mouse>(), InputSystem.AddDevice<Keyboard>());
        }

        public void Dispose()
        {
            InputSystem.RemoveDevice(_mouse);
            InputSystem.RemoveDevice(_keyboard);
            (InputSystem.settings.backgroundBehavior, InputSystem.settings.editorInputBehaviorInPlayMode) = (_background, _editor);
        }

        public IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            yield return null;
        }

        public IEnumerator Click(Vector3 world, MouseButton button = MouseButton.Left) => ClickAt(Camera.main.WorldToScreenPoint(world), button);

        public IEnumerator ClickAt(Vector2 at, MouseButton button = MouseButton.Left)
        {
            yield return Move(at, button, false);
            yield return Move(at, button, true);
            yield return Move(at, button, false);
        }

        // meanwhile = with the button still down at the end.
        public IEnumerator Drag(Vector2 from, Vector2 to, Action meanwhile = null)
        {
            yield return Move(from, MouseButton.Left, false);
            for (int i = 0; i <= DragFrames; i++) yield return Move(Vector2.Lerp(from, to, (float)i / DragFrames), MouseButton.Left, true);
            meanwhile?.Invoke();
            yield return Move(to, MouseButton.Left, false);
        }

        public IEnumerator Move(Vector2 at, MouseButton button, bool down)
        {
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = at }.WithButton(button, down));
            yield return null;
            yield return null;
        }
    }
}
