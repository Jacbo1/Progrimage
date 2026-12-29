using ImGuiNET;
using Jacbo.Math2;
using Progrimage.CoroutineUtils;
using Progrimage.DrawingShapes;
using Progrimage.Undo;
using Progrimage.Utils;
using System;

namespace Progrimage.Tools
{
	public class ToolBlurBrush : ITool
	{
		#region Fields
		// Public fields
		public const string CONST_NAME = "Blur Brush";
		public double BlurRadius = 10;
		#endregion

		#region Properties
		public string Name => CONST_NAME;
		public TexPair Icon { get; private set; }
		#endregion

		#region Constructor
		public ToolBlurBrush()
		{
			Icon = new(@"Assets\Textures\Tools\blur.png", Defs.TOOL_ICON_SIZE, true);
		}
		#endregion

		#region ITool Methods
		public void Update(float _)
		{
			double2 cursorPos;
			if (Program.ActiveInstance.BrushSettings.IsPencil)
				cursorPos = MainWindow.MousePosCanvas + (Program.ActiveInstance.BrushSettings.Size % 2 == 1 ? 0.5 : 0);
			else
				cursorPos = MainWindow.MousePosCanvasDouble;
			Program.ActiveInstance.Draw(new DrawingCircleCursor(cursorPos, Program.ActiveInstance.BrushSettings.Size));
		}

		public void OnLayerDeselect(Layer layer)
		{
			Program.ActiveInstance.Stroke.WaitForJobs();
		}

		public void OnSelect(Instance instance)
		{
			instance.BrushMode = BrushMode.Brush;
			instance.Stroke.BrushState = instance.BrushSettings;
			instance.Stroke.SetBrushTexture(instance.BrushSettings.Path);
		}

		public void DrawQuickActionsToolbar()
		{
			var instance = Program.ActiveInstance;

			// Brush size
			int size = instance.BrushSettings.Size;
			ImGui.SetNextItemWidth(100);
			ImGui.DragInt("Brush size", ref size, 1, 1);
			size = Math.Max(size, 1);
			if (size != instance.BrushSettings.Size)
			{
				instance.BrushSettings.Size = size;
				instance.Stroke.BrushState = instance.BrushSettings;
			}

			// Pencil checkbox
			ImGui.SameLine();
			bool isPencil = instance.BrushSettings.IsPencil;
			if (ImGui.Checkbox("Pencil ", ref isPencil))
			{
				instance.BrushSettings.IsPencil = isPencil;
				instance.Stroke.BrushState = instance.BrushSettings;
			}

			// Blur radius slider
			ImGui.SameLine();
			ImGui.SetNextItemWidth(100);
			float temp = (float)BlurRadius;
			if (ImGui.SliderFloat("Blur radius", ref temp, 1, 100))
			{
				BlurRadius = temp;
			}
		}

		public void OnMouseDownCanvas(int2 pos)
		{
			if (!MainWindow.IsDragging) return;
			Program.ActiveInstance.Stroke.Layer = Program.ActiveInstance.ActiveLayer;
			Program.ActiveInstance.Stroke.BeginStroke(MainWindow.MousePosCanvasDouble);
			JobQueue.Queue.Add(new CoroutineJob(Program.ActiveInstance.Changed));
		}

		public void OnMouseMoveCanvasDouble(double2 pos)
		{
			if (!MainWindow.IsDragging) return;
			Program.ActiveInstance.Stroke.ContinueStroke(pos);
			JobQueue.Queue.Add(new CoroutineJob(Program.ActiveInstance.Changed));
		}

		public void OnMouseUp(int2 _, int2 _2)
		{
			Stroke stroke = Program.ActiveInstance.Stroke;
			if (stroke.Layer is null) return;

			var layer = stroke.Layer;
			var image = layer.Image;

			JobQueue.Queue.Add(new CoroutineJob(() => UndoManager.AddUndo(new UndoRegion(layer, stroke.Min, stroke.Size))));

			// Queue the blur operation (runs after undo is recorded, before stroke is cleared)
			JobQueue.Queue.Add(new CoroutineJob(() =>
			{
				float[]? mask = stroke.GetMask();
				if (mask is not null)
					Util.ApplyBlur(image, stroke.Min, stroke.Size, mask, BlurRadius);
				layer.Changed();
			}));

			JobQueue.Queue.Add(new CoroutineJob(() =>
			{
				stroke.Layer = null;
				stroke.QueueClear();
			}));
		}
		#endregion
	}
}
