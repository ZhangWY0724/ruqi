namespace Ruqi.App.Controls;

/// <summary>
/// 首页无框精密辐射刻度倒计时表盘（方案 C）：统一以 30 天满刻度线性映射。
/// </summary>
public sealed class CountdownArcView : GraphicsView
{
    public static readonly BindableProperty HasPlanProperty = BindableProperty.Create(
        nameof(HasPlan), typeof(bool), typeof(CountdownArcView), false,
        propertyChanged: (b, _, _) => ((CountdownArcView)b).Invalidate());

    public static readonly BindableProperty DaysRemainingProperty = BindableProperty.Create(
        nameof(DaysRemaining), typeof(int), typeof(CountdownArcView), 0,
        propertyChanged: (b, _, _) => ((CountdownArcView)b).Invalidate());

    public bool HasPlan
    {
        get => (bool)GetValue(HasPlanProperty);
        set => SetValue(HasPlanProperty, value);
    }

    public int DaysRemaining
    {
        get => (int)GetValue(DaysRemainingProperty);
        set => SetValue(DaysRemainingProperty, value);
    }

    public CountdownArcView()
    {
        HeightRequest = 166;
        WidthRequest = 272;
        HorizontalOptions = LayoutOptions.Center;
        Drawable = new PrecisionTickDrawable(this);
    }

    private sealed class PrecisionTickDrawable(CountdownArcView owner) : IDrawable
    {
        // 从左下 214° 顺时针扫过顶部 90° 到右下 -34°（总跨度 248°）
        private const float StartDeg = 214f;
        private const float SweepDeg = 248f;
        private const int TickSegments = 44;

        private static readonly Color LitPrimary = Color.FromArgb("#5B6CF9");
        private static readonly Color LitToday = Color.FromArgb("#E89B2D");
        private static readonly Color UnlitTick = Color.FromArgb("#DCE2F0");
        private static readonly Color SubtitleColor = Color.FromArgb("#8A94A6");
        private static readonly Color UnitColor = Color.FromArgb("#68738A");
        private static readonly Color NumberColor = Color.FromArgb("#182033");

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            var cx = dirtyRect.Center.X;
            var cy = dirtyRect.Y + dirtyRect.Height * 0.63f;
            var outerRadius = Math.Min(dirtyRect.Width * 0.34f, dirtyRect.Height * 0.54f);
            if (outerRadius <= 16) return;

            canvas.SaveState();
            canvas.StrokeLineCap = LineCap.Round;

            // 1. 计算 30 天满刻度进度比例
            var progress = 0f;
            var isToday = owner.HasPlan && owner.DaysRemaining <= 0;
            if (owner.HasPlan)
            {
                var clamped = Math.Clamp(owner.DaysRemaining, 0, 30);
                progress = clamped >= 30 ? 0.08f : Math.Clamp((30f - clamped) / 30f, 0.08f, 1f);
            }

            // 2. 精密辐射刻度环（45 根圆角短棒，每 4 格一根主刻度）
            for (var i = 0; i <= TickSegments; i++)
            {
                var frac = i / (float)TickSegments;
                var deg = StartDeg - frac * SweepDeg;
                var rad = deg * MathF.PI / 180f;
                var cos = MathF.Cos(rad);
                var sin = MathF.Sin(rad);

                var isMajor = i % 4 == 0;
                var isLit = owner.HasPlan && frac <= progress + 0.008f;

                var tickLen = isMajor ? 14.5f : 9.8f;
                var innerRadius = outerRadius - tickLen;

                canvas.StrokeColor = isLit ? (isToday ? LitToday : LitPrimary) : UnlitTick;
                canvas.StrokeSize = isMajor ? 2.6f : 1.7f;
                canvas.DrawLine(
                    cx + cos * innerRadius,
                    cy - sin * innerRadius,
                    cx + cos * outerRadius,
                    cy - sin * outerRadius);
            }

            // 3. 中央排版
            if (!owner.HasPlan)
            {
                canvas.FontColor = SubtitleColor;
                canvas.FontSize = 16f;
                canvas.Font = Microsoft.Maui.Graphics.Font.DefaultBold;
                canvas.DrawString("暂无计划续费", cx - 90, cy - 16, 180, 32, HorizontalAlignment.Center, VerticalAlignment.Center);
            }
            else
            {
                canvas.FontColor = SubtitleColor;
                canvas.FontSize = 12f;
                canvas.Font = Microsoft.Maui.Graphics.Font.Default;
                canvas.DrawString("距下次续费", cx - 72, cy - 42, 144, 20, HorizontalAlignment.Center, VerticalAlignment.Center);

                if (isToday)
                {
                    canvas.FontColor = LitToday;
                    canvas.FontSize = 36f;
                    canvas.Font = Microsoft.Maui.Graphics.Font.DefaultBold;
                    canvas.DrawString("今天", cx - 90, cy - 14, 180, 48, HorizontalAlignment.Center, VerticalAlignment.Center);
                }
                else
                {
                    var numText = owner.DaysRemaining.ToString();
                    const string unitText = "天";

                    var numSize = canvas.GetStringSize(numText, Microsoft.Maui.Graphics.Font.DefaultBold, 44f);
                    var unitSize = canvas.GetStringSize(unitText, Microsoft.Maui.Graphics.Font.Default, 15f);
                    const float gap = 4f;
                    var totalWidth = numSize.Width + gap + unitSize.Width;
                    var startX = cx - totalWidth / 2f;

                    canvas.FontColor = NumberColor;
                    canvas.FontSize = 44f;
                    canvas.Font = Microsoft.Maui.Graphics.Font.DefaultBold;
                    canvas.DrawString(numText, startX, cy - 18, numSize.Width + 4f, 52, HorizontalAlignment.Left, VerticalAlignment.Center);

                    canvas.FontColor = UnitColor;
                    canvas.FontSize = 15f;
                    canvas.Font = Microsoft.Maui.Graphics.Font.Default;
                    canvas.DrawString(unitText, startX + numSize.Width + gap, cy - 3, unitSize.Width + 6f, 36, HorizontalAlignment.Left, VerticalAlignment.Center);
                }
            }

            canvas.RestoreState();
        }
    }
}
