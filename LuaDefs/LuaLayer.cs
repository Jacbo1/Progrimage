using Jacbo.Math2;
using NLua;
using System;

namespace Progrimage.LuaDefs
{
    public class LuaLayer
	{
		internal LuaImage? LuaImage;
		internal Layer? Layer;

		#region Properties
		public string? name
		{
			get
			{
				try { return Layer?.Name; }
				catch (Exception e) { LuaManager.ReportError(e); throw; }
			}
			set
			{
				try
				{
					if (Layer is null) { LuaManager.ReportError("Layer is nil"); throw new InvalidOperationException("Layer is nil"); }
					Layer.Name = value ?? "";
				}
				catch (Exception e) { LuaManager.ReportError(e); throw; }
			}
		}

		public LuaImage? image
		{
			get => LuaImage;
			set
			{
				try
				{
					if (Layer is null) { LuaManager.ReportError("Layer is nil"); throw new InvalidOperationException("Layer is nil"); }
					if (value?.Image is null) { LuaManager.ReportError("image is nil"); throw new ArgumentNullException("image"); }
					LuaImage = value;
					Layer.Image = LuaImage.Image;
				}
				catch (Exception e) { LuaManager.ReportError(e); throw; }
			}
		}

		public LuaTable? pos
		{
			get
			{
				try { return image?.pos; }
				catch (Exception e) { LuaManager.ReportError(e); throw; }
			}
			set
			{
				try
				{
					if (image is null) { LuaManager.ReportError("Layer image is nil"); throw new InvalidOperationException("Layer image is nil"); }
					image.pos = value;
				}
				catch (Exception e) { LuaManager.ReportError(e); throw; }
			}
		}

		public LuaTable? size
		{
			get
			{
				try { return image?.size; }
				catch (Exception e) { LuaManager.ReportError(e); throw; }
			}
			set
			{
				try
				{
					if (image is null) { LuaManager.ReportError("Layer image is nil"); throw new InvalidOperationException("Layer image is nil"); }
					image.size = value;
				}
				catch (Exception e) { LuaManager.ReportError(e); throw; }
			}
		}

		public int? width
		{
			get
			{
				try { return image?.width; }
				catch (Exception e) { LuaManager.ReportError(e); throw; }
			}
			set
			{
				try
				{
					if (image is null) { LuaManager.ReportError("Layer image is nil"); throw new InvalidOperationException("Layer image is nil"); }
					if (value is null) { LuaManager.ReportError("width is nil"); throw new ArgumentNullException("width"); }
					image.width = value.Value;
				}
				catch (Exception e) { LuaManager.ReportError(e); throw; }
			}
		}

		public int? height
		{
			get
			{
				try { return image?.height; }
				catch (Exception e) { LuaManager.ReportError(e); throw; }
			}
			set
			{
				try
				{
					if (image is null) { LuaManager.ReportError("Layer image is nil"); throw new InvalidOperationException("Layer image is nil"); }
					if (value is null) { LuaManager.ReportError("height is nil"); throw new ArgumentNullException("height"); }
					image.height = value.Value;
				}
				catch (Exception e) { LuaManager.ReportError(e); throw; }
			}
		}

        public int? x
        {
            get
			{
				try { return image?.x; }
				catch (Exception e) { LuaManager.ReportError(e); throw; }
			}
            set
			{
				try
				{
					if (image is null) { LuaManager.ReportError("Layer image is nil"); throw new InvalidOperationException("Layer image is nil"); }
					if (value is null) { LuaManager.ReportError("x is nil"); throw new ArgumentNullException("x"); }
					image.x = value.Value;
				}
				catch (Exception e) { LuaManager.ReportError(e); throw; }
			}
        }

        public int? y
        {
            get
			{
				try { return image?.y; }
				catch (Exception e) { LuaManager.ReportError(e); throw; }
			}
            set
			{
				try
				{
					if (image is null) { LuaManager.ReportError("Layer image is nil"); throw new InvalidOperationException("Layer image is nil"); }
					if (value is null) { LuaManager.ReportError("y is nil"); throw new ArgumentNullException("y"); }
					image.y = value.Value;
				}
				catch (Exception e) { LuaManager.ReportError(e); throw; }
			}
        }
        #endregion

        #region Constructors
        public LuaLayer(Layer? layer)
		{
			if (layer is null)
			{
				Layer = null;
				LuaImage = null;
				return;
			}
			Layer = layer;
			LuaImage = new LuaImage(layer);
		}

		public LuaLayer(int? width, int? height)
		{
			try
			{
				if (Program.ActiveInstance is null)
				{
					LuaManager.ReportError("No active instance");
					Layer = null;
					LuaImage = null;
					return;
				}
				int w = Math.Max(1, width ?? 1);
				int h = Math.Max(1, height ?? 1);
				Layer = new Layer(Program.ActiveInstance, new int2(w, h));
				LuaImage = new LuaImage(Layer);
				Program.ActiveInstance.LayerManager.Add(Layer);
			}
			catch (Exception e)
			{
				LuaManager.ReportError(e);
				Layer = null;
				LuaImage = null;
			}
		}
		#endregion

		#region Public Methods
		public void update()
		{
			try
			{
				if (Layer is null) { LuaManager.ReportError("Layer is nil"); throw new InvalidOperationException("Layer is nil"); }
				Layer.Changed();
			}
			catch (Exception e) { LuaManager.ReportError(e); throw; }
		}

		public void setActive()
		{
			try
			{
				if (Layer is null) { LuaManager.ReportError("Layer is nil"); throw new InvalidOperationException("Layer is nil"); }
				if (Program.ActiveInstance is null) { LuaManager.ReportError("No active instance"); throw new InvalidOperationException("No active instance"); }
				Program.ActiveInstance.ActiveLayer = Layer;
			}
			catch (Exception e) { LuaManager.ReportError(e); throw; }
		}

		public void dispose()
		{
			try
			{
				Layer?.Dispose();
				LuaImage?.dispose();
				Layer = null;
				LuaImage = null;
			}
			catch (Exception e) { LuaManager.ReportError(e); throw; }
		}

		public static bool operator ==(LuaLayer? a, LuaLayer? b)
		{
			if (ReferenceEquals(a, b)) return true;
			if (a is null || b is null) return false;
			return a.Layer == b.Layer;
		}
		public static bool operator !=(LuaLayer? a, LuaLayer? b) => !(a == b);
		public override bool Equals(object? obj) => obj is LuaLayer other && this == other;
		public override int GetHashCode() => Layer?.GetHashCode() ?? 0;
		#endregion
	}
}

