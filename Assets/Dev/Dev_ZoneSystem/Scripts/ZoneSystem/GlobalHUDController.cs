/// <summary>Compatibility component for scenes serialized before the map HUD rename.</summary>
public class GlobalHUDController : GlobalMapHUDController
{
    public new static GlobalHUDController Instance => GlobalMapHUDController.Instance as GlobalHUDController;
}
