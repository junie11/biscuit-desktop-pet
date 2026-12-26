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
using Ellipse = System.Windows.Shapes.Ellipse;
using Path = System.Windows.Shapes.Path;
using Shape = System.Windows.Shapes.Shape;
using System.Windows.Threading;

public class Pet : Window
{
    const string Version = "1.3"; // setup and the menu show this

    static readonly string[] Cheers = {
        "You're doing great.", "One step at a time.", "I like hanging out with you.",
        "Psst. Unclench your jaw.", "Sip of water?", "Shoulders down. There you go.",
        "I believe in you, and I'm half {me}, so that's rare.", "Look out a window for a second.",
        "That last bit looked hard. You did it anyway.", "Purrrrrr.",
        "If you need a break, I'm an expert.", "You've got this.",
        "I read that too. No idea.", "Small progress is still progress.",
        "Big stretch! Your turn.", "Just checking on you.",
        "Blink a few times. Feels nice.", "Future you says thanks.", "Good work deserves a snack."
    };
    static readonly string[] Holiday = {
        "Do you like my hat?", "Happy holidays, human.", "I did not touch the tree. Much.", "Cocoa break?"
    };
    static readonly string[] Meows = {
        "How are you doing?", "How's your day going?", "Feeling okay?", "Doing alright over there?",
        "You look nice today.", "You're so good at this.", "You're a smart cookie.", "You make this look easy."
    };
    // Friendship grows as you pet and play with it, and never shrinks. Each level has its own sweet words.
    static readonly string[] Levels = { "New friends", "Good friends", "Great friends", "Best friends" };
    static readonly int[] LevelAt = { 0, 10, 35, 80 };   // points needed
    const int DailyPoints = 10;                          // so it takes days, not one busy minute
    static readonly string[][] Sweet = {
        new[] { "I like you!", "It's nice to meet you.", "I think we'll get along." },
        new[] { "I like you a lot!", "I'm glad you're here.", "You give good pets." },
        new[] { "I love you!", "I'm lucky you're my human.", "You make my day." },
        new[] { "I love you lots!", "You're my favorite human.", "Best friends forever." }
    };
    static readonly string[] LevelUp = { "", "We're good friends now!\nI like you a lot!", "We're great friends now.\nI love you!", "We're best friends!\nI love you lots!" };
    static readonly string[] Pats = { "Purrrr.", "Yes, right there.", "Mrrp!", "More, please.", "Best day ever.", "Hehe." };

    readonly Random rng = new Random();
    static string dir;
    FrameworkElement root; Canvas cat, fx; Grid bubble; TextBlock text;
    RotateTransform tail, tilt, earL, earR; ScaleTransform breath; TranslateTransform bob, look, topperBob;
    UIElement eyesOpen, eyesHappy, eyesSleep, hat;

    string creature = "Cat", spirit = "Moon", size = "Medium", corner = "Right"; bool quiet, wearHat = true; Color accent; double savedX, savedY;
    bool asleep, happy; string act; DateTime actStart, nextAct, nextMeow, nextPatWords, nextPoint;
    bool pressed, dragging; Point grab; int lastLine = -1, lastMeow = -1, lastSweet = -1, friendship, pointsToday; string pointsDay = "";
    IntPtr hwnd, previous; static EventWaitHandle showAgain = null;
    DateTime nextTwirl, nextBlink, nextSwish, nextEar, nextWords, nextNap, napEnd, nextZ, nextPlace, nextMote, happyEnd, bubbleEnd, hiddenUntil = DateTime.MaxValue;

    T Find<T>(string n) where T : class { return root.FindName(n) as T; }
    DateTime In(double lo, double hi) { return DateTime.Now.AddSeconds(lo + rng.NextDouble() * (hi - lo)); }

    public Pet()
    {
        using (Stream s = File.OpenRead(System.IO.Path.Combine(dir, "cat.xaml")))
            root = (FrameworkElement)XamlReader.Load(s);
        cat = Find<Canvas>("Cat"); fx = Find<Canvas>("Fx"); bubble = Find<Grid>("Bubble"); text = Find<TextBlock>("BubbleText");
        tail = Find<RotateTransform>("TailTurn"); tilt = Find<RotateTransform>("HeadTilt");
        Find<UIElement>("Collar").RenderTransform = Find<UIElement>("Head").RenderTransform; // the collar moves with the head
        earL = Find<RotateTransform>("EarL"); earR = Find<RotateTransform>("EarR");
        breath = Find<ScaleTransform>("Breath");
        bob = Find<TranslateTransform>("HeadBob"); look = Find<TranslateTransform>("Look");
        Find<UIElement>("PupilL").RenderTransform = Find<UIElement>("PupilR").RenderTransform = look; // a glance: the eye moves a little, and the pupil as much again inside it
        topperBob = Find<TranslateTransform>("TopperBob");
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
        nextAct = In(40, 90); nextTwirl = In(600, 900); nextMeow = In(600, 1200); nextBlink = In(2, 5); nextSwish = In(15, 30); nextEar = In(8, 20);
        nextWords = In(600, 1200); nextNap = In(900, 1800); nextPlace = In(30, 30);
        var life = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        life.Tick += delegate { Tick(); };
        life.Start();
        var eyes = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(125) };
        eyes.Tick += delegate { Breathe(); FollowCursor(); };
        eyes.Start();
        water = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
        water.Tick += delegate { Drift(); };
        if (creature == "Axolotl") water.Start();
        Say(DateTime.Now.Month == 12 && wearHat ? "Hi! I'm Biscuit. Do you like my hat?" : "Hi! I'm Biscuit. Click to pet me.", 7);
    }

    void Tick()
    {
        DateTime now = DateTime.Now;
        bool openedAgain = showAgain != null && showAgain.WaitOne(0); // someone opened Biscuit while it was already running
        if (!IsVisible) { if (openedAgain || now > hiddenUntil) { hiddenUntil = DateTime.MaxValue; Show(); Place(); } return; }
        if (bubble.Visibility == Visibility.Visible && now > bubbleEnd) HideBubble();
        if (happy && now > happyEnd) { happy = false; ShowEyes(); }
        if (now > nextPlace) { nextPlace = In(30, 30); if (!pressed) Place(); DressUp(); }
        if (now > nextMote && SystemParameters.ClientAreaAnimation) { nextMote = In(6, 14); FloatMote(); }
        if (asleep)
        {
            if (now > napEnd) Wake();
            else if (now > nextZ && (!Nimble || lying >= NodTime)) { nextZ = In(2.2, 3); FloatZ(); }
            return;
        }
        bool move = SystemParameters.ClientAreaAnimation;
        if (now > nextBlink && act == null && lying <= 0 && !happy && glow <= 0) { nextBlink = In(2.5, 7); if (move) StartBlink(); }
        if (now > nextSwish) { nextSwish = creature == "Cat" ? In(50, 110) : In(6, 16); if (move && creature == "Cat") LazyFlick(); else if (move && Fox) Keys(tail, RotateTransform.AngleProperty, .45, 0, 10, -8, 7, 0); } // the axolotl's tail drifts instead
        if (now > nextEar && glow <= 0) { nextEar = In(12, 35); if (move && Nimble) Keys(rng.Next(2) == 0 ? earL : earR, RotateTransform.AngleProperty, .09, 0, 9, -3, 7, 0); }
        if (now > nextWords) { nextWords = In(600, 1200); if (!quiet) SayNice(); }
        // A paw lick every few minutes and, more rarely, a twirl; never one right after the other.
        if (now > nextTwirl && act == null) { nextTwirl = In(600, 900); if (nextAct < In(60, 60)) nextAct = In(60, 120); if (move && !happy && !pressed) StartAct("twirl"); }
        if (now > nextAct && nextTwirl < In(60, 60)) nextAct = In(120, 180);
        if (now > nextAct) { nextAct = In(180, 480); if (move && !happy && !pressed) StartAct("lick"); }
        if (now > nextMeow && act == null) { nextMeow = In(1200, 2400); if (move && !happy && !pressed) StartAct("meow"); }
        if (now > nextNap && !happy && act == null) Nap();
    }

    void Nap()
    {
        StopAct(); CalmFace(); asleep = true; waiting = null; napEnd = In(150, 300); nextZ = In(1, 1); HideBubble();
        if (Nimble) LieDown(); else Glide(tilt, RotateTransform.AngleProperty, 7, .9);
        ShowEyes();
    }
    void Wake()
    {
        asleep = false; nextNap = In(900, 1800);
        if (lying > 0) { lying = Math.Min(lying, LieTime); LieDown(); } else Glide(tilt, RotateTransform.AngleProperty, 0, .4);
        ShowEyes();
    }

    // The cat and fox nap on their bellies. "lying" counts seconds: down on the floor by LieTime, eyes closing from ShutAt to NodTime.
    // They take their time, sinking slowly while their eyes grow heavy. "drowsy" is how far they have closed (0 to 1).
    // Waking runs it back to 0, sitting up.
    const double LieTime = 4.4, ShutAt = .5, NodTime = 4.5;
    double lying, drowsy; bool lieMoving; DateTime lieLast; string waiting; bool lieReady;
    static readonly double[,] TailNap = { { 114, 147 }, { 137, 149 }, { 155, 146 }, { 167, 135 }, { 169, 115 } };
    void LieDown()
    {
        if (!SystemParameters.ClientAreaAnimation) { lying = asleep ? NodTime : 0; drowsy = 0; LiePose(); return; }
        if (lieMoving) return;
        lieMoving = true; lieLast = DateTime.Now; CompositionTarget.Rendering += LieFrame;
    }
    void LieFrame(object s, EventArgs e)
    {
        double dt = Math.Max(0, Math.Min(.1, (DateTime.Now - lieLast).TotalSeconds)); lieLast = DateTime.Now;
        lying = asleep ? Math.Min(NodTime, lying + dt) : Math.Max(0, lying - .93 * LieTime * dt); // up again in about a second
        if (!asleep) drowsy = lying > 0 ? Math.Max(0, drowsy - 3 * dt) : 0;
        LiePose();
        if (asleep ? lying < NodTime : lying > 0) return;
        lieMoving = false; CompositionTarget.Rendering -= LieFrame; ShowEyes();
        string next = waiting; waiting = null; if (next != null) StartAct(next);
    }
    void SitUpNow() { if (asleep) Wake(); if (lying <= 0) return; lying = drowsy = 0; LiePose(); }
    void LiePose()
    {
        double k = Ease(lying / LieTime), melt = Clamp((k - .12) / .5);
        if (!lieReady)
        {
            lieReady = true; tilt.BeginAnimation(RotateTransform.AngleProperty, null);
            Find<UIElement>("Stand").Visibility = Find<UIElement>("NapPaws").Visibility = Visibility.Visible;
            Find<UIElement>("Legs").Visibility = Find<UIElement>("Bib").Visibility = Visibility.Collapsed;
        }
        Find<UIElement>("Body").Opacity = 1 - melt;
        Find<Path>("Trunk").StrokeThickness = 49 + 3 * k;
        Find<Path>("Trunk").Data = Geometry.Parse(N("M{0:0.00},{2:0.00} L{1:0.00},{2:0.00}", 80 - 8 * k, 80.01 + 38 * k, 118 + 14 * k));
        Find<UIElement>("Haunch").Opacity = .5 * Clamp((k - .6) / .4);
        Find<UIElement>("NapPawL").RenderTransform = new TranslateTransform(-13 * k, 0); Find<UIElement>("NapPawR").RenderTransform = new TranslateTransform(-25 * k, 0);
        var pose = new Point[5]; for (int i = 0; i < 5; i++) pose[i] = new Point(TailNap[i, 0], TailNap[i, 1]);
        collarDrop = CollarDrop * (1 - k); // snug under the chin while lying down
        MoveTail(pose, k, SitFat - 4.5 * k, 0); Collar(-CollarEnd + (CollarEnd + 14) * k, CollarEnd + (37 - CollarEnd) * k, 0, true); // its end tucks under the cheek fur
        var go = Find<TranslateTransform>("HeadGo"); go.X = -18 * k; go.Y = (Fox ? 42 : 47) * k; tilt.Angle = -4 * k;
        if (asleep) drowsy = Smooth((lying - ShutAt) / (NodTime - ShutAt));
        Lids(drowsy, false);
        if (lying > 0) return;

        lieReady = false; SitTail(); Find<UIElement>("Body").Opacity = 1; tilt.Angle = 0; go.X = go.Y = 0;
        Find<Path>("Trunk").StrokeThickness = 49; Find<UIElement>("Stand").RenderTransform = Transform.Identity;
        Find<UIElement>("Stand").Visibility = Find<UIElement>("NapPaws").Visibility = Visibility.Collapsed;
        Find<UIElement>("Legs").Visibility = Find<UIElement>("Bib").Visibility = Visibility.Visible;
    }
    void ShowEyes()
    {
        bool shut = asleep && (!Nimble || lying >= NodTime) || act == "lick";
        bool glad = glow >= 1 || happy && !SystemParameters.ClientAreaAnimation; // until then the eyelids are still on their way
        eyesOpen.Visibility = !shut && !glad ? Visibility.Visible : Visibility.Hidden;
        eyesHappy.Visibility = glad ? Visibility.Visible : Visibility.Hidden;
        eyesSleep.Visibility = shut && !glad ? Visibility.Visible : Visibility.Hidden;
    }

    // ---------- moves for the cat and fox: "meow", "twirl" and, for the cat only, "lick", each a pose worked out from the time since it began ----------
    const double MeowTime = 1.4, BarkTime = 1.45, LiftTime = .5, OneLick = .75, LickTime = LiftTime + 5 * OneLick, RiseTime = .65, WalkTime = 4.2, SitTime = .9, TwirlTime = RiseTime + WalkTime + SitTime;
    void StartAct(string name)
    {
        if (!Nimble || act != null || Fox && name == "lick") return; // licking a paw is a cat thing
        if (asleep) Wake();
        if (lying > 0) { waiting = name; return; } // sit up first
        CalmFace(); act = name; actStart = DateTime.Now; ShowEyes(); HideBubble();
        tilt.BeginAnimation(RotateTransform.AngleProperty, null); // a finished animation would hold the head still
        if (name == "meow") foreach (var a in new[] { earL, earR, tail }) a.BeginAnimation(RotateTransform.AngleProperty, null);
        if (nextSwish < In(3, 3)) nextSwish = creature == "Cat" ? In(25, 50) : In(3, 6); if (nextEar < In(3, 3)) nextEar = In(3, 6);
        if (name == "meow" && !quiet)
        {
            int i; do i = rng.Next(Meows.Length); while (i == lastMeow);
            if (rng.Next(4) == 0) Say(SweetWords(), 6); else { lastMeow = i; Say(Meows[i], 6); }
            if (nextWords < In(300, 300)) nextWords = In(300, 600); // not two messages close together
        }
        if (name == "lick")
        {
            Find<UIElement>("Lick").Visibility = Visibility.Visible;
            Find<UIElement>("PawL").Opacity = Find<UIElement>("FoxPawL").Opacity = Find<UIElement>("ToesL").Opacity = 0;
        }
        Pose(0);
        CompositionTarget.Rendering += ActFrame; // drawn in step with the screen, so it stays smooth
    }
    void ActFrame(object s, EventArgs e)
    {
        double t = (DateTime.Now - actStart).TotalSeconds;
        if (t < 0 || t > (act == "lick" ? LickTime + LiftTime : act == "meow" ? Fox ? BarkTime : MeowTime : TwirlTime) || !IsVisible) StopAct(); else Pose(t);
    }
    void Pose(double t) { if (act == "lick") LickPose(t); else if (act == "meow") MeowPose(t); else TwirlPose(t); }
    void StopAct()
    {
        if (act == null) return;
        act = null; CompositionTarget.Rendering -= ActFrame; tilt.Angle = 0;
        Find<UIElement>("Lick").Visibility = Visibility.Collapsed;
        Find<UIElement>("PawL").Opacity = Find<UIElement>("FoxPawL").Opacity = Find<UIElement>("ToesL").Opacity = 1;
        if (twirling) EndTwirl();
        Find<UIElement>("Meow").Visibility = Visibility.Collapsed; Ruff(0, 0); PurrFace(0, 0); ChinUp(0);
        tail.Angle = 0;
        ShowEyes();
    }
    static double Clamp(double v) { return Math.Max(0, Math.Min(1, v)); }
    static double Ease(double v) { v = Clamp(v); return v * v * v * (v * (6 * v - 15) + 10); }
    static string N(string f, params object[] v) { return string.Format(CultureInfo.InvariantCulture, f, v); }
    static readonly Geometry HeadShape = Geometry.Parse("M34.4,68.74 A46,36 0 1 1 125.6,68.74 Q127.6,75.5 131.2,80.2 Q127.4,81.6 123.4,81 Q124.2,84 123,87.4 Q119.6,88.2 116.8,87.4 Q116.6,90.2 114.8,92.8 Q109.6,95.4 101,98.7 A46,39 0 0 1 59,98.7 Q50.4,95.4 45.2,92.8 Q43.4,90.2 43.2,87.4 Q40.4,88.2 37,87.4 Q35.8,84 36.6,81 Q32.6,81.6 28.8,80.2 Q32.4,75.5 34.4,68.74 Z"); // the same outline as CatHead
    static readonly Geometry MochiPaw = Geometry.Parse("M-6.25,0 L6.25,0 C10.21,0 12.01,-2.39 12.01,-6.15 C12.01,-12.98 7.45,-17.08 0,-17.08 C-7.45,-17.08 -12.01,-12.98 -12.01,-6.15 C-12.01,-2.39 -10.21,0 -6.25,0 Z"); // a small paw to walk on: a soft dome with a flat base
    static readonly string[] FaceParts = { "Mark", "Muzzle", "Dots", "CatNose", "CatMouth", "Meow", "EyeL", "EyeR", "HappyL", "HappyR", "WhiskL", "WhiskR", "FoxMask", "FoxSnout", "Tabby", "CircletCharm", "PinkMark", "Jewel" };
    static readonly double[] FaceX = { 80, 80, 80, 80, 80, 80, 62, 98, 62, 98, 50, 110, 80, 80, 80, 80, 80, 80 };
    // The tail's centre line from root to tip: where it lies when sitting, and (behind the hips, to the side, height) when standing.
    static readonly double[,] TailSit = { { 98, 147 }, { 122, 147.5 }, { 141.5, 134 }, { 146, 108.5 }, { 151, 74 } };
    static readonly double[,] TailUp = { { -34.4, 0, 112 }, { -50.4, 16, 104 }, { -58.4, 30, 84 }, { -52.4, 34, 64 }, { -60.4, 46, 40 } };
    static readonly double[,] FoxSit = { { 100, 148 }, { 127, 147 }, { 145, 131 }, { 147, 104 }, { 146, 71 } };
    static readonly Geometry FoxHead = Geometry.Parse("M80,28 C107,28 125,41 127.5,61 C128.3,68 131.5,75 137,80.6 Q136.4,85 130.8,86.6 Q133.2,89 132.8,92 Q127.6,93.4 122.6,92.8 Q124,95 123.2,97.4 Q118.4,98.2 113.6,97.2 C110.5,98.8 107.3,100.1 104,101 C96,103.5 88,104.5 80,104.5 C72,104.5 64,103.5 56,101 C52.7,100.1 49.5,98.8 46.4,97.2 Q41.6,98.2 36.8,97.4 Q36,95 37.4,92.8 Q32.4,93.4 27.2,92 Q26.8,89 29.2,86.6 Q23.6,85 23,80.6 C28.5,75 31.7,68 32.5,61 C35,41 53,28 80,28 Z");
    double SitFat { get { return Fox ? 21.5 : 18.5; } }
    bool twirling;
    // The sitting cat's lazy tail flick: one slow wave that starts at the base and ripples up to the tip. The tail has no joints;
    // it bends as a single smooth curve, hardly at all near the base and more and more toward the tip.
    const double Wave = 3.4, WaveLag = 1, LazyTime = Wave + WaveLag;
    double flick = -1; DispatcherTimer lazy; DateTime lazyStart; // flick: seconds since it began, or -1
    // How far the tail has turned at s, which runs from 0 (base) to 1 (tip).
    double TailTurn(double s) { return flick < 0 ? 0 : 46 * Math.Pow(s, 1.7) * Glides((flick - WaveLag * s) / Wave, 0, 1, .38, -.85, .60, .25, .80, 0); }
    Point[] Swayed(Point[] p, double much)
    {
        const int n = 24; var q = new Point[n + 1]; q[0] = p[0];
        for (int i = 1; i <= n; i++) q[i] = q[i - 1] + Turned(Along(p, (double)i / n) - Along(p, (i - 1.0) / n), much * TailTurn((i - .5) / n));
        return q;
    }
    void LazyFlick()
    {
        if (lazy == null) { lazy = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(25) }; lazy.Tick += delegate { LazyPose((DateTime.Now - lazyStart).TotalSeconds); }; }
        if (lazy.IsEnabled) return;
        lazyStart = DateTime.Now; lazy.Start();
    }
    void LazyPose(double t)
    {
        bool over = t < 0 || t > LazyTime || creature != "Cat"; if (over && lazy != null) lazy.Stop();
        flick = over ? -1 : t;
        if (!twirling && !lieReady) MoveTail(new Point[5], 0, SitFat, 0); // otherwise that move draws the tail, starting from here
    }
    // Glides from 0 at "start" to a (at ta), b (at tb), c (at tc) and d (at 1), easing in and out of each.
    static double Glides(double u, double start, double a, double ta, double b, double tb, double c, double tc, double d)
    {
        return u <= ta ? a * Ease((u - start) / (ta - start)) : u <= tb ? a + (b - a) * Ease((u - ta) / (tb - ta)) : u <= tc ? b + (c - b) * Ease((u - tb) / (tc - tb)) : c + (d - c) * Ease((u - tc) / (1 - tc));
    }
    // The cat's collar follows the lower edge of its head. from, to and tagAt are angles: 0 is under the chin, plus is to the right.
    double collarDrop = 4; const double CollarDrop = 4, CollarEnd = 35.5; // how far below the head it hangs, and where it ends at the shoulders while sitting
    void Collar(double from, double to, double tagAt, bool tag)
    {
        Point t = Neck(tagAt); Find<Path>("RingEdge").Data = Find<Path>("RingBand").Data = null; Find<UIElement>("Collar").Clip = Find<UIElement>("CollarTag").Clip = null;
        Find<Path>("CollarEdge").Data = Around(from - .9, to + .9, 0); Find<Path>("CollarBand").Data = Around(from, to, 0);
        Find<Path>("StitchTop").Data = Around(from + 1, to - 1, -2); Find<Path>("StitchLow").Data = Around(from + 1, to - 1, 2);
        var charm = Find<UIElement>("CollarTag"); charm.RenderTransform = new TranslateTransform(t.X, t.Y + 2.4 - 6 * (1 - collarDrop / CollarDrop)); charm.Visibility = tag ? Visibility.Visible : Visibility.Hidden;
    }
    // While it walks around, the collar is a real ring around the neck: its ends go up under the cheeks, the stitches travel
    // around with the body and the bell stays at the throat, so it swings to the side and then out of sight behind the neck.
    // up blends from the sitting collar (0) to the ring (1); turn is how far the body has turned, in radians.
    void Ring(double up, double turn)
    {
        double side = Math.Sin(turn), lean = side * (1.5 - .5 * side * side), deg = turn * 180 / Math.PI;
        Find<Path>("CollarEdge").Data = Find<Path>("CollarBand").Data = null;
        Find<Path>("RingEdge").Data = Band(1 + .9 / CollarEnd, 4.2, up, lean); Find<Path>("RingBand").Data = Band(1, 3.4, up, lean);
        Find<Path>("StitchTop").Data = Stitches(-2, 36, up, lean, turn); Find<Path>("StitchLow").Data = Stitches(2, 39, up, lean, turn);

        Point sit = Neck(0), ring = OnRing(turn, lean); ring.Y += 2.5 * side * side;
        var t = new Point(sit.X + (ring.X - sit.X) * up, sit.Y + (ring.Y - sit.Y) * up + 2.4);
        var charm = Find<UIElement>("CollarTag"); charm.RenderTransform = new TranslateTransform(t.X, t.Y);
        double away = Math.Min(deg, 360 - deg), behind = Ease((away - 80) / 15);
        charm.Visibility = away < 145 ? Visibility.Visible : Visibility.Hidden;
        charm.Clip = behind <= 0 ? null : Without(new EllipseGeometry(new Point(80 + (StandHalf - 18) * side - 9 * (1 - behind) * Math.Sign(side) - t.X, 131 - StandChest - t.Y), StandChest, StandChest)); // the chest hides it
        bool back = Math.Cos(turn) < -.8; var all = Find<UIElement>("Collar");
        Panel.SetZIndex(all, back ? 1 : 0); all.Clip = back ? Without(HeadShape) : null; // seen from behind it lies over the body, but still under the head
    }
    static Geometry Without(Geometry hole) { return new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(new Rect(-300, -300, 760, 760)), hole); }
    static Point OnRing(double angle, double lean) { return new Point(80 + 3 * lean + 24.5 * Math.Sin(angle), 94 + 12.6 * Math.Cos(angle) + 3.5 * lean * Math.Sin(angle)); }
    // A point on the collar: u runs from -1 (left end) to 1 (right end), wide from its upper edge (minus) to its lower one (plus).
    Point OnCollar(double u, double wide, double up, double lean)
    {
        Point sit = Neck(CollarEnd * u), ring = OnRing(u * Math.PI / 2, lean); Vector outward = sit - new Point(80, 64 + collarDrop); outward.Normalize(); sit += outward * wide;
        return new Point(sit.X + (ring.X - sit.X) * up, sit.Y + (ring.Y + wide - sit.Y) * up);
    }
    Geometry Band(double end, double half, double up, double lean)
    {
        var shape = new StreamGeometry();
        using (var g = shape.Open())
        {
            g.BeginFigure(OnCollar(-end, -half, up, lean), true, true);
            for (int i = 1; i <= 40; i++) g.LineTo(OnCollar(end * (i / 20.0 - 1), -half, up, lean), true, true);
            for (int i = 40; i >= 0; i--) g.LineTo(OnCollar(end * (i / 20.0 - 1), half, up, lean), true, true);
        }
        return shape;
    }
    // count stitches go all the way around the neck; only the ones on the near side are drawn.
    Geometry Stitches(double wide, int count, double up, double lean, double turn)
    {
        double end = 1 - 1 / CollarEnd, gap = 4.0 / count, moved = turn / (Math.PI / 2) / gap; moved -= Math.Floor(moved);
        var shape = new StreamGeometry();
        using (var g = shape.Open())
            for (double u = -end + gap * (moved - 1); u < end; u += gap)
            {
                double from = Math.Max(u, -end), to = Math.Min(u + gap / 2, end); if (to - from < .002) continue;
                g.BeginFigure(OnCollar(from, wide, up, lean), false, false); g.LineTo(OnCollar(to, wide, up, lean), true, false);
            }
        return shape;
    }
    // A curve around the neck. "wide" moves it toward the lower edge of the collar (plus) or the upper one (minus).
    Geometry Around(double from, double to, double wide)
    {
        Point a = Neck(from), b = Neck(to), mid = new Point(80, 64 + collarDrop); a += (a - mid) * (wide / (a - mid).Length); b += (b - mid) * (wide / (b - mid).Length);
        return Geometry.Parse(N("M{0:0.00},{1:0.00} A{4:0.00},{5:0.00} 0 0 0 {2:0.00},{3:0.00}", a.X, a.Y, b.X, b.Y, 48.6 + wide, 38.6 + wide));
    }
    Point Neck(double degrees) { double a = degrees * Math.PI / 180; return new Point(80 + 48.6 * Math.Sin(a), 64 + collarDrop + 38.6 * Math.Cos(a)); }
    void SitTail()
    {
        collarDrop = CollarDrop; MoveTail(new Point[5], 0, SitFat, 0); Collar(-CollarEnd, CollarEnd, 0, true);
    }
    // k moves the tail from where it lies when sitting (0) to the given pose (1).
    void MoveTail(Point[] pose, double k, double fat, double edge)
    {
        var sit = Fox ? FoxSit : TailSit; var p = new Point[5];
        for (int i = 0; i < 5; i++) p[i] = new Point(sit[i, 0] + (pose[i].X - sit[i, 0]) * k, sit[i, 1] + (pose[i].Y - sit[i, 1]) * k);
        DrawTail(flick < 0 ? p : Swayed(p, 1 - Clamp(k)), fat, edge);
    }
    void DrawTail(Point[] p, double fat, double edge)
    {
        var tail = Find<Path>(Fox ? "FoxTail" : "CatTail"); tail.Data = Fox ? Plume(p, fat) : FurPlume(p, fat); tail.StrokeThickness = edge;
        if (!Fox) return;
        // The pale tip is the same shape again, showing only beyond a zigzag across the tail.
        var zig = new StreamGeometry();
        using (var g = zig.Open())
        {
            Point end = Along(p, 1); Vector on = end - Along(p, .9); on.Normalize(); var across = new Vector(-on.Y, on.X);
            g.BeginFigure(end + on * 22 - across * 45, true, true);
            g.LineTo(Edge(p, fat, .64, -2.2), true, false);
            for (int i = 0; i <= 6; i++) g.LineTo(Edge(p, fat, i % 2 == 0 ? .69 : .59, -1.2 + .4 * i), true, false);
            g.LineTo(Edge(p, fat, .64, 2.2), true, false); g.LineTo(end + on * 22 + across * 45, true, false);
        }
        var tip = Find<Path>("FoxTip"); tip.Data = tail.Data; tip.Clip = zig;
    }

    // Stand up, walk one small circle, sit down. Everything is placed from one turning angle, so nothing jumps:
    // side = 1 facing right, -1 facing left; front = 1 facing you, -1 facing away.
    void TwirlPose(double t)
    {
        double up = Ease(t / RiseTime) * Ease((TwirlTime - t) / SitTime);
        double walk = Clamp((t - RiseTime * .7) / (WalkTime + RiseTime * .3 + SitTime * .25));
        double a = 2 * Math.PI * (walk * walk * (3 - 2 * walk)), side = Math.Sin(a), front = Math.Cos(a);
        double pace = Clamp(5.5 * walk * (1 - walk)), step = 6 * a;
        double x = 80 + 11 * (1 - front), y = 4 * side - 2 * (1 - front), hop = -1.2 * pace * (1 - Math.Cos(2 * step)) / 2;

        if (!twirling) { twirling = true; Find<UIElement>("Stand").Visibility = Visibility.Visible; }
        // The sitting body narrows and melts into the standing one, which is already there behind it.
        Find<UIElement>("Body").Opacity = 1 - Clamp((up - .25) / .6); breath.ScaleX = 1 - .22 * up;
        Panel.SetZIndex(Find<UIElement>("Stand"), front < -.8 ? 1 : 0); // over the head only once the face has turned away
        Find<Path>("Trunk").StrokeThickness = 0; Find<Path>("Trunk").Data = Pear(new Point(x + StandHalf * side, 134 - StandChest + y + hop), StandChest, new Point(x - StandHalf * side, 136 - StandRump + y + hop), StandRump);
        double bib = (front > 0 ? 7 + 15 * front : 7 * Clamp(1 + front / .5)) / 19.2;
        Find<UIElement>("Bib").RenderTransform = new MatrixTransform(bib, 0, 0, 1, x + 39.5 * side - 80 * bib, y + hop);
        Leg("FL", 23.5, -18, x, y, side, front, step, pace); Leg("FR", 23.5, 18, x, y, side, front, step + Math.PI, pace);
        Leg("BL", -23.5, -18, x, y, side, front, step + Math.PI, pace); Leg("BR", -23.5, 18, x, y, side, front, step, pace);

        var pose = new Point[5];
        for (int i = 0; i < 5; i++)
        {
            double sway = i * 1.6 * pace * Math.Sin(step / 2) + Flick(t, i), lean = TailUp[i, 1] * (front > 0 ? front : .3 * front);
            pose[i] = new Point(x + TailUp[i, 0] * side + lean + sway, TailUp[i, 2] + y + hop);
        }
        MoveTail(pose, up, SitFat - 1.5 * up, 1.4 * Clamp(-front * 1.5));
        Panel.SetZIndex(Find<UIElement>("SitTail"), front < 0 ? 2 : 0);

        var go = Find<TranslateTransform>("HeadGo"); go.X = x - 80 + 18 * side; go.Y = y + hop + 3 * up;
        tilt.Angle = 2 * pace * Math.Sin(step / 2);
        // It calls out once, as it sets off.
        double open = Fox ? Snap(t - .7) : OpenMouth(t - .55, 1.25);
        go.Y -= 2.5 * open; PurrFace(Clamp(Math.Min(t, TwirlTime - t) / .22), Fox ? 0 : open);
        if (Fox) Ruff(Ease(t / .3) * Ease((TwirlTime - t) / .3), open);
        // The head keeps looking your way for as long as it can, then turns past quickly.
        double deg = a * 180 / Math.PI, d = Math.Min(deg, 360 - deg);
        double yaw = (deg <= 180 ? 1 : -1) * (15 * Ease(d / 75) + 120 * Ease((d - 100) / 58)); TurnFace(yaw);
        if (!Fox) Ring(up, a);
    }
    // Three quick tail flicks per twirl. Each runs up the tail, so the tip follows last and swings furthest.
    static readonly double[] FlickAt = { 1.65, 2.7, 3.75 }, FlickReach = { 0, 1, 5, 14, 24 };
    static double Flick(double t, int joint)
    {
        double sum = 0;
        foreach (double at in FlickAt)
        {
            double u = (t - at - .05 * joint) / .7; if (u <= 0 || u >= 1) continue;
            double fade = Math.Sin(Math.PI * u); sum += fade * fade * Math.Sin(3 * Math.PI * u);
        }
        return FlickReach[joint] * sum;
    }
    // Eyelids. The eye itself never changes: an upper and a lower lid slide over it until their two lines meet on the closed-eye line.
    // shut runs from 0 (open) to 1 (closed); happily picks the ^ line of happy eyes instead of the sleepy one.
    void Lids(double shut, bool happily)
    {
        if (act != null || asleep || glow > 0) { look.X *= .82; look.Y *= .82; } // closed eyes sit in the middle, so drift back there
        LidOf("L", 62, shut, happily); LidOf("R", 98, shut, happily);
    }
    void LidOf(string eye, double mid, double shut, bool happily)
    {
        var ball = Find<Canvas>("Eyeball" + eye); Path upper = Find<Path>("Lid" + eye), lower = Find<Path>("Under" + eye);
        if (shut <= 0) { ball.Clip = null; upper.StrokeThickness = lower.StrokeThickness = 0; return; }
        var size = Find<ScaleTransform>("EyeSize" + eye);
        double rx = 8 * size.ScaleX, ry = 9.5 * size.ScaleY, cy = 64 - .5 * size.ScaleY;        // the open eye
        // Each lid is a curve, y = at + arch * (x / 8)^2, gliding from the edge of the eye to the line where they meet.
        // It keeps its soft roundness for most of the way (k), so half-closed eyes look sleepy and not stern.
        double round = 32 * ry / (rx * rx), meet = happily ? 61 : 67.5, curve = happily ? 6 : -3.5, k = shut * shut * shut;
        double topAt = cy - ry + (meet - cy + ry) * shut, topArch = round + (curve - round) * k;
        double lowAt = cy + ry + (meet - cy - ry) * shut, lowArch = -round + (curve + round) * k;
        double w = rx * Math.Sqrt(2 / (1 + shut + shut * shut)), end = w * w / 64;                                          // where the two curves cross, beside the eye
        var gap = Geometry.Parse(N("M{0:0.00},{1:0.00} Q{2:0.00},{3:0.00} {4:0.00},{1:0.00} L{4:0.00},{5:0.00} Q{2:0.00},{6:0.00} {0:0.00},{5:0.00} Z",
            mid - w, topAt + topArch * end, mid, topAt - topArch * end, mid + w, lowAt + lowArch * end, lowAt - lowArch * end)).Clone();
        gap.Transform = new ScaleTransform(1 / size.ScaleX, 1 / size.ScaleY, mid, 64); ball.Clip = shut < .9 ? gap : Geometry.Empty; // by then the lines cover it
        LidLine(upper, mid, topAt, topArch, rx, ry, cy, shut); LidLine(lower, mid, lowAt, lowArch, rx, ry, cy, shut);
        double full = happily ? 3.4 : 3.2, last = Smooth((shut - .6) / .3), begin = Clamp(shut / .25);
        upper.StrokeThickness = begin * (2.3 + (full - 2.3) * last); lower.StrokeThickness = begin * (1.3 + (full - 1.3) * last);
    }
    // The line along a lid's edge, from one side of the eye to the other.
    void LidLine(Path line, double mid, double at, double arch, double rx, double ry, double cy, double shut)
    {
        double x = 0, far = rx;
        for (int i = 0; i < 12; i++) { double m = (x + far) / 2, y = (at + arch * m * m / 64 - cy) / ry; if (y * y + m * m / (rx * rx) < 1) x = m; else far = m; }
        x += (8 - x) * Smooth((shut - .9) / .1); double end = arch * x * x / 64;
        line.Data = Geometry.Parse(N("M{0:0.00},{1:0.00} Q{2:0.00},{3:0.00} {4:0.00},{1:0.00}", mid - x, at + end, mid, at - end, mid + x));
    }
    static double Smooth(double v) { v = Clamp(v); return v * v * (3 - 2 * v); }
    DateTime blinkStart; bool blinking;
    void StartBlink() { if (blinking) return; blinking = true; blinkStart = DateTime.Now; CompositionTarget.Rendering += BlinkFrame; }
    void BlinkFrame(object s, EventArgs e)
    {
        double t = (DateTime.Now - blinkStart).TotalSeconds; bool over = t < 0 || t > .28 || act != null || asleep || happy || glow > 0;
        if (over) { blinking = false; CompositionTarget.Rendering -= BlinkFrame; if (act == null && !asleep && glow <= 0) Lids(0, false); }
        else Lids(BlinkShut(t), false);
    }
    static double BlinkShut(double t) { return Smooth(t / .09) * Smooth((.28 - t) / .14); }
    // 0 = the usual face, 1 = purring: eyes squeezed happily shut, a wider smile and rosy cheeks.
    void PurrFace(double p, double open)
    {
        double smile = p * (1 - open);
        eyesHappy.Visibility = p >= 1 ? Visibility.Visible : Visibility.Hidden;
        eyesOpen.Visibility = p >= 1 ? Visibility.Hidden : Visibility.Visible;
        Lids(Smooth(p), true);
        Find<Path>("CatMouth").Data = Geometry.Parse(N("M80,79 Q80,{0:0.00} {1:0.00},{2:0.00} M80,79 Q80,{0:0.00} {3:0.00},{2:0.00}", 85 + 3 * smile, 73 - 3 * smile, 84.5 - 1.5 * smile, 87 + 3 * smile));
        Find<Path>("FoxMouth").Data = Geometry.Parse(N("M80,89 Q80,{0:0.00} {1:0.00},{2:0.00} M80,89 Q80,{0:0.00} {3:0.00},{2:0.00}", 95 + 2.5 * smile, 73.5 - 3 * smile, 94.5 - 1.5 * smile, 86.5 + 3 * smile));
    }
    void TurnFace(double yaw)
    {
        double turned = Math.Abs(yaw);
        for (int i = 0; i < FaceParts.Length; i++)
        {
            var e = Find<FrameworkElement>(FaceParts[i]);
            double at = Math.Asin((FaceX[i] - 80) / 46), now = at + yaw * Math.PI / 180, w = Math.Max(0, Math.Cos(now) / Math.Cos(at));
            double left = Canvas.GetLeft(e); if (double.IsNaN(left)) left = 0;
            w = Math.Min(w, 1.06); // the near side does not grow
            e.RenderTransform = new MatrixTransform(w, 0, 0, 1, 80 + 46 * Math.Sin(now) - left - w * (FaceX[i] - left), 0);
        }
        Find<Canvas>("FaceWindow").Clip = Fox ? turned > 40 ? FoxHead : null : turned > .3 ? HeadShape : null; // the cat's whiskers stay inside its cheeks
        Find<Canvas>("FoxMaskWindow").Clip = turned > .3 ? FoxHead : null;
        Find<UIElement>("InnerL").Opacity = Find<UIElement>("InnerR").Opacity = Find<UIElement>("WispsL").Opacity = Find<UIElement>("WispsR").Opacity = Find<UIElement>("FoxInL").Opacity = Find<UIElement>("FoxInR").Opacity = 1 - Clamp((turned - 45) / 50);
        Find<UIElement>("BackFur").Opacity = .55 * Clamp((turned - 85) / 45);
    }
    // The standing body is as round as the sitting one: a chest at the front, a bigger rump behind, and one smooth outline around both.
    const double StandChest = 28, StandRump = 34, StandHalf = 21;
    static Geometry Pear(Point a, double ra, Point b, double rb)
    {
        var shape = new StreamGeometry();
        using (var g = shape.Open())
            for (int i = 0; i < 120; i++)
            {
                double turn = i * Math.PI / 60; var way = new Vector(Math.Cos(turn), Math.Sin(turn));
                Point p = (Vector)a * way + ra > (Vector)b * way + rb ? a + way * ra : b + way * rb;
                if (i == 0) g.BeginFigure(p, true, true); else g.LineTo(p, true, true);
            }
        return shape;
    }
    void Leg(string name, double along, double across, double x, double y, double side, double front, double step, double pace)
    {
        double swing = 6.5 * pace * Math.Sin(step), lift = 4 * pace * Math.Max(0, Math.Cos(step)), near = along * front - across * side;
        double top = x + along * side + across * front, foot = top + (swing + 1.5) * side, ground = 151 + y + .1 * near - lift;
        var fur = ((SolidColorBrush)root.Resources["Fur"]).Color; var dark = ((SolidColorBrush)root.Resources["Tip"]).Color;
        float k = (float)(.75 * Clamp(-near / 16));
        Find<Path>("Shin" + name).Stroke = new SolidColorBrush(fur * (1 - k) + dark * k);
        Find<Path>("Shin" + name).Data = Geometry.Parse(N("M{0:0.00},{1:0.00} L{2:0.00},{3:0.00}", top, 126 + y, foot, ground - 4.3));
        var paw = MochiPaw.Clone(); paw.Transform = new TranslateTransform(foot, ground + 6.6); Find<Path>("Foot" + name).Data = paw;
        Panel.SetZIndex(Find<UIElement>("Leg" + name), (int)near + 40);
    }
    void EndTwirl()
    {
        TurnFace(0);
        foreach (string p in FaceParts) Find<UIElement>(p).RenderTransform = Transform.Identity;
        twirling = false; SitTail();
        Panel.SetZIndex(Find<UIElement>("SitTail"), 0); Panel.SetZIndex(Find<UIElement>("Stand"), 0); Panel.SetZIndex(Find<UIElement>("Collar"), 0);
        Find<UIElement>("Stand").Visibility = Visibility.Collapsed; Find<UIElement>("Body").Opacity = 1; breath.ScaleX = 1;
        var go = Find<TranslateTransform>("HeadGo"); go.X = go.Y = 0;
    }

    // A fluffy tail around a centre line: soft tufts down both sides, narrowing to a tip.
    static Point Along(Point[] p, double t)
    {
        t = Math.Max(0, Math.Min(.9999, t)) * (p.Length - 1); int i = (int)t; double u = t - i;
        Point a = p[Math.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Math.Min(p.Length - 1, i + 2)];
        return new Point(Bend(a.X, b.X, c.X, d.X, u), Bend(a.Y, b.Y, c.Y, d.Y, u));
    }
    static double Bend(double a, double b, double c, double d, double u)
    {
        return .5 * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * u * u + (3 * b - a - 3 * c + d) * u * u * u);
    }
    static Point Edge(Point[] p, double fat, double t, double k)
    {
        double w = fat * (t < .62 ? .42 + .58 * Math.Sin(t / .62 * Math.PI / 2) : Math.Pow(Math.Cos((t - .62) / .38 * Math.PI / 2), .8));
        Point at = Along(p, t); Vector v = Along(p, t + .01) - Along(p, t - .01); double l = v.Length < 1e-6 ? 1 : v.Length;
        return new Point(at.X - v.Y / l * w * k, at.Y + v.X / l * w * k);
    }
    // The cat's tail: layers of fur like its cheeks. Each tuft swells gently, ends in a soft corner and steps in to where the next one starts.
    // Per tuft: where its side bows out, its corner, and the step in (each as place along the tail, 0 to 1, and how far out). The last one is the tip.
    static readonly double[,] OuterFur = { { .15, 1.12, .28, 1.12, .29, .97 }, { .4, 1.14, .5, 1.14, .515, .97 }, { .62, 1.18, .7, 1.2, .715, 1 }, { .8, 1.35, .86, 1.5, .873, 1.15 }, { .96, 1.5, 1, 0, 0, 0 } };
    static readonly double[,] InnerFur = { { .25, 1, .42, 1, 0, 0 }, { .52, 1.15, .61, 1.16, .625, .98 }, { .73, 1.25, .81, 1.38, .823, 1.08 }, { .94, 1.55, 1, 0, 0, 0 } };
    static Geometry FurPlume(Point[] p, double fat)
    {
        // Let the tail bend in one soft curve, without a kink at any joint.
        var spine = new Point[25]; for (int i = 0; i < 25; i++) spine[i] = Along(p, i / 24.0);
        for (int pass = 0; pass < 14; pass++) { var soft = (Point[])spine.Clone(); for (int i = 1; i < 24; i++) soft[i] = Halfway(spine[i], Halfway(spine[i - 1], spine[i + 1])); spine = soft; }
        var rim = Fur(spine, fat, OuterFur, 1); var inner = Fur(spine, fat, InnerFur, -1); inner.Reverse(); Curve(rim, Along(spine, 1), inner[0], 6); rim.AddRange(inner);
        // In a tight bend the outline crosses itself; leave out the little loop that makes.
        for (int i = 0; i < rim.Count - 3; i++)
            for (int j = Math.Min(rim.Count - 2, i + 45); j > i + 1; j--)
            {
                Point? x = Crossing(rim[i], rim[i + 1], rim[j], rim[j + 1]);
                if (x == null) continue;
                rim.RemoveRange(i + 1, j - i); rim.Insert(i + 1, x.Value); break;
            }
        var g = new StreamGeometry { FillRule = FillRule.Nonzero };
        using (var c = g.Open()) { c.BeginFigure(rim[0], true, true); c.PolyLineTo(rim, true, true); }
        g.Freeze(); return g;
    }
    static List<Point> Fur(Point[] spine, double fat, double[,] tufts, int side)
    {
        const double round = 1.3; var rim = new List<Point> { Edge(spine, fat, 0, side) };
        for (int i = 0; i < tufts.GetLength(0); i++)
        {
            Point bow = Edge(spine, fat, tufts[i, 0], side * tufts[i, 1]), corner = Edge(spine, fat, Math.Min(.999, tufts[i, 2]), side * tufts[i, 3]);
            if (tufts[i, 4] == 0) { Curve(rim, bow, i == tufts.GetLength(0) - 1 ? corner + (bow - corner) * (1.8 / (bow - corner).Length) : corner, 14); continue; } // no step: the root, or the softly rounded tip
            Point step = Edge(spine, fat, tufts[i, 4], side * tufts[i, 5]);
            Curve(rim, bow, corner + (bow - corner) * Math.Min(.4, round / (bow - corner).Length), 14);
            Curve(rim, corner, corner + (step - corner) * Math.Min(.4, round / (step - corner).Length), 5); rim.Add(step);
        }
        return rim;
    }
    // Continues the outline to "to", bending toward "by".
    static void Curve(List<Point> rim, Point by, Point to, int parts)
    {
        Point from = rim[rim.Count - 1];
        for (int i = 1; i <= parts; i++) { double u = i / (double)parts; rim.Add(from + (by - from) * (2 * u * (1 - u)) + (to - from) * (u * u)); }
    }
    static Point Halfway(Point a, Point b) { return new Point((a.X + b.X) / 2, (a.Y + b.Y) / 2); }
    static Point? Crossing(Point a, Point b, Point c, Point d)
    {
        Vector r = b - a, s = d - c, q = c - a; double z = Vector.CrossProduct(r, s); if (Math.Abs(z) < 1e-9) return null;
        double u = Vector.CrossProduct(q, s) / z, v = Vector.CrossProduct(q, r) / z;
        return u > 0 && u < 1 && v > 0 && v < 1 ? a + r * u : (Point?)null;
    }
    static Geometry Plume(Point[] p, double fat)
    {
        const int n = 5; var g = new StreamGeometry { FillRule = FillRule.Nonzero };
        using (var c = g.Open())
        {
            c.BeginFigure(Edge(p, fat, 0, 1), true, true);
            for (int i = 0; i < n; i++)
            {
                double a = i * .9 / n, b = (i + 1) * .9 / n;
                c.QuadraticBezierTo(Edge(p, fat, a + (b - a) * .55, 1.22), Edge(p, fat, b + .045, 1.12), true, true);
                if (i < n - 1) c.LineTo(Edge(p, fat, b + .005, .86), true, true);
            }
            c.QuadraticBezierTo(Edge(p, fat, .97, .8), Along(p, 1), true, true);
            c.QuadraticBezierTo(Edge(p, fat, .97, -.8), Edge(p, fat, .945, -1.12), true, true);
            for (int i = n - 1; i >= 0; i--)
            {
                double a = i * .9 / n, b = (i + 1) * .9 / n;
                c.QuadraticBezierTo(Edge(p, fat, a + (b - a) * .55, -1.22), Edge(p, fat, a, i > 0 ? -.86 : -1), true, true);
                if (i > 0) c.LineTo(Edge(p, fat, a + .045, -1.12), true, true);
            }
        }
        g.Freeze(); return g;
    }
    // A lazy, contented "Meow!" (no sound) while sitting: eyes happily shut, chin tipped up, mouth opening tall and then round ("me-ow").
    void MeowPose(double t)
    {
        if (Fox) { BarkPose(t); return; }
        double open = OpenMouth(t - .1, MeowTime - .2, .42);
        PurrFace(Clamp(Math.Min(t, MeowTime - t) / .22), open);
        ChinUp(Ease(t / .55) * Ease((MeowTime - t) / .45));
    }
    // A soft, happy little "ruff": the head lifts slightly, the mouth opens small and quick, then a smile and a slow tail wag.
    void BarkPose(double t)
    {
        double lift = Ease((t - .05) / .24) * Ease((.85 - t) / .45), grin = .75 * Ease(t / .22) * Ease((BarkTime - t) / .3);
        PurrFace(Clamp((t - .5) / .16) * Clamp((BarkTime - t) / .18), 0);
        Ruff(grin, Snap(t - .16));
        Find<UIElement>("FaceWindow").RenderTransform = new TranslateTransform(0, -2 * lift);
        Find<TranslateTransform>("HeadGo").Y = -1.5 * lift; tilt.Angle = -1.8 * lift;
        earL.Angle = 2.5 * lift; earR.Angle = -2.5 * lift;
        tail.Angle = 4 * Math.Sin((t - .25) * 2 * Math.PI / .6) * Ease((t - .25) / .3) * Ease((BarkTime - t) / .5);
    }
    // How far open the mouth is during one bark: quick, but small and soft.
    static double Snap(double t) { return .58 * Ease(t / .15) * Ease((.38 - t) / .18); }
    void Ruff(double grin, double open)
    {
        double lx = 6.5 + 4.5 * grin, ly = 94.5 - 3.5 * grin, cx = 4 * grin, cy = 95 + .3 * grin, floor = cy - 1.5 + 9.5 * open;
        string lips = N("M{0:0.00},{1:0.00} Q{2:0.00},{3:0.00} 80,89 Q{4:0.00},{3:0.00} {5:0.00},{1:0.00}", 80 - lx, ly, 80 - cx, cy, 80 + cx, 80 + lx);
        Find<Path>("FoxMouth").Data = Geometry.Parse(lips);
        Find<UIElement>("Ruff").Visibility = open > .02 ? Visibility.Visible : Visibility.Collapsed; if (open <= .02) return;
        var hole = Geometry.Parse(lips + N(" C{0:0.00},{1:0.00} {2:0.00},{3:0.00} 80,{3:0.00} C{4:0.00},{3:0.00} {5:0.00},{1:0.00} {6:0.00},{7:0.00} Z", 80 + lx + .3, ly + 7 * open, 86.5, floor, 73.5, 80 - lx - .3, 80 - lx, ly));
        Find<Path>("RuffMouth").Data = hole;
        var tongue = Find<UIElement>("RuffTongue"); Canvas.SetTop(tongue, floor - 4.6 * open); var cut = hole.Clone(); cut.Transform = new TranslateTransform(-73, -(floor - 4.6 * open)); tongue.Clip = cut;
        double tx = lx * .68, ty = ly + 2.1; Find<Path>("RuffTeeth").Data = Geometry.Parse(N("M{0:0.00},{2:0.00} l2.6,.5 l-1.5,{3:0.00} Z M{1:0.00},{2:0.00} l-2.6,.5 l1.5,{3:0.00} Z", 80 - tx - 1.3, 80 + tx + 1.3, ty, 2.8 * open));
    }
    // Looking up: the face slides up the head and the ears lean back.
    void ChinUp(double k)
    {
        Find<UIElement>("FaceWindow").RenderTransform = new TranslateTransform(0, -4 * k);
        Find<TranslateTransform>("HeadGo").Y = -2.5 * k; tilt.Angle = -2 * k; earL.Angle = -6 * k; earR.Angle = 6 * k;
    }
    // t seconds into a meow that lasts "length"; "opening" is the share of it spent opening. Returns how open the mouth is, 0 to 1.
    double OpenMouth(double t, double length, double opening = .28)
    {
        double open = Ease(t / (opening * length)) * Ease((length - t) / (.36 * length)), round = Ease((t / length - .28) / .36);
        var mouth = Find<ScaleTransform>("MeowOpen");
        mouth.ScaleY = open * (.8 + .2 * round + .04 * Math.Sin(t * 26)); mouth.ScaleX = .82 + .22 * round * open;
        Find<UIElement>("Meow").Visibility = open > 0 ? Visibility.Visible : Visibility.Collapsed;
        return open;
    }
    void LickPose(double t)
    {
        double up = t < LiftTime ? t / LiftTime : t > LickTime ? 1 - (t - LickTime) / LiftTime : 1;
        up = Math.Max(0, Math.Min(1, up)); up = up * up * (3 - 2 * up);
        double wave = t > LiftTime && t < LickTime ? (1 - Math.Cos((t - LiftTime) / OneLick * 2 * Math.PI)) / 2 : 0;
        double px = 59 + 14 * up, py = 150.5 - (Fox ? 39 : 48.5) * up - 2.5 * wave;
        Find<TranslateTransform>("LickPaw").X = px; Find<TranslateTransform>("LickPaw").Y = py;
        Find<ScaleTransform>("Tongue").ScaleY = wave;
        tilt.Angle = -4 * up + 3 * wave;
        var arm = Geometry.Parse(N("M{0:0.0},{1:0.0} L{2:0.0},{3:0.0}", 55 + 2 * up, 149 - 14 * up, px - 1.5 * up, py + 3 * up));
        Find<Path>("LickArm").Data = arm; Find<Path>("LickEdge").Data = arm;
    }
    void PetMe()
    {
        if (asleep) Wake();
        double rising = lying > 0 ? 1.1 : 0; // a pet that was napping sits up first
        StopAct(); happy = true; happyEnd = In(2.6 + rising, 2.6 + rising); swayEnd = In(2 + rising, 2 + rising); ShowEyes();
        if (SystemParameters.ClientAreaAnimation) Nuzzle();
        for (int i = 0; i < 3; i++) FloatHeart(rising + .3 + i * .45);
        if (Befriend(true)) return;
        // Mostly just purrs: a comment on about one pet in eight, and never two within a minute.
        if (DateTime.Now > nextPatWords && rng.Next(8) == 0) { nextPatWords = In(60, 60); Say(rng.Next(2) == 0 ? SweetWords() : Pats[rng.Next(Pats.Length)], 3); }
    }
    // Being petted: the head leans toward your hand and sways slowly while the eyes glide shut, the smile widens and the ears relax.
    // "glow" is how happy the face is and "sway" how much the head moves (both 0 to 1). They swell and fade, so petting again just carries on.
    double glow, sway, swayTime, side; bool nuzzling; DateTime swayEnd, nuzzleLast;
    void Nuzzle()
    {
        if (sway <= 0) { swayTime = 0; side = Mouse.GetPosition(cat).X < 80 ? -1 : 1; }
        if (nuzzling) return;
        nuzzling = true; nuzzleLast = DateTime.Now; CompositionTarget.Rendering += NuzzleFrame; // drawn in step with the screen, so it stays smooth
    }
    void NuzzleFrame(object s, EventArgs e)
    {
        double dt = Math.Max(0, Math.Min(.1, (DateTime.Now - nuzzleLast).TotalSeconds)); nuzzleLast = DateTime.Now;
        if (!IsVisible) { CalmFace(); sway = 0; } // hidden from the menu
        NuzzleStep(dt, happy && DateTime.Now < swayEnd);
        if (!happy && glow <= 0 && sway <= 0) { nuzzling = false; CompositionTarget.Rendering -= NuzzleFrame; }
    }
    void CalmFace() // back to the usual face at once, because something else is about to happen
    {
        happy = false; if (glow <= 0) return;
        glow = 0; earL.Angle = earR.Angle = 0; PurrFace(0, 0);
    }
    void NuzzleStep(double dt, bool swaying)
    {
        bool still = act == null && !asleep && lying <= 0; // sitting, with nothing else going on
        sway = Clamp(sway + (swaying && still ? dt / .7 : -dt / .9)); if (sway > 0) swayTime += dt;
        Find<RotateTransform>("HeadSway").Angle = side * Ease(sway) * (1.2 + 2.8 * Math.Sin(swayTime * 2 * Math.PI / 1.9));
        if (!still || !happy && glow <= 0) return;
        glow = Clamp(glow + (happy ? dt / .5 : -dt / .6)); PurrFace(glow, 0);
        double ease = Nimble ? 5 * Ease(glow) : 0; earL.Angle = -ease; earR.Angle = ease;
    }
    int Level { get { int n = 0; while (n + 1 < LevelAt.Length && friendship >= LevelAt[n + 1]) n++; return n; } }
    string SweetWords()
    {
        var words = Sweet[Level]; int i; do i = rng.Next(words.Length); while (i == lastSweet); lastSweet = i; return words[i];
    }
    // One point per pet or game, at most one every half minute. Only a pet reaches a new level; true means it just did.
    bool Befriend(bool petted)
    {
        string today = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (today != pointsDay) { pointsDay = today; pointsToday = 0; }
        int was = Level;
        if (DateTime.Now < nextPoint || pointsToday >= DailyPoints || friendship >= LevelAt[LevelAt.Length - 1]) return false;
        if (!petted && friendship + 1 >= LevelAt[was + 1]) return false;
        nextPoint = In(30, 30); friendship++; pointsToday++; SaveSettings();
        if (Level == was) return false;
        for (int i = 0; i < 10; i++) FloatHeart(.5 + i * .16);
        happyEnd = In(4, 4); if (!quiet) { Say(LevelUp[Level], 8); nextPatWords = In(60, 60); }
        return true;
    }
    void SayNice()
    {
        if (asleep) Wake();
        bool dec = DateTime.Now.Month == 12; int n = Cheers.Length + (dec ? Holiday.Length : 0), i;
        do i = rng.Next(n); while (i == lastLine || i == Cheers.Length && !wearHat); // no asking about a hat it isn't wearing
        if (nextMeow < In(300, 300)) nextMeow = In(300, 600);
        if (rng.Next(6) == 0) { Say(SweetWords(), 8); return; }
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
        if (lying > 0)
        {
            double k = Ease(lying / LieTime), slow = (1 - Math.Cos(t * Math.PI / 2.9)) / 2; // deeper, slower breaths
            Find<UIElement>("Stand").RenderTransform = new ScaleTransform(1, 1 + .045 * k * slow, 80, 158); b *= 1 - .6 * k;
        }
        breath.ScaleY = 1 + .022 * b; bob.Y = -1.6 * b; topperBob.Y = -1 + 1.7 * Math.Sin(t * Math.PI / 1.7);
    }
    // The axolotl under water. A slow wave runs up its tail. In its gills the stalks sway a little from the root, their fringes ripple from root
    // to tip, and a soft glint travels outward. Slower and smaller while it sleeps. It starts from rest and swells up gently (afloat).
    DispatcherTimer water; DateTime lastDrift; double drift, calm, afloat; RadialGradientBrush glint, finGlint;
    readonly Dictionary<string, PathFigureCollection> restingGills = new Dictionary<string, PathFigureCollection>();
    void Drift()
    {
        if (!IsVisible || !SystemParameters.ClientAreaAnimation) return;
        double dt = Math.Min(.1, (DateTime.Now - lastDrift).TotalSeconds); lastDrift = DateTime.Now; if (dt < 0) dt = 0;
        calm += ((asleep ? 1 : 0) - calm) * Math.Min(1, dt * 1.5); drift += dt * (1 - .5 * calm);
        afloat = Math.Min(1, afloat + dt / 4); double much = Smooth(afloat) * (1 - .4 * calm);
        PoseGills(drift, much); PoseTail(drift, much);
    }
    PathFigureCollection Resting(string part)
    {
        PathFigureCollection f;
        if (!restingGills.TryGetValue(part, out f)) restingGills[part] = f = PathGeometry.CreateFromGeometry(Find<Path>(part).Data).Figures;
        return f;
    }
    void PoseGills(double t, double much)
    {
        foreach (string side in new[] { "L", "R" })
        {
            var stalks = Resting("Gills" + side); var fringes = Resting("Fringe" + side); double way = side == "L" ? 1 : -1;
            var body = new StreamGeometry(); var hair = new StreamGeometry();
            using (var b = body.Open()) using (var h = hair.Open())
            for (int s = 0; s < stalks.Count; s++)
            {
                var q = (QuadraticBezierSegment)stalks[s].Segments[0]; Point p0 = stalks[s].StartPoint, p1 = q.Point1, p2 = q.Point2;
                double beat = t * 1.75 - s * .75 - (way > 0 ? 0 : .5);
                Vector along = p2 - p0; along.Normalize(); var across = new Vector(-along.Y, along.X) * way * much;
                Point m1 = p1 + across * 1.1 * Swell(beat - .5), m2 = p2 + across * 3.4 * Swell(beat - 1.3);
                b.BeginFigure(p0, false, false); b.QuadraticBezierTo(m1, m2, true, true);
                for (int i = 0; i < 8; i++)
                {
                    var f = fringes[s * 8 + i]; Point root = f.StartPoint; Vector tip = ((LineSegment)f.Segments[0]).Point - root;
                    double u = .42 + .185 * (i / 2), v = 1 - u;                            // how far out along the stalk
                    root += (m1 - p1) * (2 * u * v) + (m2 - p2) * (u * u);
                    double wave = beat * 1.35 - 3.6 * u - (i % 2) * .5;                    // each pair follows the one before it
                    Vector end = Turned(tip, way * much * 17 * Swell(wave)), mid = Turned(tip, way * much * 17 * Swell(wave + .7)) * .55;
                    h.BeginFigure(root, false, false); h.QuadraticBezierTo(root + mid, root + end, true, true);
                }
            }
            body.Freeze(); hair.Freeze(); Find<Path>("Gills" + side).Data = body; Find<Path>("Fringe" + side).Data = hair;
            if (glint != null) Find<Path>("Fringe" + side).Stroke = glint;
        }
        if (glint == null) return;
        MoveGlint(glint, .35 + (t / 4.2) % 1);
    }
    void PoseTail(double t, double much)
    {
        Point root = new Point(104, 156), end = new Point(152, 86); Vector up = end - root; double length = up.Length; up.Normalize(); var across = new Vector(-up.Y, up.X);
        Func<Point, Point> move = delegate(Point p)
        {
            double u = Math.Max(0, (p - root) * up / length);
            return p + across * (much * 7.5 * u * Math.Sqrt(u) * Swell(t * 1.45 - 2.3 * u));
        };
        foreach (string part in new[] { "AxoFin", "AxoTail" })
        {
            var shape = new StreamGeometry();
            using (var g = shape.Open())
                foreach (var f in Resting(part))
                {
                    g.BeginFigure(move(f.StartPoint), true, true);
                    foreach (var seg in f.Segments)
                    {
                        var many = seg as PolyBezierSegment; var one = seg as BezierSegment; var p = new List<Point>();
                        if (many != null) p.AddRange(many.Points); else if (one != null) p.AddRange(new[] { one.Point1, one.Point2, one.Point3 });
                        g.PolyBezierTo(p.ConvertAll(q => move(q)), true, true);
                    }
                }
            shape.Freeze(); Find<Path>(part).Data = shape;
        }
        if (finGlint == null) return;
        Find<Path>("AxoFin").Fill = finGlint; MoveGlint(finGlint, 1.4 * ((t / 4.2 + .4) % 1) - .2);
    }
    static void MoveGlint(RadialGradientBrush b, double at)
    {
        b.GradientStops[1].Offset = at - .15; b.GradientStops[2].Offset = at; b.GradientStops[3].Offset = at + .15;
    }
    static double Swell(double a) { return .72 * Math.Sin(a) + .28 * Math.Sin(a * 1.618 + 1); } // two waves, so it never looks mechanical
    static Vector Turned(Vector v, double degrees)
    {
        double a = degrees * Math.PI / 180, s = Math.Sin(a), k = Math.Cos(a); return new Vector(v.X * k - v.Y * s, v.X * s + v.Y * k);
    }
    static RadialGradientBrush Glint(Color c, double strong, Point from)
    {
        Color light = Color.FromRgb((byte)(c.R + (255 - c.R) * strong), (byte)(c.G + (255 - c.G) * strong), (byte)(c.B + (255 - c.B) * strong));
        var b = new RadialGradientBrush { MappingMode = BrushMappingMode.Absolute, Center = from, GradientOrigin = from, RadiusX = 95, RadiusY = 95 };
        foreach (var stop in new[] { new GradientStop(c, -1), new GradientStop(c, 0), new GradientStop(light, 0), new GradientStop(c, 0), new GradientStop(c, 2) }) b.GradientStops.Add(stop);
        return b;
    }
    void FollowCursor()
    {
        if (!IsVisible || asleep || happy || glow > 0 || act != null) return;
        POINT c; if (!GetCursorPos(out c)) return;
        Point face = cat.PointToScreen(new Point(80, 64));
        double dx = c.X - face.X, dy = c.Y - face.Y, d = Math.Sqrt(dx * dx + dy * dy);
        double r = Math.Min(1, d / 180);
        double x = d < 1 ? 0 : dx / d * 1.3 * r, y = d < 1 ? 0 : dy / d * 1.1 * r;
        if (Math.Abs(x - look.X) + Math.Abs(y - look.Y) < .06) return;
        look.X += (x - look.X) * .5; look.Y += (y - look.Y) * .5;
    }

    // ---------- effects ----------
    void FloatHeart(double delay)
    {
        var p = new Path { Fill = new SolidColorBrush(Color.FromRgb(240, 98, 120)),
            Data = Geometry.Parse("M8,14 C-4,6 2,-2 8,4 C14,-2 20,6 8,14 Z") };
        Rise(p, 30 + rng.NextDouble() * 88, 34, 44, 2.3, delay, .4);
    }
    // A small, soft sparkle now and then, usually drifting up from the tail. The pale golds are a touch deeper here, so they show on a white page.
    void FloatMote()
    {
        double s = 6 + rng.NextDouble() * 4.5;
        Color soft = spirit == "Moon" || spirit == "Ember" ? Mix(accent, Hex("#F0A83C"), .5) : accent;
        var p = new Path { Fill = new SolidColorBrush(soft), Stretch = Stretch.Fill, Width = s, Height = s,
            Data = Geometry.Parse("M5,0 Q5.6,4.4 10,5 Q5.6,5.6 5,10 Q4.4,5.6 0,5 Q4.4,4.4 5,0 Z") };
        bool byTail = rng.Next(4) > 0;
        Rise(p, byTail ? 122 + rng.NextDouble() * 32 : 4 + rng.NextDouble() * 24, (byTail ? 78 : 70) + rng.NextDouble() * 50, 40, 4.4, 0, .45);
    }
    void FloatZ()
    {
        var t = new TextBlock { Text = "z", FontFamily = new FontFamily("Segoe UI"), FontWeight = FontWeights.Bold,
            FontSize = 18 + rng.Next(8), Foreground = new SolidColorBrush(Color.FromRgb(126, 140, 190)) };
        bool low = lying > 0; Rise(t, (low ? 108 : 130) + rng.NextDouble() * 12, low ? 66 : 24, 34, 2.2, 0);
    }
    // It fades in, stays until "stay" (a part of the time) and fades out.
    void Rise(UIElement e, double x, double y, double up, double secs, double delay, double stay = .2)
    {
        e.Opacity = 0; Canvas.SetLeft(e, x); Canvas.SetTop(e, y); fx.Children.Add(e);
        var begin = TimeSpan.FromSeconds(delay);
        e.BeginAnimation(Canvas.TopProperty, Rate(new DoubleAnimation(y, y - up, TimeSpan.FromSeconds(secs)) { BeginTime = begin }));
        var fade = new DoubleAnimationUsingKeyFrames { BeginTime = begin, Duration = TimeSpan.FromSeconds(secs) };
        fade.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(0)));
        fade.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromPercent(.2)));
        if (stay > .2) fade.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromPercent(stay)));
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
    // What the menu calls each color, the name it has in the code and settings, and its swatch.
    static readonly string[,] ColorNames = { { "Purple", "Moon", "#B5A2EA" }, { "Orange", "Ember", "#FF9F66" }, { "Green", "Moss", "#94C98C" }, { "Blue", "Tide", "#7FC4E8" }, { "Pink", "Blossom", "#FFA3C2" } };
    MenuItem[] Colors()
    {
        var list = new MenuItem[ColorNames.GetLength(0)];
        for (int i = 0; i < list.Length; i++)
        {
            string name = ColorNames[i, 0], v = ColorNames[i, 1]; var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(new Ellipse { Width = 12, Height = 12, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center, Fill = (Brush)new BrushConverter().ConvertFromString(ColorNames[i, 2]) });
            row.Children.Add(new TextBlock { Text = name });
            list[i] = Item(name, v == spirit, delegate { spirit = v; ApplySpirit(); });
            list[i].Header = row; System.Windows.Automation.AutomationProperties.SetName(list[i], name);
        }
        return list;
    }
    void OpenMenu()
    {
        var m = new ContextMenu { PlacementTarget = cat };
        m.Items.Add(new MenuItem { Header = Levels[Level] + "  " + new string('\u2665', Level + 1) + new string('\u2661', 3 - Level),
            Foreground = new SolidColorBrush(Color.FromRgb(200, 60, 100)), IsHitTestVisible = false, Focusable = false });
        m.Items.Add(new Separator());
        m.Items.Add(Item("Say something nice", false, SayNice));
        m.Items.Add(asleep ? Item("Wake up", false, Wake) : Item("Take a nap", false, Nap));
        if (Nimble)
        {
            m.Items.Add(Item(Fox ? "Bark" : "Meow", false, delegate { StopAct(); StartAct("meow"); Befriend(false); }));
            if (!Fox) m.Items.Add(Item("Lick paw", false, delegate { StopAct(); StartAct("lick"); Befriend(false); }));
            m.Items.Add(Item("Twirl around", false, delegate { StopAct(); StartAct("twirl"); Befriend(false); }));
        }
        m.Items.Add(new Separator());
        m.Items.Add(Group("Creature", Choices(new[] { "Cat", "Fox", "Axolotl" }, creature, delegate(string v) { StopAct(); SitUpNow(); creature = v; ApplyCreature(); })));
        m.Items.Add(Group("Color", Colors()));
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
        m.Items.Add(new Separator());
        m.Items.Add(new MenuItem { Header = "Biscuit " + Version, IsEnabled = false });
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
        ShowParts(cat); DressMoves();
        foreach (var a in new[] { tail, tilt, earL, earR }) a.BeginAnimation(RotateTransform.AngleProperty, null); // nothing left over from the last pet
        if (creature == "Axolotl") { afloat = 0; PoseGills(drift, 0); PoseTail(drift, 0); }
        if (water != null) water.IsEnabled = creature == "Axolotl";
        // How much bigger the open eyes are than drawn: the fox's a bit wider, the axolotl's big and round.
        double eye = Nimble ? 1.14 : AxoTall, wide = Fox ? FoxEye : Nimble ? eye : AxoWide;
        foreach (string n in new[] { "EyeSizeL", "EyeSizeR" }) { Find<ScaleTransform>(n).ScaleX = wide; Find<ScaleTransform>(n).ScaleY = eye; }
        double d = creature == "Axolotl" ? AxoApart : Fox ? FoxApart : 0; // how far the eyes sit from the cat's
        Canvas.SetLeft(Find<UIElement>("EyeL"), -d); Canvas.SetLeft(Find<UIElement>("EyeR"), d);
        Find<Path>("HappyL").Data = Geometry.Parse(N("M{0},67 Q{1},55 {2},67", 54 - d, 62 - d, 70 - d));
        Find<Path>("HappyR").Data = Geometry.Parse(N("M{0},67 Q{1},55 {2},67", 90 + d, 98 + d, 106 + d));
        Find<Path>("EyesSleep").Data = Geometry.Parse(string.Format(CultureInfo.InvariantCulture, "M{0},64 Q{1},71 {2},64 M{3},64 Q{4},71 {5},64", 54 - d, 62 - d, 70 - d, 90 + d, 98 + d, 106 + d));
    }
    const double FoxEye = 1.32, FoxApart = 2, AxoWide = 1.55, AxoTall = 1.32, AxoApart = 9;
    bool Nimble { get { return creature != "Axolotl"; } } // the cat and fox can twirl, call and lie down
    bool Fox { get { return creature == "Fox"; } }
    void DressMoves()
    {
        SitTail();
        string paw = Fox ? "Line" : "Belly";
        foreach (string n in new[] { "FootFL", "FootFR", "FootBL", "FootBR" }) Find<Path>(n).SetResourceReference(Shape.FillProperty, paw);
        foreach (string n in new[] { "NapPadL", "NapPadR", "LickPad" }) Find<Path>(n).SetResourceReference(Shape.FillProperty, paw);
        Find<UIElement>("Bib").Opacity = Fox ? .72 : 1;
        Canvas.SetTop(Find<UIElement>("TongueSpot"), Fox ? 9.5 : 0); // the fox's mouth sits lower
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
    static Color Mix(Color a, Color b, double k) { return Color.FromRgb((byte)(a.R + (b.R - a.R) * k), (byte)(a.G + (b.G - a.G) * k), (byte)(a.B + (b.B - a.B) * k)); }
    static Color Hex(string s) { return (Color)ColorConverter.ConvertFromString(s); }
    static Brush Fade(string top, string bottom) { return new LinearGradientBrush(Hex(top), Hex(bottom), 90); }
    void ApplySpirit()
    {
        // fur, tips, belly, line, iris, accent, inner ear, outline
        string[] c;
        if (spirit == "Ember")
        {
            c = new[] { "#FFB98A", "#F0654F", "#FFF0DC", "#6B3428", "#8A3B2A", "#FFD15C", "#FFD9B8", "#E8963C" };
        }
        else if (spirit == "Moss")
        {
            c = new[] { "#B5D9A4", "#5FA083", "#F6F8E2", "#35523F", "#3F6B4C", "#8FD468", "#F3C9C0", "#5E9E4C" };
        }
        else if (spirit == "Blossom")
        {
            c = new[] { "#FFC6D8", "#F07FA6", "#FFF6F8", "#6E3350", "#A8436F", "#FF94BB", "#FFE3EA", "#D9608D" };
        }
        else if (spirit == "Tide")
        {
            c = new[] { "#A9DDF0", "#4F8FD0", "#F0FBFF", "#2C4A6E", "#2F6296", "#6FE0E6", "#C9D3FA", "#4AA9C4" };
        }
        else
        {
            c = new[] { "#CDBDF2", "#7F74CF", "#F8F2FF", "#453A73", "#5A4AA0", "#FFE08A", "#F4BFDC", "#D9AE4A" };
        }
        accent = Hex(c[5]); var r = root.Resources;
        glint = Glint(Hex(c[1]), .42, new Point(80, 66)); finGlint = Glint(Hex(c[1]), .3, new Point(104, 156));
        Find<Path>("FringeL").Stroke = Find<Path>("FringeR").Stroke = glint; Find<Path>("AxoFin").Fill = finGlint; // in the new color right away
        // The collar: a deeper color that goes with the fur.
        Color collar = Hex(spirit == "Ember" ? "#2B5F70" : spirit == "Moss" ? "#8F4A36" : spirit == "Tide" ? "#5A4794" : spirit == "Blossom" ? "#477A66" : "#2E6F7E");
        r["CollarColor"] = new SolidColorBrush(collar); r["CollarDark"] = new SolidColorBrush(Mix(collar, Hex("#000000"), .32)); r["CollarThread"] = new SolidColorBrush(Mix(collar, Hex("#FFFFFF"), .55));
        r["Fur"] = new SolidColorBrush(Hex(c[0])); r["EarFur"] = Fade(c[1], c[0]); r["TailFur"] = Fade(c[1], c[0]);
        r["Belly"] = new SolidColorBrush(Hex(c[2])); r["Line"] = new SolidColorBrush(Hex(c[3]));
        r["Iris"] = Fade(c[3], c[1]); r["Pupil"] = new SolidColorBrush(Hex(c[3]));
        r["Tip"] = new SolidColorBrush(Hex(c[1])); r["Accent"] = new SolidColorBrush(accent); r["Inner"] = new SolidColorBrush(Hex(c[6])); r["Stripe"] = new SolidColorBrush(Hex(c[7])); r["Claw"] = new SolidColorBrush(Hex(c[7])) { Opacity = .7 };
        Color g = Hex(c[0]); var halo = new RadialGradientBrush();
        halo.GradientStops.Add(new GradientStop(Color.FromArgb(170, g.R, g.G, g.B), .45));
        halo.GradientStops.Add(new GradientStop(Color.FromArgb(0, g.R, g.G, g.B), 1));
        r["Halo"] = halo;
        // The mark on the forehead and what floats above the head.
        foreach (var only in new[] { new[] { "Mark", "Moon" }, new[] { "PinkMark", "Blossom" }, new[] { "Tabby", "Ember" }, new[] { "Circlet", "Moss" }, new[] { "Leaf", "Moss" }, new[] { "Jewel", "Tide" }, new[] { "Pearl", "Tide" }, new[] { "Warm", "Ember" }, new[] { "Sky", "Moon" }, new[] { "Cherry", "Blossom" } }) Find<UIElement>(only[0]).Visibility = spirit == only[1] ? Visibility.Visible : Visibility.Collapsed;
        DressUp();
    }
    string SettingsFile { get { return System.IO.Path.Combine(dir, "settings.txt"); } }
    void LoadSettings()
    {
        bool placed = true;
        try
        {
            foreach (string line in File.ReadAllLines(SettingsFile))
            {
                int i = line.IndexOf('='); if (i < 0) continue;
                string k = line.Substring(0, i), v = line.Substring(i + 1);
                if (k == "creature") creature = v; else if (k == "spirit") spirit = v; else if (k == "hat") wearHat = v == "True"; else if (k == "size") size = v; else if (k == "corner") corner = v;
                else if (k == "quiet") quiet = v == "True";
                else if (k == "friendship") { if (int.TryParse(v, out friendship)) friendship = Math.Max(0, friendship); }
                else if (k == "pointsToday") int.TryParse(v, out pointsToday);
                else if (k == "pointsDay") pointsDay = v;
                else if (k == "x") placed &= Number(v, out savedX);
                else if (k == "y") placed &= Number(v, out savedY);
            }
        }
        catch (IOException) { } catch (UnauthorizedAccessException) { }
        if (!placed) { savedX = savedY = 0; corner = "Right"; } // the saved place makes no sense, so use the usual corner
    }
    static bool Number(string s, out double n)
    {
        return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out n) && Math.Abs(n) < 1e6;
    }
    void SaveSettings()
    {
        try
        {
            File.WriteAllLines(SettingsFile, new[] { "creature=" + creature, "spirit=" + spirit, "hat=" + wearHat, "size=" + size, "corner=" + corner, "quiet=" + quiet, "friendship=" + friendship, "pointsToday=" + pointsToday, "pointsDay=" + pointsDay,
                "x=" + savedX.ToString(CultureInfo.InvariantCulture), "y=" + savedY.ToString(CultureInfo.InvariantCulture) });
        }
        catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
    // "Start with Windows" is just a copy of the shortcut in your Startup folder.
    static string StartupLink { get { return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Biscuit.lnk"); } }
    static bool IsOurs(string link) // a shortcut that opens this pet, and not some other "Biscuit"
    {
        // The text inside a shortcut is stored with a zero byte after each letter.
        try { return File.Exists(link) && System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(link)).Replace("\0", "").Contains("\\Biscuit.ps1"); }
        catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; }
    }
    bool AutoStart
    {
        get { return IsOurs(StartupLink); }
        set
        {
            try
            {
                if (File.Exists(StartupLink) && !IsOurs(StartupLink)) Say("Something else called Biscuit already starts with Windows, so I left it alone.", 8);
                else if (value) File.Copy(System.IO.Path.Combine(dir, "Biscuit.lnk"), StartupLink, true);
                else File.Delete(StartupLink);
            }
            catch (IOException) { Say("Windows wouldn't let me change that.", 6); } catch (UnauthorizedAccessException) { Say("Windows wouldn't let me change that.", 6); }
        }
    }

    [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
    [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);

    public static void Run(string folder)
    {
        dir = folder;
        RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly; // cheaper than the GPU for a small see-through window
        // Only one pet at a time. Opening Biscuit again brings back a pet that is hiding.
        bool first;
        using (showAgain = new EventWaitHandle(false, EventResetMode.AutoReset, "BiscuitDesktopCatShow"))
        using (var one = new Mutex(true, "BiscuitDesktopCat", out first)) { if (first) new Application().Run(new Pet()); else showAgain.Set(); }
    }
}
