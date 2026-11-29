using Windows.Gaming.Input;

namespace PadControl;

internal sealed class ModeSwitch
{
    private const GamepadButtons Chord = GamepadButtons.View | GamepadButtons.Menu;
    private TimeSpan? pressedAt;
    private bool waitForRelease;

    internal bool Update(GamepadButtons buttons, TimeSpan now)
    {
        var chordButtons = buttons & Chord;
        if (chordButtons == GamepadButtons.None)
        {
            pressedAt = null;
            waitForRelease = false;
        }
        else if (!waitForRelease)
        {
            if (chordButtons == Chord)
            {
                pressedAt ??= now;
                if (now - pressedAt.Value >= TimeSpan.FromSeconds(1))
                {
                    waitForRelease = true;
                    return true;
                }
            }
            else if (pressedAt.HasValue)
            {
                waitForRelease = true;
            }
        }

        return false;
    }

    internal void Reset()
    {
        pressedAt = null;
        waitForRelease = true;
    }
}
