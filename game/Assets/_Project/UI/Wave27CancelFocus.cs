using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI
{
    /// <summary>One instance per persistent document root. Button names include the stable trip ID.</summary>
    public sealed class Wave27CancelFocus : IDisposable
    {
        readonly VisualElement root;
        readonly Func<IEnumerable<Button>> rows;
        readonly Func<Button> returnButton;
        IVisualElementScheduledItem pending;
        VisualElement dialog;
        Button opener, back, confirm;
        string key;
        Action<bool> closeAndRebuild;

        public Wave27CancelFocus(VisualElement root, Func<IEnumerable<Button>> rows, Func<Button> returnButton)
        {
            this.root = root;
            this.rows = rows;
            this.returnButton = returnButton;
        }

        // Call before showing the dialog. The callback closes it and rebuilds the list.
        public void Open(Button trigger, VisualElement window, Button dismiss, Button accept, Action<bool> rebuild)
        {
            if (dialog != null) throw new InvalidOperationException("Cancel dialog already open.");
            if (string.IsNullOrEmpty(trigger.name)) throw new ArgumentException("Missing trip key.", nameof(trigger));
            pending?.Pause();
            opener = trigger;
            key = trigger.name;
            dialog = window;
            back = dismiss;
            confirm = accept;
            closeAndRebuild = rebuild;
            back.clicked += Dismiss;
            confirm.clicked += Confirm;
            dialog.RegisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown);
            dialog.RegisterCallback<NavigationCancelEvent>(OnCancel);
        }

        void OnKey(KeyDownEvent evt)
        {
            if (evt.keyCode != KeyCode.Escape) return;
            evt.StopImmediatePropagation();
            Dismiss();
        }

        void OnCancel(NavigationCancelEvent evt)
        {
            evt.StopImmediatePropagation();
            Dismiss();
        }

        void Dismiss() => Close(false);
        void Confirm() => Close(true);

        void Close(bool removed)
        {
            if (dialog == null) return;
            var rebuild = closeAndRebuild;
            var original = opener;
            var name = key;
            Dispose();
            rebuild(removed);
            if (dialog == null)
                pending = root.schedule.Execute(() => Restore(removed, original, name));
        }

        bool Available(Button button)
        {
            if (button == null || button.panel == null || !root.Contains(button) ||
                !button.enabledInHierarchy || !button.canGrabFocus || !button.visible) return false;
            for (VisualElement node = button; node != null; node = node.parent)
                if (node.resolvedStyle.display == DisplayStyle.None || node.style.display == DisplayStyle.None)
                    return false;
            return true;
        }

        void Restore(bool removed, Button original, string name)
        {
            pending = null;
            Button target = null;
            if (!removed)
            {
                target = original.name == name && Available(original) ? original : root.Q<Button>(name);
            }
            if (!Available(target))
            {
                target = null;
                foreach (var row in rows())
                {
                    if (!Available(row)) continue;
                    target = row;
                    break;
                }
                if (target == null) target = returnButton();
            }
            if (Available(target) && root.panel.focusController.focusedElement != target)
                target.Focus();
        }

        public void Dispose()
        {
            pending?.Pause();
            pending = null;
            if (dialog == null) return;
            back.clicked -= Dismiss;
            confirm.clicked -= Confirm;
            dialog.UnregisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown);
            dialog.UnregisterCallback<NavigationCancelEvent>(OnCancel);
            dialog = null;
            back = confirm = opener = null;
            closeAndRebuild = null;
            key = null;
        }
    }
}

