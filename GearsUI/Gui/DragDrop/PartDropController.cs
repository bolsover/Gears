using System;
using System.Collections.Generic;
using System.Linq;
using Bolsover.Gears.Gui.Presenters;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Gui.DragDrop
{
    /// <summary>Decides which palette actions apply to a target and routes enabled drops to the presenter.</summary>
    public sealed class PartDropController
    {
        private readonly GearTrainPresenter _presenter;

        public PartDropController(GearTrainPresenter presenter)
        {
            _presenter = presenter ?? throw new ArgumentNullException(nameof(presenter));
        }

        public IReadOnlyList<DropOption> GetOptions(PartSpec part, object target)
        {
            if (part == null) throw new ArgumentNullException(nameof(part));
            var spec = PartCatalogue.Get(part.Key);
            List<DropOption> options;

            if (target == null)
            {
                options = new List<DropOption>
                {
                    CreateOption(DropAction.Float, CanFloat(spec), CannotFloatReason(spec))
                };
            }
            else if (target is Shaft shaft)
            {
                var validShaft = _presenter.Assembly.Shafts.Contains(shaft);
                options = new List<DropOption>
                {
                    CreateOption(DropAction.MountOnShaft,
                        validShaft && CanMount(spec),
                        !validShaft ? "The target shaft is not part of this train." : CannotMountReason(spec))
                };
            }
            else if (target is GearComponent gear)
            {
                options = GetGearOptions(spec, gear);
            }
            else if (target is TimingBelt || target is RollerChain)
            {
                options = new List<DropOption>
                {
                    CreateOption(DropAction.None, false, "Parts cannot be dropped onto a belt or chain.")
                };
            }
            else
            {
                options = new List<DropOption>
                {
                    CreateOption(DropAction.None, false, "This is not a supported drop target.")
                };
            }

            if (_presenter.Planetary != null)
            {
                const string reason = "Parts cannot be dropped while a planetary stage is open.";
                options = options.Select(option => new DropOption(option.Action, false, reason)).ToList();
            }

            return options.AsReadOnly();
        }

        public void Execute(PartSpec part, object target, DropAction action, DropLocation location)
        {
            if (part == null) throw new ArgumentNullException(nameof(part));
            var spec = PartCatalogue.Get(part.Key);
            var option = GetOptions(spec, target).FirstOrDefault(candidate => candidate.Action == action);
            if (option == null)
            {
                throw new InvalidOperationException($"The {action} action is not available for this drop.");
            }

            if (!option.Enabled)
            {
                throw new InvalidOperationException(option.Reason);
            }

            switch (action)
            {
                case DropAction.Float:
                    if (location?.FloatingPlacement == null)
                    {
                        throw new ArgumentException("A floating drop needs a world placement.", nameof(location));
                    }

                    _presenter.AddFloatingPart(spec, location.FloatingPlacement);
                    break;
                case DropAction.MountOnShaft:
                    _presenter.AddPartToShaft(spec, GetTargetShaft(target));
                    break;
                case DropAction.Mesh:
                    if (!TryGetMeshType(spec, (GearComponent)target, out var meshType, out var reason))
                    {
                        throw new InvalidOperationException(reason);
                    }

                    _presenter.AddMate((GearComponent)target, meshType, 0, location?.CentreLineAngleDeg);
                    break;
                case DropAction.Belt:
                {
                    var pulley = _presenter.AddBeltedPulley((TimingPulleyComponent)target);
                    if (location?.CentreLineAngleDeg.HasValue == true)
                    {
                        var belt = _presenter.Assembly.Belts.Last(item => ReferenceEquals(item.Driven, pulley));
                        belt.CentreLineAngleDeg = location.CentreLineAngleDeg.Value;
                        _presenter.Refresh();
                    }

                    break;
                }
                case DropAction.Chain:
                {
                    var sprocket = _presenter.AddChainedSprocket((SprocketComponent)target);
                    if (location?.CentreLineAngleDeg.HasValue == true)
                    {
                        var chain = _presenter.Assembly.Chains.Last(item => ReferenceEquals(item.Driven, sprocket));
                        chain.CentreLineAngleDeg = location.CentreLineAngleDeg.Value;
                        _presenter.Refresh();
                    }

                    break;
                }
                default:
                    throw new InvalidOperationException("Cancel or unsupported drop actions cannot be executed.");
            }
        }

        private List<DropOption> GetGearOptions(PartSpec part, GearComponent target)
        {
            var targetIsMounted = _presenter.Assembly.FindMount(target, out _) != null;
            var meshReason = (string)null;
            var canMesh = targetIsMounted && TryGetMeshType(part, target, out _, out meshReason);
            if (!targetIsMounted) meshReason = "The target gear is not part of this train.";

            var canBelt = targetIsMounted && part.Kind == PartKind.TimingPulley && target is TimingPulleyComponent pulley &&
                          string.Equals(part.BeltProfile.DisplayName, pulley.BeltProfile.DisplayName, StringComparison.OrdinalIgnoreCase);
            var beltReason = !targetIsMounted
                ? "The target pulley is not part of this train."
                : part.Kind != PartKind.TimingPulley
                    ? "A belt needs a timing-pulley part."
                    : target is TimingPulleyComponent
                        ? "The pulley profiles do not match."
                        : "A belt can only connect timing pulleys.";

            var canChain = targetIsMounted && part.Kind == PartKind.Sprocket && target is SprocketComponent sprocket &&
                           part.ChainSeries == sprocket.Series;
            var chainReason = !targetIsMounted
                ? "The target sprocket is not part of this train."
                : part.Kind != PartKind.Sprocket
                    ? "A chain needs a sprocket part."
                    : target is SprocketComponent
                        ? "The sprocket chain series do not match."
                        : "A chain can only connect sprockets.";

            var canMount = targetIsMounted && CanMount(part);
            var mountReason = !targetIsMounted
                ? "The target gear is not part of this train."
                : CannotMountReason(part);

            return new List<DropOption>
            {
                CreateOption(DropAction.Mesh, canMesh, canMesh ? null : meshReason),
                CreateOption(DropAction.Belt, canBelt, canBelt ? null : beltReason),
                CreateOption(DropAction.Chain, canChain, canChain ? null : chainReason),
                CreateOption(DropAction.MountOnShaft, canMount, canMount ? null : mountReason)
            };
        }

        private bool TryGetMeshType(PartSpec part, GearComponent target, out MeshType meshType, out string reason)
        {
            meshType = MeshType.Parallel;
            reason = null;

            switch (part.Kind)
            {
                case PartKind.Spur:
                case PartKind.Helical:
                    if (!(target is InvoluteGearComponent involute))
                    {
                        reason = "Spur and helical gears mesh with involute gears.";
                        return false;
                    }

                    if (part.Kind == PartKind.Spur && involute.IsHelical || part.Kind == PartKind.Helical && !involute.IsHelical)
                    {
                        reason = "The dropped gear and target must both be spur gears or both be helical gears.";
                        return false;
                    }

                    meshType = MeshType.Parallel;
                    return true;
                case PartKind.Bevel:
                    if (target.GetType() != typeof(BevelGearComponent))
                    {
                        reason = "This bevel type meshes only with the same bevel type.";
                        return false;
                    }

                    if (((BevelGearComponent)target).BevelType != part.BevelType)
                    {
                        reason = "Standard and Gleason bevel gears cannot mesh with each other.";
                        return false;
                    }

                    meshType = MeshType.Bevel;
                    return true;
                case PartKind.SpiralBevel:
                    if (target.GetType() != typeof(SpiralBevelGearComponent))
                    {
                        reason = "A spiral bevel gear needs another spiral bevel gear.";
                        return false;
                    }

                    meshType = MeshType.Bevel;
                    return true;
                case PartKind.ZerolBevel:
                    if (target.GetType() != typeof(ZerolBevelGearComponent))
                    {
                        reason = "A zerol gear needs another zerol gear.";
                        return false;
                    }

                    meshType = MeshType.Bevel;
                    return true;
                case PartKind.HypoidPinion:
                    if (!(target is HypoidGearComponent hypoid) || hypoid.IsPinion)
                    {
                        reason = "A hypoid pinion needs a hypoid gear as its driver.";
                        return false;
                    }

                    meshType = MeshType.Hypoid;
                    return true;
                case PartKind.Rack:
                    if (!(target is InvoluteGearComponent pinion) || pinion.IsInternal)
                    {
                        reason = "A rack needs an external involute pinion.";
                        return false;
                    }

                    meshType = MeshType.Rack;
                    return true;
                case PartKind.WormWheel:
                    if (!(target is WormComponent))
                    {
                        reason = "A worm wheel needs a worm as its driver.";
                        return false;
                    }

                    meshType = MeshType.Worm;
                    return true;
                case PartKind.CycloidalWheel:
                case PartKind.CycloidalPinion:
                    if (!(target is CycloidalGearComponent cycloidal) ||
                        cycloidal.IsPinion == (part.CycloidalRole == CycloidalGearRole.Pinion))
                    {
                        reason = "A cycloidal gear meshes with a gear of the opposite role.";
                        return false;
                    }

                    meshType = MeshType.Cycloidal;
                    return true;
                case PartKind.Worm:
                    reason = "A worm drives a worm wheel; drop a worm wheel onto the worm.";
                    return false;
                case PartKind.TimingPulley:
                    reason = "Timing pulleys connect with a belt, not a gear mesh.";
                    return false;
                case PartKind.Sprocket:
                    reason = "Sprockets connect with a chain, not a gear mesh.";
                    return false;
                case PartKind.Shaft:
                    reason = "A shaft can only be dropped into empty space.";
                    return false;
                default:
                    reason = "This part does not support a gear mesh.";
                    return false;
            }
        }

        private static bool CanFloat(PartSpec part) => part.Kind != PartKind.Rack && part.Kind != PartKind.WormWheel;

        private static bool CanMount(PartSpec part) => part.Kind != PartKind.Shaft && CanFloat(part);

        private static string CannotFloatReason(PartSpec part)
        {
            return part.Kind == PartKind.Rack || part.Kind == PartKind.WormWheel
                ? $"A {part.Caption.ToLowerInvariant()} needs a compatible mate and cannot float by itself."
                : null;
        }

        private static string CannotMountReason(PartSpec part)
        {
            if (part.Kind == PartKind.Shaft) return "A shaft can only be dropped into empty space.";
            if (part.Kind == PartKind.Rack || part.Kind == PartKind.WormWheel)
            {
                return $"A {part.Caption.ToLowerInvariant()} needs a compatible mate and cannot be mounted by itself.";
            }

            return null;
        }

        private Shaft GetTargetShaft(object target)
        {
            if (target is Shaft shaft) return shaft;
            return _presenter.Assembly.FindMount((GearComponent)target, out var gearShaft) == null
                ? throw new InvalidOperationException("The target gear is not part of this train.")
                : gearShaft;
        }

        private static DropOption CreateOption(DropAction action, bool enabled, string reason)
        {
            return new DropOption(action, enabled, enabled ? null : reason);
        }
    }
}
