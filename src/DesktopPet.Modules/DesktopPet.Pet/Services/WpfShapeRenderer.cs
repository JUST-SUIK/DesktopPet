using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace DesktopPet.Modules.DesktopPet.Pet.Services;

public class WpfShapeRenderer : ICharacterRenderer
{
    private Canvas? _canvas;
    public string Name => "WpfShape";

    // Character visual definitions
    private static readonly Dictionary<string, CharacterVisual> Characters = new()
    {
        ["cute_cat"] = new CharacterVisual
        {
            BodyColor = "#FFF0F0",
            EarColor = "#FFB6C1",
            CheekColor = "#FFB6C1",
            EyeOpen = "#333333",
            EyeClosed = "#999999",
            MouthHappy = "#FF69B4",
            MouthSad = "#888888",
            AccentColor = "#FF69B4",
            HasWhiskers = true,
            HasCatEars = true,
            EarOffsetX = 0,
            EarOffsetY = -18,
        },
        ["tsundere_bunny"] = new CharacterVisual
        {
            BodyColor = "#E8DAEF",
            EarColor = "#D5B4E0",
            CheekColor = "#E8DAEF",
            EyeOpen = "#333333",
            EyeClosed = "#999999",
            MouthHappy = "#884EA0",
            MouthSad = "#884EA0",
            AccentColor = "#884EA0",
            HasWhiskers = false,
            HasCatEars = false,
            EarOffsetX = 0,
            EarOffsetY = -28,
        },
        ["ordis"] = new CharacterVisual
        {
            BodyColor = "#1A2A3A",
            EarColor = "#1E90FF",
            CheekColor = "#00CED1",
            EyeOpen = "#00FFFF",
            EyeClosed = "#555555",
            MouthHappy = "#1E90FF",
            MouthSad = "#666666",
            AccentColor = "#1E90FF",
            HasWhiskers = false,
            HasCatEars = false,
            IsCephalon = true,
            CephalonGlow = "#00BFFF",
            EarOffsetX = 0,
            EarOffsetY = 0,
        }
    };

    public void Attach(Canvas canvas)
    {
        _canvas = canvas;
    }

    public void Clear()
    {
        if (_canvas == null) return;
        if (!_canvas.Dispatcher.CheckAccess())
        {
            _canvas.Dispatcher.Invoke(Clear);
            return;
        }
        _canvas.Children.Clear();
    }

    public void Render(string characterId, string emotion, int frameIndex)
    {
        if (_canvas == null) return;

        if (!_canvas.Dispatcher.CheckAccess())
        {
            _canvas.Dispatcher.Invoke(() => Render(characterId, emotion, frameIndex));
            return;
        }

        if (!Characters.TryGetValue(characterId, out var visual))
            visual = Characters["cute_cat"];

        _canvas.Children.Clear();

        var centerX = 75;
        var centerY = 75;
        var bounce = emotion switch
        {
            "happy" => Math.Sin(frameIndex * 0.5) * 3,
            "idle" => Math.Sin(frameIndex * 0.3) * 1,
            "tired" or "sleeping" => 0,
            _ => 0
        };

        // Cephalon (Ordis) takes a completely different rendering path
        if (visual.IsCephalon)
        {
            DrawCephalon(centerX, centerY + bounce, emotion, frameIndex, visual);
            return;
        }

        // Draw ears (behind body)
        if (visual.HasCatEars)
            DrawCatEars(centerX, centerY + bounce, visual);
        else if (visual.HasWhiskers == false && visual.EarOffsetY < -20)
            DrawBunnyEars(centerX, centerY + bounce, visual);

        // Draw body (face)
        DrawFace(centerX, centerY + bounce, visual);

        // Draw cheeks
        DrawCheeks(centerX, centerY + bounce, emotion, visual);

        // Draw eyes
        DrawEyes(centerX, centerY + bounce, emotion, frameIndex, visual);

        // Draw mouth
        DrawMouth(centerX, centerY + bounce, emotion, visual);

        // Draw whiskers (cat only)
        if (visual.HasWhiskers)
            DrawWhiskers(centerX, centerY + bounce, emotion, visual);

        // Draw accessories per emotion
        DrawAccessories(centerX, centerY + bounce, emotion, frameIndex, visual);
    }

    private void DrawCatEars(double cx, double cy, CharacterVisual v)
    {
        // Left ear (triangle)
        var leftEar = new Polygon
        {
            Points = new PointCollection
            {
                new(cx - 30, cy - 20),
                new(cx - 10, cy - 40),
                new(cx - 10, cy - 15)
            },
            Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString(v.EarColor)),
            Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString(v.AccentColor)),
            StrokeThickness = 1
        };
        _canvas!.Children.Add(leftEar);

        // Right ear
        var rightEar = new Polygon
        {
            Points = new PointCollection
            {
                new(cx + 30, cy - 20),
                new(cx + 10, cy - 40),
                new(cx + 10, cy - 15)
            },
            Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString(v.EarColor)),
            Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString(v.AccentColor)),
            StrokeThickness = 1
        };
        _canvas!.Children.Add(rightEar);

        // Inner ear pink
        var innerLeft = new Polygon
        {
            Points = new PointCollection
            {
                new(cx - 25, cy - 20),
                new(cx - 12, cy - 33),
                new(cx - 12, cy - 18)
            },
            Fill = new SolidColorBrush(Color.FromArgb(120, 255, 182, 193))
        };
        _canvas!.Children.Add(innerLeft);

        var innerRight = new Polygon
        {
            Points = new PointCollection
            {
                new(cx + 25, cy - 20),
                new(cx + 12, cy - 33),
                new(cx + 12, cy - 18)
            },
            Fill = new SolidColorBrush(Color.FromArgb(120, 255, 182, 193))
        };
        _canvas!.Children.Add(innerRight);
    }

    private void DrawBunnyEars(double cx, double cy, CharacterVisual v)
    {
        // Left ear (tall ellipse)
        var leftEar = new Ellipse
        {
            Width = 20,
            Height = 40,
            Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString(v.EarColor)),
            Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString(v.AccentColor)),
            StrokeThickness = 1
        };
        Canvas.SetLeft(leftEar, cx - 30);
        Canvas.SetTop(leftEar, cy - 50);
        _canvas!.Children.Add(leftEar);

        // Right ear
        var rightEar = new Ellipse
        {
            Width = 20,
            Height = 40,
            Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString(v.EarColor)),
            Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString(v.AccentColor)),
            StrokeThickness = 1
        };
        Canvas.SetLeft(rightEar, cx + 10);
        Canvas.SetTop(rightEar, cy - 50);
        _canvas!.Children.Add(rightEar);

        // Inner ear
        var innerLeft = new Ellipse
        {
            Width = 10,
            Height = 28,
            Fill = new SolidColorBrush(Color.FromArgb(120, 255, 182, 193))
        };
        Canvas.SetLeft(innerLeft, cx - 25);
        Canvas.SetTop(innerLeft, cy - 45);
        _canvas!.Children.Add(innerLeft);

        var innerRight = new Ellipse
        {
            Width = 10,
            Height = 28,
            Fill = new SolidColorBrush(Color.FromArgb(120, 255, 182, 193))
        };
        Canvas.SetLeft(innerRight, cx + 15);
        Canvas.SetTop(innerRight, cy - 45);
        _canvas!.Children.Add(innerRight);
    }

    private void DrawFace(double cx, double cy, CharacterVisual v)
    {
        var face = new Ellipse
        {
            Width = 80,
            Height = 75,
            Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString(v.BodyColor)),
            Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString(v.AccentColor)),
            StrokeThickness = 2
        };
        Canvas.SetLeft(face, cx - 40);
        Canvas.SetTop(face, cy - 38);
        _canvas!.Children.Add(face);
    }

    private void DrawCheeks(double cx, double cy, string emotion, CharacterVisual v)
    {
        if (emotion == "happy" || emotion == "idle")
        {
            var cheekColor = emotion == "happy"
                ? Color.FromArgb(180, 255, 182, 193)
                : Color.FromArgb(100, 255, 182, 193);

            var leftCheek = new Ellipse { Width = 16, Height = 10, Fill = new SolidColorBrush(cheekColor) };
            Canvas.SetLeft(leftCheek, cx - 35);
            Canvas.SetTop(leftCheek, cy + 5);
            _canvas!.Children.Add(leftCheek);

            var rightCheek = new Ellipse { Width = 16, Height = 10, Fill = new SolidColorBrush(cheekColor) };
            Canvas.SetLeft(rightCheek, cx + 19);
            Canvas.SetTop(rightCheek, cy + 5);
            _canvas!.Children.Add(rightCheek);
        }
    }

    private void DrawEyes(double cx, double cy, string emotion, int frameIndex, CharacterVisual v)
    {
        var eyeColor = (Color)ColorConverter.ConvertFromString(v.EyeOpen);
        var blinkFrame = frameIndex % 60 == 0;
        var isSleeping = emotion == "sleeping";
        var isSad = emotion == "sad";
        var isAngry = emotion == "angry";
        var isHappy = emotion == "happy";

        double eyeSize = isSleeping || blinkFrame ? 2 : 6;
        double eyeY = isAngry ? -3 : isSad ? 3 : 0;
        double eyeXGap = isHappy ? 2 : 0;

        if (isSleeping || blinkFrame)
        {
            // Closed eyes - horizontal lines
            var leftLine = new Line
            {
                X1 = cx - 18, Y1 = cy - 2, X2 = cx - 8, Y2 = cy - 2,
                Stroke = new SolidColorBrush(eyeColor),
                StrokeThickness = 2,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
            _canvas!.Children.Add(leftLine);

            var rightLine = new Line
            {
                X1 = cx + 8, Y1 = cy - 2, X2 = cx + 18, Y2 = cy - 2,
                Stroke = new SolidColorBrush(eyeColor),
                StrokeThickness = 2,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
            _canvas!.Children.Add(rightLine);
        }
        else
        {
            // Open eyes
            var leftEye = new Ellipse
            {
                Width = eyeSize + eyeXGap,
                Height = eyeSize,
                Fill = new SolidColorBrush(eyeColor)
            };
            Canvas.SetLeft(leftEye, cx - 18 + eyeXGap / 2);
            Canvas.SetTop(leftEye, cy - 5 + eyeY);
            _canvas!.Children.Add(leftEye);

            var rightEye = new Ellipse
            {
                Width = eyeSize + eyeXGap,
                Height = eyeSize,
                Fill = new SolidColorBrush(eyeColor)
            };
            Canvas.SetLeft(rightEye, cx + 8 - eyeXGap / 2);
            Canvas.SetTop(rightEye, cy - 5 + eyeY);
            _canvas!.Children.Add(rightEye);

            // Eye shine
            if (isHappy || !isSad)
            {
                var shine = new Ellipse { Width = 2, Height = 2, Fill = Brushes.White };
                Canvas.SetLeft(shine, cx - 15);
                Canvas.SetTop(shine, cy - 6);
                _canvas!.Children.Add(shine);

                var shine2 = new Ellipse { Width = 2, Height = 2, Fill = Brushes.White };
                Canvas.SetLeft(shine2, cx + 11);
                Canvas.SetTop(shine2, cy - 6);
                _canvas!.Children.Add(shine2);
            }
        }

        // Angry eyebrows
        if (isAngry)
        {
            var leftBrow = new Line
            {
                X1 = cx - 22, Y1 = cy - 12, X2 = cx - 8, Y2 = cy - 8,
                Stroke = new SolidColorBrush(eyeColor),
                StrokeThickness = 2,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
            _canvas!.Children.Add(leftBrow);

            var rightBrow = new Line
            {
                X1 = cx + 22, Y1 = cy - 12, X2 = cx + 8, Y2 = cy - 8,
                Stroke = new SolidColorBrush(eyeColor),
                StrokeThickness = 2,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
            _canvas!.Children.Add(rightBrow);
        }
    }

    private void DrawMouth(double cx, double cy, string emotion, CharacterVisual v)
    {
        var mouthColor = (Color)ColorConverter.ConvertFromString(v.MouthHappy);

        switch (emotion)
        {
            case "happy":
            {
                var mouth = new Path
                {
                    Data = new PathGeometry
                    {
                        Figures = { new PathFigure(
                            new Point(cx - 8, cy + 12),
                            new[]
                            {
                                new QuadraticBezierSegment(
                                    new Point(cx, cy + 18),
                                    new Point(cx + 8, cy + 12),
                                    true)
                            },
                            false) }
                    },
                    Stroke = new SolidColorBrush(mouthColor),
                    StrokeThickness = 2,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                };
                _canvas!.Children.Add(mouth);
                break;
            }
            case "sad":
            {
                var mouth = new Path
                {
                    Data = new PathGeometry
                    {
                        Figures = { new PathFigure(
                            new Point(cx - 6, cy + 16),
                            new[]
                            {
                                new QuadraticBezierSegment(
                                    new Point(cx, cy + 10),
                                    new Point(cx + 6, cy + 16),
                                    true)
                            },
                            false) }
                    },
                    Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString(v.MouthSad)),
                    StrokeThickness = 2,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                };
                _canvas!.Children.Add(mouth);
                break;
            }
            case "surprised":
            {
                var mouth = new Ellipse
                {
                    Width = 10,
                    Height = 12,
                    Fill = new SolidColorBrush(mouthColor)
                };
                Canvas.SetLeft(mouth, cx - 5);
                Canvas.SetTop(mouth, cy + 8);
                _canvas!.Children.Add(mouth);
                break;
            }
            default: // idle, thinking, bored
            {
                var mouth = new Line
                {
                    X1 = cx - 6, Y1 = cy + 13, X2 = cx + 6, Y2 = cy + 13,
                    Stroke = new SolidColorBrush(mouthColor),
                    StrokeThickness = 2,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                };
                _canvas!.Children.Add(mouth);
                break;
            }
        }
    }

    private void DrawWhiskers(double cx, double cy, string emotion, CharacterVisual v)
    {
        var whiskerColor = new SolidColorBrush(Color.FromRgb(153, 153, 153));

        // Left whiskers
        _canvas!.Children.Add(new Line { X1 = cx - 35, Y1 = cy - 2, X2 = cx - 18, Y2 = cy + 4, Stroke = whiskerColor, StrokeThickness = 0.5 });
        _canvas!.Children.Add(new Line { X1 = cx - 35, Y1 = cy + 4, X2 = cx - 18, Y2 = cy + 8, Stroke = whiskerColor, StrokeThickness = 0.5 });
        _canvas!.Children.Add(new Line { X1 = cx - 32, Y1 = cy + 10, X2 = cx - 18, Y2 = cy + 12, Stroke = whiskerColor, StrokeThickness = 0.5 });

        // Right whiskers
        _canvas!.Children.Add(new Line { X1 = cx + 35, Y1 = cy - 2, X2 = cx + 18, Y2 = cy + 4, Stroke = whiskerColor, StrokeThickness = 0.5 });
        _canvas!.Children.Add(new Line { X1 = cx + 35, Y1 = cy + 4, X2 = cx + 18, Y2 = cy + 8, Stroke = whiskerColor, StrokeThickness = 0.5 });
        _canvas!.Children.Add(new Line { X1 = cx + 32, Y1 = cy + 10, X2 = cx + 18, Y2 = cy + 12, Stroke = whiskerColor, StrokeThickness = 0.5 });
    }

    private void DrawAccessories(double cx, double cy, string emotion, int frameIndex, CharacterVisual v)
    {
        // Sleep Z's
        if (emotion == "sleeping")
        {
            var zSize = 8 + (frameIndex % 30) * 0.3;
            var zOffset = -(frameIndex % 30) * 0.5;

            var z1 = new TextBlock
            {
                Text = "Z",
                FontSize = zSize,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(v.AccentColor)),
                Opacity = 0.6
            };
            Canvas.SetLeft(z1, cx + 30);
            Canvas.SetTop(z1, cy - 30 + zOffset);
            _canvas!.Children.Add(z1);
        }

        // Happy sparkle
        if (emotion == "happy" && frameIndex % 20 < 10)
        {
            var sparkle = new TextBlock { Text = "✨", FontSize = 12, Opacity = 0.6 };
            Canvas.SetLeft(sparkle, cx + 35);
            Canvas.SetTop(sparkle, cy - 25);
            _canvas!.Children.Add(sparkle);

            var sparkle2 = new TextBlock { Text = "✨", FontSize = 10, Opacity = 0.4 };
            Canvas.SetLeft(sparkle2, cx - 40);
            Canvas.SetTop(sparkle2, cy - 15);
            _canvas!.Children.Add(sparkle2);
        }

        // Angry steam
        if (emotion == "angry")
        {
            var steam = new TextBlock { Text = "💢", FontSize = 14 };
            Canvas.SetLeft(steam, cx + 30);
            Canvas.SetTop(steam, cy - 35);
            _canvas!.Children.Add(steam);
        }
    }

    private void DrawCephalon(double cx, double cy, string emotion, int frameIndex, CharacterVisual v)
    {
        var glowColor = (Color)ColorConverter.ConvertFromString(v.CephalonGlow);
        var bodyColor = (Color)ColorConverter.ConvertFromString(v.BodyColor);
        var eyeColor = (Color)ColorConverter.ConvertFromString(v.EyeOpen);
        var mouthColor = (Color)ColorConverter.ConvertFromString(v.MouthHappy);

        // Body — hexahedron (six-sided polygon)
        var bodyGeom = new PathGeometry();
        var bodyFig = new PathFigure { StartPoint = new Point(cx, cy - 35) };
        bodyFig.Segments.Add(new PolyLineSegment(new[]
        {
            new Point(cx + 30, cy - 20),
            new Point(cx + 35, cy + 10),
            new Point(cx, cy + 30),
            new Point(cx - 35, cy + 10),
            new Point(cx - 30, cy - 20),
        }, true));
        bodyGeom.Figures.Add(bodyFig);

        var body = new System.Windows.Shapes.Path
        {
            Data = bodyGeom,
            Fill = new SolidColorBrush(bodyColor),
            Stroke = new SolidColorBrush(glowColor),
            StrokeThickness = 2
        };
        _canvas!.Children.Add(body);

        // Inner body glow pulse
        var pulseAlpha = (byte)(140 + Math.Sin(frameIndex * 0.08) * 40);
        var innerGeom = new PathGeometry();
        var innerFig = new PathFigure { StartPoint = new Point(cx, cy - 28) };
        innerFig.Segments.Add(new PolyLineSegment(new[]
        {
            new Point(cx + 22, cy - 15),
            new Point(cx + 26, cy + 8),
            new Point(cx, cy + 22),
            new Point(cx - 26, cy + 8),
            new Point(cx - 22, cy - 15),
        }, true));
        innerGeom.Figures.Add(innerFig);

        var innerBody = new System.Windows.Shapes.Path
        {
            Data = innerGeom,
            Fill = new SolidColorBrush(Color.FromArgb(pulseAlpha, glowColor.R, glowColor.G, glowColor.B)),
            StrokeThickness = 0
        };
        _canvas.Children.Add(innerBody);

        // Crack line (Ordis's signature damage)
        var crackColor = Color.FromArgb(180, 0, 191, 255);
        var crackGeom = new PathGeometry();
        var crackFig = new PathFigure { StartPoint = new Point(cx - 15, cy - 25) };
        crackFig.Segments.Add(new PolyLineSegment(new[]
        {
            new Point(cx - 8, cy - 10),
            new Point(cx + 5, cy - 18),
            new Point(cx + 12, cy - 5),
            new Point(cx + 8, cy + 8),
            new Point(cx + 15, cy + 15),
        }, false));
        crackGeom.Figures.Add(crackFig);

        var crack = new System.Windows.Shapes.Path
        {
            Data = crackGeom,
            Stroke = new SolidColorBrush(crackColor),
            StrokeThickness = 1.5,
            StrokeDashArray = new DoubleCollection { 3, 2 }
        };
        _canvas.Children.Add(crack);

        // Eyes — glowing dots
        var leftEye = new Ellipse { Width = 8, Height = 8, Fill = new SolidColorBrush(eyeColor) };
        Canvas.SetLeft(leftEye, cx - 14);
        Canvas.SetTop(leftEye, cy - 6);
        _canvas.Children.Add(leftEye);

        var rightEye = new Ellipse { Width = 8, Height = 8, Fill = new SolidColorBrush(eyeColor) };
        Canvas.SetLeft(rightEye, cx + 6);
        Canvas.SetTop(rightEye, cy - 6);
        _canvas.Children.Add(rightEye);

        // Mouth
        switch (emotion)
        {
            case "happy":
                var happyMouth = new System.Windows.Shapes.Path
                {
                    Data = new PathGeometry
                    {
                        Figures = { new PathFigure(
                            new Point(cx - 5, cy + 10),
                            new[] { new QuadraticBezierSegment(new Point(cx, cy + 16), new Point(cx + 5, cy + 10), true) },
                            false) }
                    },
                    Stroke = new SolidColorBrush(mouthColor),
                    StrokeThickness = 1.5
                };
                _canvas.Children.Add(happyMouth);
                break;
            case "angry":
                var angryMouth = new System.Windows.Shapes.Path
                {
                    Data = new PathGeometry
                    {
                        Figures = { new PathFigure(
                            new Point(cx - 5, cy + 14),
                            new[] { new QuadraticBezierSegment(new Point(cx, cy + 8), new Point(cx + 5, cy + 14), true) },
                            false) }
                    },
                    Stroke = new SolidColorBrush(mouthColor),
                    StrokeThickness = 1.5
                };
                _canvas.Children.Add(angryMouth);
                break;
            default:
                var neutralMouth = new Line
                {
                    X1 = cx - 5, Y1 = cy + 12, X2 = cx + 5, Y2 = cy + 12,
                    Stroke = new SolidColorBrush(mouthColor), StrokeThickness = 1.5
                };
                _canvas.Children.Add(neutralMouth);
                break;
        }

        // Radio-wave ripple when not sleeping
        if (emotion != "sleeping" && frameIndex % 40 < 20)
        {
            for (int i = 0; i < 3; i++)
            {
                var rippleSize = 35 + i * 12 + Math.Sin(frameIndex * 0.3 + i) * 4;
                var rippleAlpha = (byte)(60 - i * 15);
                var ripple = new Ellipse
                {
                    Width = rippleSize,
                    Height = rippleSize * 0.4,
                    Stroke = new SolidColorBrush(Color.FromArgb(rippleAlpha, glowColor.R, glowColor.G, glowColor.B)),
                    StrokeThickness = 1
                };
                Canvas.SetLeft(ripple, cx - rippleSize / 2);
                Canvas.SetTop(ripple, cy + 25 + i * 5);
                _canvas.Children.Add(ripple);
            }
        }
    }

    private class CharacterVisual
    {
        public string BodyColor { get; init; } = "#FFF0F0";
        public string EarColor { get; init; } = "#FFB6C1";
        public string CheekColor { get; init; } = "#FFB6C1";
        public string EyeOpen { get; init; } = "#333333";
        public string EyeClosed { get; init; } = "#999999";
        public string MouthHappy { get; init; } = "#FF69B4";
        public string MouthSad { get; init; } = "#888888";
        public string AccentColor { get; init; } = "#FF69B4";
        public bool HasWhiskers { get; init; }
        public bool HasCatEars { get; init; }
        public bool IsCephalon { get; init; }
        public string CephalonGlow { get; init; } = "#00BFFF";
        public double EarOffsetX { get; init; }
        public double EarOffsetY { get; init; }
    }
}
