using System;

namespace Bolsover.Gears.Gui.DragDrop
{
    public enum DropAction
    {
        None,
        Float,
        MountOnShaft,
        Mesh,
        Belt,
        Chain
    }

    /// <summary>An available drop action, or a disabled action with the reason it is unavailable.</summary>
    public sealed class DropOption
    {
        public DropOption(DropAction action, bool enabled, string reason = null)
        {
            if (!enabled && string.IsNullOrWhiteSpace(reason))
            {
                throw new ArgumentException("A disabled drop action needs a reason.", nameof(reason));
            }

            Action = action;
            Enabled = enabled;
            Reason = reason;
        }

        public DropAction Action { get; }
        public bool Enabled { get; }
        public string Reason { get; }
    }
}
