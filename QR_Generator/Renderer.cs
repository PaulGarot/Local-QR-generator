using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace QR_Generator
{
    /// <summary>
    /// Class responsible for converting a boolean matrix to render-ready formats.
    /// </summary>
    public static class Renderer
    {

        /// <summary>
        /// Converts a boolean matrix to a WriteableBitmap with specified color and optional background painting.
        /// </summary>
        /// <param name="matrix">boolean matrix input</param>
        /// <param name="color">color property</param>
        /// <param name="bgPainted">boolean for painted or transparent background</param>
        /// <returns>A redner ready <see cref="WriteableBitmap"/> of the input</returns>
        public static WriteableBitmap ToBtm(bool[,] matrix, Color color, bool bgPainted = false)
        {
            int scale = 10;
            int margin = 4;
            int size = matrix.GetLength(0);
            int pixelSize = (size + margin * 2) * scale;

            WriteableBitmap bmp = new(
                pixelSize,
                pixelSize,
                96, 96,
                PixelFormats.Bgra32,
                null
            );

            int stride = pixelSize * 4;
            byte[] pixels = new byte[pixelSize * stride];

            for (int y = 0; y < pixelSize; y++)
            {
                int my = (y / scale) - margin;

                for (int x = 0; x < pixelSize; x++)
                {
                    int mx = (x / scale) - margin;

                    bool isPainted =
                        mx >= 0 && mx < size &&
                        my >= 0 && my < size &&
                        matrix[mx, my];

                    int index = (y * stride) + (x * 4);

                    if (isPainted)
                    {
                        pixels[index + 0] = color.B;     // B
                        pixels[index + 1] = color.G;     // G
                        pixels[index + 2] = color.R;     // R
                        pixels[index + 3] = color.A;     // A
                    }
                    else
                    {
                        pixels[index + 0] = 255;
                        pixels[index + 1] = 255;
                        pixels[index + 2] = 255;
                        pixels[index + 3] = bgPainted ? (byte)0 : (byte)255;
                    }
                }
            }

            bmp.WritePixels(
                new Int32Rect(0, 0, pixelSize, pixelSize),
                pixels,
                stride,
                0
            );

            return bmp;
        }
    }
}
