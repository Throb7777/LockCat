using LockPig.Localization;
using LockPig.Models;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace LockPig.Services;

public sealed class TrayService : IDisposable
{
    private readonly Icon _icon;
    private readonly NotifyIcon _notifyIcon;
    private readonly ToolStripMenuItem _lockItem;
    private readonly ToolStripMenuItem _unlockItem;
    private readonly ToolStripMenuItem _petVisibilityItem;
    private readonly ToolStripMenuItem _settingsItem;
    private readonly ToolStripMenuItem _exitItem;
    private readonly ToolStripMenuItem _quickMenu;
    private readonly ToolStripMenuItem _keyboardItem;
    private readonly ToolStripMenuItem _awayItem;
    private readonly ToolStripMenuItem _screenItem;
    private readonly ToolStripMenuItem _findItem;
    private readonly AppState _appState;
    public event Action? FindPetRequested;
    private readonly Action _showPetRequested;
    private readonly Action _hidePetRequested;
    private LocalizedStrings _strings;
    private LockState _state = LockState.Normal;
    private bool _petVisible;

    public TrayService(
        AppState state,
        AppSettings settings,
        Action settingsRequested,
        Action showPetRequested,
        Action hidePetRequested,
        Action exitRequested)
    {
        _appState = state;
        _strings = Strings.For(settings.Language);
        _petVisible = settings.PetVisible;
        _showPetRequested = showPetRequested;
        _hidePetRequested = hidePetRequested;

        _lockItem = new ToolStripMenuItem(_strings.TrayLock, null, (_, _) => state.Lock());
        _unlockItem = new ToolStripMenuItem(_strings.TrayUnlock, null, (_, _) => state.Unlock());
        _petVisibilityItem = new ToolStripMenuItem(string.Empty, null, (_, _) =>
        {
            if (_petVisible)
            {
                _hidePetRequested();
            }
            else
            {
                _showPetRequested();
            }
        });
        _keyboardItem = new ToolStripMenuItem("", null, (_, _) => state.Lock(false));
        _awayItem = new ToolStripMenuItem("", null, (_, _) => state.Lock(true));
        _screenItem = new ToolStripMenuItem("", null, (_, _) => state.DisplayOnly());
        _findItem = new ToolStripMenuItem("", null, (_, _) => FindPetRequested?.Invoke());
        _settingsItem = new ToolStripMenuItem(_strings.TraySettings, null, (_, _) => settingsRequested());
        _exitItem = new ToolStripMenuItem(_strings.TrayExit, null, (_, _) => exitRequested());

        ContextMenuStrip menu = new()
        {
            BackColor = Color.FromArgb(255, 246, 222),
            ForeColor = Color.FromArgb(59, 33, 20),
            Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold, GraphicsUnit.Point),
            Padding = new Padding(4, 5, 4, 5),
            ShowCheckMargin = false,
            ShowImageMargin = false,
            Renderer = new PixelTrayMenuRenderer()
        };
        menu.Items.Add(_lockItem);
        menu.Items.Add(_unlockItem);
        menu.Items.Add(new ToolStripSeparator());
        _quickMenu = new ToolStripMenuItem();
        _quickMenu.DropDownItems.AddRange(new ToolStripItem[] { _keyboardItem, _awayItem, _screenItem });
        _quickMenu.DropDown.Renderer = menu.Renderer;
        _quickMenu.DropDown.BackColor = menu.BackColor;
        _quickMenu.DropDown.ForeColor = menu.ForeColor;
        menu.Items.Add(_quickMenu);
        menu.Items.Add(_petVisibilityItem);
        menu.Items.Add(_findItem);
        menu.Items.Add(_settingsItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_exitItem);

        _icon = LoadIcon();
        _notifyIcon = new NotifyIcon
        {
            Icon = _icon,
            ContextMenuStrip = menu,
            Visible = true
        };

        _notifyIcon.DoubleClick += (_, _) => settingsRequested();
        StyleItems(menu);
        StyleItems(_quickMenu.DropDown);
        ApplySettings(settings);
    }

    public void ApplySettings(AppSettings settings)
    {
        _strings = Strings.For(settings.Language);
        _lockItem.Text = $"{_strings.TrayLock}    {settings.LockHotkey}";
        _unlockItem.Text = $"{_strings.TrayUnlock}    {settings.UnlockHotkey}";
        _quickMenu.Text = _strings.QuickMenu;
        _keyboardItem.Text = _strings.KeyboardOnly;
        _awayItem.Text = _strings.LockAndOff;
        _screenItem.Text = _strings.DisplayOnly;
        _findItem.Text = _strings.FindPet;
        _settingsItem.Text = _strings.TraySettings;
        _exitItem.Text = _strings.TrayExit;
        UpdateState(_state);
        UpdatePetVisibility(settings.PetVisible);
    }

    public void UpdatePetVisibility(bool visible)
    {
        _petVisible = visible;
        _petVisibilityItem.Text = _petVisible ? _strings.TrayHidePet : _strings.TrayShowPet;
    }

    public void UpdateState(LockState state)
    {
        _state = state;
        bool normal = state == LockState.Normal;
        _lockItem.Visible = normal;
        _unlockItem.Visible = !normal;
        _quickMenu.Visible = normal && !_appState.DisableMonitorOff;
        _notifyIcon.Text = state == LockState.Locked ? $"{Strings.AppName} - {_strings.TrayLockedSuffix}" : Strings.AppName;
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.ContextMenuStrip?.Dispose();
        _notifyIcon.Dispose();
        _icon.Dispose();
    }

    private static Icon LoadIcon()
    {
        try
        {
            Uri uri = new("pack://application:,,,/LockCat;component/Assets/Icons/LockCat.ico", UriKind.Absolute);
            System.Windows.Resources.StreamResourceInfo? resource = System.Windows.Application.GetResourceStream(uri);
            if (resource is null)
            {
                return (Icon)SystemIcons.Application.Clone();
            }

            using Stream stream = resource.Stream;
            return new Icon(stream);
        }
        catch
        {
            return (Icon)SystemIcons.Application.Clone();
        }
    }

    private static void StyleItems(ToolStrip menu)
    {
        foreach (ToolStripItem item in menu.Items)
        {
            item.AutoSize = true;
            item.ForeColor = Color.FromArgb(59, 33, 20);
            item.BackColor = Color.Transparent;
            item.Padding = item is ToolStripSeparator ? Padding.Empty : new Padding(14, 6, 18, 6);
            item.Margin = item is ToolStripSeparator ? new Padding(6, 4, 6, 4) : new Padding(2, 1, 2, 1);
        }
    }

    private sealed class PixelTrayMenuRenderer : ToolStripRenderer
    {
        private static readonly Color Border = Color.FromArgb(122, 76, 36);
        private static readonly Color InnerBorder = Color.FromArgb(255, 209, 90);
        private static readonly Color Background = Color.FromArgb(255, 246, 222);
        private static readonly Color Hover = Color.FromArgb(255, 209, 90);
        private static readonly Color Pressed = Color.FromArgb(242, 179, 38);
        private static readonly Color Text = Color.FromArgb(59, 33, 20);
        private static readonly Color DisabledText = Color.FromArgb(156, 119, 82);
        private static readonly Color Separator = Color.FromArgb(232, 201, 141);

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using SolidBrush background = new(Background);
            e.Graphics.FillRectangle(background, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            Rectangle outer = new(0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            Rectangle inner = new(2, 2, e.ToolStrip.Width - 5, e.ToolStrip.Height - 5);
            using Pen outerPen = new(Border, 2);
            using Pen innerPen = new(InnerBorder, 1);
            e.Graphics.SmoothingMode = SmoothingMode.None;
            e.Graphics.DrawRectangle(outerPen, outer);
            if (inner.Width > 0 && inner.Height > 0)
            {
                e.Graphics.DrawRectangle(innerPen, inner);
            }
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.Item is not ToolStripMenuItem || !e.Item.Selected)
            {
                return;
            }

            Rectangle bounds = new(4, 1, e.Item.Width - 8, e.Item.Height - 2);
            using SolidBrush fill = new(e.Item.Pressed ? Pressed : Hover);
            using Pen border = new(Border, 1);
            e.Graphics.FillRectangle(fill, bounds);
            e.Graphics.DrawRectangle(border, bounds);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Text : DisabledText;
            e.TextRectangle = new Rectangle(
                e.TextRectangle.X,
                e.TextRectangle.Y,
                e.TextRectangle.Width,
                e.TextRectangle.Height);
            base.OnRenderItemText(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            using Pen shadow = new(Color.FromArgb(255, 247, 216, 148), 1);
            using Pen line = new(Separator, 1);
            e.Graphics.DrawLine(line, 8, y, e.Item.Width - 8, y);
            e.Graphics.DrawLine(shadow, 8, y + 1, e.Item.Width - 8, y + 1);
        }
    }
}
