using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using AotForms;

namespace Armora
{
    public sealed class OverlayForm : Form
    {
        private const int WsExTransparent = 0x20;
        private const int WsExLayered = 0x80000;
        private const int WsExToolWindow = 0x80;
        private const byte AcSrcOver = 0x00;
        private const byte AcSrcAlpha = 0x01;
        private const int UlwAlpha = 0x02;

        [StructLayout(LayoutKind.Sequential)]
        private struct Rect { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct PointApi { public int X, Y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct SizeApi { public int Width, Height; }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct BlendFunction
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BitmapInfoHeader
        {
            public int biSize;
            public int biWidth;
            public int biHeight;
            public short biPlanes;
            public short biBitCount;
            public int biCompression;
            public int biSizeImage;
            public int biXPelsPerMeter;
            public int biYPelsPerMeter;
            public int biClrUsed;
            public int biClrImportant;
        }

        private delegate bool EnumWinProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWinProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumChildWindows(IntPtr hWndParent, EnumWinProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out Rect lpRect);

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UpdateLayeredWindow(
            IntPtr hwnd, IntPtr hdcDst, ref PointApi pptDst, ref SizeApi psize,
            IntPtr hdcSrc, ref PointApi pptSrc, int crKey, ref BlendFunction pblend, int dwFlags);

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr hDC);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateDIBSection(IntPtr hdc, ref BitmapInfoHeader pbmi, uint iUsage, out IntPtr ppvBits, IntPtr hSection, uint dwOffset);

        [DllImport("kernel32.dll")]
        private static extern void RtlZeroMemory(IntPtr dst, UIntPtr length);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

        private IntPtr _hwnd = IntPtr.Zero;
        private IntPtr _targetHwnd = IntPtr.Zero;
        private IntPtr _memDc = IntPtr.Zero;
        private IntPtr _dib = IntPtr.Zero;
        private IntPtr _oldDib = IntPtr.Zero;
        private IntPtr _dibBits = IntPtr.Zero;
        private int _bmpW, _bmpH;

        private readonly Pen _penOutline = new(Color.FromArgb(200, 0, 0, 0), 2.5f);
        private readonly SolidBrush _hpGreen = new(Color.LimeGreen);
        private readonly SolidBrush _hpGold = new(Color.Gold);
        private readonly SolidBrush _hpRed = new(Color.Red);
        private readonly SolidBrush _hpBg = new(Color.FromArgb(170, 15, 15, 15));
        private readonly SolidBrush _shadowBrush = new(Color.FromArgb(210, 0, 0, 0));
        private readonly SolidBrush _hudBg = new(Color.FromArgb(165, 12, 16, 24));
        private readonly SolidBrush _hudAccent = new(Color.FromArgb(56, 189, 248));
        private readonly Font _hudFont = new("Segoe UI", 8.5f, FontStyle.Bold);

        private int _fpsCounter;
        private int _currentFps;
        private long _lastFpsTick = Environment.TickCount;

        public int CurrentFps => _currentFps;

        public OverlayForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Bounds = new Rectangle(-10000, -10000, 1, 1);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= WsExTransparent | WsExLayered | WsExToolWindow;
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            _hwnd = Handle;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _penOutline.Dispose();
                _hpGreen.Dispose();
                _hpGold.Dispose();
                _hpRed.Dispose();
                _hpBg.Dispose();
                _shadowBrush.Dispose();
                _hudBg.Dispose();
                _hudAccent.Dispose();
                _hudFont.Dispose();
            }
            FreeDib();
            base.Dispose(disposing);
        }

        private void FreeDib()
        {
            if (_memDc != IntPtr.Zero && _oldDib != IntPtr.Zero)
                SelectObject(_memDc, _oldDib);
            if (_dib != IntPtr.Zero)
            {
                DeleteObject(_dib);
                _dib = IntPtr.Zero;
            }
            if (_memDc != IntPtr.Zero)
            {
                DeleteDC(_memDc);
                _memDc = IntPtr.Zero;
            }
            _oldDib = IntPtr.Zero;
            _dibBits = IntPtr.Zero;
            _bmpW = 0;
            _bmpH = 0;
        }

        private void EnsureDib(int w, int h)
        {
            if (_memDc != IntPtr.Zero && _dib != IntPtr.Zero && _bmpW == w && _bmpH == h)
                return;

            FreeDib();
            IntPtr screenDc = GetDC(IntPtr.Zero);
            _memDc = CreateCompatibleDC(screenDc);

            var bmi = new BitmapInfoHeader
            {
                biSize = Marshal.SizeOf<BitmapInfoHeader>(),
                biWidth = w,
                biHeight = -h,
                biPlanes = 1,
                biBitCount = 32,
                biCompression = 0
            };

            _dib = CreateDIBSection(_memDc, ref bmi, 0, out _dibBits, IntPtr.Zero, 0);
            _oldDib = SelectObject(_memDc, _dib);
            ReleaseDC(IntPtr.Zero, screenDc);
            _bmpW = w;
            _bmpH = h;
        }

        private static IntPtr FindHdPlayerRenderWindow()
        {
            var procs = Process.GetProcessesByName("HD-Player");
            if (procs.Length == 0) return IntPtr.Zero;

            var pids = new System.Collections.Generic.HashSet<uint>();
            foreach (var p in procs)
            {
                try { pids.Add((uint)p.Id); } catch { }
            }

            IntPtr found = IntPtr.Zero;
            EnumWindows((hwnd, _) =>
            {
                if (!IsWindowVisible(hwnd)) return true;
                GetWindowThreadProcessId(hwnd, out uint pid);
                if (!pids.Contains(pid)) return true;

                IntPtr renderChild = IntPtr.Zero;
                EnumChildWindows(hwnd, (child, __) =>
                {
                    if (!IsWindowVisible(child)) return true;
                    var sb = new StringBuilder(128);
                    GetWindowText(child, sb, sb.Capacity);
                    string title = sb.ToString();
                    if (!string.IsNullOrEmpty(title) && title != "HD-Player")
                    {
                        renderChild = child;
                        return false;
                    }
                    return true;
                }, IntPtr.Zero);

                found = renderChild != IntPtr.Zero ? renderChild : hwnd;
                return false;
            }, IntPtr.Zero);

            return found;
        }

        public void SyncToEmulator()
        {
            if (_hwnd == IntPtr.Zero) return;

            if (_targetHwnd == IntPtr.Zero || !IsWindow(_targetHwnd))
                _targetHwnd = FindHdPlayerRenderWindow();

            if (_targetHwnd == IntPtr.Zero || !GetWindowRect(_targetHwnd, out Rect r))
                return;

            int w = r.Right - r.Left;
            int h = r.Bottom - r.Top;
            if (w < 100 || h < 100) return;

            Core.Handle = _targetHwnd;
            Core.X = r.Left;
            Core.Y = r.Top;
            Core.Width = w;
            Core.Height = h;

            EnsureDib(w, h);
            if (_dibBits != IntPtr.Zero)
                RtlZeroMemory(_dibBits, (UIntPtr)(w * h * 4));

            using (var g = Graphics.FromHdc(_memDc))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                RenderEsp(g, w, h);
            }

            IntPtr screenDc = GetDC(IntPtr.Zero);
            var dstPt = new PointApi { X = r.Left, Y = r.Top };
            var dstSz = new SizeApi { Width = w, Height = h };
            var srcPt = new PointApi { X = 0, Y = 0 };
            var blend = new BlendFunction
            {
                BlendOp = AcSrcOver,
                BlendFlags = 0,
                SourceConstantAlpha = 255,
                AlphaFormat = AcSrcAlpha
            };
            UpdateLayeredWindow(_hwnd, screenDc, ref dstPt, ref dstSz, _memDc, ref srcPt, 0, ref blend, UlwAlpha);
            ReleaseDC(IntPtr.Zero, screenDc);

            _fpsCounter++;
            long now = Environment.TickCount;
            if (now - _lastFpsTick >= 1000)
            {
                _currentFps = _fpsCounter;
                _fpsCounter = 0;
                _lastFpsTick = now;
            }
        }

        private void RenderEsp(Graphics g, int w, int h)
        {
            if (!Config.EnableESP)
                return;

            int activeEntities = 0;

            float fontSize = Math.Max(7f, Math.Min(14f, Config.FontSize));
            using var font = new Font("Segoe UI", fontSize, FontStyle.Bold);
            using var smallFont = new Font("Segoe UI", Math.Max(6.5f, fontSize - 1f), FontStyle.Bold);
            using var penBox = new Pen(Config.BoxColor, Config.BoxThickness);
            using var penBot = new Pen(Config.BotColor, Config.BoxThickness);
            using var penKnocked = new Pen(Config.KnockedColor, Config.BoxThickness);
            using var penSkeleton = new Pen(Config.SkeletonColor, Config.SkeletonThickness);
            using var penLine = new Pen(Config.LineColor, Config.LineThickness);
            using var textBrush = new SolidBrush(Config.TextColor);
            using var botBrush = new SolidBrush(Config.BotColor);
            using var knockedBrush = new SolidBrush(Config.KnockedColor);
            using var fillBrush = new SolidBrush(Color.FromArgb(Math.Max(0, Math.Min(180, Config.BoxFillAlpha)), Config.BoxColor));

            if (Core.HaveMatrix && Core.Entities.Count > 0)
            {
                Matrix4x4 viewMatrix = Core.CameraMatrix;

                foreach (var kv in Core.Entities)
                {
                    Entity entity = kv.Value;
                    if (entity == null || entity.IsDead || !entity.IsKnown)
                        continue;

                    if (entity.IsTeam == Bool3.True)
                        continue;

                    if (Config.IgnoreKnocked && entity.IsKnocked)
                        continue;

                    if (Config.IgnoreBots && entity.IsClientBot)
                        continue;

                    if (entity.Distance > Config.ESPMaxDistance)
                        continue;

                    Vector2 headScreen = W2S.WorldToScreen(viewMatrix, entity.Head, w, h);
                    Vector2 rootScreen = W2S.WorldToScreen(viewMatrix, entity.Root, w, h);

                    if (headScreen.X <= 0 || headScreen.Y <= 0 || rootScreen.X <= 0 || rootScreen.Y <= 0)
                        continue;
                    if (headScreen.X > w || rootScreen.X > w)
                        continue;

                    activeEntities++;

                    float boxHeight = Math.Abs(rootScreen.Y - headScreen.Y);
                    if (boxHeight < 4f) boxHeight = 4f;
                    float boxWidth = boxHeight * 0.55f;
                    float boxX = headScreen.X - boxWidth * 0.5f;
                    float boxY = headScreen.Y - boxHeight * 0.12f;
                    float fullHeight = boxHeight * 1.15f;

                    Pen activePen = entity.IsKnocked ? penKnocked : (entity.IsClientBot ? penBot : penBox);

                    if (Config.ESPLine)
                    {
                        float startY = Config.LineOrigin switch
                        {
                            EspLineOrigin.Center => h * 0.5f,
                            EspLineOrigin.Bottom => h,
                            _ => 0f
                        };
                        float endY = Config.LineOrigin == EspLineOrigin.Bottom ? boxY + fullHeight : boxY;
                        g.DrawLine(penLine, w * 0.5f, startY, headScreen.X, endY);
                    }

                    if (Config.ESPBox)
                    {
                        if (Config.BoxStyle == EspBoxStyle.Filled)
                        {
                            g.FillRectangle(fillBrush, boxX, boxY, boxWidth, fullHeight);
                            DrawFullBox(g, activePen, boxX, boxY, boxWidth, fullHeight);
                        }
                        else if (Config.BoxStyle == EspBoxStyle.Corner)
                        {
                            DrawCornerBox(g, activePen, boxX, boxY, boxWidth, fullHeight);
                        }
                        else
                        {
                            DrawFullBox(g, activePen, boxX, boxY, boxWidth, fullHeight);
                        }
                    }

                    if (Config.ESPSkeleton)
                    {
                        DrawSkeleton(g, penSkeleton, viewMatrix, entity, w, h);
                    }

                    if (Config.ESPHeadDot)
                    {
                        float r = Math.Max(2.5f, Math.Min(6f, boxHeight * 0.06f));
                        g.FillEllipse(entity.IsClientBot ? botBrush : textBrush, headScreen.X - r, headScreen.Y - r, r * 2f, r * 2f);
                    }

                    if (Config.ESPHealth)
                    {
                        float hp = Math.Max(0f, Math.Min(200f, entity.Health));
                        float maxHp = hp > 100f ? 200f : 100f;
                        float ratio = hp / maxHp;
                        float barW = 3.5f;
                        float barX = boxX - 6f;

                        g.FillRectangle(_hpBg, barX - 1f, boxY - 1f, barW + 2f, fullHeight + 2f);
                        float fillH = fullHeight * ratio;
                        Brush hpBrush = ratio > 0.6f ? _hpGreen : (ratio > 0.3f ? _hpGold : _hpRed);
                        g.FillRectangle(hpBrush, barX, boxY + (fullHeight - fillH), barW, fillH);
                    }

                    float textY = boxY - (fontSize + 7f);
                    if (Config.ESPName)
                    {
                        string label = string.IsNullOrWhiteSpace(entity.Name) ? "Player" : entity.Name;
                        if (entity.IsClientBot) label = "[BOT] " + label;
                        else if (entity.IsKnocked) label = "[KNOCK] " + label;
                        DrawCenteredText(g, label, font, entity.IsKnocked ? knockedBrush : (entity.IsClientBot ? botBrush : textBrush), boxX + boxWidth * 0.5f, textY);
                    }

                    float bottomY = boxY + fullHeight + 2f;
                    if (Config.ESPDistance)
                    {
                        DrawCenteredText(g, $"{entity.Distance:F0}m", smallFont, textBrush, boxX + boxWidth * 0.5f, bottomY);
                        bottomY += fontSize + 4f;
                    }

                    if (Config.ESPWeapon && !string.IsNullOrWhiteSpace(entity.WeaponName))
                    {
                        DrawCenteredText(g, entity.WeaponName, smallFont, _hudAccent, boxX + boxWidth * 0.5f, bottomY);
                    }
                }
            }

            if (Config.ShowHudBadge)
            {
                g.FillRectangle(_hudBg, 10, 10, 200, 24);
                g.DrawString($"ARMORA ESP  |  {activeEntities}  |  {_currentFps} FPS", _hudFont, _hudAccent, 18, 14);
            }
        }

        private void DrawFullBox(Graphics g, Pen pen, float x, float y, float w, float h)
        {
            g.DrawRectangle(_penOutline, x, y, w, h);
            g.DrawRectangle(pen, x, y, w, h);
        }

        private void DrawCornerBox(Graphics g, Pen pen, float x, float y, float w, float h)
        {
            float c = Math.Min(w, h) * 0.28f;
            DrawCornerSegments(g, _penOutline, x, y, w, h, c);
            DrawCornerSegments(g, pen, x, y, w, h, c);
        }

        private static void DrawCornerSegments(Graphics g, Pen pen, float x, float y, float w, float h, float c)
        {
            g.DrawLine(pen, x, y, x + c, y);
            g.DrawLine(pen, x, y, x, y + c);

            g.DrawLine(pen, x + w - c, y, x + w, y);
            g.DrawLine(pen, x + w, y, x + w, y + c);

            g.DrawLine(pen, x, y + h, x + c, y + h);
            g.DrawLine(pen, x, y + h - c, x, y + h);

            g.DrawLine(pen, x + w - c, y + h, x + w, y + h);
            g.DrawLine(pen, x + w, y + h - c, x + w, y + h);
        }

        private void DrawSkeleton(Graphics g, Pen pen, Matrix4x4 m, Entity e, int w, int h)
        {
            DrawBoneLink(g, pen, m, e.Head, e.Neck, w, h);
            DrawBoneLink(g, pen, m, e.Neck, e.Spine, w, h);
            DrawBoneLink(g, pen, m, e.Spine, e.Hip, w, h);

            DrawBoneLink(g, pen, m, e.Neck, e.LeftShoulder, w, h);
            DrawBoneLink(g, pen, m, e.LeftShoulder, e.LeftElbow, w, h);
            DrawBoneLink(g, pen, m, e.LeftElbow, e.LeftWrist, w, h);

            DrawBoneLink(g, pen, m, e.Neck, e.RightShoulder, w, h);
            DrawBoneLink(g, pen, m, e.RightShoulder, e.RightElbow, w, h);
            DrawBoneLink(g, pen, m, e.RightElbow, e.RightWrist, w, h);

            DrawBoneLink(g, pen, m, e.Hip, e.LeftCalf, w, h);
            DrawBoneLink(g, pen, m, e.LeftCalf, e.LeftAnkle, w, h);
            DrawBoneLink(g, pen, m, e.LeftAnkle, e.LeftFoot, w, h);

            DrawBoneLink(g, pen, m, e.Hip, e.RightCalf, w, h);
            DrawBoneLink(g, pen, m, e.RightCalf, e.RightAnkle, w, h);
            DrawBoneLink(g, pen, m, e.RightAnkle, e.RightFoot, w, h);
        }

        private static void DrawBoneLink(Graphics g, Pen pen, Matrix4x4 m, Vector3 a, Vector3 b, int w, int h)
        {
            if (a == Vector3.Zero || b == Vector3.Zero) return;
            Vector2 p1 = W2S.WorldToScreen(m, a, w, h);
            Vector2 p2 = W2S.WorldToScreen(m, b, w, h);
            if (p1.X <= 0 || p1.Y <= 0 || p2.X <= 0 || p2.Y <= 0) return;
            if (p1.X > w || p2.X > w || p1.Y > h || p2.Y > h) return;
            g.DrawLine(pen, p1.X, p1.Y, p2.X, p2.Y);
        }

        private void DrawCenteredText(Graphics g, string text, Font font, Brush brush, float cx, float y)
        {
            SizeF sz = g.MeasureString(text, font);
            float x = cx - sz.Width * 0.5f;
            g.DrawString(text, font, _shadowBrush, x + 1f, y + 1f);
            g.DrawString(text, font, brush, x, y);
        }
    }
}
