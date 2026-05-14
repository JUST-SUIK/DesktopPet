using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace DesktopPet.Modules.DesktopPet.Pet.Services;

public class WpfShapeRenderer : ICharacterRenderer
{
    private Canvas? _canvas;
    private const double FPS = 20.0;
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
        var glow = (Color)ColorConverter.ConvertFromString(v.CephalonGlow);
        var bodyDark = Color.FromRgb(10, 22, 40);
        var bodyMid = Color.FromRgb(26, 58, 92);
        var bodyLight = Color.FromRgb(17, 39, 68);
        var cyan = Color.FromRgb(0, 170, 255);
        var cyanBright = Color.FromRgb(0, 255, 255);
        var white = Color.FromRgb(224, 255, 255);
        var crackColor = Color.FromArgb(200, 0, 255, 255);

        var t = frameIndex;
        var bounce = Math.Sin(t * 0.3) * 1.5;
        var shiftY = bounce;
        var shiftX = 0.0;

        // === Isometric Cube Body ===
        // Top face
        DrawPolygon(cx, cy + shiftY, new[] {
            new Point(0, -28), new Point(-30, -12), new Point(0, 4), new Point(30, -12)
        }, new SolidColorBrush(bodyMid), new Pen(new SolidColorBrush(Color.FromRgb(30, 77, 122)), 1));

        // Left face
        DrawPolygon(cx, cy + shiftY, new[] {
            new Point(-30, -12), new Point(0, 4), new Point(0, 38), new Point(-30, 22)
        }, new SolidColorBrush(bodyDark), new Pen(new SolidColorBrush(Color.FromRgb(13, 40, 66)), 1));

        // Right face
        DrawPolygon(cx, cy + shiftY, new[] {
            new Point(0, 4), new Point(30, -12), new Point(30, 22), new Point(0, 38)
        }, new SolidColorBrush(bodyLight), new Pen(new SolidColorBrush(Color.FromRgb(13, 40, 66)), 1));

        // === Energy Grid Lines ===
        var gridPen = new Pen(new SolidColorBrush(Color.FromArgb(50, 0, 170, 255)), 0.5);
        // Top face grid
        DrawLine(cx - 15, cy - 20 + shiftY, cx - 15, cy - 4 + shiftY, gridPen);
        DrawLine(cx, cy - 28 + shiftY, cx, cy + 4 + shiftY, gridPen);
        DrawLine(cx + 15, cy - 20 + shiftY, cx + 15, cy - 4 + shiftY, gridPen);
        // Left face grid
        DrawLine(cx - 15, cy - 4 + shiftY, cx - 15, cy + 30 + shiftY, gridPen);
        DrawLine(cx, cy + 4 + shiftY, cx, cy + 38 + shiftY, gridPen);
        // Right face grid
        DrawLine(cx + 15, cy - 4 + shiftY, cx + 15, cy + 30 + shiftY, gridPen);

        // === Damage Crack (with glow) ===
        var crackPen = new Pen(new SolidColorBrush(crackColor), 1.2);
        var crackPoints = new[] {
            new Point(cx - 6, cy - 14 + shiftY), new Point(cx - 3, cy - 10 + shiftY),
            new Point(cx - 5, cy - 6 + shiftY), new Point(cx, cy - 4 + shiftY),
            new Point(cx + 3, cy - 2 + shiftY)
        };
        DrawPolyline(crackPoints, crackPen);
        // Extended crack to left face
        var crackPoints2 = new[] {
            new Point(cx - 5, cy - 6 + shiftY), new Point(cx - 8, cy + 2 + shiftY),
            new Point(cx - 6, cy + 14 + shiftY), new Point(cx - 10, cy + 24 + shiftY)
        };
        DrawPolyline(crackPoints2, crackPen);

        // === Central Energy Core ===
        var coreCx = cx;
        var coreCy = cy - 10 + shiftY;
        var corePulse = 1.0 + Math.Sin(t * 0.15) * 0.1;

        // Outer glow halo
        var haloR = 14 * corePulse;
        DrawEllipse(coreCx, coreCy, haloR, haloR, null,
            new Pen(new SolidColorBrush(Color.FromArgb(40, 0, 170, 255)), 6));
        DrawEllipse(coreCx, coreCy, haloR * 0.7, haloR * 0.7, null,
            new Pen(new SolidColorBrush(Color.FromArgb(60, 0, 255, 255)), 3));

        // Inner core layers
        var innerR = 7 * corePulse;
        DrawEllipse(coreCx, coreCy, innerR, innerR,
            new SolidColorBrush(cyan), null);
        DrawEllipse(coreCx, coreCy, innerR * 0.55, innerR * 0.55,
            new SolidColorBrush(Color.FromArgb(240, 224, 255, 255)), null);
        DrawEllipse(coreCx, coreCy, innerR * 0.25, innerR * 0.25,
            new SolidColorBrush(white), null);

        // Core ring
        var ringR = innerR * 1.3;
        DrawEllipse(coreCx, coreCy, ringR, ringR, null,
            new Pen(new SolidColorBrush(Color.FromArgb(150, 0, 255, 255)), 0.8));

        // === Energy Rays ===
        var rayLen = innerR * 1.6;
        var rayPen = new Pen(new SolidColorBrush(Color.FromArgb(80, 0, 255, 255)), 0.8);
        DrawLine(coreCx, coreCy - innerR * 1.1, coreCx, coreCy - rayLen, rayPen);
        DrawLine(coreCx, coreCy + innerR * 1.1, coreCx, coreCy + rayLen, rayPen);
        DrawLine(coreCx - innerR * 1.1, coreCy, coreCx - rayLen, coreCy, rayPen);
        DrawLine(coreCx + innerR * 1.1, coreCy, coreCx + rayLen, coreCy, rayPen);
        // Diagonals
        var diagPen = new Pen(new SolidColorBrush(Color.FromArgb(50, 0, 255, 255)), 0.5);
        var dOff = innerR * 0.7;
        var dLen = innerR * 1.1;
        DrawLine(coreCx - dOff, coreCy - dOff, coreCx - dLen, coreCy - dLen, diagPen);
        DrawLine(coreCx + dOff, coreCy - dOff, coreCx + dLen, coreCy - dLen, diagPen);
        DrawLine(coreCx - dOff, coreCy + dOff, coreCx - dLen, coreCy + dLen, diagPen);
        DrawLine(coreCx + dOff, coreCy + dOff, coreCx + dLen, coreCy + dLen, diagPen);

        // === Orbiting Fragments (8 pieces, 3 orbits) ===
        var fragColor = new SolidColorBrush(bodyMid);
        var fragStroke = new Pen(new SolidColorBrush(cyan), 0.6);
        var orbitDefs = new (double radius, double period, double phase, int count)[]
        {
            (40, 3.0, 0.0, 3),
            (52, 6.0, 0.5, 3),
            (62, 6.0, 1.0, 2),
        };
        foreach (var (radius, period, phase, count) in orbitDefs)
        {
            for (int i = 0; i < count; i++)
            {
                var angle = 2 * Math.PI * t / (period * FPS) + phase + i * 2 * Math.PI / count;
                var fx = coreCx + radius * Math.Cos(angle);
                var fy = coreCy + radius * Math.Sin(angle) * 0.7;
                var size = 3 + (count - i) * 1.5;
                DrawEllipse(fx, fy, size, size * 0.7, fragColor, fragStroke);
            }
        }

        // === Floating large fragments (2 pieces, vertical bounce) ===
        var float1X = cx + 42;
        var float1Y = cy - 10 + Math.Sin(t * 0.42) * 3 + shiftY;
        DrawPolygon(cx, cy + shiftY, new[] {
            new Point(float1X - cx - 6, float1Y - cy - shiftY - 4),
            new Point(float1X - cx + 4, float1Y - cy - shiftY - 6),
            new Point(float1X - cx + 6, float1Y - cy - shiftY + 2),
            new Point(float1X - cx - 3, float1Y - cy - shiftY + 4),
        }, new SolidColorBrush(bodyMid), fragStroke);

        var float2X = cx - 45;
        var float2Y = cy - 18 + Math.Sin(t * 0.33) * 2.5 + shiftY;
        DrawPolygon(cx, cy + shiftY, new[] {
            new Point(float2X - cx - 4, float2Y - cy - shiftY - 3),
            new Point(float2X - cx + 3, float2Y - cy - shiftY - 5),
            new Point(float2X - cx + 5, float2Y - cy - shiftY + 4),
            new Point(float2X - cx - 2, float2Y - cy - shiftY + 2),
        }, new SolidColorBrush(bodyLight), fragStroke);

        // === Energy particles (3, opacity pulse) ===
        var pMask = (byte)(100 + Math.Sin(t * 0.5) * 60);
        var p1 = new Ellipse { Width = 3, Height = 3, Fill = new SolidColorBrush(Color.FromArgb(pMask, 0, 255, 255)) };
        Canvas.SetLeft(p1, cx + 50); Canvas.SetTop(p1, cy - 20 + shiftY);
        _canvas!.Children.Add(p1);
        var p2 = new Ellipse { Width = 2, Height = 2, Fill = new SolidColorBrush(Color.FromArgb((byte)(255 - pMask), 0, 200, 255)) };
        Canvas.SetLeft(p2, cx - 52); Canvas.SetTop(p2, cy + 10 + shiftY);
        _canvas.Children.Add(p2);

        // === Ambient background glow ===
        var ambientR = 48 + Math.Sin(t * 0.1) * 3;
        DrawEllipse(coreCx, coreCy, ambientR, ambientR * 0.9, null,
            new Pen(new SolidColorBrush(Color.FromArgb(20, 0, 170, 255)), ambientR * 0.5));
    }

    // --- Helper draw methods for Cephalon ---
    private void DrawPolygon(double cx, double cy, Point[] relativePoints, Brush? fill, Pen? stroke)
    {
        var pts = new PointCollection(relativePoints.Select(p => new Point(cx + p.X, cy + p.Y)));
        var poly = new Polygon { Points = pts, Fill = fill, Stroke = stroke?.Brush, StrokeThickness = stroke?.Thickness ?? 0 };
        _canvas!.Children.Add(poly);
    }

    private void DrawLine(double x1, double y1, double x2, double y2, Pen pen)
    {
        var line = new Line { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Stroke = pen.Brush, StrokeThickness = pen.Thickness };
        _canvas!.Children.Add(line);
    }

    private void DrawPolyline(Point[] points, Pen pen)
    {
        var geom = new PathGeometry();
        var fig = new PathFigure { StartPoint = points[0] };
        for (int i = 1; i < points.Length; i++)
            fig.Segments.Add(new LineSegment(points[i], true));
        geom.Figures.Add(fig);
        var path = new System.Windows.Shapes.Path { Data = geom, Stroke = pen.Brush, StrokeThickness = pen.Thickness };
        _canvas!.Children.Add(path);
    }

    private void DrawEllipse(double cx, double cy, double rx, double ry, Brush? fill, Pen? stroke)
    {
        var el = new Ellipse
        {
            Width = rx * 2, Height = ry * 2,
            Fill = fill,
            Stroke = stroke?.Brush,
            StrokeThickness = stroke?.Thickness ?? 0
        };
        Canvas.SetLeft(el, cx - rx);
        Canvas.SetTop(el, cy - ry);
        _canvas!.Children.Add(el);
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
