using System.Windows.Forms;

namespace ShelfKit;

/// <summary>Bind one check box to the always-on-top state of its own window.</summary>
/// <remarks>For WinForms UI threads. No global hooks, settings, or other app windows.</remarks>
public sealed class WindowPin : IDisposable
{
    private readonly Form window;
    private readonly CheckBox toggle;
    private bool detached;

    public WindowPin(Form window, CheckBox toggle)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(toggle);
        ObjectDisposedException.ThrowIf(window.IsDisposed, window);
        ObjectDisposedException.ThrowIf(toggle.IsDisposed, toggle);
        if (toggle.FindForm() != window)
            throw new ArgumentException("Place the toggle in this window before binding it.", nameof(toggle));

        this.window = window;
        this.toggle = toggle;
        toggle.Checked = window.TopMost;
        toggle.CheckedChanged += Changed;
        toggle.Disposed += Detach;
        window.Disposed += Detach;
    }

    public bool Pinned
    {
        get => window.TopMost;
        set
        {
            ObjectDisposedException.ThrowIf(detached, this);
            window.TopMost = value;
            toggle.Checked = value;
        }
    }

    private void Changed(object sender, EventArgs args)
    {
        if (!detached && !window.IsDisposed) window.TopMost = toggle.Checked;
    }

    private void Detach(object sender, EventArgs args) => Dispose();

    // Keep the current pin state when a layout replaces its controls.
    public void Dispose()
    {
        if (detached) return;
        detached = true;
        toggle.CheckedChanged -= Changed;
        toggle.Disposed -= Detach;
        window.Disposed -= Detach;
    }
}
