using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Bolsover.Gears.Calculator;
using Bolsover.Gears.Gui.DragDrop;
using Bolsover.Gears.Model.Assemblies;
using HelixToolkit.Wpf;
using ModelVector3D = Bolsover.Gears.Model.Assemblies.Vector3D;

namespace Bolsover.Gears.Gui
{
    public sealed class ViewportPartDragStartedEventArgs : EventArgs
    {
        public ViewportPartDragStartedEventArgs(string partKey)
        {
            PartKey = partKey;
        }

        public string PartKey { get; }
    }

    public sealed class ViewportPartDragEventArgs : EventArgs
    {
        public ViewportPartDragEventArgs(string partKey, object target, ModelVector3D rayOrigin,
            ModelVector3D rayDirection, DropLocation location, Point position)
        {
            PartKey = partKey;
            Target = target;
            RayOrigin = rayOrigin;
            RayDirection = rayDirection;
            Location = location;
            Position = position;
        }

        public string PartKey { get; }
        public object Target { get; }
        public ModelVector3D RayOrigin { get; }
        public ModelVector3D RayDirection { get; }
        public DropLocation Location { get; }
        public Point Position { get; }
        public bool IsAllowed { get; set; }
        public bool KeepDragActive { get; set; }
    }

    /// <summary>
    /// WPF 3D viewport for a whole gear assembly. It keeps one visual per gear and per shaft (a scene graph), so each
    /// part can be coloured by shaft, highlighted when selected, hidden, or picked with the mouse.
    /// </summary>
    public class HelixAssemblyViewport : UserControl
    {
        private static readonly System.Windows.Media.Color[] Palette =
        {
            System.Windows.Media.Color.FromRgb(70, 130, 180),
            System.Windows.Media.Color.FromRgb(60, 160, 110),
            System.Windows.Media.Color.FromRgb(170, 110, 190),
            System.Windows.Media.Color.FromRgb(200, 120, 80),
            System.Windows.Media.Color.FromRgb(90, 160, 170),
            System.Windows.Media.Color.FromRgb(150, 150, 70)
        };

        private static readonly System.Windows.Media.Color SelectedColor = System.Windows.Media.Color.FromRgb(255, 170, 0);
        private static readonly System.Windows.Media.Color ShaftColor = System.Windows.Media.Color.FromRgb(150, 150, 155);
        private static readonly System.Windows.Media.Color BeltColor = System.Windows.Media.Color.FromRgb(55, 55, 60);

        private readonly List<Visual3D> _sceneVisuals = new List<Visual3D>();
        private readonly Dictionary<Model3D, object> _modelTags = new Dictionary<Model3D, object>();
        private GeometryModel3D _highlightedModel;
        private Material _originalMaterial;
        private Material _originalBackMaterial;
        private ModelVector3D _sceneCentre = ModelVector3D.Zero;
        private string _dragPartKey;
        private bool _dragActive;
        private bool _dropInProgress;
        private bool _hasFitted;
        private System.Windows.Point _downPoint;
        private System.Windows.Point _rightDownPoint;
        private bool _rightButtonDown;

        public HelixAssemblyViewport()
        {
            Viewport = new HelixViewport3D
            {
                ShowCoordinateSystem = true,
                ShowViewCube = true,
                ShowCameraInfo = false,
                ShowTriangleCountInfo = false,
                CameraRotationMode = CameraRotationMode.Trackball,
                IsPanEnabled = true,
                IsRotationEnabled = true,
                IsZoomEnabled = true
            };

            Viewport.Children.Add(new DefaultLights());
            Viewport.MouseLeftButtonDown += (s, e) => _downPoint = e.GetPosition(Viewport);
            Viewport.MouseLeftButtonUp += HandleMouseUp;
            Viewport.PreviewMouseRightButtonDown += HandleRightButtonDown;
            Viewport.PreviewMouseRightButtonUp += HandleRightButtonUp;
            AllowDrop = true;
            DragEnter += HandleDragEnter;
            DragOver += HandleDragOver;
            DragLeave += HandleDragLeave;
            Drop += HandleDrop;
            Content = Viewport;
        }

        public HelixViewport3D Viewport { get; }

        /// <summary>Raised when the user clicks a gear or shaft in solid mode. The argument is the picked <see cref="GearComponent"/> or <see cref="Shaft"/>.</summary>
        public event Action<object> ItemPicked;

        public event Action<object> ContextMenuRequested;

        public event EventHandler<ViewportPartDragStartedEventArgs> PartDragStarted;
        public event EventHandler<ViewportPartDragEventArgs> PartDragOver;
        public event EventHandler<ViewportPartDragEventArgs> PartDropRequested;
        public event EventHandler PartDragEnded;

        /// <summary>Number of visuals currently in the scene (gears and shafts).</summary>
        public int VisualCount => _sceneVisuals.Count;

        public object HighlightedTarget { get; private set; }

        /// <summary>Replaces the displayed scene.</summary>
        /// <param name="scene">The solved scene; null clears the viewport.</param>
        /// <param name="selected">The selected gears, shafts and belts, drawn in the highlight colour; may be null.</param>
        /// <param name="hiddenGears">Gears that are not drawn; may be null.</param>
        /// <param name="wireframe">True to draw triangle edges instead of solid faces.</param>
        /// <param name="showShafts">True to draw the shaft cylinders.</param>
        public void SetScene(AssemblyScene scene, IReadOnlyCollection<object> selected, ISet<GearComponent> hiddenGears, bool wireframe, bool showShafts)
        {
            ClearTargetHighlight();
            _sceneCentre = GetSceneCentre(scene);
            bool IsSelected(object tag)
            {
                if (selected == null) return false;
                foreach (var candidate in selected)
                {
                    if (ReferenceEquals(candidate, tag)) return true;
                }

                return false;
            }

            foreach (var visual in _sceneVisuals)
            {
                Viewport.Children.Remove(visual);
            }

            _sceneVisuals.Clear();
            _modelTags.Clear();
            if (scene == null) return;

            var shaftIndex = new Dictionary<Shaft, int>();
            foreach (var shaftItem in scene.ShaftItems)
            {
                shaftIndex[shaftItem.Shaft] = shaftIndex.Count;
                if (!showShafts) continue;
                var color = IsSelected(shaftItem.Shaft) ? SelectedColor : ShaftColor;
                AddMesh(shaftItem.Mesh, shaftItem.Shaft, color, wireframe);
            }

            foreach (var item in scene.Items)
            {
                if (hiddenGears != null && hiddenGears.Contains(item.Component)) continue;
                var index = shaftIndex.TryGetValue(item.Shaft, out var i) ? i : 0;
                var color = IsSelected(item.Component) ? SelectedColor : Palette[index % Palette.Length];
                AddMesh(item.Mesh, item.Component, color, wireframe);
            }

            foreach (var beltItem in scene.BeltItems)
            {
                if (hiddenGears != null && (hiddenGears.Contains(beltItem.Belt.Driver) || hiddenGears.Contains(beltItem.Belt.Driven))) continue;
                var color = IsSelected(beltItem.Belt) ? SelectedColor : BeltColor;
                AddMesh(beltItem.Mesh, beltItem.Belt, color, wireframe);
            }

            foreach (var chainItem in scene.ChainItems)
            {
                if (hiddenGears != null && (hiddenGears.Contains(chainItem.Chain.Driver) || hiddenGears.Contains(chainItem.Chain.Driven))) continue;
                var color = IsSelected(chainItem.Chain) ? SelectedColor : BeltColor;
                AddMesh(chainItem.Mesh, chainItem.Chain, color, wireframe);
            }

            if (!_hasFitted && _sceneVisuals.Count > 0)
            {
                _hasFitted = true;
                FitView();
            }
        }

        /// <summary>Replaces the displayed scene with a single mesh, for example a gear blank under test.</summary>
        /// <param name="mesh">The mesh to show; null clears the viewport.</param>
        /// <param name="color">The colour of the solid.</param>
        /// <param name="wireframe">True to draw triangle edges instead of solid faces.</param>
        /// <param name="fit">True to zoom the view to the mesh.</param>
        public void ShowMesh(GearMesh3DBuilder.Mesh3D mesh, System.Windows.Media.Color color, bool wireframe, bool fit)
        {
            ClearTargetHighlight();
            foreach (var visual in _sceneVisuals)
            {
                Viewport.Children.Remove(visual);
            }

            _sceneVisuals.Clear();
            _modelTags.Clear();
            if (mesh == null) return;

            AddMesh(mesh, null, color, wireframe);
            if (fit && _sceneVisuals.Count > 0) FitView();
        }

        public bool HighlightTarget(object target)
        {
            ClearTargetHighlight();
            if (target == null) return false;

            foreach (var pair in _modelTags)
            {
                if (!ReferenceEquals(pair.Value, target) || !(pair.Key is GeometryModel3D model)) continue;

                _highlightedModel = model;
                _originalMaterial = model.Material;
                _originalBackMaterial = model.BackMaterial;
                var highlight = new MaterialGroup();
                highlight.Children.Add(new DiffuseMaterial(new SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 190, 25))));
                highlight.Children.Add(new SpecularMaterial(new SolidColorBrush(System.Windows.Media.Color.FromArgb(90, 255, 255, 255)), 18.0));
                model.Material = highlight;
                model.BackMaterial = highlight;
                HighlightedTarget = target;
                return true;
            }

            return false;
        }

        public void ClearTargetHighlight()
        {
            if (_highlightedModel != null)
            {
                _highlightedModel.Material = _originalMaterial;
                _highlightedModel.BackMaterial = _originalBackMaterial;
            }

            _highlightedModel = null;
            _originalMaterial = null;
            _originalBackMaterial = null;
            HighlightedTarget = null;
        }

        public void CompleteDrag()
        {
            _dropInProgress = false;
            ClearTargetHighlight();
            if (!_dragActive) return;
            _dragActive = false;
            _dragPartKey = null;
            PartDragEnded?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>Starts a drag feedback session for a palette part key.</summary>
        public void BeginDrag(string partKey)
        {
            if (string.IsNullOrWhiteSpace(partKey)) throw new ArgumentException("A drag needs a part key.", nameof(partKey));
            if (_dragActive && _dragPartKey == partKey) return;

            CompleteDrag();
            _dragActive = true;
            _dragPartKey = partKey;
            PartDragStarted?.Invoke(this, new ViewportPartDragStartedEventArgs(partKey));
        }

        private void HandleDragEnter(object sender, DragEventArgs e)
        {
            HandleDragOver(sender, e);
        }

        private void HandleDragOver(object sender, DragEventArgs e)
        {
            if (!TryGetPartKey(e.Data, out var partKey) || !TryCreateDragEventArgs(partKey, e.GetPosition(Viewport.Viewport), out var args))
            {
                e.Effects = DragDropEffects.None;
                e.Handled = true;
                return;
            }

            if (!_dragActive || _dragPartKey != partKey)
            {
                BeginDrag(partKey);
                if (!TryCreateDragEventArgs(partKey, e.GetPosition(Viewport.Viewport), out args))
                {
                    e.Effects = DragDropEffects.None;
                    e.Handled = true;
                    return;
                }
            }

            ClearTargetHighlight();
            if (args.Target != null) HighlightTarget(args.Target);
            PartDragOver?.Invoke(this, args);
            e.Effects = args.IsAllowed ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        }

        private void HandleDragLeave(object sender, DragEventArgs e)
        {
            if (_dropInProgress) return;
            CompleteDrag();
        }

        private void HandleDrop(object sender, DragEventArgs e)
        {
            if (!TryGetPartKey(e.Data, out var partKey) || !TryCreateDragEventArgs(partKey, e.GetPosition(Viewport.Viewport), out var args))
            {
                e.Effects = DragDropEffects.None;
                e.Handled = true;
                CompleteDrag();
                return;
            }

            _dropInProgress = true;
            PartDropRequested?.Invoke(this, args);
            e.Effects = args.IsAllowed ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
            if (!args.KeepDragActive) CompleteDrag();
        }

        private bool TryCreateDragEventArgs(string partKey, Point position, out ViewportPartDragEventArgs args)
        {
            args = null;
            var ray = Viewport3DHelper.Point2DtoRay3D(Viewport.Viewport, position);
            if (ray == null) return false;

            var rayOrigin = ToModelVector(ray.Origin);
            var rayDirection = ToModelVector(ray.Direction);
            var target = TryFindTarget(position, out var hitTarget) ? hitTarget : null;
            var shaft = target as Shaft ?? (target as GearComponent)?.CarrierShaft;
            var camera = Viewport.Camera as ProjectionCamera;
            var fallbackPlaneOrigin = _sceneCentre;
            var fallbackPlaneNormal = camera == null ? ModelVector3D.UnitZ : ToModelVector(camera.LookDirection);
            var location = DropLocation.FromRay(rayOrigin, rayDirection, fallbackPlaneOrigin, fallbackPlaneNormal, shaft?.Placement);
            args = new ViewportPartDragEventArgs(partKey, target, rayOrigin, rayDirection, location, position);
            return true;
        }

        private static ModelVector3D GetSceneCentre(AssemblyScene scene)
        {
            if (scene == null || scene.ShaftItems.Count == 0) return ModelVector3D.Zero;

            var total = ModelVector3D.Zero;
            foreach (var item in scene.ShaftItems)
            {
                total += item.Shaft.Placement.Origin;
            }

            return total * (1.0 / scene.ShaftItems.Count);
        }

        private bool TryFindTarget(Point position, out object target)
        {
            try
            {
                foreach (var hit in Viewport3DHelper.FindHits(Viewport.Viewport, position))
                {
                    if (hit.Model != null && _modelTags.TryGetValue(hit.Model, out target)) return true;
                }
            }
            catch
            {
                // Picking is unavailable until the viewport is ready.
            }

            target = null;
            return false;
        }

        private static bool TryGetPartKey(IDataObject data, out string partKey)
        {
            partKey = data.GetData(PartSpec.DragDataFormat) as string;
            return !string.IsNullOrWhiteSpace(partKey);
        }

        private static ModelVector3D ToModelVector(Point3D point)
        {
            return new ModelVector3D(point.X, point.Y, point.Z);
        }

        private static ModelVector3D ToModelVector(System.Windows.Media.Media3D.Vector3D vector)
        {
            return new ModelVector3D(vector.X, vector.Y, vector.Z);
        }

        public void FitView()
        {
            try
            {
                Viewport.ZoomExtents();
            }
            catch
            {
                // Ignore if the viewport is not yet sized.
            }
        }

        private void AddMesh(GearMesh3DBuilder.Mesh3D mesh, object tag, System.Windows.Media.Color color, bool wireframe)
        {
            if (mesh == null || mesh.Vertices.Count == 0 || mesh.TriangleIndices.Count < 3) return;

            if (wireframe)
            {
                var lines = new LinesVisual3D
                {
                    Thickness = 1.0,
                    Color = color,
                    Points = HelixMeshAdapter.ToWireframeLinePoints(mesh)
                };
                Viewport.Children.Add(lines);
                _sceneVisuals.Add(lines);
                return;
            }

            var material = new MaterialGroup();
            material.Children.Add(new DiffuseMaterial(new SolidColorBrush(color)));
            material.Children.Add(new SpecularMaterial(new SolidColorBrush(System.Windows.Media.Color.FromArgb(40, 255, 255, 255)), 10.0));

            var model = new GeometryModel3D
            {
                Geometry = HelixMeshAdapter.ToMeshGeometry3D(mesh),
                Material = material,
                BackMaterial = material
            };

            var visual = new ModelVisual3D { Content = model };
            Viewport.Children.Add(visual);
            _sceneVisuals.Add(visual);
            _modelTags[model] = tag;
        }

        private void HandleMouseUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            var position = e.GetPosition(Viewport);
            if ((position - _downPoint).Length > 3.0) return; // the mouse was dragged, not clicked

            try
            {
                var hits = Viewport3DHelper.FindHits(Viewport.Viewport, position);
                foreach (var hit in hits)
                {
                    if (hit.Model != null && _modelTags.TryGetValue(hit.Model, out var tag))
                    {
                        ItemPicked?.Invoke(tag);
                        return;
                    }
                }
            }
            catch
            {
                // Picking is a convenience; ignore failures from a viewport that is not ready.
            }
        }

        private void HandleRightButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            _rightDownPoint = e.GetPosition(Viewport);
            _rightButtonDown = true;
        }

        private void HandleRightButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (!_rightButtonDown) return;
            _rightButtonDown = false;
            var position = e.GetPosition(Viewport);
            if ((position - _rightDownPoint).Length > 3.0) return;

            object tag = null;
            try
            {
                var hits = Viewport3DHelper.FindHits(Viewport.Viewport, position);
                foreach (var hit in hits)
                {
                    if (hit.Model != null && _modelTags.TryGetValue(hit.Model, out tag)) break;
                }
            }
            catch
            {
                // Picking is a convenience; ignore failures from a viewport that is not ready.
            }

            Viewport.Dispatcher.BeginInvoke(new Action(() => ContextMenuRequested?.Invoke(tag)));
        }
    }
}