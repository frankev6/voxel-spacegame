#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Text;
using Game.Data.Definitions;
using Game.Presentation.Presenters;

namespace Game.App.DevRuntime.Commands
{
    /// <summary>DEV-034: the district map from the console and the CLI. list names every district, status says where the player is,
    /// goto teleports like the map's Teleport button (no confirmation).</summary>
    public sealed class DistrictDevCommand : IDevCommand
    {
        public string Name => "district";
        public string Usage => "district [list|status] | district goto=<id>  (ids from district list; the district_ prefix is optional)";
        public string Summary => "List the district map's districts or teleport to one (playground only)";
        public DevCommandResult Execute(DevArgs args, DevContext ctx)
        {
            string error = DevCommandRegistry.UnknownArgument(args, Name, "goto");
            if (error != null) return DevCommandResult.Fail(error);
            if (!ctx.TryGetService<DistrictMapPresenter>(out var map)) return DevCommandResult.Fail("district map unavailable");
            if (args.Has("goto"))
            {
                if (args.Positional.Count != 0) return DevCommandResult.Fail(Usage);
                string id = args.GetString("goto", "");
                var target = Find(map, id);
                if (target == null) return DevCommandResult.Fail("Unknown district " + id + ". district list names them.");
                if (map.Travel == null) return DevCommandResult.Fail(DistrictMapPresenter.NoTravel);
                bool ok = map.Travel.Teleport(target, out string message);
                return ok ? DevCommandResult.Ok(message) : DevCommandResult.Fail(message);
            }
            if (args.Positional.Count > 1) return DevCommandResult.Fail(Usage);
            string action = args.Positional.Count == 0 ? "list" : args.Positional[0];
            if (action == "status")
            {
                var at = map.Travel?.Current;
                return DevCommandResult.Ok(map.Travel == null ? DistrictMapPresenter.NoTravel : at == null ? "Not at a district." : "At " + at.DisplayName + " (" + at.IdString + ").");
            }
            if (action != "list") return DevCommandResult.Fail(Usage);
            var text = new StringBuilder();
            foreach (var d in map.Districts)
                text.Append(d.IdString).Append(": ").Append(d.DisplayName).Append(" · ").Append(DistrictText.Kind(d.Kind)).Append(" · ")
                    .Append(DistrictText.Host(d.Host)).Append(" · ").Append(d.Owner != null ? d.Owner.DisplayName : "nobody")
                    .Append(d.IsEmpty ? " · empty" : "").Append('\n');
            return DevCommandResult.Ok(text.Length == 0 ? "No districts in content." : text.ToString().TrimEnd());
        }
        internal static DistrictDefinition Find(DistrictMapPresenter map, string id)
        {
            foreach (var d in map.Districts)
                if (d.IdString == id || d.IdString == "district_" + id) return d;
            return null;
        }
    }
}
#endif
