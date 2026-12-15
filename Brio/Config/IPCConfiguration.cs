namespace Brio.Config;

public class IPCConfiguration
{
    public bool EnableBrioIPC { get; set; } = true;

    /// <summary>Brio.FreezePhysics IPC 會對遊戲碼做記憶體修補 ⇒ 預設關,使用者知情後自己開。</summary>
    public bool AllowFreezePhysicsIPC { get; set; } = false;
    public bool AllowPenumbraIntegration { get; set; } = true;
    public bool AllowGlamourerIntegration { get; set; } = true;
    public bool AllowMareIntegration { get; set; } = true;
    public bool AllowWebAPI { get; set; } = false;
    public bool AllowCustomizePlusIntegration { get; set; } = true;
}
