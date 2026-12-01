namespace Game.UI.Views
{
    /// <summary>DEV-034: the district map's commands (SPEC-61 §4.3 pattern). Teleport asks for confirmation before it moves the ship.</summary>
    public interface IDistrictMapCommands
    {
        void Select(int pointIndex);
        void Teleport();
        void FocusCurrent();
    }
}
