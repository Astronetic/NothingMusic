#nullable enable
using System;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace NothingMusic
{
    internal static class AppFont
    {
        private static readonly PrivateFontCollection Fonts = new();
        private static readonly string? FamilyName;

        static AppFont()
        {
            try
            {
                using Stream? stream = Assembly.GetExecutingAssembly()
                    .GetManifestResourceStream("NothingMusic.Roboto-Regular.ttf");

                if (stream != null)
                {
                    byte[] data = new byte[stream.Length];
                    stream.ReadExactly(data);

                    IntPtr memory = Marshal.AllocCoTaskMem(data.Length);
                    Marshal.Copy(data, 0, memory, data.Length);
                    Fonts.AddMemoryFont(memory, data.Length);

                    if (Fonts.Families.Length > 0)
                        FamilyName = Fonts.Families[0].Name;
                }
            }
            catch
            {
                FamilyName = null;
            }
        }

        public static Font Ui(float pixelSize, FontStyle style = FontStyle.Regular)
        {
            return FamilyName != null
                ? new Font(FamilyName, pixelSize, style, GraphicsUnit.Pixel)
                : new Font("Segoe UI", pixelSize * 0.75f, style, GraphicsUnit.Point);
        }

        public static Font Dot(float pixelSize, FontStyle style = FontStyle.Regular) => Ui(pixelSize, style);
        public static Font Display(float pixelSize, FontStyle style = FontStyle.Regular) => Ui(pixelSize, style);
    }
}
