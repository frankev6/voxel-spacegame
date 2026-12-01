using Game.UI.Data;
using Unity.Properties;
using UnityEngine.UIElements;

namespace Game.UI.ViewModels
{
    /// <summary>DEV-034: the district map's bindable data (SPEC-61 §4.2 pattern); app-lifetime identity.</summary>
    public sealed class DistrictMapViewModel : ViewModelBase
    {
        [Game.Core.StaticStateOk("Readonly cached property-name notification; passed by readonly reference, contains no session state.")]
        static readonly BindablePropertyChangedEventArgs DataChanged = new BindablePropertyChangedEventArgs(nameof(Data));
        MapData data;
        [CreateProperty] public MapData Data { get => data; set => Set(ref data, value, DataChanged); }

        [Game.Core.StaticStateOk("Readonly cached property-name notification; passed by readonly reference, contains no session state.")]
        static readonly BindablePropertyChangedEventArgs DataVersionChanged = new BindablePropertyChangedEventArgs(nameof(DataVersion));
        int dataVersion;
        [CreateProperty] public int DataVersion { get => dataVersion; set => Set(ref dataVersion, value, DataVersionChanged); }

        [Game.Core.StaticStateOk("Readonly cached property-name notification; passed by readonly reference, contains no session state.")]
        static readonly BindablePropertyChangedEventArgs SelectedIndexChanged = new BindablePropertyChangedEventArgs(nameof(SelectedIndex));
        int selectedIndex = -1;
        [CreateProperty] public int SelectedIndex { get => selectedIndex; set => Set(ref selectedIndex, value, SelectedIndexChanged); }

        [Game.Core.StaticStateOk("Readonly cached property-name notification; passed by readonly reference, contains no session state.")]
        static readonly BindablePropertyChangedEventArgs SelectedNameChanged = new BindablePropertyChangedEventArgs(nameof(SelectedName));
        string selectedName;
        [CreateProperty] public string SelectedName { get => selectedName; set => Set(ref selectedName, value, SelectedNameChanged); }

        [Game.Core.StaticStateOk("Readonly cached property-name notification; passed by readonly reference, contains no session state.")]
        static readonly BindablePropertyChangedEventArgs SelectedRegionChanged = new BindablePropertyChangedEventArgs(nameof(SelectedRegion));
        string selectedRegion;
        [CreateProperty] public string SelectedRegion { get => selectedRegion; set => Set(ref selectedRegion, value, SelectedRegionChanged); }

        [Game.Core.StaticStateOk("Readonly cached property-name notification; passed by readonly reference, contains no session state.")]
        static readonly BindablePropertyChangedEventArgs SelectedFactsChanged = new BindablePropertyChangedEventArgs(nameof(SelectedFacts));
        string selectedFacts;
        [CreateProperty] public string SelectedFacts { get => selectedFacts; set => Set(ref selectedFacts, value, SelectedFactsChanged); }

        [Game.Core.StaticStateOk("Readonly cached property-name notification; passed by readonly reference, contains no session state.")]
        static readonly BindablePropertyChangedEventArgs SelectedBlurbChanged = new BindablePropertyChangedEventArgs(nameof(SelectedBlurb));
        string selectedBlurb;
        [CreateProperty] public string SelectedBlurb { get => selectedBlurb; set => Set(ref selectedBlurb, value, SelectedBlurbChanged); }

        [Game.Core.StaticStateOk("Readonly cached property-name notification; passed by readonly reference, contains no session state.")]
        static readonly BindablePropertyChangedEventArgs SelectedStatusChanged = new BindablePropertyChangedEventArgs(nameof(SelectedStatus));
        string selectedStatus;
        [CreateProperty] public string SelectedStatus { get => selectedStatus; set => Set(ref selectedStatus, value, SelectedStatusChanged); }

        [Game.Core.StaticStateOk("Readonly cached property-name notification; passed by readonly reference, contains no session state.")]
        static readonly BindablePropertyChangedEventArgs CanTeleportChanged = new BindablePropertyChangedEventArgs(nameof(CanTeleport));
        bool canTeleport;
        [CreateProperty] public bool CanTeleport { get => canTeleport; set => Set(ref canTeleport, value, CanTeleportChanged); }

        [Game.Core.StaticStateOk("Readonly cached property-name notification; passed by readonly reference, contains no session state.")]
        static readonly BindablePropertyChangedEventArgs TeleportBlockedReasonChanged = new BindablePropertyChangedEventArgs(nameof(TeleportBlockedReason));
        string teleportBlockedReason;
        [CreateProperty] public string TeleportBlockedReason { get => teleportBlockedReason; set => Set(ref teleportBlockedReason, value, TeleportBlockedReasonChanged); }
    }
}
