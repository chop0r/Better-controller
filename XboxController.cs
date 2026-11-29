using Windows.Gaming.Input;

namespace PadControl;

internal sealed record XboxController(Gamepad Gamepad, string Id, string Name, ushort ProductId)
{
    private const ushort Microsoft = 0x045e;

    internal static bool IsSupported(ushort vendor, ushort product) =>
        vendor == Microsoft && product is
            0x02d1 or 0x02dd or 0x02e0 or 0x02e3 or 0x02ea or 0x02fd or 0x02ff or
            0x0b00 or 0x0b05 or 0x0b12 or 0x0b13 or 0x0b20 or 0x0b22;

    internal static XboxController? Find(string? preferredId)
    {
        XboxController? first = null;
        foreach (var gamepad in Gamepad.Gamepads)
        {
            var raw = RawGameController.FromGameController(gamepad);
            if (raw is null || !IsSupported(raw.HardwareVendorId, raw.HardwareProductId))
                continue;

            var device = new XboxController(gamepad, raw.NonRoamableId, raw.DisplayName, raw.HardwareProductId);
            if (device.Id == preferredId)
                return device;

            first ??= device;
        }

        return preferredId is null ? first : null;
    }
}
