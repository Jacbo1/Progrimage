using ImageSharpExtensions;
using Jacbo.Math2;
using includes;
using NLua;
using Progrimage.DrawingShapes;
using SixLabors.ImageSharp.Advanced;
using SixLabors.ImageSharp.Drawing;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using System;
using System.Linq;
using Color = SixLabors.ImageSharp.Color;
using PointF = SixLabors.ImageSharp.PointF;
using Rectangle = SixLabors.ImageSharp.Rectangle;
using RectangleF = SixLabors.ImageSharp.RectangleF;
using SizeF = SixLabors.ImageSharp.SizeF;

namespace Progrimage.LuaDefs
{
	public class LuaImage
	{
		#region Fields
		internal PositionedImage<Argb32>? Image;
		#endregion

		#region Constructors
		public LuaImage()
		{
			Image = new();
		}

		public LuaImage(Layer layer)
		{
			Image = layer?.Image ?? new();
		}

		public LuaImage(PositionedImage<Argb32> image)
		{
			Image = image;
		}

		public LuaImage(int x, int y, int width, int height)
		{
			Image = new(new int2(x, y), new int2(width, height));
		}
		#endregion

		#region Properties
		public LuaTable? pos
		{
			get
			{
				try
				{
					if (LuaManager.Current is null || Image is null) return null;
					return LuaManager.Current.CreateVector2(Image.Pos);
				}
				catch (Exception e)
				{
					LuaManager.ReportError(e);
					throw;
				}
			}
			set
			{
				try
				{
					if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
					Image.Pos = LuaManager.ToInt2(value);
				}
				catch (Exception e)
				{
					LuaManager.ReportError(e);
				}
			}
		}

		public LuaTable? size
		{
			get
			{
				try
				{
					if (LuaManager.Current is null || Image is null) return null;
					return LuaManager.Current.CreateVector2(Image.Width, Image.Height);
				}
				catch (Exception e)
				{
					LuaManager.ReportError(e);
					throw;
				}
			}
			set
			{
				try
				{
					if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
					Image.Size = LuaManager.ToInt2(value);
				}
				catch (Exception e)
				{
					LuaManager.ReportError(e);
				}
			}
		}

		public int width
		{
			get => Image?.Width ?? 0;
			set
			{
				try
				{
					if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
					Image.Size = new int2(value, Image.Height);
				}
				catch (Exception e)
				{
					LuaManager.ReportError(e);
				}
			}
		}

		public int height
		{
			get => Image?.Height ?? 0;
			set
			{
				try
				{
					if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
					Image.Size = new int2(Image.Width, value);
				}
				catch (Exception e)
				{
					LuaManager.ReportError(e);
				}
			}
		}

		public int x
		{
			get => Image?.X ?? 0;
			set
			{
				try
				{
					if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
					Image.X = value;
				}
				catch (Exception e)
				{
					LuaManager.ReportError(e);
				}
			}
		}

		public int y
		{
			get => Image?.Y ?? 0;
			set
			{
				try
				{
					if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
					Image.Y = value;
				}
				catch (Exception e)
				{
					LuaManager.ReportError(e);
				}
			}
		}
		#endregion

		#region Public Methods
		public LuaImage? clone()
		{
			try
			{
				if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				return new LuaImage(Image.Clone());
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
				throw;
			}
		}

		public LuaTable? getPixels()
		{
			try
			{
				if (Image?.Image is null) return null;
				if (LuaManager.Current?.Lua is null) { LuaManager.ReportError("Lua is not initialized"); throw new InvalidOperationException("Lua is not initialized"); }

				string[] columns = new string[Image.Width];
				for (int x = 0; x < Image.Width; x++)
				{
					string s = "{";
					for (int y = 0; y < Image.Height; y++)
					{
						if (y != 0) s += ",";
						Argb32 pixel = Image.Image[x, y];
						s += "vec4(" + pixel.R + "," + pixel.G + "," + pixel.B + "," + pixel.A + ")";
					}
					columns[x] = s + "}";
				}

				object?[]? result = LuaManager.Current.Lua.DoString("return {" + string.Join(',', columns) + "}");
				return result?.FirstOrDefault() as LuaTable;
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
				throw;
			}
		}

		public void setPixels(LuaTable? pixels)
		{
			try
			{
				if (Image?.Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				if (pixels is null) { LuaManager.ReportError("pixels is nil"); throw new ArgumentNullException("pixels"); }

				var columnEnum = pixels.Values.GetEnumerator();
				int x = 0;
				while (columnEnum.MoveNext() && x < Image.Width)
				{
					if (columnEnum.Current is not LuaTable column) { x++; continue; }
					int y = 0;
					var pixelEnum = column.Values.GetEnumerator();
					while (pixelEnum.MoveNext() && y < Image.Height)
					{
						if (pixelEnum.Current is LuaTable pixelTable)
							Image.Image[x, y] = LuaManager.ToColor(pixelTable).ToArgb32();
						y++;
					}
					x++;
				}
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public LuaTable? getPixel(int? x, int? y)
		{
			try
			{
				if (Image?.Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				if (LuaManager.Current is null) { LuaManager.ReportError("LuaManager is not initialized"); throw new InvalidOperationException("LuaManager is not initialized"); }
				if (x is null || y is null) { LuaManager.ReportError("Position is nil"); throw new ArgumentNullException("pos"); }
				int ix = x.Value;
				int iy = y.Value;
				if (ix < 0 || iy < 0 || ix >= Image.Width || iy >= Image.Height)
				{
					LuaManager.ReportError($"Pixel coordinate ({ix}, {iy}) is out of bounds for image of size ({Image.Width}, {Image.Height})");
					return null;
				}
				var pixel = Image.Image[ix, iy];
				return LuaManager.Current.CreateVector4(pixel.R, pixel.G, pixel.B, pixel.A);
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
				throw;
			}
		}

		public LuaTable? getPixel(LuaTable? pos)
		{
			try
			{
				if (pos is null) { LuaManager.ReportError("pos is nil"); throw new ArgumentNullException("pos"); }
				int2 ipos = LuaManager.ToInt2(pos);
				return getPixel(ipos.X, ipos.Y);
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
				throw;
			}
		}

		public void setPixel(int? x, int? y, LuaTable? pixel)
		{
			try
			{
				if (Image?.Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				if (x is null || y is null) { LuaManager.ReportError("Position is nil"); throw new ArgumentNullException("pos"); }
				if (pixel is null) { LuaManager.ReportError("pixel is nil"); throw new ArgumentNullException("pixel"); }
				int ix = x.Value;
				int iy = y.Value;
				if (ix < 0 || iy < 0 || ix >= Image.Width || iy >= Image.Height)
				{
					LuaManager.ReportError($"Pixel coordinate ({ix}, {iy}) is out of bounds for image of size ({Image.Width}, {Image.Height})");
					return;
				}
				Image.Image[ix, iy] = LuaManager.ToColor(pixel).ToArgb32();
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void setPixel(LuaTable? pos, LuaTable? pixel)
		{
			try
			{
				if (pos is null) { LuaManager.ReportError("pos is nil"); throw new ArgumentNullException("pos"); }
				int2 ipos = LuaManager.ToInt2(pos);
				setPixel(ipos.X, ipos.Y, pixel);
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public LuaImage? getSubimage(LuaTable? pos, LuaTable? size)
		{
			try
			{
				if (Image?.Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				if (pos is null || size is null) { LuaManager.ReportError("pos or size is nil"); throw new ArgumentNullException("pos"); }
				return new LuaImage(Image.Image.GetSubimage(LuaManager.ToInt2(pos), LuaManager.ToInt2(size)));
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
				throw;
			}
		}

		public LuaImage? getSubimage(int? x, int? y, int? width, int? height)
		{
			try
			{
				if (Image?.Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				if (x is null || y is null || width is null || height is null) { LuaManager.ReportError("Argument is nil"); throw new ArgumentNullException("argument"); }
				return new LuaImage(Image.Image.GetSubimage(new int2(x.Value, y.Value), new int2(width.Value, height.Value)));
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
				throw;
			}
		}

		public void expandToContain(double? x, double? y, double? width, double? height)
		{
			try
			{
				if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				if (x is null || y is null || width is null || height is null) { LuaManager.ReportError("Argument is nil"); throw new ArgumentNullException("argument"); }
				double2 pos = new double2(x.Value, y.Value);
				int2 min = Math2.Floor(pos);
				int2 size = Math2.Ceiling(pos + new double2(width.Value, height.Value)) + 1 - min;
				Image.ExpandToContain(min, size);
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void expandToContain(LuaTable? pos, LuaTable? size)
		{
			try
			{
				if (pos is null || size is null) { LuaManager.ReportError("pos or size is nil"); throw new ArgumentNullException("pos"); }
				double2 dpos = LuaManager.ToDouble2(pos);
				double2 dsize = LuaManager.ToDouble2(size);
				expandToContain(dpos.X, dpos.Y, dsize.X, dsize.Y);
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void resize(int? width, int? height)
		{
			try
			{
				if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				if (width is null || height is null) { LuaManager.ReportError("width or height is nil"); throw new ArgumentNullException("width"); }
				Image.Mutate(op => op.Resize(width.Value, height.Value));
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void resize(LuaTable? size)
		{
			try
			{
				if (size is null) { LuaManager.ReportError("size is nil"); throw new ArgumentNullException("size"); }
				int2 isize = LuaManager.ToInt2(size);
				resize(isize.X, isize.Y);
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void resize(int? width, int? height, string? sampler)
		{
			try
			{
				if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				if (width is null || height is null) { LuaManager.ReportError("width or height is nil"); throw new ArgumentNullException("width"); }
				if (string.IsNullOrEmpty(sampler)) { LuaManager.ReportError("sampler is nil"); throw new ArgumentNullException("sampler"); }

				if (sampler == "boxp")
				{
					if (Image.Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
					ISEUtils.HighQualityDownscale(ref Image.Image, new int2(width.Value, height.Value));
					return;
				}

				Image.Mutate(op => op.Resize(width.Value, height.Value, sampler switch
				{
					"bicubic" => KnownResamplers.Bicubic,
					"box" => KnownResamplers.Box,
					"catmullrom" => KnownResamplers.CatmullRom,
					"hermite" => KnownResamplers.Hermite,
					"lanczos2" => KnownResamplers.Lanczos2,
					"lanczos3" => KnownResamplers.Lanczos3,
					"lanczos5" => KnownResamplers.Lanczos5,
					"lanczos8" => KnownResamplers.Lanczos8,
					"mitchell" => KnownResamplers.MitchellNetravali,
					"nearestneighbor" => KnownResamplers.NearestNeighbor,
					"robidoux" => KnownResamplers.Robidoux,
					"robidouxsharp" => KnownResamplers.RobidouxSharp,
					"spline" => KnownResamplers.Spline,
					"triangle" => KnownResamplers.Triangle,
					"welch" => KnownResamplers.Welch,
					_ => throw new Exception("Unknown sampler \"" + sampler + "\"")
				}));
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void resize(LuaTable? size, string? sampler)
		{
			try
			{
				if (size is null) { LuaManager.ReportError("size is nil"); throw new ArgumentNullException("size"); }
				int2 isize = LuaManager.ToInt2(size);
				resize(isize.X, isize.Y, sampler);
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void dispose()
		{
			try
			{
				Image?.Dispose();
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public static bool operator ==(LuaImage? a, LuaImage? b)
		{
			if (ReferenceEquals(a, b)) return true;
			if (a is null || b is null) return false;
			return a.Image == b.Image;
		}

		public static bool operator !=(LuaImage? a, LuaImage? b) => !(a == b);

		public override bool Equals(object? obj) => obj is LuaImage other && this == other;
		public override int GetHashCode() => Image?.GetHashCode() ?? 0;

		#region Drawing
		public void drawImage(LuaImage? overlay, bool? expand = false)
		{
			try
			{
				if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				if (overlay?.Image is null) { LuaManager.ReportError("overlay is nil"); throw new ArgumentNullException("overlay"); }
				Image.DrawOver(overlay.Image, expand ?? false);
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void drawImage(LuaImage? overlay, LuaTable? pos, bool? expand = false)
		{
			try
			{
				if (pos is null) { LuaManager.ReportError("pos is nil"); throw new ArgumentNullException("pos"); }
				int2 ipos = LuaManager.ToInt2(pos);
				drawImage(overlay, ipos.X, ipos.Y, expand);
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void drawImage(LuaImage? overlay, int? x, int? y, bool? expand = false)
		{
			try
			{
				if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				if (overlay?.Image is null) { LuaManager.ReportError("overlay is nil"); throw new ArgumentNullException("overlay"); }
				if (x is null || y is null) { LuaManager.ReportError("Position is nil"); throw new ArgumentNullException("pos"); }
				int2 oldPos = overlay.Image.Pos;
				overlay.Image.Pos = Image.Pos + new int2(x.Value, y.Value);
				Image.DrawOver(overlay.Image, expand ?? false);
				overlay.Image.Pos = oldPos;
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void drawReplace(LuaImage? overlay, bool? expand = false)
		{
			try
			{
				if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				if (overlay?.Image is null) { LuaManager.ReportError("overlay is nil"); throw new ArgumentNullException("overlay"); }
				Image.DrawReplace(overlay.Image, expand ?? false);
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void drawReplace(LuaImage? overlay, LuaTable? pos, bool? expand = false)
		{
			try
			{
				if (pos is null) { LuaManager.ReportError("pos is nil"); throw new ArgumentNullException("pos"); }
				int2 ipos = LuaManager.ToInt2(pos);
				drawReplace(overlay, ipos.X, ipos.Y, expand);
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void drawReplace(LuaImage? overlay, int? x, int? y, bool? expand = false)
		{
			try
			{
				if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				if (overlay?.Image is null) { LuaManager.ReportError("overlay is nil"); throw new ArgumentNullException("overlay"); }
				if (x is null || y is null) { LuaManager.ReportError("Position is nil"); throw new ArgumentNullException("pos"); }
				int2 oldPos = overlay.Image.Pos;
				overlay.Image.Pos = Image.Pos + new int2(x.Value, y.Value);
				Image.DrawReplace(overlay.Image, expand ?? false);
				overlay.Image.Pos = oldPos;
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void drawMask(LuaImage? overlay)
		{
			try
			{
				if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				if (overlay?.Image is null) { LuaManager.ReportError("overlay is nil"); throw new ArgumentNullException("overlay"); }
				Image.DrawMask(overlay.Image);
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void drawMask(LuaImage? overlay, LuaTable? pos)
		{
			try
			{
				if (pos is null) { LuaManager.ReportError("pos is nil"); throw new ArgumentNullException("pos"); }
				int2 ipos = LuaManager.ToInt2(pos);
				drawMask(overlay, ipos.X, ipos.Y);
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void drawMask(LuaImage? overlay, int? x, int? y)
		{
			try
			{
				if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				if (overlay?.Image is null) { LuaManager.ReportError("overlay is nil"); throw new ArgumentNullException("overlay"); }
				if (x is null || y is null) { LuaManager.ReportError("Position is nil"); throw new ArgumentNullException("pos"); }
				int2 oldPos = overlay.Image.Pos;
				overlay.Image.Pos = Image.Pos + new int2(x.Value, y.Value);
				Image.DrawMask(overlay.Image);
				overlay.Image.Pos = oldPos;
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void multiplyColor(LuaTable? color)
		{
			try
			{
				if (Image?.Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				if (color is null) { LuaManager.ReportError("color is nil"); throw new ArgumentNullException("color"); }
				int4 col = Math2.Round(LuaManager.ToColor(color));
				for (int y = 0; y < Image.Height; y++)
				{
					Span<Argb32> row = Image.Image.DangerousGetPixelRowMemory(y).Span;
					for (int x = 0; x < row.Length; x++)
					{
						ref var pixel = ref row[x];

						pixel.R = (byte)Math.Clamp(pixel.R * col.X / byte.MaxValue, 0, 255);
						pixel.G = (byte)Math.Clamp(pixel.G * col.Y / byte.MaxValue, 0, 255);
						pixel.B = (byte)Math.Clamp(pixel.B * col.Z / byte.MaxValue, 0, 255);
						pixel.A = (byte)Math.Clamp(pixel.A * col.W / byte.MaxValue, 0, 255);
					}
				}
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		private void clear(Color color, int x, int y, int width, int height) => Image?.Mutate(op => op.Clear(color, new Rectangle(x, y, width, height)));

		public void clear(LuaTable? color, int? x, int? y, int? width, int? height)
		{
			try
			{
				if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				if (color is null) { LuaManager.ReportError("color is nil"); throw new ArgumentNullException("color"); }
				if (x is null || y is null || width is null || height is null) { LuaManager.ReportError("Argument is nil"); throw new ArgumentNullException("argument"); }
				clear(LuaManager.ToColor(color).ToArgb32(), x.Value, y.Value, width.Value, height.Value);
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void clear(LuaTable? color, LuaTable? pos, LuaTable? size)
		{
			try
			{
				if (pos is null || size is null) { LuaManager.ReportError("pos or size is nil"); throw new ArgumentNullException("pos"); }
				int2 ipos = LuaManager.ToInt2(pos);
				int2 isize = LuaManager.ToInt2(size);
				clear(color, ipos.X, ipos.Y, isize.X, isize.Y);
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void clear(LuaTable? color)
		{
			try
			{
				if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				if (color is null) { LuaManager.ReportError("color is nil"); throw new ArgumentNullException("color"); }
				clear(color, 0, 0, Image.Width, Image.Height);
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void clear()
		{
			try
			{
				if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				clear(Color.Transparent, 0, 0, Image.Width, Image.Height);
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void drawLine(LuaTable? color, double? thickness, double? x1, double? y1, double? x2, double? y2)
		{
			try
			{
				if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				if (color is null || thickness is null || x1 is null || y1 is null || x2 is null || y2 is null) { LuaManager.ReportError("Argument is nil"); throw new ArgumentNullException("argument"); }
				Image.Mutate(op => op.DrawLine(
					LuaManager.ToColor(color).ToArgb32(),
					(float)thickness.Value,
					new PointF((float)x1.Value, (float)y1.Value),
					new PointF((float)x2.Value, (float)y2.Value))
				);
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void drawLine(LuaTable? color, double? thickness, LuaTable? start, LuaTable? end)
		{
			try
			{
				if (start is null || end is null) { LuaManager.ReportError("start or end is nil"); throw new ArgumentNullException("start"); }
				double2 startPos = LuaManager.ToDouble2(start);
				double2 endPos = LuaManager.ToDouble2(end);
				drawLine(color, thickness, startPos.X, startPos.Y, endPos.X, endPos.Y);
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void drawRect(LuaTable? color, double? thickness, double? x, double? y, double? width, double? height)
		{
			try
			{
				if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				if (color is null || thickness is null || x is null || y is null || width is null || height is null) { LuaManager.ReportError("Argument is nil"); throw new ArgumentNullException("argument"); }
				Image.Mutate(op => op.Draw(LuaManager.ToColor(color).ToArgb32(), (float)thickness.Value, new RectangleF((float)x.Value, (float)y.Value, (float)width.Value, (float)height.Value)));
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void drawRect(LuaTable? color, double? thickness, LuaTable? pos, LuaTable? size)
		{
			try
			{
				if (pos is null || size is null) { LuaManager.ReportError("pos or size is nil"); throw new ArgumentNullException("pos"); }
				double2 dpos = LuaManager.ToDouble2(pos);
				double2 dsize = LuaManager.ToDouble2(size);
				drawRect(color, thickness, dpos.X, dpos.Y, dsize.X, dsize.Y);
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void fillRect(LuaTable? color, double? x, double? y, double? width, double? height)
		{
			try
			{
				if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				if (color is null || x is null || y is null || width is null || height is null) { LuaManager.ReportError("Argument is nil"); throw new ArgumentNullException("argument"); }
				Image.Mutate(op => op.Fill(LuaManager.ToColor(color).ToArgb32(), new RectangleF((float)x.Value, (float)y.Value, (float)width.Value, (float)height.Value)));
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void fillRect(LuaTable? color, LuaTable? pos, LuaTable? size)
		{
			try
			{
				if (pos is null || size is null) { LuaManager.ReportError("pos or size is nil"); throw new ArgumentNullException("pos"); }
				double2 dpos = LuaManager.ToDouble2(pos);
				double2 dsize = LuaManager.ToDouble2(size);
				fillRect(color, dpos.X, dpos.Y, dsize.X, dsize.Y);
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void drawOval(LuaTable? color, double? thickness, double? x, double? y, double? width, double? height)
		{
			try
			{
				if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				if (color is null || thickness is null || x is null || y is null || width is null || height is null) { LuaManager.ReportError("Argument is nil"); throw new ArgumentNullException("argument"); }
				Image.Mutate(op => op.Draw(LuaManager.ToColor(color).ToArgb32(), (float)thickness.Value, new EllipsePolygon((float)x.Value, (float)y.Value, (float)width.Value, (float)height.Value)));
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void drawOval(LuaTable? color, double? thickness, LuaTable? pos, LuaTable? size)
		{
			try
			{
				if (pos is null || size is null) { LuaManager.ReportError("pos or size is nil"); throw new ArgumentNullException("pos"); }
				double2 dpos = LuaManager.ToDouble2(pos);
				double2 dsize = LuaManager.ToDouble2(size);
				drawOval(color, thickness, dpos.X, dpos.Y, dsize.X, dsize.Y);
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void fillOval(LuaTable? color, double? x, double? y, double? width, double? height)
		{
			try
			{
				if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				if (color is null || x is null || y is null || width is null || height is null) { LuaManager.ReportError("Argument is nil"); throw new ArgumentNullException("argument"); }
				Image.Mutate(op => op.Fill(LuaManager.ToColor(color).ToArgb32(), new EllipsePolygon((float)x.Value, (float)y.Value, (float)width.Value, (float)height.Value)));
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void fillOval(LuaTable? color, LuaTable? pos, LuaTable? size)
		{
			try
			{
				if (pos is null || size is null) { LuaManager.ReportError("pos or size is nil"); throw new ArgumentNullException("pos"); }
				double2 dpos = LuaManager.ToDouble2(pos);
				double2 dsize = LuaManager.ToDouble2(size);
				fillOval(color, dpos.X, dpos.Y, dsize.X, dsize.Y);
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void drawQuadraticCurve(LuaTable? color, double? thickness, LuaTable? p1, LuaTable? p2, LuaTable? p3)
		{
			try
			{
				if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				if (color is null || thickness is null || p1 is null || p2 is null || p3 is null) { LuaManager.ReportError("Argument is nil"); throw new ArgumentNullException("argument"); }
				Image.Mutate(new DrawingQuadraticCurve(LuaManager.ToColor(color).ToArgb32(), (float)thickness.Value, LuaManager.ToDouble2(p1), LuaManager.ToDouble2(p2), LuaManager.ToDouble2(p3)).Draw);
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void drawCubicCurve(LuaTable? color, double? thickness, LuaTable? p1, LuaTable? p2, LuaTable? p3, LuaTable? p4)
		{
			try
			{
				if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				if (color is null || thickness is null || p1 is null || p2 is null || p3 is null || p4 is null) { LuaManager.ReportError("Argument is nil"); throw new ArgumentNullException("argument"); }
				Image.Mutate(new DrawingCubicCurve(LuaManager.ToColor(color).ToArgb32(), (float)thickness.Value, LuaManager.ToDouble2(p1), LuaManager.ToDouble2(p2), LuaManager.ToDouble2(p3), LuaManager.ToDouble2(p4)).Draw);
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void drawPolygon(LuaTable? color, double? thickness, LuaTable? points)
		{
			try
			{
				if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				if (color is null || thickness is null || points is null) { LuaManager.ReportError("Argument is nil"); throw new ArgumentNullException("argument"); }
				var values = points.Values;
				var valEnum = values.GetEnumerator();
				PointF[] pointfs = new PointF[values.Count];
				for (int i = 0; i < pointfs.Length; i++)
				{
					if (!valEnum.MoveNext() || valEnum.Current is not LuaTable pt) { LuaManager.ReportError("Invalid polygon point"); throw new ArgumentException("Invalid polygon point"); }
					double2 point = LuaManager.ToDouble2(pt);
					pointfs[i] = new PointF((float)point.X, (float)point.Y);
				}
				Image.Mutate(op => op.DrawPolygon(LuaManager.ToColor(color).ToArgb32(), (float)thickness.Value, pointfs));
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void fillPolygon(LuaTable? color, LuaTable? points)
		{
			try
			{
				if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				if (color is null || points is null) { LuaManager.ReportError("Argument is nil"); throw new ArgumentNullException("argument"); }
				var values = points.Values;
				var valEnum = values.GetEnumerator();
				PointF[] pointfs = new PointF[values.Count];
				for (int i = 0; i < pointfs.Length; i++)
				{
					if (!valEnum.MoveNext() || valEnum.Current is not LuaTable pt) { LuaManager.ReportError("Invalid polygon point"); throw new ArgumentException("Invalid polygon point"); }
					double2 point = LuaManager.ToDouble2(pt);
					pointfs[i] = new PointF((float)point.X, (float)point.Y);
				}
				Image.Mutate(op => op.FillPolygon(LuaManager.ToColor(color).ToArgb32(), pointfs));
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void drawArc(LuaTable? color, LuaTable? center, LuaTable? radius, double? thickness, double? startAng, double? angDelta)
		{
			try
			{
				if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				if (color is null || center is null || radius is null || thickness is null || startAng is null || angDelta is null) { LuaManager.ReportError("Argument is nil"); throw new ArgumentNullException("argument"); }
				double2 dcenter = LuaManager.ToDouble2(center);
				double2 dradius = LuaManager.ToDouble2(radius);
				Image.Mutate(op => op.Draw(LuaManager.ToColor(color).ToArgb32(), (float)thickness.Value, new SixLabors.ImageSharp.Drawing.Path(new ArcLineSegment(new PointF((float)dcenter.X, (float)dcenter.Y), new SizeF((float)dradius.X, (float)dradius.Y), 0, (float)startAng.Value, (float)angDelta.Value))));
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void blur()
		{
			try
			{
				if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				Image.Mutate(op => op.GaussianBlur());
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}

		public void blur(double? sigma)
		{
			try
			{
				if (Image is null) { LuaManager.ReportError("Image is nil"); throw new InvalidOperationException("Image is nil"); }
				if (sigma is null) { LuaManager.ReportError("Sigma is nil"); return; }
				Image.Mutate(op => op.GaussianBlur((float)sigma.Value));
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
			}
		}
		#endregion
		#endregion
	}
}

