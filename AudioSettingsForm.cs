#nullable enable
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace NothingMusic
{
    internal sealed class AudioSettingsForm : Form
    {
        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HT_CAPTION = 0x2;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWCP_ROUND = 2;

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private static readonly Color Bg = Color.FromArgb(16, 16, 16);
        private static readonly Color HeaderBg = Color.FromArgb(20, 20, 20);
        private static readonly Color Card = Color.FromArgb(28, 28, 28);
        private static readonly Color CardHover = Color.FromArgb(42, 42, 42);
        private static readonly Color Border = Color.FromArgb(52, 52, 52);
        private static readonly Color TextColor = Color.FromArgb(244, 244, 244);
        private static readonly Color Dim = Color.FromArgb(160, 160, 160);
        private static readonly Color Accent = Color.FromArgb(255, 255, 255);
        private static readonly Color AccentSoft = Color.FromArgb(210, 210, 210);

        private const int ContentWidth = 300;
        private const int LeftMargin = 16;
        private const int HeaderHeight = 52;

        private readonly AudioSettings _settings;
        private readonly BufferedPanel _content;
        private readonly List<(AccentSlider Slider, Func<double> Get)> _sliderSync = new();
        private readonly List<(ToggleSwitch Box, Func<bool> Get)> _checkSync = new();
        private readonly List<(TextBox Box, Func<string> Get)> _textSync = new();
        private readonly List<ButtonHoverAnimator> _hoverAnimators = new();

        private bool _suppress;
        private int _y;

        public event Action<AudioSettings>? SettingsChanged;

        public AudioSettingsForm(AudioSettings settings)
        {
            _settings = settings;

            Text = "Настройки звука";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            BackColor = Bg;
            ClientSize = new Size(360, 620);
            KeyPreview = true;
            DoubleBuffered = true;
            Font = AppFont.Ui(13f);

            BuildHeader();

            _content = new BufferedPanel
            {
                Location = new Point(0, HeaderHeight),
                Size = new Size(ClientSize.Width, ClientSize.Height - HeaderHeight),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = Bg,
                AutoScroll = true,
                AutoScrollMargin = new Size(0, 18)
            };
            Controls.Add(_content);

            BuildContent();
            SyncFromSettings();

            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape) HideAnimated();
            };
            FormClosing += (s, e) =>
            {
                if (e.CloseReason == CloseReason.UserClosing)
                {
                    e.Cancel = true;
                    HideAnimated();
                }
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                foreach (var animator in _hoverAnimators)
                    animator.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int value = DWMWCP_ROUND;
                DwmSetWindowAttribute(Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref value, sizeof(int));
            }
            catch
            {
            }
        }

        public void ShowAnimated(Point target)
        {
            Location = target;
            if (!Visible)
            {
                if (Owner != null)
                    Show(Owner);
                else
                    Show();
            }
        }

        public void HideAnimated()
        {
            if (Visible)
                Hide();
        }

        private void BuildHeader()
        {
            var header = new BufferedPanel
            {
                Location = new Point(0, 0),
                Size = new Size(ClientSize.Width, HeaderHeight),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = HeaderBg
            };
            header.MouseDown += DragWindow;
            header.Paint += (s, e) =>
            {
                using var pen = new Pen(Color.FromArgb(44, 44, 44));
                e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
            };

            var title = new Label
            {
                Text = "Звук",
                ForeColor = TextColor,
                Font = AppFont.Dot(20f),
                AutoSize = true,
                BackColor = HeaderBg,
                Location = new Point(LeftMargin, 14)
            };
            title.MouseDown += DragWindow;

            var close = MakeButton("×", new Size(34, 30), new Point(ClientSize.Width - 46, 11), HeaderBg, TextColor);
            close.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            close.Font = AppFont.Ui(18f);
            close.FlatAppearance.BorderSize = 0;
            close.Click += (s, e) => HideAnimated();
            AttachHover(close, HeaderBg, Color.FromArgb(46, 46, 46), TextColor, TextColor, HeaderBg, HeaderBg);

            header.Controls.Add(title);
            header.Controls.Add(close);
            Controls.Add(header);
        }

        private void DragWindow(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            ReleaseCapture();
            SendMessage(Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0);
        }

        private void BuildContent()
        {
            _y = 18;

            AddSection("Скорость");
            AddSlider("Темп", 0.5, 2.0, 0.01,
                v => v.ToString("0.00") + "x",
                v => _settings.Speed = v,
                () => _settings.Speed);

            AddCheckBox("Сохранять тон", _settings.PreservePitch,
                v => _settings.PreservePitch = v,
                () => _settings.PreservePitch);

            _y += 10;
            AddSection("Эффекты");
            AddCheckBox("Под водой", _settings.Underwater,
                v => _settings.Underwater = v,
                () => _settings.Underwater);

            AddSlider("Глубина", 0, 1, 0.05,
                v => Math.Round(v * 100) + "%",
                v => _settings.UnderwaterDepth = v,
                () => _settings.UnderwaterDepth);

            AddSlider("Реверберация", 0, 1, 0.05,
                v => Math.Round(v * 100) + "%",
                v => _settings.Reverb = v,
                () => _settings.Reverb);

            _y += 10;
            AddSection("Окно");
            AddCheckBox("Системный заголовок", _settings.NativeTitleBar,
                v => _settings.NativeTitleBar = v,
                () => _settings.NativeTitleBar);

            AddCheckBox("Тёмный заголовок", _settings.DarkTitleBar,
                v => _settings.DarkTitleBar = v,
                () => _settings.DarkTitleBar);

            AddTextBox("Название окна", _settings.WindowTitle,
                v => _settings.WindowTitle = v,
                () => _settings.WindowTitle);

            AddCheckBox("Колесо меняет слайдеры", _settings.SliderWheelEnabled,
                v =>
                {
                    _settings.SliderWheelEnabled = v;
                    foreach (var pair in _sliderSync)
                        pair.Slider.WheelEnabled = v;
                },
                () => _settings.SliderWheelEnabled);

            _content.AutoScrollMinSize = new Size(0, _y + 20);
        }


        private Button MakeButton(string text, Size size, Point location, Color backColor, Color foreColor)
        {
            var button = new Button
            {
                Text = text,
                Size = size,
                Location = location,
                FlatStyle = FlatStyle.Flat,
                BackColor = backColor,
                ForeColor = foreColor,
                Cursor = Cursors.Hand,
                TabStop = false,
                UseVisualStyleBackColor = false
            };
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = Border;
            button.FlatAppearance.MouseOverBackColor = backColor;
            button.FlatAppearance.MouseDownBackColor = backColor;
            return button;
        }

        private void AttachHover(Button button, Color normalBack, Color hoverBack, Color normalFore, Color hoverFore, Color normalBorder, Color hoverBorder)
        {
            var animator = new ButtonHoverAnimator(button, normalBack, hoverBack, normalFore, hoverFore, normalBorder, hoverBorder);
            _hoverAnimators.Add(animator);
            button.Disposed += (s, e) => animator.Dispose();
        }

        private void AddSection(string text)
        {
            var label = new Label
            {
                Text = text,
                ForeColor = Accent,
                Font = AppFont.Dot(15f),
                AutoSize = false,
                Width = ContentWidth,
                Height = 22,
                TextAlign = ContentAlignment.MiddleLeft,
                Location = new Point(LeftMargin, _y),
                BackColor = Bg
            };
            _content.Controls.Add(label);
            _y += 28;
        }

        private void AddSlider(string caption, double min, double max, double step,
            Func<double, string> format, Action<double> setter, Func<double> getter)
        {
            var title = new Label
            {
                Text = caption,
                ForeColor = Dim,
                Font = AppFont.Ui(12f),
                AutoSize = false,
                Width = 210,
                Height = 18,
                TextAlign = ContentAlignment.MiddleLeft,
                Location = new Point(LeftMargin, _y),
                BackColor = Bg
            };

            var value = new Label
            {
                Text = format(min),
                ForeColor = TextColor,
                Font = AppFont.Ui(12f, FontStyle.Bold),
                AutoSize = false,
                Width = 90,
                Height = 18,
                TextAlign = ContentAlignment.MiddleRight,
                Location = new Point(LeftMargin + ContentWidth - 90, _y),
                BackColor = Bg
            };

            var slider = new AccentSlider
            {
                Minimum = min,
                Maximum = max,
                Step = step,
                Value = min,
                Width = ContentWidth,
                Location = new Point(LeftMargin, _y + 22),
                AccentColor = Accent,
                AccentColor2 = AccentSoft,
                BackColor = Bg,
                WheelZoneSize = _settings.SliderWheelZone,
                WheelEnabled = _settings.SliderWheelEnabled
            };

            value.Text = format(slider.Value);

            slider.ValueChanged += (s, e) =>
            {
                value.Text = format(slider.Value);
                if (_suppress) return;
                setter(slider.Value);
                RaiseChanged();
            };

            _content.Controls.Add(title);
            _content.Controls.Add(value);
            _content.Controls.Add(slider);
            _sliderSync.Add((slider, getter));

            _y += 58;
        }

        private void AddCheckBox(string text, bool initial, Action<bool> setter, Func<bool> getter)
        {
            var box = new ToggleSwitch
            {
                Text = text,
                ForeColor = TextColor,
                Font = AppFont.Ui(13f),
                BackColor = Bg,
                Checked = initial,
                Size = new Size(ContentWidth, 26),
                Location = new Point(LeftMargin, _y),
                AccentColor = Accent
            };

            box.CheckedChanged += (s, e) =>
            {
                if (_suppress) return;
                setter(box.Checked);
                RaiseChanged();
            };

            _content.Controls.Add(box);
            _checkSync.Add((box, getter));

            _y += 36;
        }

        private void AddTextBox(string caption, string initial, Action<string> setter, Func<string> getter)
        {
            var title = new Label
            {
                Text = caption,
                ForeColor = Dim,
                Font = AppFont.Ui(12f),
                AutoSize = false,
                Width = ContentWidth,
                Height = 18,
                TextAlign = ContentAlignment.MiddleLeft,
                Location = new Point(LeftMargin, _y),
                BackColor = Bg
            };

            var box = new TextBox
            {
                Text = initial ?? string.Empty,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.FromArgb(24, 24, 24),
                ForeColor = TextColor,
                Font = AppFont.Ui(13f),
                Width = ContentWidth,
                Location = new Point(LeftMargin, _y + 22)
            };

            box.TextChanged += (s, e) =>
            {
                if (_suppress) return;
                setter(box.Text);
                RaiseChanged();
            };

            _content.Controls.Add(title);
            _content.Controls.Add(box);
            _textSync.Add((box, getter));

            _y += 54;
        }

        private void SyncFromSettings()
        {
            _suppress = true;
            foreach (var (slider, get) in _sliderSync)
                slider.Value = get();
            foreach (var (box, get) in _checkSync)
                box.Checked = get();
            foreach (var (box, get) in _textSync)
                box.Text = get() ?? string.Empty;
            foreach (var (slider, _) in _sliderSync)
            {
                slider.WheelZoneSize = _settings.SliderWheelZone;
                slider.WheelEnabled = _settings.SliderWheelEnabled;
            }
            _suppress = false;
        }

        private void RaiseChanged()
        {
            _settings.Sanitize();
            SettingsChanged?.Invoke(_settings);
        }

        private sealed class ButtonHoverAnimator : IDisposable
        {
            private readonly Timer _timer;
            private Color _normalBack;
            private Color _hoverBack;
            private Color _normalFore;
            private Color _hoverFore;
            private Color _normalBorder;
            private Color _hoverBorder;
            private float _progress;
            private float _target;

            public Button Button { get; }

            public ButtonHoverAnimator(Button button, Color normalBack, Color hoverBack, Color normalFore, Color hoverFore, Color normalBorder, Color hoverBorder)
            {
                Button = button;
                _normalBack = normalBack;
                _hoverBack = hoverBack;
                _normalFore = normalFore;
                _hoverFore = hoverFore;
                _normalBorder = normalBorder;
                _hoverBorder = hoverBorder;

                _timer = new Timer { Interval = 15 };
                _timer.Tick += (s, e) => Tick();

                button.MouseEnter += (s, e) => AnimateTo(1f);
                button.MouseLeave += (s, e) => AnimateTo(0f);
                Apply();
            }

            public void SetBaseColors(Color normalBack, Color hoverBack, Color normalFore, Color hoverFore, Color normalBorder, Color hoverBorder)
            {
                _normalBack = normalBack;
                _hoverBack = hoverBack;
                _normalFore = normalFore;
                _hoverFore = hoverFore;
                _normalBorder = normalBorder;
                _hoverBorder = hoverBorder;
                Apply();
            }

            private void AnimateTo(float target)
            {
                _target = target;
                if (!WindowsEffects.AnimationsEnabled)
                {
                    _progress = _target;
                    Apply();
                    return;
                }
                _timer.Start();
            }

            private void Tick()
            {
                float diff = _target - _progress;
                if (Math.Abs(diff) < 0.02f)
                {
                    _progress = _target;
                    Apply();
                    _timer.Stop();
                    return;
                }

                _progress += diff * 0.28f;
                Apply();
            }

            private void Apply()
            {
                Button.BackColor = Blend(_normalBack, _hoverBack, _progress);
                Button.ForeColor = Blend(_normalFore, _hoverFore, _progress);
                Button.FlatAppearance.BorderColor = Blend(_normalBorder, _hoverBorder, _progress);
                Button.FlatAppearance.MouseOverBackColor = Button.BackColor;
                Button.FlatAppearance.MouseDownBackColor = Blend(_normalBack, _hoverBack, Math.Min(1f, _progress + 0.12f));
            }

            private static Color Blend(Color from, Color to, float t)
            {
                t = Math.Clamp(t, 0f, 1f);
                return Color.FromArgb(
                    (int)Math.Round(from.A + (to.A - from.A) * t),
                    (int)Math.Round(from.R + (to.R - from.R) * t),
                    (int)Math.Round(from.G + (to.G - from.G) * t),
                    (int)Math.Round(from.B + (to.B - from.B) * t));
            }

            public void Dispose()
            {
                _timer.Stop();
                _timer.Dispose();
            }
        }
    }
}
