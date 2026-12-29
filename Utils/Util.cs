using ImageSharpExtensions;
using ImGuiNET;
using includes;
using Jacbo.Math2;
using LockedBitmapLibrary;
using Microsoft.Xna.Framework.Graphics;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Advanced;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using Svg;
using Svg.Transforms;
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Numerics;
using System.Runtime.InteropServices;
using Color = SixLabors.ImageSharp.Color;
using Image = SixLabors.ImageSharp.Image;
using Point = SixLabors.ImageSharp.Point;
using PointF = SixLabors.ImageSharp.PointF;
using Rectangle = SixLabors.ImageSharp.Rectangle;
using Size = SixLabors.ImageSharp.Size;
using XnaColor = Microsoft.Xna.Framework.Color;
using XnaVector4 = Microsoft.Xna.Framework.Vector4;

namespace Progrimage.Utils
{
	public static class Util
    {
        private static int _windowID = 0;
        private static Image<Argb32>? _defaultIconImg, _defaultTextureImg;
        private static TexPair _defaultIconTex, _defaultTextureTex;
        private static ImGuiMouseCursor _currentCusor = ImGuiMouseCursor.Arrow;

        public static long Time
        {
            get => DateTime.Now.Ticks / TimeSpan.TicksPerMillisecond;
        }

        /// <summary>
        /// Converts a screen position to a canvas position
        /// </summary>
        /// <param name="pos">Screen position</param>
        /// <returns>Canvas position</returns>
        public static int2 ScreenToCanvas(int2 pos) => Math2.Floor((pos - MainWindow.CanvasOriginDouble) / Program.ActiveInstance.Zoom);
        public static double2 ScreenToCanvasDouble(int2 pos) => (pos - MainWindow.CanvasOriginDouble) / Program.ActiveInstance.Zoom;

        /// <summary>
        /// Converts a canvas position to a screen position
        /// </summary>
        /// <param name="pos">Canvas position</param>
        /// <returns>Screen position</returns>
        public static int2 CanvasToScreen(int2 pos) => Math2.Round((pos + MainWindow.CanvasOriginDouble) * Program.ActiveInstance.Zoom);
        public static double2 CanvasToScreenDouble(int2 pos) => (pos + MainWindow.CanvasOriginDouble) * Program.ActiveInstance.Zoom;
        public static double2 CanvasToScreenDouble(double2 pos) => (pos + MainWindow.CanvasOriginDouble) * Program.ActiveInstance.Zoom;

        /// <summary>
        /// Converts a canvas position to a position on the rendered image
        /// </summary>
        /// <param name="pos">Canvas position</param>
        /// <returns>Rendered position</returns>
        public static int2 CanvasToRender(double2 pos) => Math2.Floor((pos - Program.ActiveInstance.RT_pixMin) * Program.ActiveInstance.Zoom);

		public static double2 CanvasToRenderDouble(double2 pos) => (pos - Program.ActiveInstance.RT_pixMin) * Program.ActiveInstance.Zoom;

        /// <summary>
        /// Gets a unique window ID for ImGui
        /// </summary>
        /// <returns>A unique identifier as a string</returns>
        public static string GetUniqueWindowID()
        {
            _windowID = (_windowID + 1) % int.MaxValue;
            return _windowID.ToString();
        }

        /// <summary>
        /// Allows dragging and dropping a color onto the component
        /// </summary>
        /// <returns>A Vector4 if a color was dropped, else null</returns>
        public static Vector4? DragDropColor()
        {
            if (!ImGui.BeginDragDropTarget()) return null;

            Vector4? col = null;
            unsafe
            {
                ImGuiPayloadPtr payload = ImGui.AcceptDragDropPayload("_COL3F");

                if (payload.NativePtr != null)
                    col = new Vector4(Marshal.PtrToStructure<Vector3>(payload.Data), 1);
                else
                {
                    payload = ImGui.AcceptDragDropPayload("_COL4F");

                    if (payload.NativePtr != null)
                        col = Marshal.PtrToStructure<Vector4>(payload.Data);
                }
            }
            ImGui.EndDragDropTarget();

            return col;
        }

        /// <summary>
        /// Checks whether the user is dragging a color to drop it somewhere
        /// </summary>
        /// <returns>True if dragging</returns>
        public static bool IsDraggingColor()
        {
            unsafe
            {
                ImGuiPayloadPtr payload = ImGui.GetDragDropPayload();
                if (payload.NativePtr != null)
                    return payload.IsDataType("_COL3F") || payload.IsDataType("_COL4F");
            }
            return false;
        }

        public static Argb32 Blend(in Argb32 source, in Argb32 over)
        {
			if (over.A == 0) return source; // Overlay pixel is fully transparent
			if (over.A == 255)
			{
				// Overlay pixel is opaque
				return new(over.R, over.G, over.B, 255);
			}

			int iOverlayAlpha = 255 - over.A;
			int overAlpha = over.A * 255;
			int alpha = overAlpha + source.A * iOverlayAlpha;

			if (source.A == 0)
			{
				// Overlay is the only source of color and will darken if not handled separately
                return new(over.R, over.G, over.B, (byte)(alpha / 255));
			}
			else
			{
                // Blend colors
                return new(
                    (byte)((over.R * overAlpha + source.R * source.A * iOverlayAlpha) / alpha),
                    (byte)((over.G * overAlpha + source.G * source.A * iOverlayAlpha) / alpha),
                    (byte)((over.B * overAlpha + source.B * source.A * iOverlayAlpha) / alpha),
                    (byte)(alpha / 255));
			}
        }

        ///// <summary>
        ///// Alpha blend 2 colors
        ///// </summary>
        ///// <param name="a">Source color</param>
        ///// <param name="b">Overlay color</param>
        ///// <returns>Blended color</returns>
        //public static int4 BlendColors(int4 a, int4 b)
        //{
        //    if (b.W == 255 || a.W == 0) return b; // No need to blend alpha

        //    double aAlpha = a.W / 255.0;
        //    double bAlpha = b.W / 255.0;
        //    double alpha1 = 1 - bAlpha;
        //    double denom = bAlpha + aAlpha * alpha1;
        //    if (denom == 0) return a;
        //    double alphaMult = aAlpha * alpha1;
        //    return new int4(
        //        (int)Math.Round((b.X * bAlpha + a.X * alphaMult) / denom, MidpointRounding.AwayFromZero),
        //        (int)Math.Round((b.Y * bAlpha + a.Y * alphaMult) / denom, MidpointRounding.AwayFromZero),
        //        (int)Math.Round((b.Z * bAlpha + a.Z * alphaMult) / denom, MidpointRounding.AwayFromZero),
        //        (int)Math.Round(b.W + a.W * alpha1, MidpointRounding.AwayFromZero));
        //}

        public static int4 BlendColorsErase(int4 a, int4 b)
        {
            if (b.W == 0) return a;

            double srcAlpha = a.W / 255.0;
            int colorAlpha = 255 - b.W;
            double alpha1 = 1 - srcAlpha;
            double denom = srcAlpha + colorAlpha / 255.0 * alpha1;
            if (denom == 0) return a;

            double alphaMult = colorAlpha * alpha1;
            return new int4(
                (int)Math.Round((b.X * alphaMult + a.X * srcAlpha) / denom, MidpointRounding.AwayFromZero),
                (int)Math.Round((b.Y * alphaMult + a.Y * srcAlpha) / denom, MidpointRounding.AwayFromZero),
                (int)Math.Round((b.Z * alphaMult + a.Z * srcAlpha) / denom, MidpointRounding.AwayFromZero),
                (int)Math.Round(colorAlpha * alpha1 + a.W, MidpointRounding.AwayFromZero));
        }

		/// <summary>
		/// Draws an <see cref="Image"/> to a <see cref="Texture2D"/>
		/// </summary>
		/// <param name="tex">Destination texture</param>
		/// <param name="img">Source image</param>
		public static void DrawImageToTexture2D(Texture2D tex, Image<Rgb24> img)
        {
            XnaColor[] pixels = new XnaColor[tex.Width * tex.Height];

            LimitedParallel.For(0, Math.Min(img.Height, tex.Height), y =>
            {
                int j = y * tex.Width;
                var row = img.DangerousGetPixelRowMemory(y).Span;
                for (int x = 0; x < Math.Min(row.Length, tex.Width); x++)
                {
                    var pixel = row[x];
                    pixels[x + j] = XnaColor.FromNonPremultiplied(pixel.R, pixel.G, pixel.B, 255);
                }
            });
            tex.SetData(pixels);
        }

        /// <summary>
        /// Draws an <see cref="Image"/> to a <see cref="Texture2D"/>
        /// </summary>
        /// <param name="tex">Destination texture</param>
        /// <param name="img">Source image</param>
        public static void DrawImageToTexture2D(Texture2D tex, Image<Argb32> img)
        {
            XnaColor[] pixels = new XnaColor[tex.Width * tex.Height];

			LimitedParallel.For(0, Math.Min(img.Height, tex.Height), y =>
            {
                int j = y * tex.Width;
                var row = img.DangerousGetPixelRowMemory(y).Span;
                for (int x = 0; x < Math.Min(row.Length, tex.Width); x++)
                {
                    var pixel = row[x];
                    pixels[x + j] = XnaColor.FromNonPremultiplied(pixel.R, pixel.G, pixel.B, pixel.A);
                }
            });
            tex.SetData(pixels);
        }

        /// <summary>
        /// Draws an <see cref="Image"/> to a <see cref="Texture2D"/> while supporting alpha
        /// </summary>
        /// <param name="tex">Destination texture (must be SurfaceColor.Color)</param>
        /// <param name="img">Source image</param>
        public static void DrawImageToTexture2DFixSrgb(Texture2D tex, Image<Argb32> img)
        {
            XnaColor[] pixels = new XnaColor[tex.Width * tex.Height];

			LimitedParallel.For(0, Math.Min(img.Height, tex.Height), y =>
            {
                int j = y * img.Width;
                var row = img.DangerousGetPixelRowMemory(y).Span;
                for (int x = 0; x < Math.Min(row.Length, tex.Width); x++)
                {
                    var pixel = row[x];
                    float r = (float)Math.Pow(pixel.R / 255.0, 2.2);
                    float g = (float)Math.Pow(pixel.G / 255.0, 2.2);
                    float b = (float)Math.Pow(pixel.B / 255.0, 2.2);
                    pixels[x + j] = XnaColor.FromNonPremultiplied(new XnaVector4(r, g, b, pixel.A / 255f));
                }
            });
            tex.SetData(pixels);
		}

        public static Image<Argb32> BitmapToImage(Bitmap img)
        {
            LockedBitmap src = new(img);
            Image<Argb32> dest = new(img.Width, img.Height);
			LimitedParallel.For(0, src.Height, y =>
			{
				Span<Argb32> row = dest.DangerousGetPixelRowMemory(y).Span;
				for (int x = 0; x < row.Length; x++)
				{
					SimpleColor srcPixel = src.GetPixel(x, y);
                    ref var destPixel = ref row[x];
					destPixel.A = srcPixel.A;
					destPixel.R = srcPixel.R;
					destPixel.G = srcPixel.G;
					destPixel.B = srcPixel.B;
				}
			});
            src.Unlock();

            return dest;
		}

        public static LockedBitmap ImageToBitmap(Image<Argb32> img)
        {
            LockedBitmap dest = new(img.Width, img.Height, PixelFormat.Format32bppArgb);
            dest.Lock();
			LimitedParallel.For(0, img.Height, y =>
			{
				Span<Argb32> row = img.DangerousGetPixelRowMemory(y).Span;
				for (int x = 0; x < row.Length; x++)
				{
					ref var srcPixel = ref row[x];
                    dest.SetPixel(x, y, new SimpleColor(srcPixel.R, srcPixel.G, srcPixel.B, srcPixel.A));
				}
			});

            return dest;
		}

		/// <summary>
		/// Generates a checkered white and gray background used to indicate transparency
		/// </summary>
		public static Image<Rgb24> GetTransparencyChecker(int width, int height, int checkerSize)
        {
            Image<Rgb24> img = new(width, height, Color.White);
            img.Mutate(i =>
            {
                for (int x = 0; x < (int)Math.Ceiling(width / (double)checkerSize); x++)
                {
                    int x1 = x * checkerSize;
                    for (int y = (x % 2) * checkerSize; y < height; y += checkerSize * 2)
                        i.Fill(Color.LightGray, new Rectangle(x1, y, checkerSize, checkerSize));
                }
            });
            return img;
        }

        public static float GetSliderHeight()
        {
            return MainWindow.Style.FrameBorderSize + MainWindow.Style.FramePadding.Y * 2 + ImGui.GetFontSize();
        }

        /// <summary>
        /// Gets a path to open a file load dialog to
        /// </summary>
        /// <returns>File or directory path</returns>
        public static string? GetLoadPath()
        {
            return Program.ActiveInstance?.LastLoadPath ?? MainWindow.LastLoadPath;
        }

        /// <summary>
        /// Gets a path to open a file save dialog to
        /// </summary>
        /// <returns>File or directory path</returns>
        public static string? GetSavePath()
        {
            return Program.ActiveInstance?.LastSavePath ?? MainWindow.LastSavePath;
        }

        /// <summary>
        /// Sets a default path for opening file load dialog to
        /// </summary>
        public static void SetLastLoadPath(string path)
        {
            if (Program.ActiveInstance != null)
                Program.ActiveInstance.LastLoadPath = path;
            MainWindow.LastLoadPath = path;
        }

        /// <summary>
        /// Sets a default path for opening file save dialog to
        /// </summary>
        public static void SetLastSavePath(string path)
        {
            if (Program.ActiveInstance != null)
                Program.ActiveInstance.LastSavePath = path;
            MainWindow.LastSavePath = path;
        }

        /// <summary>
        /// Scales a size to fit within the size of the target size without exceeding
        /// </summary>
        /// <param name="size">Source Size</param>
        /// <param name="target">Target Size</param>
        public static int2 ScaleToFit(int2 size, int2 target, bool scaleUp = true)
        {
            if (!scaleUp && size.X <= target.X && size.Y <= target.Y) return size;

            // Resize
            double xscale = size.X / (double)target.X;
            double yscale = size.Y / (double)target.Y;
            if (xscale > yscale) return new int2(target.X, (int)Math.Round(size.Y / xscale, MidpointRounding.AwayFromZero));
            else return new int2((int)Math.Round(size.X / yscale, MidpointRounding.AwayFromZero), target.Y);
        }

        /// <summary>
        /// Loads an image saved as L8 into a TexPair
        /// </summary>
        /// <param name="path">Path to the file</param>
        /// <returns>The image</returns>
        public static TexPair LoadA8Texture(string path)
        {
            using var img = Image.Load<L8>(path);
            TexPair pair = MainWindow.CreateTexture(img.Width, img.Height);
            Texture2D tex = pair.Texture;
            XnaColor[] pixels = new XnaColor[tex.Width * tex.Height];
			LimitedParallel.For(0, img.Height, y =>
            {
                int j = y * tex.Width;
                var row = img.DangerousGetPixelRowMemory(y).Span;
                for (int x = 0; x < row.Length; x++)
                {
                    byte value = row[x].PackedValue;
                    ref XnaColor pixel = ref pixels[x + j];
                    pixel.A = value;
                    pixel.R = byte.MaxValue;
                    pixel.G = byte.MaxValue;
                    pixel.B = byte.MaxValue;
                }
            });
            tex.SetData(pixels);
            return pair;
        }

        public static void SaveA8Image(Image<A8> img, string path, bool binary = false)
        {
            using var dest = new Image<L8>(img.Width, img.Height);
            for (int y = 0; y < img.Height; y++)
            {
                var srcRow = img.DangerousGetPixelRowMemory(y).Span;
                var destRow = dest.DangerousGetPixelRowMemory(y).Span;
                for (int x = 0; x < destRow.Length; x++)
                    destRow[x].PackedValue = srcRow[x].PackedValue;
            }
            dest.SaveAsPng(path, new PngEncoder() { ColorType = PngColorType.Grayscale, CompressionLevel = PngCompressionLevel.BestCompression, BitDepth = binary ? PngBitDepth.Bit1 : PngBitDepth.Bit8 });
        }

        public static Rectangle Clamp(Rectangle rect, Rectangle bounds)
        {
            int x = Math.Max(rect.X, bounds.X);
            int y = Math.Max(rect.Y, bounds.Y);
            return new Rectangle(
                x, y,
                Math.Min(rect.X + rect.Width, bounds.X + bounds.Width) - x,
                Math.Min(rect.Y + rect.Height, bounds.Y + bounds.Height) - y
            );
        }

        public static void ClearAndSetSize<TPixel>(ref Image<TPixel>? img, int2 size, Color? color = null) where TPixel : unmanaged, IPixel<TPixel>
        {
            if (img is null)
            {
                img = new(size.X, size.Y);
                if (color is null) return;
				img.Mutate(i => i.Clear((Color)color));
				return;
            }

            if (img.Width != size.X || img.Height != size.Y)
            {
                img.Dispose();
                img = new(size.X, size.Y);
				if (color is null) return;
				img.Mutate(i => i.Clear((Color)color));
				return;
            }

            img.Mutate(i => i.Clear(color ?? Color.Transparent));
        }

        public static Image<Argb32> GetDefaultIconImage()
        {
            _defaultIconImg ??= Image.Load<Argb32>(@"Assets\Textures\Icons\default.png");
            return _defaultIconImg;
        }

        public static Image<Argb32> GetDefaultTextureImage()
        {
            _defaultTextureImg ??= Image.Load<Argb32>(@"Assets\Textures\default.png");
            return _defaultTextureImg;
        }

        public static TexPair GetDefaultIconTexture()
        {
            if (!_defaultIconTex.IsValid())
                _defaultIconTex = new(@"Assets\Textures\Icons\default.png", true);
            return _defaultIconTex;
        }

        public static TexPair GetDefaultTexture()
        {
            if (!_defaultTextureTex.IsValid())
                _defaultTextureTex = new(@"Assets\Textures\default.png", true);
            return _defaultTextureTex;
        }

        public static bool Overlaps(this IImageProcessingContext context, int2 pos, int2 size)
        {
            Size contextSize = context.GetCurrentSize();
            return pos + size > int2.Zero  && pos.X < contextSize.Width && pos.Y < contextSize.Height;
        }

        public static bool Overlaps(this IImageProcessingContext context, int2 pos1, int2 pos2, int2 size)
        {
            Size contextSize = context.GetCurrentSize();
            return pos1 < pos2 + size && pos2.X < pos1.X + contextSize.Width && pos2.Y < pos1.Y + contextSize.Height;
        }

        public static bool Overlaps(this IImageProcessingContext context, int2 pos, Image img)
        {
            Size contextSize = context.GetCurrentSize();
            return pos.X + img.Width > 0 && pos.Y + img.Height > 0 && pos.X < contextSize.Width && pos.Y < contextSize.Height;
        }

        public static bool Overlaps(this Image img, int2 pos, int2 size)
        {
            return pos + size > int2.Zero  && pos.X < img.Width && pos.Y < img.Height;
        }

        public static bool Overlaps(this Image target, int2 pos, Image img)
        {
            return pos.X + img.Width > 0 && pos.Y + img.Height > 0 && pos.X < target.Width && pos.Y < target.Height;
        }

        public static void SetMouseCursor() => SetMouseCursor(_currentCusor);

        public static void SetMouseCursor(ImGuiMouseCursor cursor)
        {
            _currentCusor = cursor;
            if (cursor == ImGuiMouseCursor.Arrow || cursor == ImGuiMouseCursor.None)
            {
                ImGui.GetIO().MouseDrawCursor = false;
                return;
            }

            ImGui.GetIO().MouseDrawCursor = true;
            ImGui.SetMouseCursor(cursor);
        }

        public static void DrawImageSafe(this IImageProcessingContext context, Image img, int2 pos)
        {
            if (!context.Overlaps(pos, img)) return;
            context.DrawImage(img, new Point(pos.X, pos.Y), 1);
        }

        /// <summary>
        /// Extends an image to contain a region
        /// </summary>
        /// <param name="image">The image to extend</param>
        /// <param name="imagePos">The position of the image</param>
        /// <param name="imageSize">The size of the image</param>
        /// <param name="regionPos">The position of the region</param>
        /// <param name="regionSize">The size of the region</param>
        /// <returns>True if extended, false otherwise</returns>
        public static bool ExtendToContain(ref Image<Argb32>? image, ref int2 imagePos, ref int2 imageSize, int2 regionPos, int2 regionSize)
        {
            if (image is null)
            {
                // Image is null
                image = new(regionSize.X, regionSize.Y);
                imagePos = regionPos;
                imageSize = regionSize;
                return true;
            }

            if (ISEUtils.RectContains(imagePos, imageSize, regionPos, regionSize)) return false; // Region within bounds

            // Extend Image
            imageSize = Math2.Max(regionPos + regionSize, imageSize) - Math2.Min(regionPos, imagePos);
            int2 offset = Math2.Max(regionPos - imagePos, 0);

            var img = image.GetSubimage(offset, imageSize);
            image.Dispose();
            image = img;
            imagePos -= offset;

            return true;
        }

        /// <summary>
        /// Extends an image to contain a region
        /// </summary>
        /// <param name="image">The image to extend</param>
        /// <param name="regionPos">The position of the region</param>
        /// <param name="regionSize">The size of the region</param>
        /// <returns>True if extended, false otherwise</returns>
        public static bool ExtendToContain(ref Image<Argb32>? image, int2 regionPos, int2 regionSize)
        {
            int2 pos = int2.Zero;
            int2 size = new int2(image?.Width ?? 0, image?.Height ?? 0);
            return ExtendToContain(ref image, ref pos, ref size, regionPos, regionSize);
        }

        public static Bitmap? LoadSVG(string path, double width, double height, bool fit) => LoadSVG(path, width, height, fit, out double _, out double _);
        public static Bitmap? LoadSVG(string path, double width, double height, bool fit, out double srcWidth, out double srcHeight)
		{
			SvgDocument svgDoc = SvgDocument.Open(path);
			srcWidth = 0;
			srcHeight = 0;
			if (svgDoc == null) return null;

			double ogWidth, ogHeight;
			if (svgDoc.Width.Type == SvgUnitType.Percentage)
			{
				if (svgDoc.ContainsAttribute("viewBox"))
				{
					svgDoc.Width = svgDoc.ViewBox.Width;
					ogWidth = svgDoc.Width.ToDeviceValue(null, UnitRenderingType.Other, null);
				}
				else ogWidth = 100;
			}
			else ogWidth = svgDoc.Width.ToDeviceValue(null, UnitRenderingType.Other, null);
            srcWidth = ogWidth;

			if (svgDoc.Height.Type == SvgUnitType.Percentage)
			{
				if (svgDoc.ContainsAttribute("viewBox"))
				{
					svgDoc.Height = svgDoc.ViewBox.Height;
					ogHeight = svgDoc.Height.ToDeviceValue(null, UnitRenderingType.Other, null);
				}
				else ogHeight = 100;
			}
			else ogHeight = svgDoc.Height.ToDeviceValue(null, UnitRenderingType.Other, null);
            srcHeight = ogHeight;

			SvgScale svgScale = null;
			void SetWidth(float newWidth)
			{
				if (ogWidth == newWidth) return;

				if (svgDoc.Width.Type == SvgUnitType.Percentage)
				{
					svgDoc.Width = (float)newWidth;
					return;
				}
				svgDoc.Width = (float)newWidth;

				if (svgDoc.ContainsAttribute("viewBox")) return;
				svgDoc.Transforms ??= new SvgTransformCollection();

				float scale = newWidth / svgDoc.Bounds.Width;
				if (svgScale == null)
				{
					svgScale = new SvgScale(scale, 1);
					svgDoc.Transforms.Add(svgScale);
				}
				else svgScale.X = scale;
			}

			void SetHeight(float newHeight)
			{
				if (ogHeight == newHeight) return;

				if (svgDoc.Height.Type == SvgUnitType.Percentage)
				{
					svgDoc.Height = newHeight;
					return;
				}
				svgDoc.Height = newHeight;

				if (svgDoc.ContainsAttribute("viewBox")) return;
				svgDoc.Transforms ??= new SvgTransformCollection();

				float scale = newHeight / svgDoc.Bounds.Height;
				if (svgScale == null)
				{
					svgScale = new SvgScale(1, scale);
					svgDoc.Transforms.Add(svgScale);
				}
				else svgScale.Y = scale;
			}

			if (fit)
			{
				double scalex = ogWidth / width;
				double scaley = ogHeight / height;
				if (scalex > scaley) height = ogHeight / scalex;
				else width = ogWidth / scaley;

				SetWidth(Math.Max(1f, (float)width));
				SetHeight(Math.Max(1f, (float)height));
				return svgDoc.Draw();
			}

			SetWidth((float)width);
			SetHeight((float)height);
			return svgDoc.Draw();
		}

		public static string RemoveInvalidChars(string filename)
		{
            char[] arr = Path.GetInvalidFileNameChars();
			for (int i = 0; i < arr.Length; i++)
                filename.Replace(arr[i].ToString(), "");

            arr = Path.GetInvalidPathChars();
			for (int i = 0; i < arr.Length; i++)
                filename.Replace(arr[i].ToString(), "");

			return filename;
		}

		public static int ToInt(object o)
        {
            return o switch
            {
                byte b => b,
                ushort u => u,
                int i => i,
                long l => (int)l,
                double d => (int)d,
                _ => 0
            };
        }

        public static double ToDouble(object o)
        {
            return o switch
            {
				byte b => b,
				ushort u => u,
				int i => i,
                long l => l,
                double d => d,
                _ => 0
            };
        }

        public static int2 Size(this Image img) => new int2(img.Width, img.Height);

        public static Size ToSize(this int2 n) => new Size(n.X, n.Y);

        public static Point ToPoint(this int2 n) => new Point(n.X, n.Y);

        public static PointF ToPointF(this double2 n) => new PointF((float)n.X, (float)n.Y);

        public static int2 ToInt2(this Vector2 v) => new int2((int)Math.Round(v.X, MidpointRounding.AwayFromZero), (int)Math.Round(v.Y, MidpointRounding.AwayFromZero));

        public static Vector4 ToVector4(this Color c)
        {
            var pixel = c.ToPixel<RgbaVector>();
            return new Vector4(pixel.R, pixel.G, pixel.B, pixel.A);
        }

        public static int2 Min(this Rectangle rect) => new int2(rect.X, rect.Y);

        public static int2 Max(this Rectangle rect) => new int2(rect.X + rect.Width - 1, rect.Y + rect.Height - 1);

        public static int2 Size(this Rectangle rect) => new int2(rect.Width, rect.Height);

        /// <summary>
        /// Applies a Gaussian blur to the region of the image covered by the stroke mask,
        /// blending between the original and blurred image based on the mask intensity.
        /// Ported from LockedBitmap.GaussianBlur to work with ImageSharp.
        /// </summary>
        public static void ApplyBlur(PositionedImage<Argb32> positionedImage, int2 maskMin, int2 maskSize, float[] mask, double radius)
        {
            if (radius <= 0) return;
            var img = positionedImage.Image;
            if (img is null) return;

            int2 imagePos = positionedImage.Pos;

            // Calculate overlap between stroke mask and image in image-local coordinates
            int localOX = Math.Max(0, maskMin.X - imagePos.X);
            int localOY = Math.Max(0, maskMin.Y - imagePos.Y);
            int localOX2 = Math.Min(img.Width - 1, maskMin.X + maskSize.X - 1 - imagePos.X);
            int localOY2 = Math.Min(img.Height - 1, maskMin.Y + maskSize.Y - 1 - imagePos.Y);
            int overlapW = localOX2 - localOX + 1;
            int overlapH = localOY2 - localOY + 1;

            if (overlapW <= 0 || overlapH <= 0) return;

            // Mask-local offset for the overlap
            int maskOX = Math.Max(0, imagePos.X - maskMin.X);
            int maskOY = Math.Max(0, imagePos.Y - maskMin.Y);

            var kernel = GuassianKernel.GetKernel(radius);
            int radiusInt = kernel.RadiusInt;
            int width1 = img.Width - 1;
            int height1 = img.Height - 1;

            // Grow scan region to include pixels needed for kernel
            int growTop = Math.Min(radiusInt, localOY);
            int growBottom = Math.Min(radiusInt, height1 - localOY2);
            int scanHeight = overlapH + growTop + growBottom;

            int scanStartY = localOY - growTop;

            // Temp buffer stores premultiplied RGBA: X=R*A, Y=G*A, Z=B*A, W=A
            double4[] temp = new double4[overlapW * scanHeight];

            // First pass: horizontal blur (read from source, write to temp)
            LimitedParallel.For(0, scanHeight, y =>
            {
                int imageY = y + scanStartY;
                int rowOffset = y * overlapW;
                Span<Argb32> sourceRow = img.DangerousGetPixelRowMemory(imageY).Span;

                for (int x = 0; x < overlapW; x++)
                {
                    int imageX = x + localOX;
                    double4 pixel = default;
                    double weight = 0;
                    int kernelMax = Math.Min(radiusInt, width1 - imageX);

                    for (int k = -Math.Min(imageX, radiusInt); k <= kernelMax; k++)
                    {
                        double f = kernel.Kernel[k + radiusInt];
                        if (f == 0) continue;

                        weight += f;

                        // Read pixel and premultiply RGB by alpha
                        Argb32 c = sourceRow[imageX + k];
                        pixel.X += f * c.R * c.A;
                        pixel.Y += f * c.G * c.A;
                        pixel.Z += f * c.B * c.A;
                        pixel.W += f * c.A;
                    }

                    if (weight != 0) temp[rowOffset + x] = pixel / weight;
                }
            });

            // Second pass: vertical blur (read from temp, write back to temp)
            LimitedParallel.For(0, overlapW, x =>
            {
                for (int y = growTop; y < overlapH + growTop; y++)
                {
                    int imageY = y + scanStartY;
                    int rowOffset = y * overlapW;
                    double4 pixel = default;
                    double weight = 0;
                    int kernelMax = Math.Min(radiusInt, height1 - imageY);

                    for (int k = -Math.Min(imageY, radiusInt); k <= kernelMax; k++)
                    {
                        double f = kernel.Kernel[k + radiusInt];
                        if (f == 0) continue;

                        weight += f;
                        pixel += temp[(y + k) * overlapW + x] * f;
                    }

                    if (weight != 0) temp[y * overlapW + x] = pixel / weight;
                }
            });

            // Write back to image, blending with original based on mask values
            LimitedParallel.For(0, overlapH, y =>
            {
                int rowOffset = (y + growTop) * overlapW;
                Span<Argb32> row = img.DangerousGetPixelRowMemory(y + localOY).Span;
                int maskYBase = (y + maskOY) * maskSize.X;

                for (int x = 0; x < overlapW; x++)
                {
                    float maskValue = mask[x + maskOX + maskYBase];
                    if (maskValue <= 0) continue;

                    var pixel = temp[x + rowOffset];

                    // Unpremultiply alpha
                    byte blurredR, blurredG, blurredB, blurredA;
                    if (pixel.W == 0)
                    {
                        blurredR = 0;
                        blurredG = 0;
                        blurredB = 0;
                        blurredA = 0;
                    }
                    else
                    {
                        blurredR = (byte)Math.Round(pixel.X / pixel.W, MidpointRounding.AwayFromZero);
                        blurredG = (byte)Math.Round(pixel.Y / pixel.W, MidpointRounding.AwayFromZero);
                        blurredB = (byte)Math.Round(pixel.Z / pixel.W, MidpointRounding.AwayFromZero);
                        blurredA = (byte)Math.Round(pixel.W, MidpointRounding.AwayFromZero);
                    }

                    ref Argb32 dst = ref row[x + localOX];

                    if (maskValue >= 1)
                    {
                        // Fully replace with blurred pixel
                        dst.R = blurredR;
                        dst.G = blurredG;
                        dst.B = blurredB;
                        dst.A = blurredA;
                    }
                    else
                    {
                        // Blend between original and blurred based on mask intensity
                        float invMask = 1 - maskValue;
                        dst.R = (byte)Math.Round(dst.R * invMask + blurredR * maskValue, MidpointRounding.AwayFromZero);
                        dst.G = (byte)Math.Round(dst.G * invMask + blurredG * maskValue, MidpointRounding.AwayFromZero);
                        dst.B = (byte)Math.Round(dst.B * invMask + blurredB * maskValue, MidpointRounding.AwayFromZero);
                        dst.A = (byte)Math.Round(dst.A * invMask + blurredA * maskValue, MidpointRounding.AwayFromZero);
                    }
                }
            });
        }

		/// <summary>
		/// Checks if a URI is a URL or file. The file:// scheme returns <see langword="false"/>. Use <see cref="ExtractURLFilePath(string)"/> to handle file:// URIs.
		/// </summary>
		/// <param name="uri">The URI.</param>
		/// <returns><see langword="true"/> if the URI uses http:// or https:// schemes, <see langword="false"/> otherwise.</returns>
		public static bool IsUrl(string uri)
		{
			if (string.IsNullOrWhiteSpace(uri))
				return false;

			if (!Uri.TryCreate(uri, UriKind.Absolute, out var uriResult))
				return false;

			return uriResult.Scheme == Uri.UriSchemeHttp || uriResult.Scheme == Uri.UriSchemeHttps;
		}

		/// <summary>
		/// Converts a file:// URI to a local file path. No-op for any string that is not a file:// URI.
		/// </summary>
		/// <param name="path">The file path.</param>
		/// <returns>The extracted file path if the provided string is a file:// scheme, otherwise returns the original string.</returns>
		public static string ExtractURLFilePath(string path)
		{
			if (string.IsNullOrWhiteSpace(path))
				return path;

			if (Uri.TryCreate(path, UriKind.Absolute, out var uriResult))
			{
				if (uriResult.Scheme == Uri.UriSchemeFile)
					return uriResult.LocalPath;
			}

			return path;
		}
	}
}
