// Biscuit: a small desktop spirit (cat, fox or axolotl). Started by Biscuit.ps1. To change what it says, edit the
// lists just below, then close and reopen it.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Path = System.Windows.Shapes.Path;
using System.Windows.Threading;

public class Pet : Window
{
    static readonly string[] Cheers = {
        "You're doing great.", "One page at a time.", "I like reading with you.",
        "Psst. Unclench your jaw.", "Sip of water?", "Shoulders down. There you go.",
        "I believe in you, and I'm half {me}, so that's rare.", "Look out a window for a second.",
        "That last bit looked hard. You did it anyway.", "Purrrrrr.",
        "If you need a break, I'm an expert.", "You've got this.",
        "I read that paragraph too. No idea.", "Small progress is still progress.",
        "Big stretch! Your turn.", "Just checking on you.", "You're my favorite human.",
        "Blink a few times. Feels nice.", "Future you says thanks.", "Good work deserves a snack."
    };
    static readonly string[] Holiday = {
        "Do you like my hat?", "Happy holidays, human.", "I did not touch the tree. Much.", "Cocoa break?"
    };
    static readonly string[] Pats = { "Purrrr.", "Yes, right there.", "Mrrp!", "More, please.", "Best day ever.", "Hehe." };

    readonly Random rng = new Random();
    static string dir;
    FrameworkElement root; Canvas cat, fx; Grid bubble; TextBlock text;
    RotateTransform tail, tilt, earL, earR; ScaleTransform breath, blink; TranslateTransform bob, look, topperBob;
    UIElement eyesOpen, eyesHappy, eyesSleep, hat;

    string creature = "Cat", spirit = "Moon", size = "Medium", corner = "Right"; bool quiet, wearHat = true; Color accent; double savedX, savedY;
    bool asleep, happy, pressed, dragging; Point grab; int lastLine = -1;
    IntPtr hwnd, previous;
    DateTime nextBlink, nextSwish, nextEar, nextWords, nextNap, napEnd, nextZ, nextPlace, nextMote, happyEnd, bubbleEnd, hiddenUntil = DateTime.MaxValue;

    T Find<T>(string n) where T : class { return root.FindName(n) as T; }
    DateTime In(double lo, double hi) { return DateTime.Now.AddSeconds(lo + rng.NextDouble() * (hi - lo)); }

    public Pet()
    {
        using (Stream s = File.OpenRead(System.IO.Path.Combine(dir, "cat.xaml")))
            root = (FrameworkElement)XamlReader.Load(s);
        cat = Find<Canvas>("Cat"); fx = Find<Canvas>("Fx"); bubble = Find<Grid>("Bubble"); text = Find<TextBlock>("BubbleText");
        tail = Find<RotateTransform>("TailTurn"); tilt = Find<RotateTransform>("HeadTilt");
        earL = Find<RotateTransform>("EarL"); earR = Find<RotateTransform>("EarR");
        breath = Find<ScaleTransform>("Breath"); blink = Find<ScaleTransform>("Blink");
        bob = Find<TranslateTransform>("HeadBob"); look = Find<TranslateTransform>("Look"); topperBob = Find<TranslateTransform>("TopperBob");
        eyesOpen = Find<UIElement>("EyesOpen"); eyesHappy = Find<UIElement>("EyesHappy");
        eyesSleep = Find<UIElement>("EyesSleep"); hat = Find<UIElement>("Hat");

        Title = "Biscuit"; Content = root; WindowStyle = WindowStyle.None; AllowsTransparency = true;
        Background = Brushes.Transparent; Topmost = true; ShowInTaskbar = false; ShowActivated = false;
        Focusable = false; ResizeMode = ResizeMode.NoResize; SizeToContent = SizeToContent.WidthAndHeight;
        WindowStartupLocation = WindowStartupLocation.Manual; Left = -9999;

        LoadSettings(); ApplyCreature(); ApplySpirit(); ApplySize();
        cat.MouseLeftButtonDown += Press; cat.MouseMove += Drag; cat.MouseLeftButtonUp += Release;
        cat.LostMouseCapture += delegate { pressed = dragging = false; };
        cat.MouseRightButtonUp += delegate { OpenMenu(); };
        bubble.MouseLeftButtonDown += delegate { HideBubble(); };

        SourceInitialized += delegate
        {
            hwnd = new WindowInteropHelper(this).Handle;
            // Never take keyboard focus, and stay out of Alt+Tab.
            SetWindowLong(hwnd, -20, GetWindowLong(hwnd, -20) | 0x08000000 | 0x00000080);
            HwndSource.FromHwnd(hwnd).AddHook(Hook);
        };
        Loaded += delegate { Place(); Start(); };
    }

    IntPtr Hook(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
    {
        if (msg == 0x0021) { handled = true; return new IntPtr(3); } // clicks do not activate
        return IntPtr.Zero;
    }

    // ---------- life ----------
    void Start()
    {
        nextBlink = In(2, 5); nextSwish = In(3, 8); nextEar = In(8, 20);
        nextWords = In(600, 1200); nextNap = In(900, 1800); nextPlace = In(30, 30);
        var life = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        life.Tick += delegate { Tick(); };
        life.Start();
        var eyes = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(125) };
        eyes.Tick += delegate { Breathe(); FollowCursor(); };
        eyes.Start();
        Say(DateTime.Now.Month == 12 ? "Hi! I'm Biscuit. I dressed up for you." : "Hi! I'm Biscuit. Click to pet me.", 7);
    }

    void Tick()
    {
        DateTime now = DateTime.Now;
        if (!IsVisible) { if (now > hiddenUntil) { hiddenUntil = DateTime.MaxValue; Show(); Place(); } return; }
        if (bubble.Visibility == Visibility.Visible && now > bubbleEnd) HideBubble();
        if (happy && now > happyEnd) { happy = false; ShowEyes(); }
        if (now > nextPlace) { nextPlace = In(30, 30); if (!pressed) Place(); DressUp(); }
        if (now > nextMote && SystemParameters.ClientAreaAnimation) { nextMote = In(6, 14); FloatMote(); }
        if (asleep)
        {
            if (now > napEnd) Wake();
            else if (now > nextZ) { nextZ = In(2.2, 3); FloatZ(); }
            return;
        }
        bool move = SystemParameters.ClientAreaAnimation;
        if (now > nextBlink) { nextBlink = In(2.5, 7); if (move) Keys(blink, ScaleTransform.ScaleYProperty, .09, 1, .08, .09, 1); }
        if (now > nextSwish) { nextSwish = In(6, 16); if (move) Keys(tail, RotateTransform.AngleProperty, .45, 0, 10, -8, 7, 0); }
        if (now > nextEar) { nextEar = In(12, 35); if (move) Keys(rng.Next(2) == 0 ? earL : earR, RotateTransform.AngleProperty, .09, 0, 9, -3, 7, 0); }
        if (now > nextWords) { nextWords = In(600, 1200); if (!quiet) SayNice(); }
        if (now > nextNap && !happy) Nap();
    }

    void Nap()
    {
        asleep = true; happy = false; napEnd = In(150, 300); nextZ = In(1, 1); HideBubble(); ShowEyes();
        Glide(tilt, RotateTransform.AngleProperty, 7, .9);
    }
    void Wake()
    {
        asleep = false; nextNap = In(900, 1800); ShowEyes();
        Glide(tilt, RotateTransform.AngleProperty, 0, .4);
    }
    void ShowEyes()
    {
        eyesOpen.Visibility = !asleep && !happy ? Visibility.Visible : Visibility.Hidden;
        eyesHappy.Visibility = happy ? Visibility.Visible : Visibility.Hidden;
        eyesSleep.Visibility = asleep && !happy ? Visibility.Visible : Visibility.Hidden;
    }
    void PetMe()
    {
        if (asleep) Wake();
        happy = true; happyEnd = In(2.2, 2.2); ShowEyes();
        if (SystemParameters.ClientAreaAnimation) Keys(tilt, RotateTransform.AngleProperty, .16, 0, -5, 4, -3, 0);
        for (int i = 0; i < 4; i++) FloatHeart(i * .13);
        if (rng.Next(3) == 0) Say(Pats[rng.Next(Pats.Length)], 2.5);
    }
    void SayNice()
    {
        if (asleep) Wake();
        bool dec = DateTime.Now.Month == 12; int n = Cheers.Length + (dec ? Holiday.Length : 0), i;
        do i = rng.Next(n); while (i == lastLine);
        lastLine = i;
        Say(i < Cheers.Length ? Cheers[i] : Holiday[i - Cheers.Length], 8);
    }
    void Say(string line, double seconds)
    {
        text.Text = line.Replace("{me}", creature.ToLowerInvariant()); bubbleEnd = In(seconds, seconds); bubble.Visibility = Visibility.Visible;
        Glide(bubble, OpacityProperty, 1, .25);
    }
    void HideBubble()
    {
        bubble.BeginAnimation(OpacityProperty, null); bubble.Opacity = 0; bubble.Visibility = Visibility.Collapsed;
    }
    // Stepped by a slow timer: endless WPF animations keep the CPU busy even at low frame rates.
    void Breathe()
    {
        if (!IsVisible || !SystemParameters.ClientAreaAnimation) return;
        double t = Environment.TickCount / 1000.0, b = (1 - Math.Cos(t * Math.PI / 2.2)) / 2;
        breath.ScaleY = 1 + .022 * b; bob.Y = -1.6 * b; topperBob.Y = -1 + 1.7 * Math.Sin(t * Math.PI / 1.7);
    }
    void FollowCursor()
    {
        if (!IsVisible || asleep || happy) return;
        POINT c; if (!GetCursorPos(out c)) return;
        Point face = cat.PointToScreen(new Point(80, 64));
        double dx = c.X - face.X, dy = c.Y - face.Y, d = Math.Sqrt(dx * dx + dy * dy);
        double r = Math.Min(1, d / 180);
        double x = d < 1 ? 0 : dx / d * 3.6 * r, y = d < 1 ? 0 : dy / d * 3 * r;
        if (Math.Abs(x - look.X) + Math.Abs(y - look.Y) < .15) return;
        look.X += (x - look.X) * .5; look.Y += (y - look.Y) * .5;
    }

    // ---------- effects ----------
    void FloatHeart(double delay)
    {
        var p = new Path { Fill = new SolidColorBrush(Color.FromRgb(240, 98, 120)),
            Data = Geometry.Parse("M8,14 C-4,6 2,-2 8,4 C14,-2 20,6 8,14 Z") };
        Rise(p, 30 + rng.NextDouble() * 88, 34, 44, 1.3, delay);
    }
    void FloatMote()
    {
        double s = 5 + rng.NextDouble() * 5;
        var p = new Path { Fill = new SolidColorBrush(accent), Stretch = Stretch.Fill, Width = s, Height = s,
            Data = Geometry.Parse("M5,0 Q5.6,4.4 10,5 Q5.6,5.6 5,10 Q4.4,5.6 0,5 Q4.4,4.4 5,0 Z") };
        bool left = rng.Next(2) == 0;
        Rise(p, left ? 4 + rng.NextDouble() * 24 : 128 + rng.NextDouble() * 24, 70 + rng.NextDouble() * 60, 46, 3.2, 0);
    }
    void FloatZ()
    {
        var t = new TextBlock { Text = "z", FontFamily = new FontFamily("Segoe UI"), FontWeight = FontWeights.Bold,
            FontSize = 18 + rng.Next(8), Foreground = new SolidColorBrush(Color.FromRgb(126, 140, 190)) };
        Rise(t, 130 + rng.NextDouble() * 12, 24, 34, 2.2, 0);
    }
    void Rise(UIElement e, double x, double y, double up, double secs, double delay)
    {
        e.Opacity = 0; Canvas.SetLeft(e, x); Canvas.SetTop(e, y); fx.Children.Add(e);
        var begin = TimeSpan.FromSeconds(delay);
        e.BeginAnimation(Canvas.TopProperty, Rate(new DoubleAnimation(y, y - up, TimeSpan.FromSeconds(secs)) { BeginTime = begin }));
        var fade = new DoubleAnimationUsingKeyFrames { BeginTime = begin, Duration = TimeSpan.FromSeconds(secs) };
        fade.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(0)));
        fade.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromPercent(.2)));
        fade.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(1)));
        fade.Completed += delegate { fx.Children.Remove(e); };
        e.BeginAnimation(OpacityProperty, Rate(fade));
    }
    static T Rate<T>(T a) where T : Timeline { Timeline.SetDesiredFrameRate(a, 24); return a; }
    static void Glide(IAnimatable o, DependencyProperty p, double to, double secs)
    {
        o.BeginAnimation(p, Rate(new DoubleAnimation(to, TimeSpan.FromSeconds(secs)) { EasingFunction = new SineEase() }));
    }
    static void Keys(IAnimatable o, DependencyProperty p, double step, params double[] v)
    {
        var a = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
        for (int i = 0; i < v.Length; i++)
            a.KeyFrames.Add(new EasingDoubleKeyFrame(v[i], KeyTime.FromTimeSpan(TimeSpan.FromSeconds(i * step)), new SineEase { EasingMode = EasingMode.EaseInOut }));
        o.BeginAnimation(p, Rate(a));
    }

    // ---------- petting and dragging ----------
    Point CursorDip()
    {
        POINT c; GetCursorPos(out c);
        return PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice.Transform(new Point(c.X, c.Y));
    }
    void Press(object s, MouseButtonEventArgs e)
    {
        Point c = CursorDip(); grab = new Point(c.X - Left, c.Y - Top); cat.CaptureMouse(); pressed = true; dragging = false;
    }
    void Drag(object s, MouseEventArgs e)
    {
        if (!pressed) return;
        Point c = CursorDip(); double x = c.X - grab.X, y = c.Y - grab.Y;
        if (!dragging && Math.Abs(x - Left) + Math.Abs(y - Top) < 6) return;
        dragging = true; Left = x; Top = y;
    }
    void Release(object s, MouseButtonEventArgs e)
    {
        bool moved = dragging, was = pressed; cat.ReleaseMouseCapture();
        if (moved) { corner = "Free"; savedX = Left; savedY = Top; Place(); SaveSettings(); }
        else if (was) PetMe();
    }
    void Place()
    {
        Rect w = SystemParameters.WorkArea; double h = ActualHeight, wd = ActualWidth;
        if (corner == "Free")
        {
            // Keep the cat reachable if a monitor was unplugged.
            double l = SystemParameters.VirtualScreenLeft, t = SystemParameters.VirtualScreenTop;
            Left = Math.Max(l - 40, Math.Min(savedX, l + SystemParameters.VirtualScreenWidth - wd + 40));
            Top = Math.Max(t - 80, Math.Min(savedY, t + SystemParameters.VirtualScreenHeight - h));
        }
        else { Left = corner == "Left" ? w.Left : w.Right - wd; Top = w.Bottom - h; }
    }

    // ---------- menu ----------
    MenuItem Item(string label, bool on, Action act)
    {
        var m = new MenuItem { Header = label, IsChecked = on }; m.Click += delegate { act(); SaveSettings(); }; return m;
    }
    MenuItem Group(string label, params MenuItem[] kids)
    {
        var m = new MenuItem { Header = label }; foreach (var k in kids) m.Items.Add(k); return m;
    }
    MenuItem[] Choices(string[] names, string current, Action<string> pick)
    {
        var list = new List<MenuItem>();
        foreach (string n in names) { string v = n; list.Add(Item(v, v == current, delegate { pick(v); })); }
        return list.ToArray();
    }
    void OpenMenu()
    {
        var m = new ContextMenu { PlacementTarget = cat };
        m.Items.Add(Item("Say something nice", false, SayNice));
        m.Items.Add(asleep ? Item("Wake up", false, Wake) : Item("Take a nap", false, Nap));
        m.Items.Add(new Separator());
        m.Items.Add(Group("Creature", Choices(new[] { "Cat", "Fox", "Axolotl" }, creature, delegate(string v) { creature = v; ApplyCreature(); })));
        m.Items.Add(Group("Spirit", Choices(new[] { "Moon", "Ember", "Moss", "Tide", "Blossom" }, spirit, delegate(string v) { spirit = v; ApplySpirit(); })));
        m.Items.Add(Group("Size", Choices(new[] { "Small", "Medium", "Large" }, size, delegate(string v) { size = v; ApplySize(); UpdateLayout(); Place(); })));
        m.Items.Add(Group("Corner",
            Item("Bottom right", corner == "Right", delegate { corner = "Right"; Place(); }),
            Item("Bottom left", corner == "Left", delegate { corner = "Left"; Place(); })));
        if (DateTime.Now.Month == 12) m.Items.Add(Item("Santa hat", wearHat, delegate { wearHat = !wearHat; DressUp(); }));
        m.Items.Add(Item("Quiet (no messages)", quiet, delegate { quiet = !quiet; if (quiet) HideBubble(); }));
        m.Items.Add(Item("Start with Windows", AutoStart, delegate { AutoStart = !AutoStart; }));
        m.Items.Add(new Separator());
        m.Items.Add(Item("Hide for 30 minutes", false, delegate { hiddenUntil = DateTime.Now.AddMinutes(30); Hide(); }));
        m.Items.Add(Item("Goodbye (close)", false, delegate { SaveSettings(); Close(); }));
        // A menu only closes on an outside click if its window is in front, so borrow focus and give it back.
        previous = GetForegroundWindow(); SetForegroundWindow(hwnd);
        m.Closed += delegate { if (GetForegroundWindow() == hwnd || GetForegroundWindow() == IntPtr.Zero) SetForegroundWindow(previous); };
        m.IsOpen = true;
    }

    // ---------- looks and settings ----------
    void DressUp()
    {
        bool on = wearHat && DateTime.Now.Month == 12;
        hat.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        Find<UIElement>("Topper").Visibility = on ? Visibility.Collapsed : Visibility.Visible;
    }
    // Parts of cat.xaml tagged with creature names show only for those creatures.
    void ApplyCreature()
    {
        if (creature != "Fox" && creature != "Axolotl") creature = "Cat";
        ShowParts(cat);
        double d = creature == "Axolotl" ? 13 : 0; // axolotl eyes sit wide apart
        Canvas.SetLeft(Find<UIElement>("EyeL"), -d); Canvas.SetLeft(Find<UIElement>("EyeR"), d);
        Canvas.SetLeft(Find<UIElement>("BlushL"), 44 - d * .9); Canvas.SetLeft(Find<UIElement>("BlushR"), 102 + d * .9);
        Find<Path>("EyesHappy").Data = Geometry.Parse(string.Format(CultureInfo.InvariantCulture, "M{0},67 Q{1},55 {2},67 M{3},67 Q{4},55 {5},67", 54 - d, 62 - d, 70 - d, 90 + d, 98 + d, 106 + d));
        Find<Path>("EyesSleep").Data = Geometry.Parse(string.Format(CultureInfo.InvariantCulture, "M{0},64 Q{1},71 {2},64 M{3},64 Q{4},71 {5},64", 54 - d, 62 - d, 70 - d, 90 + d, 98 + d, 106 + d));
    }
    void ShowParts(Panel p)
    {
        foreach (UIElement e in p.Children)
        {
            var f = e as FrameworkElement; string t = f == null ? null : f.Tag as string;
            if (t != null) f.Visibility = Array.IndexOf(t.Split(' '), creature) >= 0 ? Visibility.Visible : Visibility.Collapsed;
            var kids = e as Panel; if (kids != null) ShowParts(kids);
        }
    }
    void ApplySize()
    {
        double k = size == "Small" ? .55 : size == "Large" ? 1.05 : .78; cat.LayoutTransform = new ScaleTransform(k, k);
    }
    static Color Hex(string s) { return (Color)ColorConverter.ConvertFromString(s); }
    static Brush Fade(string top, string bottom) { return new LinearGradientBrush(Hex(top), Hex(bottom), 90); }
    void ApplySpirit()
    {
        // fur, tips, belly, line, iris, accent, inner ear, outline
        string[] c; string mark, top;
        if (spirit == "Ember")
        {
            c = new[] { "#FFB98A", "#F0654F", "#FFF0DC", "#6B3428", "#8A3B2A", "#FFD15C", "#FFD9B8", "#E8963C" };
            mark = "M80,33 C86,39 87,43 85,46 Q80,51 75,46 C73,42 78,40 80,33 Z";
            top = "M80,28 C68,26 68,15 75,9 C76,13 78,13 79,10 C80,4 78,0 82,-5 C83,3 93,9 92,18 C91,25 86,28 80,28 Z";
        }
        else if (spirit == "Moss")
        {
            c = new[] { "#B5D9A4", "#5FA083", "#F6F8E2", "#35523F", "#3F6B4C", "#8FD468", "#F3C9C0", "#5E9E4C" };
            mark = "M80,34 C87,38 87,46 80,50 C73,46 73,38 80,34 Z";
            top = "M79,30 C79,22 79,18 80,14 C70,16 62,11 61,2 C71,0 79,5 80,13 C81,3 89,-3 100,-1 C100,9 92,15 81,15 C81,19 81,24 81,30 Z";
        }
        else if (spirit == "Blossom")
        {
            c = new[] { "#FFC6D8", "#F07FA6", "#FFF6F8", "#6E3350", "#A8436F", "#FF94BB", "#FFE3EA", "#D9608D" };
            mark = "F1 M77.0,39.0 A3,3 0 1 1 83.0,39.0 A3,3 0 1 1 77.0,39.0 Z M80.8,41.8 A3,3 0 1 1 86.8,41.8 A3,3 0 1 1 80.8,41.8 Z M79.4,46.2 A3,3 0 1 1 85.4,46.2 A3,3 0 1 1 79.4,46.2 Z M74.6,46.2 A3,3 0 1 1 80.6,46.2 A3,3 0 1 1 74.6,46.2 Z M73.2,41.8 A3,3 0 1 1 79.2,41.8 A3,3 0 1 1 73.2,41.8 Z";
            top = "F1 M74.4,1.6 A5.6,5.6 0 1 1 85.6,1.6 A5.6,5.6 0 1 1 74.4,1.6 Z M81.4,6.7 A5.6,5.6 0 1 1 92.6,6.7 A5.6,5.6 0 1 1 81.4,6.7 Z M78.7,15.0 A5.6,5.6 0 1 1 89.9,15.0 A5.6,5.6 0 1 1 78.7,15.0 Z M70.1,15.0 A5.6,5.6 0 1 1 81.3,15.0 A5.6,5.6 0 1 1 70.1,15.0 Z M67.4,6.7 A5.6,5.6 0 1 1 78.6,6.7 A5.6,5.6 0 1 1 67.4,6.7 Z";
        }
        else if (spirit == "Tide")
        {
            c = new[] { "#A9DDF0", "#4F8FD0", "#F0FBFF", "#2C4A6E", "#2F6296", "#6FE0E6", "#C9D3FA", "#4AA9C4" };
            mark = "M80,33 C84,40 87,43 85,47 Q80,52 75,47 C73,43 76,40 80,33 Z";
            top = "M80,-4 C86,6 91,11 88,18 Q80,26 72,18 C69,11 74,6 80,-4 Z";
        }
        else
        {
            c = new[] { "#CDBDF2", "#7F74CF", "#F8F2FF", "#453A73", "#5A4AA0", "#FFE08A", "#F4BFDC", "#D9AE4A" };
            mark = "M83,34 A8.5,8.5 0 1 0 88,47 A7,7 0 0 1 83,34 Z";
            top = "M80,-5 L83.6,4.6 L94,5.2 L86,11.6 L88.8,21.4 L80,15.8 L71.2,21.4 L74,11.6 L66,5.2 L76.4,4.6 Z";
        }
        accent = Hex(c[5]); var r = root.Resources;
        r["Fur"] = new SolidColorBrush(Hex(c[0])); r["EarFur"] = Fade(c[1], c[0]); r["TailFur"] = Fade(c[1], c[0]);
        r["Belly"] = new SolidColorBrush(Hex(c[2])); r["Line"] = new SolidColorBrush(Hex(c[3]));
        r["Iris"] = Fade(c[3], c[1]); r["Pupil"] = new SolidColorBrush(Hex(c[3]));
        r["Tip"] = new SolidColorBrush(Hex(c[1])); r["Accent"] = new SolidColorBrush(accent); r["Inner"] = new SolidColorBrush(Hex(c[6])); r["Stripe"] = new SolidColorBrush(Hex(c[7]));
        Color g = Hex(c[0]); var halo = new RadialGradientBrush();
        halo.GradientStops.Add(new GradientStop(Color.FromArgb(170, g.R, g.G, g.B), .45));
        halo.GradientStops.Add(new GradientStop(Color.FromArgb(0, g.R, g.G, g.B), 1));
        r["Halo"] = halo;
        Find<Path>("Mark").Data = Geometry.Parse(mark); Find<Path>("TopperShape").Data = Geometry.Parse(top);
        Find<UIElement>("FlowerHeart").Visibility = spirit == "Blossom" ? Visibility.Visible : Visibility.Collapsed;
        DressUp();
    }
    string SettingsFile { get { return System.IO.Path.Combine(dir, "settings.txt"); } }
    void LoadSettings()
    {
        try
        {
            foreach (string line in File.ReadAllLines(SettingsFile))
            {
                int i = line.IndexOf('='); if (i < 0) continue;
                string k = line.Substring(0, i), v = line.Substring(i + 1);
                if (k == "creature") creature = v; else if (k == "spirit") spirit = v; else if (k == "hat") wearHat = v == "True"; else if (k == "size") size = v; else if (k == "corner") corner = v;
                else if (k == "quiet") quiet = v == "True";
                else if (k == "x") savedX = double.Parse(v, CultureInfo.InvariantCulture);
                else if (k == "y") savedY = double.Parse(v, CultureInfo.InvariantCulture);
            }
        }
        catch (IOException) { } catch (FormatException) { corner = "Right"; }
    }
    void SaveSettings()
    {
#if !SNAP
        try
        {
            File.WriteAllLines(SettingsFile, new[] { "creature=" + creature, "spirit=" + spirit, "hat=" + wearHat, "size=" + size, "corner=" + corner, "quiet=" + quiet,
                "x=" + savedX.ToString(CultureInfo.InvariantCulture), "y=" + savedY.ToString(CultureInfo.InvariantCulture) });
        }
        catch (IOException) { }
#endif
    }
    // "Start with Windows" is just a copy of the shortcut in your Startup folder.
    static string StartupLink { get { return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Biscuit.lnk"); } }
    bool AutoStart
    {
        get { return File.Exists(StartupLink); }
        set { if (value) File.Copy(System.IO.Path.Combine(dir, "Biscuit.lnk"), StartupLink, true); else File.Delete(StartupLink); }
    }

    [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
    [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);

#if SNAP
    void Shot(string name)
    {
        UpdateLayout();
        var v = new DrawingVisual();
        using (var d = v.RenderOpen())
        {
            var r = new Rect(0, 0, root.ActualWidth, root.ActualHeight);
            d.DrawRectangle(Brushes.White, null, r); d.DrawRectangle(new VisualBrush(root) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top, ViewboxUnits = BrushMappingMode.Absolute, Viewbox = r }, null, r);
        }
        var b = new System.Windows.Media.Imaging.RenderTargetBitmap((int)root.ActualWidth * 2, (int)root.ActualHeight * 2, 192, 192, PixelFormats.Pbgra32);
        b.Render(v);
        var e = new System.Windows.Media.Imaging.PngBitmapEncoder(); e.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(b));
        using (var f = File.Create(System.IO.Path.Combine(dir, name + ".png"))) e.Save(f);
    }
    public void RunSnaps()
    {
        size = "Large"; ApplySize();
        var steps = new Queue<Action>(new Action[] {
            delegate { Shot("1hello"); PetMe(); }, delegate { Shot("2pet"); HideBubble(); wearHat = false; DressUp(); Nap(); }, delegate { }, delegate { }, delegate { Shot("3nap"); Wake(); Say(Cheers[6], 9); }, delegate { },
            delegate { Shot("4moon"); spirit = "Ember"; ApplySpirit(); Say(Cheers[8], 9); }, delegate { Shot("5ember"); spirit = "Moss"; ApplySpirit(); HideBubble(); },
            delegate { Shot("6moss"); spirit = "Tide"; ApplySpirit(); }, delegate { Shot("7tide"); Close(); } });
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
        t.Tick += delegate { if (steps.Count > 0) steps.Dequeue()(); }; t.Start();
    }
#endif

    public static void Run(string folder)
    {
        dir = folder;
        RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly; // cheaper than the GPU for a small see-through window
#if SNAP
        var p = new Pet(); p.Loaded += delegate { p.RunSnaps(); }; new Application().Run(p);
#else
        bool first;
        using (var one = new Mutex(true, "BiscuitDesktopCat", out first)) { if (first) new Application().Run(new Pet()); }
#endif
    }
}
