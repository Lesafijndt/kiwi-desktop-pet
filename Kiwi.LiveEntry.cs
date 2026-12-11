using System;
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

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        bool live = args.Length == 2 && args[0] == "--live"; bool smoke = args.Length == 2 && args[0] == "--smoke-test";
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

internal sealed class KiwiWindow : Window
{
    private const double PetWidth = 260;
    private const double PetHeight = 194;
    private const double SpriteY = 28;
    private readonly string profileFile;
    private readonly PetBrain pet;
    private readonly DispatcherTimer timer = new DispatcherTimer();
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly Canvas scene = new Canvas { ClipToBounds = true };
    private readonly Image sprite;
    private readonly BirdSprite bird;
    private readonly Props ground = new Props(false), details = new Props(true);
    private readonly ScaleTransform flip = new ScaleTransform();
    private readonly ScaleTransform bodyScale = new ScaleTransform();
    private readonly RotateTransform tilt = new RotateTransform();
    private readonly TranslateTransform lift = new TranslateTransform();
    private readonly Border bubble;
    private readonly TextBlock bubbleText;
    private readonly MenuItem status = new MenuItem { IsEnabled = false };
    private readonly TextBlock menuStatus = new TextBlock { Width = 248, TextWrapping = TextWrapping.Wrap };
    private readonly MenuOutsideClick outsideClick;
    private readonly MenuItem pauseItem, topItem, feedItem, wormItem, playItem, sleepItem, wakeItem,
        followItem, nestItem, callItem, searchItem;
    private readonly Forms.NotifyIcon tray;
    private readonly Drawing.Icon trayIcon;
    private SoundPlayer voice;
    private readonly bool enableSound;
    private bool paused, held, dragging, ready;
    private Point pointerStart, windowStart;
    private Point lastPointer;
    private Point noticedPointer;
    private double lastTick, lastSave, visualAge, velocity, nearSince, nextNotice, turnTime = 1, clockAt, drawnAt;
    private int visualDirection = -1;
    private Pose previousPose, displayedPose;
    private double motionChange = -1;
    private bool hasDrawn;

    public KiwiWindow(string profileFile, bool enableTray, bool live = false)
    {
        this.profileFile = profileFile;
        enableSound = enableTray;
        var saved = Profile.Load(profileFile);
        pet = new PetBrain(new Random(), saved);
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
        Title = "Киви";

        var source = new BitmapImage();
        using (Stream asset = Asset("Kiwi.png"))
        {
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
            Source = bird.Image, Width = BirdSprite.Width, Height = BirdSprite.Height, Stretch = Stretch.None,
            RenderTransformOrigin = new Point(.5, .885), Cursor = Cursors.Hand
        };
        RenderOptions.SetBitmapScalingMode(sprite, BitmapScalingMode.HighQuality);
        var transforms = new TransformGroup();
        transforms.Children.Add(flip);
        transforms.Children.Add(bodyScale);
        transforms.Children.Add(tilt);
        transforms.Children.Add(lift);
        sprite.RenderTransform = transforms;
        Canvas.SetLeft(sprite, (PetWidth - BirdSprite.Width) / 2);
        Canvas.SetTop(sprite, SpriteY);
        scene.Children.Add(ground);
        scene.Children.Add(sprite);
        scene.Children.Add(details);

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

        var menu = new ContextMenu { FontFamily = new FontFamily("Segoe UI"), FontSize = 13,
            Padding = new Thickness(5), StaysOpen = false };
        status.Header = menuStatus;
        menu.Items.Add(status);
        menu.Items.Add(new Separator());
        var snacks = new MenuItem { Header = "Угостить" };
        menu.Items.Add(snacks);
        feedItem = Add(snacks.Items, "Ягоды", pet.Feed);
        wormItem = Add(snacks.Items, "Червячок", delegate { pet.Offer(Activity.Worm); });
        playItem = Add(menu, "Покатить мячик", pet.Play);
        searchItem = Add(menu, "Поискать корм", pet.Search);
        followItem = Add(menu, "Позвать за курсором", pet.Follow);
        callItem = Add(menu, "Окликнуть", Call);
        sleepItem = Add(menu, "Уложить спать", pet.Sleep);
        nestItem = Add(menu, "Отдых в гнезде", pet.Nest);
        wakeItem = Add(menu, "Разбудить", pet.Wake);
        menu.Items.Add(new Separator());
        pauseItem = Add(menu, "Пауза", delegate { paused = !paused; });
        topItem = Add(menu, "Поверх окон", delegate { Topmost = !Topmost; });
        pauseItem.IsCheckable = topItem.IsCheckable = true;
        Add(menu, "Вернуть к краю экрана", delegate { Home(); pet.Land(); });
        Add(menu, "Спрятать", Hide);
        menu.Items.Add(new Separator());
        Add(menu, "Выход", Close);
        menu.Opened += delegate { RefreshMenu(); };
        outsideClick = new MenuOutsideClick(menu);
        sprite.ContextMenu = menu;

        if (enableTray)
        {
            using (var iconStream = Asset("Kiwi.ico")) trayIcon = new Drawing.Icon(iconStream);
            tray = new Forms.NotifyIcon { Icon = trayIcon, Text = "Киви — питомец", Visible = true };
            var trayMenu = new Forms.ContextMenuStrip();
            trayMenu.Items.Add("Показать / спрятать", null, delegate { ToggleVisible(); });
            trayMenu.Items.Add("Вернуть к краю экрана", null, delegate { Show(); Home(); pet.Land(); Save(); });
            var trayPause = trayMenu.Items.Add("Пауза", null, delegate { paused = !paused; Draw(); Save(); });
            trayMenu.Opening += delegate { trayPause.Text = paused ? "Продолжить" : "Пауза"; };
            trayMenu.Items.Add("Выход", null, delegate { Close(); });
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
            if (voice != null) { voice.Stop(); voice.Stream.Dispose(); voice.Dispose(); }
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

    private MenuItem Add(ContextMenu menu, string label, Action run)
    {
        return Add(menu.Items, label, run);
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
        menuStatus.Text = string.Format("Киви · {0} {1:HH:mm} · {2}\nСытость {3:0}%  ·  Силы {4:0}%\nНастроение {5:0}%  ·  Доверие {6:0}%",
            Routine.Label(Routine.At(local)), local, ActivityLabel(pet.Activity), 100 - pet.Hunger, pet.Energy, pet.Mood,
            pet.Trust);
        pauseItem.IsChecked = paused;
        topItem.IsChecked = Topmost;
        bool asleep = pet.Activity == Activity.Sleeping || pet.Activity == Activity.Settling || pet.Activity == Activity.Nesting;
        wakeItem.Visibility = asleep ? Visibility.Visible : Visibility.Collapsed;
        sleepItem.Visibility = asleep ? Visibility.Collapsed : Visibility.Visible;
        nestItem.Visibility = pet.InNest ? Visibility.Collapsed : Visibility.Visible;
    }

    private void ToggleVisible()
    {
        if (IsVisible) Hide();
        else { Show(); Place(Left, Top); }
    }

    private void Call()
    {
        pet.Call();
        if (!enableSound) return;
        if (voice == null) voice = new SoundPlayer(KiwiVoice.Create());
        voice.Play();
    }

    private void BeginDrag(object sender, MouseButtonEventArgs e)
    {
        if (sprite.ContextMenu.IsOpen)
        {
            sprite.ContextMenu.IsOpen = false;
            e.Handled = true;
            return;
        }
        pointerStart = EventPoint(e);
        windowStart = new Point(Left, Top);
        dragging = false;
        held = sprite.CaptureMouse();
        e.Handled = true;
    }

    private void Drag(object sender, MouseEventArgs e)
    {
        if (!held) return;
        Vector offset = EventPoint(e) - pointerStart;
        if (!dragging && offset.Length < 5) return;
        if (!dragging) { dragging = true; pet.PickUp(); }
        sprite.Cursor = Cursors.SizeAll;
        Place(windowStart.X + offset.X, windowStart.Y + offset.Y);
    }

    private void EndDrag(object sender, MouseButtonEventArgs e)
    {
        if (!held) return;
        if (dragging) pet.Land();
        else pet.Pet();
        sprite.ReleaseMouseCapture();
        Draw();
        Save();
        e.Handled = true;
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
        if (!sprite.ContextMenu.IsOpen && (!held || dragging))
        {
            if (!paused && now >= clockAt)
            {
                pet.UpdateClock(DateTime.Now);
                clockAt = now + 1;
            }
            pet.Step(delta, !paused);
            if (!paused || !pet.IsAutomatic) visualAge += delta;
            if (IsVisible)
            {
                if (!paused && !held) ReactToPointer(delta, now);
                if (!held && (!paused || !pet.IsAutomatic)) MoveOnGround(delta);
                else velocity = 0;
                if (pet.Direction != visualDirection)
                {
                    turnTime += delta;
                    if (turnTime >= .10)
                    {
                        visualDirection = pet.Direction;
                        turnTime = -.10;
                    }
                }
                else turnTime = Math.Min(.10, turnTime + delta);
                if (now - lastSave > 25) Place(Left, Top);
                bool canAnimate = !paused || !pet.IsAutomatic || lastDrawActivity != pet.Activity;
                bool sleeping = pet.Activity == Activity.Sleeping && lastDrawActivity == Activity.Sleeping;
                if (canAnimate && (!sleeping || now - drawnAt > .061))
                {
                    Draw();
                    drawnAt = now;
                }
            }
        }
        if (now - lastSave > 25) Save();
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
            case Activity.Running: goal = pet.Direction * 83 * Motion.Smooth(t / .28); break;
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

    private Activity lastDrawActivity;
    private void Draw()
    {
        if (!hasDrawn || lastDrawActivity != pet.Activity) Title = "Киви · " + ActivityLabel(pet.Activity);
        DrawPose(pet.Activity, pet.Age, visualAge, pet.InNest, true);
    }

    private static string ActivityLabel(Activity activity)
    {
        switch (activity)
        {
            case Activity.Nesting:
            case Activity.Settling: return "Устраивается";
            case Activity.Sleeping: return "Спит";
            case Activity.Waking: return "Просыпается";
            case Activity.Foraging:
            case Activity.Probing: return "Ищет корм";
            case Activity.Berry:
            case Activity.Worm: return "Ест";
            case Activity.Walking:
            case Activity.Running: return "Гуляет";
            case Activity.Following:
            case Activity.Approaching: return "Подходит";
            case Activity.Greeting: return "Здоровается";
            case Activity.Petted: return "Радуется";
            case Activity.Ball: return "Играет";
            case Activity.Preening: return "Чистит перья";
            default: return "Осматривается";
        }
    }

    private void DrawPose(Activity activity, double age, double time, bool inNest, bool ease = false,
        ForageFood? found = null)
    {
        double stride = Clamp(Math.Abs(velocity) / 44, 0, 1);
        Pose pose = Motion.Sample(activity, age, time, stride);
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
        displayedPose = pose;
        bird.Render(pose);
        double squash = .66 + .34 * Motion.Smooth(Math.Abs(turnTime) / .10);
        flip.ScaleX = visualDirection * squash;
        bodyScale.ScaleX = pose.BodyX;
        bodyScale.ScaleY = pose.BodyY;
        tilt.Angle = visualDirection * pose.Pitch;
        lift.X = visualDirection * (inNest || activity == Activity.Startled ? pose.Shift : 0);
        lift.Y = -pose.Lift + (inNest ? 5 * pose.NestSink : 0);
        ground.Update(pose, activity, visualDirection, inNest, false, age, found ?? pet.ForageFood);
        details.Update(pose, activity, visualDirection, inNest, true, age, found ?? pet.ForageFood);
        string message = null;

        switch (activity)
        {
            case Activity.Sleeping:
                if (age % 6.5 < 2.3) message = "z z z";
                break;
            case Activity.Following:
                if (age < 1.72) message = "Иду";
                break;
            case Activity.Calling:
                if (age > .33 && age < 2) message = "Ки-и!";
                break;
            case Activity.Idle:
                if (pet.Hunger > 86 && age < 1.9) message = "Ищу корм";
                break;
        }

        if (paused && pet.IsAutomatic) message = "Пауза";
        if (message == null) { bubble.Visibility = Visibility.Hidden; return; }
        if (bubbleText.Text != message || bubble.Visibility != Visibility.Visible)
        {
            bubbleText.Text = message;
            bubble.Visibility = Visibility.Visible;
            bubble.Measure(new Size(PetWidth, 41));
            Canvas.SetLeft(bubble, (PetWidth - bubble.DesiredSize.Width) / 2);
        }
    }

    private void Save()
    {
        lastSave = clock.Elapsed.TotalSeconds;
        if (profileFile == null) return;
        try
        {
            new Profile { Hunger = pet.Hunger, Mood = pet.Mood, Energy = pet.Energy, Trust = pet.Trust, X = Left, Y = Top,
                Topmost = Topmost, Paused = paused }.Save(profileFile);
        }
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
                RunMenuItem(nestItem);
                if (pet.Activity != Activity.Nesting || !pet.InNest) throw new Exception("Nest menu");
                RunMenuItem(followItem);
                if (pet.Activity != Activity.Following || pet.InNest) throw new Exception("Follow menu");
                RunMenuItem(searchItem);
                if (pet.Activity != Activity.Foraging) throw new Exception("Search menu");
                RunMenuItem(callItem);
                if (pet.Activity != Activity.Calling) throw new Exception("Call menu");
                pet.Step(2.7);
                RunMenuItem(pauseItem);
                if (!paused || bubbleText.Text != "Пауза") throw new Exception("Pause menu");
                RunMenuItem(topItem);
                if (Topmost) throw new Exception("Topmost menu");
                RunMenuItem(pauseItem);
                var poses = new[] { Activity.Idle, Activity.Walking, Activity.Walking, Activity.Probing,
                    Activity.Preening, Activity.Scratching, Activity.Stretching, Activity.Sleeping,
                    Activity.Waking, Activity.Berry, Activity.Worm, Activity.Ball, Activity.Petted,
                    Activity.Held, Activity.Landing, Activity.Calling, Activity.Foraging, Activity.Foraging,
                    Activity.Foraging, Activity.Greeting };
                double[] phases = { 0, .15, .46, 2.31, 1.6, .88, 1.15, 1.5, .68, 1.48, 1.68, 1.36, .8, .44,
                    .14, .71, 2.61, 3.85, 4.75, .87 };
                for (int i = 0; i < poses.Length; i++)
                {
                    DrawPose(poses[i], phases[i], phases[i], i == 7 || i == 8, false, ForageFood.Worm);
                    UpdateLayout();
                    var target = new RenderTargetBitmap((int)Width, (int)Height, 96, 96, PixelFormats.Pbgra32);
                    target.Render(scene);
                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(target));
                    string name = Path.Combine(Path.GetDirectoryName(capture), "phase-" + i.ToString("D2") + ".png");
                    using (var file = File.Create(name)) encoder.Save(file);
                }
                File.WriteAllText(capture, "PASS: Windows menu commands and 20 animation poses");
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

