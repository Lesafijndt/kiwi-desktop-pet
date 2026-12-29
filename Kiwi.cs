using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Media;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;
using Dialogs = Microsoft.Win32;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        AgentStatusKind statusKind;
        string statusMessage;
        int statusTtl;
        if (StatusBridge.TryParseCliArgs(args, out statusKind, out statusMessage, out statusTtl))
        {
            StatusBridge.WriteStatus(StatusBridge.DefaultStatusPath(), statusKind, statusMessage, statusTtl, DateTime.UtcNow);
            return 0;
        }
        if (args.Length >= 1 && string.Equals(args[0], "--status", StringComparison.OrdinalIgnoreCase))
        {
            return 2;
        }
        if (args.Length == 4 && args[0] == "--record")
        {
            return KiwiWindow.Record(args[1], args[2], args[3]);
        }

        bool live = args.Length == 2 && args[0] == "--live";
        bool smoke = args.Length == 2 && args[0] == "--smoke-test";
        bool first;
        using (var mutex = new Mutex(true, "Local\\KiwiDesktopPet.236f87", out first))
        {
            if (!first && !smoke && !live) return 0;
            string profile = live ? args[1] : smoke ? null : Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "KiwiDesktopPet", "pet.state");
            var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            var window = new KiwiWindow(profile, !smoke && !live, live);
            if (smoke) window.Loaded += delegate { window.Verify(args[1]); };
            return app.Run(window);
        }
    }
}

internal sealed partial class KiwiWindow : Window
{
    private const double PetWidth = 260;
    private const double PetHeight = 194;
    private const double SpriteY = 28;

    private struct DragSample
    {
        public double Time;
        public Point Point;
    }

    private readonly string profileFile;
    private readonly string statusFile;
    private readonly PetBrain pet;
    private readonly FocusSession focus;
    private readonly DispatcherTimer timer = new DispatcherTimer();
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly Canvas scene = new Canvas { ClipToBounds = true };
    private readonly Image sprite;
    private readonly BirdSprite bird;
    private readonly Props ground = new Props(false), details = new Props(true);
    private readonly ScaleTransform flip = new ScaleTransform(1, 1);
    private readonly ScaleTransform bodyScale = new ScaleTransform(1, 1);
    private readonly RotateTransform tilt = new RotateTransform(0);
    private readonly TranslateTransform lift = new TranslateTransform(0, 0);
    private readonly Border bubble, pill;
    private readonly TextBlock bubbleText, pillText;
    private readonly ContextMenu menu;
    private readonly MenuItem statusItem = new MenuItem { IsEnabled = false };
    private readonly TextBlock menuStatus = new TextBlock { Width = 248, TextWrapping = TextWrapping.Wrap };
    private readonly MenuOutsideClick outsideClick;
    private MenuItem snacksMenu, feedItem, wormItem, playItem, jumpWaveItem, searchItem, followItem, callItem,
        sleepItem, nestItem, wakeItem, focusMenu, focus15Item, focus25Item, focus45Item, focusPauseItem,
        focusResumeItem, focusCancelItem, clearAgentItem, optionsMenu, langMenu, langAutoItem, langEnItem,
        langRuItem, muteItem, snapItem, pauseItem, topItem, exportItem, importItem, homeItem, hideItem, exitItem;
    private readonly Forms.NotifyIcon tray;
    private Forms.ToolStripMenuItem trayShowItem, trayHomeItem, trayPauseItem, trayExitItem;
    private readonly Drawing.Icon trayIcon;
    private SoundPlayer voice;
    private Stream voiceStream;
    private readonly bool enableSound;
    private readonly List<DragSample> dragSamples = new List<DragSample>();

    private AppLanguage languagePref = AppLanguage.Auto;
    private AppLanguage lang = AppLanguage.En;
    private bool muted, snapToBottom, paused, held, dragging, ready;
    private Point pointerStart, windowStart;
    private Point lastPointer, noticedPointer;
    private DateTime lastClickUtc = DateTime.MinValue;
    private Point lastClickPoint;
    private double lastTick, lastSave, statusPollAt, visualAge, velocity, nearSince, nextNotice, turnTime = 1, clockAt, drawnAt;
    private int visualDirection = -1;
    private Pose previousPose, displayedPose;
    private double motionChange = -1;
    private double gazePitch, gazeLean;
    private bool hasGaze;
    private ThrowState throwState;
    private AgentStatusSnapshot agentStatus;
    private Activity lastDrawActivity;
    private FocusState lastDrawFocus = FocusState.None;
    private AgentStatusKind lastDrawAgent = AgentStatusKind.None;
    private bool hasDrawn;

    public KiwiWindow(string profileFile, bool enableTray) : this(profileFile, enableTray, false) { }

    public KiwiWindow(string profileFile, bool enableTray, bool live)
    {
        this.profileFile = profileFile;
        enableSound = enableTray;
        statusFile = StatusBridge.DefaultStatusPath();
        var saved = Profile.Load(profileFile);
        pet = new PetBrain(new Random(), saved);
        focus = new FocusSession(saved.FocusMinutes);
        languagePref = Localization.ParsePreference(saved.Language);
        lang = Localization.Resolve(languagePref, null);
        muted = saved.Muted;
        snapToBottom = saved.SnapToBottom;
        paused = saved.Paused;
        Topmost = saved.Topmost;
        Width = PetWidth;
        Height = PetHeight;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = live;
        ShowActivated = false;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Title = Localization.PetName(lang);

        var source = new BitmapImage();
        using (Stream asset = Asset("Kiwi.png"))
        {
            if (asset == null) throw new InvalidOperationException("Embedded resource Kiwi.png is missing.");
            source.BeginInit();
            source.CacheOption = BitmapCacheOption.OnLoad;
            source.StreamSource = asset;
            source.EndInit();
        }
        source.Freeze();
        Icon = source;

        bird = new BirdSprite(source);
        sprite = new Image
        {
            Source = bird.Image,
            Width = BirdSprite.Width,
            Height = BirdSprite.Height,
            Stretch = Stretch.None,
            RenderTransformOrigin = new Point(.5, .885),
            Cursor = Cursors.Hand
        };
        RenderOptions.SetBitmapScalingMode(sprite, BitmapScalingMode.HighQuality);
        var transforms = new TransformGroup();
        transforms.Children.Add(flip);
        transforms.Children.Add(bodyScale);
        transforms.Children.Add(tilt);
        transforms.Children.Add(lift);
        sprite.RenderTransform = transforms;
        Canvas.SetLeft(sprite, (PetWidth - BirdSprite.Width) / 2.0);
        Canvas.SetTop(sprite, SpriteY);
        scene.Children.Add(ground);
        scene.Children.Add(sprite);
        scene.Children.Add(details);

        pillText = new TextBlock
        {
            FontFamily = new FontFamily("Segoe UI"), FontSize = 11, FontWeight = FontWeights.SemiBold,
            Foreground = ColorBrush(255, 246, 224), TextAlignment = TextAlignment.Center, MaxWidth = 225,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        pill = new Border
        {
            Child = pillText, Background = ColorBrush(53, 41, 32),
            BorderBrush = ColorBrush(166, 128, 86), BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10), Padding = new Thickness(8, 2, 8, 2),
            IsHitTestVisible = false, Visibility = Visibility.Hidden
        };
        Canvas.SetTop(pill, 1);
        scene.Children.Add(pill);

        bubbleText = new TextBlock
        {
            FontFamily = new FontFamily("Segoe UI"), FontSize = 12, FontWeight = FontWeights.SemiBold,
            Foreground = ColorBrush(78, 49, 34), TextAlignment = TextAlignment.Center, MaxWidth = 225,
            TextWrapping = TextWrapping.Wrap
        };
        bubble = new Border
        {
            Child = bubbleText, Background = ColorBrush(255, 247, 225),
            BorderBrush = ColorBrush(214, 184, 142), BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12), Padding = new Thickness(9, 4, 9, 4),
            IsHitTestVisible = false, Visibility = Visibility.Hidden
        };
        Canvas.SetTop(bubble, 1);
        scene.Children.Add(bubble);
        Content = scene;

        menu = new ContextMenu
        {
            FontFamily = new FontFamily("Segoe UI"), FontSize = 13,
            Padding = new Thickness(5), StaysOpen = false
        };
        BuildContextMenu();
        menu.Opened += delegate { RefreshMenu(); };
        outsideClick = new MenuOutsideClick(menu);
        sprite.ContextMenu = menu;

        if (enableTray)
        {
            using (var iconStream = Asset("Kiwi.ico")) trayIcon = new Drawing.Icon(iconStream);
            tray = new Forms.NotifyIcon { Icon = trayIcon, Text = Localization.TrayTooltip(lang), Visible = true };
            var trayMenu = new Forms.ContextMenuStrip();
            trayShowItem = new Forms.ToolStripMenuItem(Localization.MenuShowHide(lang), null, delegate { ToggleVisible(); });
            trayHomeItem = new Forms.ToolStripMenuItem(Localization.MenuHome(lang), null, delegate { Show(); Home(); pet.Land(); Save(); });
            trayPauseItem = new Forms.ToolStripMenuItem(Localization.MenuPause(lang), null, delegate { paused = !paused; Draw(); Save(); });
            trayExitItem = new Forms.ToolStripMenuItem(Localization.MenuExit(lang), null, delegate { Close(); });
            trayMenu.Items.Add(trayShowItem);
            trayMenu.Items.Add(trayHomeItem);
            trayMenu.Items.Add(trayPauseItem);
            trayMenu.Items.Add(trayExitItem);
            trayMenu.Opening += delegate { ApplyTrayLabels(); };
            tray.ContextMenuStrip = trayMenu;
            tray.MouseDoubleClick += delegate { ToggleVisible(); };
        }

        sprite.MouseLeftButtonDown += BeginDrag;
        sprite.MouseMove += Drag;
        sprite.MouseLeftButtonUp += EndDrag;
        sprite.LostMouseCapture += delegate
        {
            if (dragging && pet.Activity == Activity.Held) pet.Land();
            held = dragging = false;
            dragSamples.Clear();
            sprite.Cursor = Cursors.Hand;
        };
        SourceInitialized += delegate
        {
            var handle = new WindowInteropHelper(this).Handle;
            SetWindowLong(handle, -20, GetWindowLong(handle, -20) | 0x08000000 | (live ? 0 : 0x80));
            if (double.IsNaN(saved.X) || double.IsNaN(saved.Y)) Home();
            else Place(saved.X, saved.Y);
            ready = true;
        };
        Closed += delegate
        {
            timer.Stop();
            outsideClick.Dispose();
            if (ready) Save();
            if (tray != null) { tray.Visible = false; tray.Dispose(); trayIcon.Dispose(); }
            DisposeVoice();
        };

        timer.Interval = TimeSpan.FromMilliseconds(33);
        timer.Tick += Tick;
        timer.Start();
        Draw();
    }

    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hwnd, int index);
    [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr hwnd, int index, int value);

    private static Stream Asset(string name) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(name); }

    private static Brush ColorBrush(byte red, byte green, byte blue)
    {
        var brush = new SolidColorBrush(Color.FromRgb(red, green, blue));
        brush.Freeze();
        return brush;
    }

    private void BuildContextMenu()
    {
        statusItem.Header = menuStatus;
        menu.Items.Add(statusItem);
        menu.Items.Add(new Separator());

        snacksMenu = new MenuItem();
        menu.Items.Add(snacksMenu);
        feedItem = Add(snacksMenu.Items, "", delegate { pet.Feed(); PlayChirp(ChirpKind.Happy); });
        wormItem = Add(snacksMenu.Items, "", delegate { pet.Offer(Activity.Worm); PlayChirp(ChirpKind.Happy); });

        playItem = Add(menu, "", delegate { pet.Play(); PlayChirp(ChirpKind.Hop); });
        jumpWaveItem = Add(menu, "", delegate { pet.JumpAndWave(); PlayChirp(ChirpKind.Hop); });
        searchItem = Add(menu, "", delegate { pet.Search(); });
        followItem = Add(menu, "", delegate { pet.Follow(); });
        callItem = Add(menu, "", Call);
        sleepItem = Add(menu, "", delegate { pet.Sleep(); PlayChirp(ChirpKind.Sleepy); });
        nestItem = Add(menu, "", delegate { pet.Nest(); PlayChirp(ChirpKind.Sleepy); });
        wakeItem = Add(menu, "", delegate { pet.Wake(); PlayChirp(ChirpKind.Happy); });

        menu.Items.Add(new Separator());
        focusMenu = new MenuItem();
        menu.Items.Add(focusMenu);
        focus15Item = Add(focusMenu.Items, "", delegate { focus.Start(15); PlayChirp(ChirpKind.Hop); });
        focus25Item = Add(focusMenu.Items, "", delegate { focus.Start(25); PlayChirp(ChirpKind.Hop); });
        focus45Item = Add(focusMenu.Items, "", delegate { focus.Start(45); PlayChirp(ChirpKind.Hop); });
        focusPauseItem = Add(focusMenu.Items, "", delegate { focus.Pause(); });
        focusResumeItem = Add(focusMenu.Items, "", delegate { focus.Resume(); });
        focusCancelItem = Add(focusMenu.Items, "", delegate { focus.Cancel(); PlayChirp(ChirpKind.Sad); });
        clearAgentItem = Add(focusMenu.Items, "", delegate { ClearAgentStatus(); });

        menu.Items.Add(new Separator());
        optionsMenu = new MenuItem();
        menu.Items.Add(optionsMenu);
        langMenu = new MenuItem();
        optionsMenu.Items.Add(langMenu);
        langAutoItem = Add(langMenu.Items, "", delegate { SetLanguage(AppLanguage.Auto); });
        langEnItem = Add(langMenu.Items, "", delegate { SetLanguage(AppLanguage.En); });
        langRuItem = Add(langMenu.Items, "", delegate { SetLanguage(AppLanguage.Ru); });
        langAutoItem.IsCheckable = langEnItem.IsCheckable = langRuItem.IsCheckable = true;

        muteItem = Add(optionsMenu.Items, "", delegate { muted = !muted; });
        snapItem = Add(optionsMenu.Items, "", delegate { snapToBottom = !snapToBottom; if (snapToBottom) StartDropIfAirborne(); });
        pauseItem = Add(optionsMenu.Items, "", delegate { paused = !paused; });
        topItem = Add(optionsMenu.Items, "", delegate { Topmost = !Topmost; });
        muteItem.IsCheckable = snapItem.IsCheckable = pauseItem.IsCheckable = topItem.IsCheckable = true;
        optionsMenu.Items.Add(new Separator());
        exportItem = Add(optionsMenu.Items, "", ExportBackup);
        importItem = Add(optionsMenu.Items, "", ImportBackup);

        homeItem = Add(menu, "", delegate { Home(); throwState.Active = false; pet.Land(); });
        hideItem = Add(menu, "", Hide);
        menu.Items.Add(new Separator());
        exitItem = Add(menu, "", Close);
        ApplyMenuLabels();
    }

    private void ApplyMenuLabels()
    {
        snacksMenu.Header = Localization.MenuSnacks(lang);
        feedItem.Header = Localization.MenuBerries(lang);
        wormItem.Header = Localization.MenuWorm(lang);
        playItem.Header = Localization.MenuPlayBall(lang);
        jumpWaveItem.Header = Localization.MenuJumpWave(lang);
        searchItem.Header = Localization.MenuForage(lang);
        followItem.Header = Localization.MenuFollow(lang);
        callItem.Header = Localization.MenuCall(lang);
        sleepItem.Header = Localization.MenuSleep(lang);
        nestItem.Header = Localization.MenuNest(lang);
        wakeItem.Header = Localization.MenuWake(lang);

        focusMenu.Header = Localization.MenuFocus(lang);
        focus15Item.Header = Localization.MenuFocusMinutes(15, lang);
        focus25Item.Header = Localization.MenuFocusMinutes(25, lang);
        focus45Item.Header = Localization.MenuFocusMinutes(45, lang);
        focusPauseItem.Header = Localization.MenuFocusPause(lang);
        focusResumeItem.Header = Localization.MenuFocusResume(lang);
        focusCancelItem.Header = Localization.MenuFocusCancel(lang);
        clearAgentItem.Header = Localization.MenuClearAgent(lang);

        optionsMenu.Header = Localization.MenuOptions(lang);
        langMenu.Header = Localization.MenuLanguage(lang);
        langAutoItem.Header = Localization.MenuLangAuto(lang);
        langEnItem.Header = Localization.MenuLangEn(lang);
        langRuItem.Header = Localization.MenuLangRu(lang);
        muteItem.Header = Localization.MenuMute(lang);
        snapItem.Header = Localization.MenuSnapBottom(lang);
        pauseItem.Header = Localization.MenuPause(lang);
        topItem.Header = Localization.MenuTopmost(lang);
        exportItem.Header = Localization.MenuExportJson(lang);
        importItem.Header = Localization.MenuImportJson(lang);

        homeItem.Header = Localization.MenuHome(lang);
        hideItem.Header = Localization.MenuHide(lang);
        exitItem.Header = Localization.MenuExit(lang);
        ApplyTrayLabels();
    }

    private void ApplyTrayLabels()
    {
        if (tray == null) return;
        tray.Text = Localization.TrayTooltip(lang);
        trayShowItem.Text = Localization.MenuShowHide(lang);
        trayHomeItem.Text = Localization.MenuHome(lang);
        trayPauseItem.Text = paused ? Localization.MenuResume(lang) : Localization.MenuPause(lang);
        trayExitItem.Text = Localization.MenuExit(lang);
    }

    private void SetLanguage(AppLanguage preference)
    {
        languagePref = preference;
        lang = Localization.Resolve(languagePref, null);
        ApplyMenuLabels();
        Title = Localization.WindowTitle(pet.Activity, focus.State, agentStatus.Kind, lang);
    }

    private void ClearAgentStatus()
    {
        try { StatusBridge.WriteStatus(statusFile, AgentStatusKind.None, "", 0, DateTime.UtcNow); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        agentStatus = new AgentStatusSnapshot();
    }

    private void ExportBackup()
    {
        var dialog = new Dialogs.SaveFileDialog
        {
            Title = Localization.DialogExportTitle(lang),
            Filter = "JSON files (*.json)|*.json",
            FileName = "kiwi-backup.json"
        };
        if (dialog.ShowDialog() != true) return;
        try
        {
            File.WriteAllText(dialog.FileName, ProfileJson.ToJson(BuildProfile()));
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private void ImportBackup()
    {
        var dialog = new Dialogs.OpenFileDialog
        {
            Title = Localization.DialogImportTitle(lang),
            Filter = "JSON files (*.json)|*.json"
        };
        if (dialog.ShowDialog() != true) return;
        try
        {
            string raw = File.ReadAllText(dialog.FileName);
            Profile imported;
            if (!ProfileJson.TryFromJson(raw, out imported))
            {
                MessageBox.Show(Localization.DialogImportInvalid(lang), Localization.PetName(lang), MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            languagePref = Localization.ParsePreference(imported.Language);
            lang = Localization.Resolve(languagePref, null);
            muted = imported.Muted;
            snapToBottom = imported.SnapToBottom;
            focus.DefaultMinutes = imported.FocusMinutes;
            pet.ApplyImportedNeeds(imported.Hunger, imported.Energy, imported.Mood, imported.Trust);
            ApplyMenuLabels();
            pet.JumpAndWave();
            PlayChirp(ChirpKind.Happy);
            Save();
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private MenuItem Add(ContextMenu target, string label, Action run)
    {
        return Add(target.Items, label, run);
    }

    private MenuItem Add(ItemCollection items, string label, Action run)
    {
        var item = new MenuItem { Header = label };
        item.Click += delegate { run(); Draw(); if (ready) Save(); };
        items.Add(item);
        return item;
    }

    private void RefreshMenu()
    {
        var local = DateTime.Now;
        menuStatus.Text = Localization.StatusSummary(Routine.At(local), local, pet.Activity,
            pet.Hunger, pet.Energy, pet.Mood, pet.Trust, lang);
        pauseItem.IsChecked = paused;
        topItem.IsChecked = Topmost;
        muteItem.IsChecked = muted;
        snapItem.IsChecked = snapToBottom;
        langAutoItem.IsChecked = languagePref == AppLanguage.Auto;
        langEnItem.IsChecked = languagePref == AppLanguage.En;
        langRuItem.IsChecked = languagePref == AppLanguage.Ru;

        bool asleep = pet.Activity == Activity.Sleeping || pet.Activity == Activity.Settling || pet.Activity == Activity.Nesting;
        wakeItem.Visibility = asleep ? Visibility.Visible : Visibility.Collapsed;
        sleepItem.Visibility = asleep ? Visibility.Collapsed : Visibility.Visible;
        nestItem.Visibility = pet.InNest ? Visibility.Collapsed : Visibility.Visible;

        bool focusing = focus.State == FocusState.Focusing;
        bool focusPaused = focus.State == FocusState.Paused;
        focusPauseItem.Visibility = focusing ? Visibility.Visible : Visibility.Collapsed;
        focusResumeItem.Visibility = focusPaused ? Visibility.Visible : Visibility.Collapsed;
        focusCancelItem.Visibility = (focusing || focusPaused) ? Visibility.Visible : Visibility.Collapsed;
        clearAgentItem.Visibility = agentStatus.IsActive ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ToggleVisible()
    {
        if (IsVisible) Hide();
        else { Show(); Place(Left, Top); }
    }

    private void Call()
    {
        pet.Call();
        PlayChirp(ChirpKind.Call);
    }

    private void PlayChirp(ChirpKind kind)
    {
        if (!enableSound || muted) return;
        try
        {
            DisposeVoice();
            voiceStream = KiwiVoice.Create(kind);
            voice = new SoundPlayer(voiceStream);
            voice.Play();
        }
        catch (InvalidOperationException) { }
    }

    private void DisposeVoice()
    {
        if (voice != null)
        {
            voice.Stop();
            voice.Dispose();
            voice = null;
        }
        if (voiceStream != null)
        {
            voiceStream.Dispose();
            voiceStream = null;
        }
    }

    private void BeginDrag(object sender, MouseButtonEventArgs e)
    {
        if (sprite.ContextMenu.IsOpen)
        {
            sprite.ContextMenu.IsOpen = false;
            e.Handled = true;
            return;
        }
        throwState.Active = false;
        pointerStart = EventPoint(e);
        windowStart = new Point(Left, Top);
        dragging = false;
        dragSamples.Clear();
        dragSamples.Add(new DragSample { Time = clock.Elapsed.TotalSeconds, Point = pointerStart });
        held = sprite.CaptureMouse();
        e.Handled = true;
    }

    private void Drag(object sender, MouseEventArgs e)
    {
        if (!held) return;
        Point current = EventPoint(e);
        Vector offset = current - pointerStart;
        double now = clock.Elapsed.TotalSeconds;
        dragSamples.Add(new DragSample { Time = now, Point = current });
        while (dragSamples.Count > 2 && now - dragSamples[0].Time > 0.18)
            dragSamples.RemoveAt(0);

        if (!dragging && offset.Length < 5) return;
        if (!dragging) { dragging = true; pet.PickUp(); }
        sprite.Cursor = Cursors.SizeAll;
        Place(windowStart.X + offset.X, windowStart.Y + offset.Y);
    }

    private void EndDrag(object sender, MouseButtonEventArgs e)
    {
        if (!held) return;
        Point releasePoint = EventPoint(e);
        if (dragging)
        {
            Vector vel = ComputeReleaseVelocity(releasePoint);
            Rect area = AreaFor(Left, Top);
            double maxY = Math.Max(area.Top, area.Bottom - PetHeight);
            throwState = KiwiPhysics.Launch(Left, Top, vel.X, vel.Y, maxY, snapToBottom);
            if (!throwState.Active) pet.Land();
        }
        else
        {
            DateTime nowUtc = DateTime.UtcNow;
            double ms = (nowUtc - lastClickUtc).TotalMilliseconds;
            if (ms <= 380 && (releasePoint - lastClickPoint).Length <= 16)
            {
                pet.JumpAndWave();
                PlayChirp(ChirpKind.Hop);
                lastClickUtc = DateTime.MinValue;
            }
            else
            {
                pet.Pet();
                PlayChirp(ChirpKind.Happy);
                lastClickUtc = nowUtc;
                lastClickPoint = releasePoint;
            }
        }
        dragSamples.Clear();
        sprite.ReleaseMouseCapture();
        Draw();
        Save();
        e.Handled = true;
    }

    private Vector ComputeReleaseVelocity(Point release)
    {
        if (dragSamples.Count < 2) return new Vector(0, 0);
        DragSample first = dragSamples[0];
        DragSample last = dragSamples[dragSamples.Count - 1];
        double dt = Math.Max(0.016, last.Time - first.Time);
        if (dt > 0.25) return new Vector(0, 0);
        return new Vector((release.X - first.Point.X) / dt, (release.Y - first.Point.Y) / dt);
    }

    private void StartDropIfAirborne()
    {
        Rect area = AreaFor(Left, Top);
        double maxY = Math.Max(area.Top, area.Bottom - PetHeight);
        throwState = KiwiPhysics.Launch(Left, Top, 0, 0, maxY, true);
    }

    private Matrix ToLogical
    {
        get
        {
            var source = PresentationSource.FromVisual(this);
            return source == null ? Matrix.Identity : source.CompositionTarget.TransformFromDevice;
        }
    }

    private Point DesktopPoint()
    {
        var point = Forms.Cursor.Position;
        return ToLogical.Transform(new Point(point.X, point.Y));
    }

    private Point EventPoint(MouseEventArgs e)
    {
        return ToLogical.Transform(PointToScreen(e.GetPosition(this)));
    }

    private Rect WorkArea(Forms.Screen screen)
    {
        var bounds = screen.WorkingArea;
        return new MatrixTransform(ToLogical).TransformBounds(new Rect(bounds.Left, bounds.Top, bounds.Width, bounds.Height));
    }

    private Rect AreaFor(double x, double y)
    {
        Matrix toDevice = ToLogical;
        toDevice.Invert();
        var center = toDevice.Transform(new Point(x + PetWidth / 2, y + PetHeight / 2));
        return WorkArea(Forms.Screen.FromPoint(new Drawing.Point((int)center.X, (int)center.Y)));
    }

    private void Home()
    {
        Rect area = WorkArea(Forms.Screen.FromPoint(Forms.Cursor.Position));
        Place(area.Right - PetWidth - 28, area.Bottom - PetHeight - 5);
    }

    private void Place(double x, double y)
    {
        Rect area = AreaFor(x, y);
        Left = Clamp(x, area.Left, Math.Max(area.Left, area.Right - PetWidth));
        Top = Clamp(y, area.Top, Math.Max(area.Top, area.Bottom - PetHeight));
    }

    private static double Clamp(double value, double lo, double hi) { return Math.Min(hi, Math.Max(lo, value)); }

    private void Tick(object sender, EventArgs e)
    {
        double now = clock.Elapsed.TotalSeconds;
        double delta = Math.Min(.1, now - lastTick);
        lastTick = now;
        if (!ready) return;

        if (now >= statusPollAt)
        {
            agentStatus = StatusBridge.ReadStatus(statusFile, DateTime.UtcNow);
            statusPollAt = now + 0.5;
        }

        FocusEvent focusEv = focus.Step(delta);
        if (focusEv == FocusEvent.Completed) PlayChirp(ChirpKind.FocusDone);
        else if (focusEv == FocusEvent.Aborted) PlayChirp(ChirpKind.Sad);

        if (!sprite.ContextMenu.IsOpen && (!held || dragging))
        {
            if (!paused && now >= clockAt)
            {
                pet.UpdateClock(DateTime.Now);
                clockAt = now + 1;
            }
            if (throwState.Active)
            {
                Rect area = AreaFor(throwState.X, throwState.Y);
                double maxX = Math.Max(area.Left, area.Right - PetWidth);
                double maxY = Math.Max(area.Top, area.Bottom - PetHeight);
                PhysicsStepResult phys = KiwiPhysics.Step(ref throwState, delta, area.Left, maxX, area.Top, maxY, snapToBottom);
                Left = throwState.X;
                Top = throwState.Y;
                double speed = Math.Sqrt(throwState.Vx * throwState.Vx + throwState.Vy * throwState.Vy);
                if (phys.Bounced && speed > 140) PlayChirp(ChirpKind.Hop);
                if (phys.Landed) pet.Land();
                velocity = throwState.Vx;
            }
            else
            {
                pet.Step(delta, !paused);
                if (!held && (!paused || !pet.IsAutomatic)) MoveOnGround(delta);
                else velocity = 0;
            }

            if (!paused || !pet.IsAutomatic || throwState.Active) visualAge += delta;
            if (IsVisible)
            {
                UpdateCursorGaze(delta);
                if (!paused && !held && !throwState.Active) ReactToPointer(delta, now);
                if (pet.Direction != visualDirection)
                {
                    turnTime += delta;
                    if (turnTime >= .10)
                    {
                        visualDirection = pet.Direction;
                        turnTime = -.10;
                    }
                }
                else
                {
                    turnTime = Math.Min(.10, turnTime + delta);
                }
                if (now - lastSave > 25) Place(Left, Top);
                bool canAnimate = !paused || !pet.IsAutomatic || throwState.Active ||
                    focus.State != FocusState.None || agentStatus.IsActive ||
                    lastDrawActivity != pet.Activity || lastDrawFocus != focus.State || lastDrawAgent != agentStatus.Kind;
                bool sleeping = pet.Activity == Activity.Sleeping && lastDrawActivity == Activity.Sleeping &&
                    focus.State == FocusState.None && !agentStatus.IsActive;
                if (canAnimate && (!sleeping || now - drawnAt > .061))
                {
                    Draw();
                    drawnAt = now;
                }
            }
        }
        if (now - lastSave > 25) Save();
    }

    private void UpdateCursorGaze(double dt)
    {
        if (held || throwState.Active)
        {
            gazePitch *= Math.Max(0, 1 - dt * 8);
            gazeLean *= Math.Max(0, 1 - dt * 8);
            hasGaze = false;
            return;
        }
        Point pointer = DesktopPoint();
        double dx = pointer.X - (Left + PetWidth * 0.5);
        double dy = pointer.Y - (Top + Props.Floor - BirdSprite.BodyHeight * 0.55);
        double dist = Math.Sqrt(dx * dx + dy * dy);
        double targetPitch = 0;
        double targetLean = 0;
        if (dist <= 360 && dist >= 16)
        {
            targetPitch = Clamp(dy / 220.0, -1, 1);
            targetLean = Clamp(Math.Abs(dx) / 220.0, 0, 1);
            if (!paused && pet.Activity == Activity.Idle && Math.Abs(dx) > 45)
                pet.Face(dx < 0 ? -1 : 1);
            hasGaze = true;
        }
        else
        {
            hasGaze = false;
        }
        double blend = Math.Min(1, dt * 8);
        gazePitch += (targetPitch - gazePitch) * blend;
        gazeLean += (targetLean - gazeLean) * blend;
    }

    private void ReactToPointer(double dt, double now)
    {
        Point pointer = DesktopPoint();
        double dx = pointer.X - (Left + PetWidth * .5);
        double dy = pointer.Y - (Top + PetHeight * .63);
        double distance = Math.Sqrt(dx * dx + dy * dy);
        bool close = distance < 142;
        double speed = (pointer - lastPointer).Length / Math.Max(.015, dt);
        lastPointer = pointer;
        if (pet.TryApproach((speed < 85 && Math.Abs(dy) < 112) ? distance : double.PositiveInfinity, dt))
        {
            pet.Face(dx < 0 ? -1 : 1);
            return;
        }
        if (!close) { nearSince = 0; return; }
        if (nearSince == 0) nearSince = now;
        if (now < nextNotice || Math.Abs(dx) < 20) return;
        bool entered = now - nearSince < .50;
        if ((now - nearSince > .32 && (entered || (pointer - noticedPointer).Length > 12)) ||
            (speed > 980 && now > 1))
        {
            pet.Listen(dx < 0 ? -1 : 1, speed > 980 && now - nearSince < .32);
            noticedPointer = pointer;
            nextNotice = now + 4.75;
        }
    }

    private void MoveOnGround(double delta)
    {
        double goal = 0;
        double t = pet.Age;
        switch (pet.Activity)
        {
            case Activity.Walking:
                goal = pet.Direction * (Routine.IsQuiet(pet.Phase) ? 28 : 38) * Motion.Smooth(t / .35);
                break;
            case Activity.Running:
                goal = pet.Direction * 83 * Motion.Smooth(t / .28);
                break;
            case Activity.Foraging:
                if (t < 1.35) goal = pet.Direction * 24 * Motion.Smooth(t / .3) * (1 - Motion.Smooth((t - .91) / .44));
                break;
            case Activity.Ball:
                if ((t > 1.60 && t < 2.95) || (t > 3.85 && t < 4.65)) goal = pet.Direction * 19;
                break;
            case Activity.Following:
                Point pointer = DesktopPoint();
                double difference = pointer.X - (Left + PetWidth / 2);
                if (Math.Abs(difference) > 64 && Math.Abs(pointer.Y - Top) < 435)
                {
                    pet.Face(difference < 0 ? -1 : 1);
                    goal = pet.Direction * Clamp((Math.Abs(difference) - 64) * 1.5, 0, 87);
                }
                break;
            case Activity.Approaching:
                Point target = DesktopPoint();
                double distance = target.X - (Left + PetWidth / 2);
                double height = target.Y - (Top + PetHeight * .63);
                if (Math.Abs(height) > 160 || Math.Abs(distance) > pet.CompanyRadius + 100)
                    pet.LoseCompany();
                else if (Math.Abs(distance) <= pet.ComfortDistance)
                    pet.ReachCompany();
                else
                {
                    pet.Face(distance < 0 ? -1 : 1);
                    goal = pet.Direction * Clamp((Math.Abs(distance) - pet.ComfortDistance) * 1.6 + 8, 0, 57);
                }
                break;
        }

        velocity += (goal - velocity) * Math.Min(1, delta * 9);
        if (Math.Abs(velocity) < .2) return;
        Rect area = AreaFor(Left, Top);
        double right = Math.Max(area.Left, area.Right - PetWidth);
        double next = Left + velocity * delta;
        if (next <= area.Left || next >= right)
        {
            if (pet.Activity == Activity.Walking || pet.Activity == Activity.Running) pet.Turn();
            if (pet.Activity == Activity.Approaching) pet.LoseCompany();
            velocity = 0;
        }
        Left = Clamp(next, area.Left, right);
    }

    private void Draw()
    {
        if (!hasDrawn || lastDrawActivity != pet.Activity || lastDrawFocus != focus.State || lastDrawAgent != agentStatus.Kind)
            Title = Localization.WindowTitle(pet.Activity, focus.State, agentStatus.Kind, lang);
        DrawPose(pet.Activity, pet.Age, visualAge, pet.InNest, true, null);
    }

    private void DrawPose(Activity activity, double age, double time, bool inNest, bool ease = false,
        ForageFood? found = null)
    {
        double stride = Clamp(Math.Abs(velocity) / 44, 0, 1);
        Pose pose = throwState.Active
            ? Motion.SampleThrown(time, throwState.Vx, throwState.Vy)
            : Motion.Sample(activity, age, time, stride);

        if (!throwState.Active)
        {
            if (activity == Activity.Idle || activity == Activity.Listening || activity == Activity.Exploring)
                Motion.ApplyCompanionOverlay(ref pose, focus.State, agentStatus.Kind, time);
            if ((hasGaze || Math.Abs(gazePitch) > 0.01 || Math.Abs(gazeLean) > 0.01) &&
                (activity == Activity.Idle || activity == Activity.Listening || activity == Activity.Following || activity == Activity.Approaching))
                Motion.ApplyGaze(ref pose, gazePitch, gazeLean);
        }

        if (ease && hasDrawn)
        {
            if (lastDrawActivity != activity)
            {
                previousPose = displayedPose;
                motionChange = time;
            }
            double duration = activity == Activity.Landing ? .068 : .17;
            if (motionChange >= 0 && time - motionChange < duration)
                pose.EaseFrom(previousPose, Motion.Smooth((time - motionChange) / duration));
        }

        hasDrawn = true;
        lastDrawActivity = activity;
        lastDrawFocus = focus.State;
        lastDrawAgent = agentStatus.Kind;
        displayedPose = pose;

        bird.Render(pose);
        double squash = .66 + .34 * Motion.Smooth(Math.Abs(turnTime) / .10);
        flip.ScaleX = visualDirection * squash;
        bodyScale.ScaleX = pose.BodyX;
        bodyScale.ScaleY = pose.BodyY;
        tilt.Angle = visualDirection * pose.Pitch;
        lift.X = visualDirection * (inNest || activity == Activity.Startled ? pose.Shift : 0);
        lift.Y = -pose.Lift + (inNest ? 5 * pose.NestSink : 0);

        bool showSparkle = focus.State == FocusState.Completed || agentStatus.Kind == AgentStatusKind.Review;
        ground.Update(pose, activity, visualDirection, inNest, false, age, found ?? pet.ForageFood, false);
        details.Update(pose, activity, visualDirection, inNest, true, age, found ?? pet.ForageFood, showSparkle);

        string pillLabel = null;
        if (agentStatus.IsActive)
        {
            string label = Localization.AgentStatusLabel(agentStatus.Kind, lang);
            pillLabel = string.IsNullOrEmpty(agentStatus.Message) ? label : label + " · " + agentStatus.Message;
        }
        else if (focus.State == FocusState.Focusing || focus.State == FocusState.Paused)
        {
            pillLabel = Localization.FocusLabel(focus.State, lang) + " " + focus.FormatRemaining();
        }
        else if (focus.State == FocusState.Completed || focus.State == FocusState.Aborted)
        {
            pillLabel = Localization.FocusLabel(focus.State, lang);
        }

        if (pillLabel == null)
        {
            pill.Visibility = Visibility.Hidden;
            Canvas.SetTop(bubble, 1);
        }
        else
        {
            if (pillText.Text != pillLabel || pill.Visibility != Visibility.Visible)
            {
                pillText.Text = pillLabel;
                pill.Visibility = Visibility.Visible;
                pill.Measure(new Size(PetWidth, 30));
                Canvas.SetLeft(pill, (PetWidth - pill.DesiredSize.Width) / 2);
            }
            Canvas.SetTop(bubble, 24);
        }

        string message = null;
        switch (activity)
        {
            case Activity.Sleeping:
                if (age % 6.5 < 2.3) message = "z z z";
                break;
            case Activity.Following:
                if (age < 1.72) message = Localization.SpeechFollow(lang);
                break;
            case Activity.Calling:
                if (age > .33 && age < 2) message = Localization.SpeechCall(lang);
                break;
            case Activity.Waving:
                if (age < 1.2) message = Localization.SpeechWave(lang);
                break;
            case Activity.Idle:
                if (pet.Hunger > 86 && age < 1.9) message = Localization.SpeechHungry(lang);
                break;
        }
        if (focus.State == FocusState.Completed && message == null) message = Localization.SpeechFocusDone(lang);
        if (paused && pet.IsAutomatic) message = Localization.SpeechPaused(lang);

        if (message == null) { bubble.Visibility = Visibility.Hidden; return; }
        if (bubbleText.Text != message || bubble.Visibility != Visibility.Visible)
        {
            bubbleText.Text = message;
            bubble.Visibility = Visibility.Visible;
            bubble.Measure(new Size(PetWidth, 41));
            Canvas.SetLeft(bubble, (PetWidth - bubble.DesiredSize.Width) / 2);
        }
    }

    private Profile BuildProfile()
    {
        return new Profile
        {
            Hunger = pet.Hunger,
            Mood = pet.Mood,
            Energy = pet.Energy,
            Trust = pet.Trust,
            X = Left,
            Y = Top,
            Topmost = Topmost,
            Paused = paused,
            Language = Localization.ToPreferenceCode(languagePref),
            Muted = muted,
            SnapToBottom = snapToBottom,
            FocusMinutes = focus.DefaultMinutes
        };
    }

    private void Save()
    {
        lastSave = clock.Elapsed.TotalSeconds;
        if (profileFile == null) return;
        try { BuildProfile().Save(profileFile); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    internal void Verify(string capture)
    {
        Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(delegate
        {
            try
            {
                RunMenuItem(feedItem);
                if (pet.Activity != Activity.Berry) throw new Exception("Berry menu");
                RunMenuItem(wormItem);
                if (pet.Activity != Activity.Worm) throw new Exception("Worm menu");
                RunMenuItem(sleepItem);
                if (pet.Activity != Activity.Settling) throw new Exception("Sleep menu");
                RunMenuItem(wakeItem);
                if (pet.Activity != Activity.Waking) throw new Exception("Wake menu");
                RunMenuItem(playItem);
                if (pet.Activity != Activity.Ball) throw new Exception("Play menu");
                RunMenuItem(jumpWaveItem);
                if (pet.Activity != Activity.Jumping) throw new Exception("Jump & wave menu");
                RunMenuItem(nestItem);
                if (pet.Activity != Activity.Nesting || !pet.InNest) throw new Exception("Nest menu");
                RunMenuItem(followItem);
                if (pet.Activity != Activity.Following || pet.InNest) throw new Exception("Follow menu");
                RunMenuItem(searchItem);
                if (pet.Activity != Activity.Foraging) throw new Exception("Search menu");
                RunMenuItem(callItem);
                if (pet.Activity != Activity.Calling) throw new Exception("Call menu");
                RunMenuItem(focus25Item);
                if (focus.State != FocusState.Focusing) throw new Exception("Focus start menu");
                RunMenuItem(focusCancelItem);
                if (focus.State != FocusState.Aborted) throw new Exception("Focus cancel menu");
                focus.Clear();
                RunMenuItem(langRuItem);
                if (lang != AppLanguage.Ru) throw new Exception("Language switch RU");
                RunMenuItem(langEnItem);
                if (lang != AppLanguage.En) throw new Exception("Language switch EN");
                pet.Step(2.7);
                RunMenuItem(pauseItem);
                if (!paused || bubbleText.Text != Localization.SpeechPaused(lang)) throw new Exception("Pause menu");
                RunMenuItem(topItem);
                if (Topmost) throw new Exception("Topmost menu");
                RunMenuItem(pauseItem);

                var poses = new[] { Activity.Idle, Activity.Walking, Activity.Walking, Activity.Probing,
                    Activity.Preening, Activity.Scratching, Activity.Stretching, Activity.Sleeping,
                    Activity.Waking, Activity.Berry, Activity.Worm, Activity.Ball, Activity.Petted,
                    Activity.Held, Activity.Landing, Activity.Calling, Activity.Foraging, Activity.Jumping,
                    Activity.Waving, Activity.Greeting };
                double[] phases = { 0, .15, .46, 2.31, 1.6, .88, 1.15, 1.5, .68, 1.48, 1.68, 1.36, .8, .44,
                    .14, .71, 2.61, .42, .50, .87 };
                for (int i = 0; i < poses.Length; i++)
                {
                    visualDirection = i == 2 ? -1 : 1;
                    velocity = poses[i] == Activity.Walking ? visualDirection * 40 : 0;
                    DrawPose(poses[i], phases[i], phases[i], i == 7 || i == 8, false, ForageFood.Worm);
                    UpdateLayout();
                    var target = new RenderTargetBitmap((int)Width, (int)Height, 96, 96, PixelFormats.Pbgra32);
                    target.Render(scene);
                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(target));
                    string name = Path.Combine(Path.GetDirectoryName(capture), "phase-" + i.ToString("D2") + ".png");
                    using (var file = File.Create(name)) encoder.Save(file);
                }
                File.WriteAllText(capture, "PASS: Windows menu commands, realistic skeletal Kiwi, focus, bilingual UI, and 20 animation poses");
                Application.Current.Shutdown(0);
            }
            catch (Exception error)
            {
                File.WriteAllText(capture + ".error", error.ToString());
                Application.Current.Shutdown(1);
            }
        }));
    }

    private static void RunMenuItem(MenuItem item) { item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); }
}
