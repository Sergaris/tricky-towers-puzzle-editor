using InControl;
using UnityEngine;

namespace TrickyTowersPuzzleEditor.Editor
{
    internal enum EditorAction
    {
        None,
        PlaceOrConfirm,
        UndoOrBack,
        RotateNext,
        RotatePrev,
        OpenMenu,
        ToggleHint,
        MoveLeft,
        MoveRight,
        MoveUp,
        MoveDown,
        ClearAll,
        OpenGamePause
    }

    /// <summary>
    /// Reads mouse / keyboard / InControl gamepad for the editor (SPEC UX). Uses unscaled time for repeats.
    /// </summary>
    internal sealed class InputReader
    {
        private float _moveCooldown;
        private const float MoveRepeatDelay = 0.18f;

        public Vector3 MouseScreenPosition
        {
            get { return Input.mousePosition; }
        }

        public EditorAction Poll(float unscaledDelta)
        {
            if (_moveCooldown > 0f)
                _moveCooldown -= unscaledDelta;

            // Keyboard
            if (Input.GetKeyDown(KeyCode.F1)) return EditorAction.ToggleHint;
            if (Input.GetKeyDown(KeyCode.Escape)) return EditorAction.OpenMenu;
            if ((Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) && Input.GetKeyDown(KeyCode.Z))
                return EditorAction.UndoOrBack;
            if (Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.Z))
                return EditorAction.UndoOrBack;
            if (Input.GetKeyDown(KeyCode.Q)) return EditorAction.RotatePrev;
            if (Input.GetKeyDown(KeyCode.E)) return EditorAction.RotateNext;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.KeypadEnter))
                return EditorAction.PlaceOrConfirm;
            // Alpha/Keypad 2/3: ClearAll / OpenGamePause in the editor menu; while placing they cycle skin.
            if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
                return EditorAction.ClearAll;
            if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))
                return EditorAction.OpenGamePause;

            if (_moveCooldown <= 0f)
            {
                if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A))
                {
                    _moveCooldown = MoveRepeatDelay;
                    return EditorAction.MoveLeft;
                }
                if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D))
                {
                    _moveCooldown = MoveRepeatDelay;
                    return EditorAction.MoveRight;
                }
                if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W))
                {
                    _moveCooldown = MoveRepeatDelay;
                    return EditorAction.MoveUp;
                }
                if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S))
                {
                    _moveCooldown = MoveRepeatDelay;
                    return EditorAction.MoveDown;
                }
            }

            // Mouse buttons / wheel
            if (Input.GetMouseButtonDown(0)) return EditorAction.PlaceOrConfirm;
            if (Input.GetMouseButtonDown(1)) return EditorAction.RotateNext;
            if (Input.GetMouseButtonDown(2)) return EditorAction.UndoOrBack;
            float scroll = Input.mouseScrollDelta.y;
            if (scroll > 0.01f) return EditorAction.RotatePrev;
            if (scroll < -0.01f) return EditorAction.RotateNext;

            // Gamepad (InControl) — qualify InputManager to avoid clash with global::InputManager.
            try
            {
                InputDevice dev = InControl.InputManager.ActiveDevice;
                if (dev != null && dev.IsAttached)
                {
                    if (dev.CommandWasPressed)
                        return EditorAction.OpenMenu;
                    if (dev.Action1.WasPressed) return EditorAction.PlaceOrConfirm;
                    if (dev.Action2.WasPressed) return EditorAction.UndoOrBack;
                    // Action3 (X): ClearAll in menu; cycles skin while placing. Left bumper: rotate prev.
                    if (dev.Action3.WasPressed)
                        return EditorAction.ClearAll;
                    if (dev.LeftBumper != null && dev.LeftBumper.WasPressed)
                        return EditorAction.RotatePrev;
                    // Action4 (Y): OpenGamePause in menu; cycles skin while placing. Right bumper: rotate next.
                    if (dev.Action4.WasPressed)
                        return EditorAction.OpenGamePause;
                    if (dev.RightBumper != null && dev.RightBumper.WasPressed)
                        return EditorAction.RotateNext;

                    if (_moveCooldown <= 0f)
                    {
                        float sx = 0f;
                        float sy = 0f;
                        if (dev.DPad != null)
                        {
                            sx += dev.DPad.X;
                            sy += dev.DPad.Y;
                        }
                        if (dev.LeftStick != null)
                        {
                            sx += dev.LeftStick.X;
                            sy += dev.LeftStick.Y;
                        }
                        const float dead = 0.5f;
                        if (sx <= -dead) { _moveCooldown = MoveRepeatDelay; return EditorAction.MoveLeft; }
                        if (sx >= dead) { _moveCooldown = MoveRepeatDelay; return EditorAction.MoveRight; }
                        if (sy >= dead) { _moveCooldown = MoveRepeatDelay; return EditorAction.MoveUp; }
                        if (sy <= -dead) { _moveCooldown = MoveRepeatDelay; return EditorAction.MoveDown; }
                    }
                }
            }
            catch (System.Exception)
            {
                // InControl missing/unavailable — keyboard/mouse still work.
            }

            return EditorAction.None;
        }
    }
}
