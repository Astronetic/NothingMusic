#nullable enable
using System;
using System.Drawing;
using System.Windows.Forms;

namespace NothingMusic
{
    internal sealed class BufferedPanel : Panel
    {
        private readonly Timer _scrollTimer;
        private int _scrollTarget;
        private int _scrollCurrent;

        public BufferedPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.FromArgb(16, 16, 16);

            _scrollTimer = new Timer { Interval = 15 };
            _scrollTimer.Tick += (s, e) => AnimateScroll();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            using var brush = new SolidBrush(BackColor);
            e.Graphics.FillRectangle(brush, ClientRectangle);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (e is HandledMouseEventArgs handled)
                handled.Handled = true;

            Point client = PointToClient(MousePosition);
            Control? child = GetChildAtPoint(client);
            if (child is AccentSlider slider && slider.WheelEnabled)
            {
                return;
            }

            int max = Math.Max(0, DisplayRectangle.Height - ClientSize.Height);
            int delta = -Math.Sign(e.Delta) * 72;
            if (delta == 0) return;

            _scrollTarget = Math.Clamp(GetScrollY() + delta, 0, max);
            _scrollCurrent = GetScrollY();
            if (WindowsEffects.AnimationsEnabled)
                _scrollTimer.Start();
            else
                SetScrollY(_scrollTarget);

            base.OnMouseWheel(new MouseEventArgs(e.Button, e.Clicks, e.X, e.Y, 0));
        }

        private void AnimateScroll()
        {
            int diff = _scrollTarget - _scrollCurrent;
            if (Math.Abs(diff) <= 1)
            {
                _scrollCurrent = _scrollTarget;
                SetScrollY(_scrollCurrent);
                _scrollTimer.Stop();
                return;
            }

            int step = (int)Math.Round(diff * 0.22);
            if (step == 0) step = Math.Sign(diff);
            _scrollCurrent += step;
            SetScrollY(_scrollCurrent);
        }

        private int GetScrollY() => -AutoScrollPosition.Y;

        private void SetScrollY(int y)
        {
            y = Math.Max(0, Math.Min(y, Math.Max(0, DisplayRectangle.Height - ClientSize.Height)));
            AutoScrollPosition = new Point(0, y);
            _scrollCurrent = y;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _scrollTimer.Dispose();
            base.Dispose(disposing);
        }
    }
}
