namespace PadControl;

internal sealed class ModeSwitch(GamepadButtons chord, TimeSpan hold)
{
    private TimeSpan? pressedAt;
    private bool waitForRelease;

    internal bool Update(GamepadButtons buttons, TimeSpan now)
    {
        var chordButtons = buttons & chord;
        if (chordButtons == GamepadButtons.None)
        {
            pressedAt = null;
            waitForRelease = false;
        }
        else if (!waitForRelease)
        {
            if (chordButtons == chord)
            {
                pressedAt ??= now;
                if (now - pressedAt.Value >= hold)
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
