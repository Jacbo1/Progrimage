using Jacbo.Math2;
using NLua;
using Progrimage.CoroutineUtils;
using Progrimage.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Progrimage.LuaDefs
{
    public class LuaManager : IDisposable
    {
        private unsafe struct FuncCallItem
		{
            public string FuncName;
            public object?[] Args;
            public Action? Callback;

			public FuncCallItem(string funcName, object?[] args)
			{
				FuncName = funcName;
				Args = args;
                Callback = null;
			}

			public FuncCallItem(string funcName, Action callback, object?[] args) : this(funcName, args)
            {
                Callback = callback;
            }
		}

        public static LuaManager? Current;
		public string? Error;
		public Lua? Lua;
        private LuaFunction? _createVector2Func, _createVector3Func, _createVector4Func, _callTimersFunc;
        private LuaFunction? _currentCoroutine;
		private Queue<FuncCallItem> _funcCallQueue = new();

		internal static string GetExceptionMessage(Exception? e)
		{
			if (e is null) return "Unknown Lua error";
			if (e.InnerException is not null && !string.IsNullOrWhiteSpace(e.InnerException.Message))
				return e.InnerException.Message;
			return string.IsNullOrWhiteSpace(e.Message) ? e.ToString() : e.Message;
		}

		internal static void ReportError(Exception? e)
		{
			if (Current is null) return;
			Current.Error ??= GetExceptionMessage(e);
		}

		internal static void ReportError(string? message)
		{
			if (Current is null) return;
			if (string.IsNullOrWhiteSpace(message)) message = "Unknown Lua error";
			Current.Error ??= message;
		}

		private void SafeInvokeCallback(Action? callback)
		{
			if (callback is null) return;
			try
			{
				callback();
			}
			catch (Exception e)
			{
				Error ??= GetExceptionMessage(e);
			}
		}

        #region Constructors
        public LuaManager()
        {
            Init();
        }
        #endregion

        #region Public Methods
        public bool CallFunction(string? funcName, params object?[] args)
        {
            if (Error is not null) return true;
            if (string.IsNullOrEmpty(funcName))
            {
                Error ??= "Lua function name is nil or empty";
                return false;
            }
            _funcCallQueue.Enqueue(new FuncCallItem(funcName, args ?? Array.Empty<object?>()));
            return !ProcessFuncCallQueue();
		}

        public bool CallFunction(string? funcName, Action? callback, params object?[] args)
        {
            if (Error is not null) return true;
            if (string.IsNullOrEmpty(funcName))
            {
                Error ??= "Lua function name is nil or empty";
                return false;
            }
            _funcCallQueue.Enqueue(new FuncCallItem(funcName, callback, args ?? Array.Empty<object?>()));
            return !ProcessFuncCallQueue();
		}

		/// <summary>
		/// Resumes the active coroutine if there is one
		/// </summary>
		/// <returns>True if processing a coroutine</returns>
		public bool TryResumeCoroutine()
        {
			if (Error is not null || Lua is null || JobQueue.ShouldYield) return true;
			if (_currentCoroutine is null) return false;
			FuncCallItem item = default;
			bool hasItem = false;
			try
            {
				Lua["timer.calltime"] = Util.Time / 1000.0;
				object?[]? result = _currentCoroutine.Call();
				if (result is not null && result.Length >= 2 && result[0] is bool success && !success)
				{
					Error ??= result[1]?.ToString() ?? "Unknown Lua error";
					_currentCoroutine = null;
					hasItem = _funcCallQueue.TryDequeue(out item);
					if (hasItem) SafeInvokeCallback(item.Callback);
					return true;
				}
                if (result is null || result.Length == 0 || result[0] is not bool b || !b) return true;
                _currentCoroutine = null;
				hasItem = _funcCallQueue.TryDequeue(out item);
				if (hasItem) SafeInvokeCallback(item.Callback);
			}
			catch (Exception e)
			{
                Error ??= GetExceptionMessage(e);
				_currentCoroutine = null;
				if (!hasItem && _funcCallQueue.TryDequeue(out item))
					SafeInvokeCallback(item.Callback);
			}
			return false;
        }

		/// <summary>
		/// Processes the function call queue.
		/// </summary>
		/// <returns>True if processing queue or coroutine</returns>
		public bool ProcessFuncCallQueue()
        {
            if (Lua is null || _currentCoroutine is not null) return true;
			while (Error is null && _currentCoroutine is null && !JobQueue.ShouldYield && _funcCallQueue.TryPeek(out FuncCallItem item))
            {
				bool dequeued = false;
				try
                {
                    if (Lua[item.FuncName] as LuaFunction is not null)
                    {
                        Lua["timer.calltime"] = Util.Time / 1000.0;
						object?[]? wrapped = Lua.DoString(
							"return coroutine.wrap(function(...) " +
	                        "local args = {...} " +
	                        "local ok, err = pcall(function() " +
	                        item.FuncName + "(table.unpack(args)) " +
	                        "end) " +
	                        "if not ok then return false, err end " +
	                        "return true " +
	                        "end)"
						);
						if (wrapped is null || wrapped.Length == 0 || wrapped[0] is not LuaFunction func)
						{
							Error ??= "Failed to create Lua coroutine";
							_funcCallQueue.Dequeue();
							SafeInvokeCallback(item.Callback);
							return true;
						}
						_currentCoroutine = func;
						object?[]? result = _currentCoroutine.Call(item.Args);
						if (result is not null && result.Length >= 2 && result[0] is bool success && !success)
						{
							Error ??= result[1]?.ToString() ?? "Unknown Lua error";
							_currentCoroutine = null;
							_funcCallQueue.Dequeue();
							SafeInvokeCallback(item.Callback);
							return true;
						}

						if (result is null || result.Length == 0 || result[0] is not bool b || !b)
							return true;

						_currentCoroutine = null;
					}
				}
                catch (Exception e)
                {
                    Error ??= GetExceptionMessage(e);
					_currentCoroutine = null;
                }
				if (!dequeued)
				{
					_funcCallQueue.Dequeue();
					SafeInvokeCallback(item.Callback);
				}
			}
			return _currentCoroutine is not null || Error is not null || !_funcCallQueue.Any();
		}

        public void InitLuaValues()
        {
			if (Lua is null) return;
			try
			{
				Lua["timer.deltaTime"] = MainWindow.IO.DeltaTime;
				double curtime = Util.Time / 1000.0;
				Lua["timer.frameTime"] = curtime;
				Lua["timer.calltime"] = curtime;
				Lua.DoString("timer.clockFrameTime = os.clock()");
			}
			catch (Exception e)
			{
				Error ??= GetExceptionMessage(e);
			}
		}

		public void Dispose()
        {
			MainWindow.OnPreUpdate -= PreUpdate;
			try { Lua?.Dispose(); } catch { }
            Lua = null;
			_currentCoroutine = null;
			_funcCallQueue.Clear();
        }
        #endregion

        #region Private Methods
        private void PreUpdate(object _, EventArgs _2)
        {
            if (Error is not null || Lua is null) return;
            try
            {
                Lua["timer.frameTime"] = MainWindow.IO.DeltaTime;
                Lua["timer.frameStartTime"] = Util.Time / 1000.0;
                Lua.DoString("timer.frameStartTimeClock = os.clock()");
                _callTimersFunc?.Call();
                TryResumeCoroutine();
                ProcessFuncCallQueue();
            }
            catch (Exception e)
            {
                Error ??= GetExceptionMessage(e);
            }
        }

        private void Init()
        {
            Lua?.Dispose();
			Lua = new Lua();
            Lua.HookException += (a, b) => {
                Console.WriteLine("EXCEPTION");
                Console.WriteLine(a);
                Console.WriteLine(b);
            };
            Current = this;
            Lua.DoFile(@"LuaDefs\Index.lua");
            _callTimersFunc = (LuaFunction)Lua.DoFile(@"LuaDefs\Timer.lua")[0];
			_createVector2Func = (LuaFunction)Lua["vec2"];
			_createVector3Func = (LuaFunction)Lua["vec3"];
			_createVector4Func = (LuaFunction)Lua["vec4"];
            Lua["input.getMousePosCanvas"] = (Func<LuaTable?>)(() => { try { return CreateVector2(MainWindow.MousePosCanvasDouble); } catch (Exception e) { ReportError(e); throw; } });
            Lua["input.getMousePosScreen"] = (Func<LuaTable?>)(() => { try { return CreateVector2(MainWindow.MousePosScreen); } catch (Exception e) { ReportError(e); throw; } });
            Lua["input.isMouseDown"] = (Func<bool>)(() => { try { return MainWindow.IsDragging; } catch (Exception e) { ReportError(e); throw; } });
            Lua["input.isMouse2Down"] = (Func<bool>)(() => { try { return MainWindow.IsDragging2; } catch (Exception e) { ReportError(e); throw; } });
            Lua["input.isMouseInCanvas"] = (Func<bool>)(() => { try { return MainWindow.MouseInCanvas; } catch (Exception e) { ReportError(e); throw; } });
            Lua["render.getActiveLayer"] = (Func<LuaLayer?>)(() => { try { return Program.ActiveInstance?.ActiveLuaLayer; } catch (Exception e) { ReportError(e); throw; } });
            Lua["render.getStrokeColor"] = (Func<LuaTable?>)(() => { try { return Program.ActiveInstance?.Stroke is null ? null : CreateVector4(Program.ActiveInstance.Stroke.BrushState.Color * 255); } catch (Exception e) { ReportError(e); throw; } });
            Lua["render.setStrokeColor"] = (Action<LuaTable?>)(color =>
            {
				try
				{
					if (Program.ActiveInstance?.Stroke is null) { ReportError("No active stroke"); return; }
					Vector4 vec = ToColor(color) / 255;
					BrushState brushState = Program.ActiveInstance.Stroke.BrushState;
					brushState.Color = vec;
					Program.ActiveInstance.Stroke.BrushState = brushState;
					Program.ActiveInstance.Stroke.BrushStateChanged();
				}
				catch (Exception e) { ReportError(e); throw; }
			});
            Lua["render.setStrokeSize"] = (Action<int?>)(brushSize =>
            {
				try
				{
					if (Program.ActiveInstance?.Stroke is null) { ReportError("No active stroke"); return; }
					if (brushSize is null) { ReportError("brushSize is nil"); return; }
					BrushState brushState = Program.ActiveInstance.Stroke.BrushState;
					brushState.Size = brushSize.Value;
					Program.ActiveInstance.Stroke.BrushState = brushState;
					Program.ActiveInstance.Stroke.BrushStateChanged();
				}
				catch (Exception e) { ReportError(e); throw; }
			});
            Lua["render.getStrokeSize"] = (Func<int>)(() =>
			{
				try { return Program.ActiveInstance?.Stroke?.BrushState.Size ?? 0; }
				catch (Exception e) { ReportError(e); throw; }
			});
            Lua["render.endStroke"] = (Action<bool?>)((erase) =>
            {
				try
				{
					var inst = Program.ActiveInstance;
					if (inst?.ActiveLayer?.Image is null || inst.Stroke is null) return;
					if (erase == true) inst.Stroke.Erase(inst.ActiveLayer.Image);
					else inst.Stroke.Draw(inst.ActiveLayer.Image, true);
				}
				catch (Exception e) { ReportError(e); throw; }
            });
            Lua["render.setActiveLayer"] = (Action<LuaLayer?>)((layer) =>
			{
				try
				{
					if (Program.ActiveInstance is null) { ReportError("No active instance"); return; }
					if (layer?.Layer is null) { ReportError("layer is nil"); return; }
					Program.ActiveInstance.ActiveLayer = layer.Layer;
				}
				catch (Exception e) { ReportError(e); throw; }
			});
            Lua["render.beginStroke"] = (Action<LuaTable?>)((pos) =>
			{
				try
				{
					if (Program.ActiveInstance?.ActiveLayer is null) { ReportError("No active layer"); return; }
					Program.ActiveInstance.ActiveLayer.BrushDown(ToDouble2(pos));
				}
				catch (Exception e) { ReportError(e); throw; }
			});
            Lua["render.continueStroke"] = (Action<LuaTable?>)((pos) =>
			{
				try
				{
					if (Program.ActiveInstance?.ActiveLayer is null) { ReportError("No active layer"); return; }
					Program.ActiveInstance.ActiveLayer.MoveBrush(ToDouble2(pos));
				}
				catch (Exception e) { ReportError(e); throw; }
			});
            Lua["render.createLayer"] = (Func<int?, int?, LuaLayer?>)((w, h) =>
			{
				try { return new LuaLayer(w, h); }
				catch (Exception e) { ReportError(e); throw; }
			});
            Lua["render.getCanvasPos"] = (Func<LuaTable?>)(() => { try { return CreateVector2(MainWindow.CanvasOriginDouble); } catch (Exception e) { ReportError(e); throw; } });
            Lua["render.getCanvasSize"] = (Func<LuaTable?>)(() => { try { return Program.ActiveInstance is null ? null : CreateVector2(Program.ActiveInstance.CanvasSize); } catch (Exception e) { ReportError(e); throw; } });
            Lua["render.getZoom"] = (Func<LuaTable?>)(() => { try { return Program.ActiveInstance is null ? null : CreateVector2(Program.ActiveInstance.Zoom); } catch (Exception e) { ReportError(e); throw; } });
            Lua["render.createImage"] = (Func<int?, int?, LuaImage?>)((w, h) =>
			{
				try
				{
					if (w is null || h is null) { ReportError("width or height is nil"); throw new ArgumentNullException("width/height"); }
					return new LuaImage(0, 0, Math.Max(1, w.Value), Math.Max(1, h.Value));
				}
				catch (Exception e) { ReportError(e); throw; }
			});
            Lua["render.update"] = (Action)(() => { try { Program.ActiveInstance?.Changed(); } catch (Exception e) { ReportError(e); throw; } });

            Lua["util.createUndoAction"] = (Func<LuaFunction?, LuaFunction?, LuaUndoAction?>)((undo, redo) => { try { if (undo is null || redo is null) { ReportError("undo or redo is nil"); throw new ArgumentNullException("undo/redo"); } return new LuaUndoAction(undo, redo); } catch (Exception e) { ReportError(e); throw; } });
            Lua["util.createUndoRegion"] = (Func<LuaLayer?, LuaTable?, LuaTable?, LuaUndoRegion?>)((layer, pos, size) => { try { if (layer?.Layer is null) { ReportError("layer is nil"); throw new ArgumentNullException("layer"); } return new LuaUndoRegion(layer.Layer, ToInt2(pos), ToInt2(size)); } catch (Exception e) { ReportError(e); throw; } });

            InitLuaValues();
			MainWindow.OnPreUpdate += PreUpdate!;
		}

        #region Vector
        public LuaTable? CreateVector2(double2 n)
        {
			try { return (LuaTable?)_createVector2Func?.Call(n.X, n.Y)?.FirstOrDefault(); }
			catch (Exception e) { ReportError(e); throw; }
		}

        public LuaTable? CreateVector2(double x, double y)
        {
			try { return (LuaTable?)_createVector2Func?.Call(x, y)?.FirstOrDefault(); }
			catch (Exception e) { ReportError(e); throw; }
		}

        public LuaTable? CreateVector3(double3 n)
        {
			try { return (LuaTable?)_createVector3Func?.Call(n.X, n.Y, n.Z)?.FirstOrDefault(); }
			catch (Exception e) { ReportError(e); throw; }
		}

        public LuaTable? CreateVector3(double x, double y, double z)
        {
			try { return (LuaTable?)_createVector3Func?.Call(x, y, z)?.FirstOrDefault(); }
			catch (Exception e) { ReportError(e); throw; }
		}

        public LuaTable? CreateVector4(double4 n)
        {
			try { return (LuaTable?)_createVector4Func?.Call(n.X, n.Y, n.Z, n.W)?.FirstOrDefault(); }
			catch (Exception e) { ReportError(e); throw; }
		}

        public LuaTable? CreateVector4(double x, double y, double z, double w)
        {
			try { return (LuaTable?)_createVector4Func?.Call(x, y, z, w)?.FirstOrDefault(); }
			catch (Exception e) { ReportError(e); throw; }
		}

        public static double4 ToColor(LuaTable? color)
        {
            if (color == null)
            {
                ReportError("Tried to convert nil to color");
                return default;
            }

            double4 c = default;
            try
            {
                var values = color.Values.GetEnumerator();
                if (!values.MoveNext()) return c;

                // R
                c.X = Util.ToDouble(values.Current);
                if (values.MoveNext())
                {
                    // G
                    c.Y = Util.ToDouble(values.Current);
                    if (values.MoveNext())
                    {
                        // B
                        c.Z = Util.ToDouble(values.Current);
                        c.W = values.MoveNext() ? Util.ToDouble(values.Current) : 255;
                    }
                    else c.W = 255; // No B
                }
                else
                {
                    // No G
                    c.Y = c.Z = c.X;
                    c.W = 255;
                }
            }
            catch (Exception e)
            {
                ReportError(e);
                return default;
            }

            return c;
        }

        public static double2 ToDouble2(LuaTable? vec)
        {
			if (vec == null)
            {
                ReportError("Tried to convert nil to vector2");
                return default;
            }

			double2 v = default;
            try
            {
                var values = vec.Values.GetEnumerator();
                if (!values.MoveNext()) return v; // No X

                v.X = Util.ToDouble(values.Current); // X
                if (values.MoveNext()) v.Y = Util.ToDouble(values.Current); // Y
                else v.Y = v.X; // No Y
            }
            catch (Exception e)
            {
                ReportError(e);
                return default;
            }

            return v;
        }

        public static int2 ToInt2(LuaTable? vec)
        {
			if (vec == null)
            {
                ReportError("Tried to convert nil to vector2");
                return default;
            }

			int2 v = default;
            try
            {
                var values = vec.Values.GetEnumerator();
                if (!values.MoveNext()) return v; // No X

                v.X = Util.ToInt(values.Current); // X
                if (values.MoveNext()) v.Y = Util.ToInt(values.Current); // Y
                else v.Y = v.X; // No Y
            }
            catch (Exception e)
            {
                ReportError(e);
                return default;
            }

            return v;
        }
        #endregion
        #endregion
    }
}


