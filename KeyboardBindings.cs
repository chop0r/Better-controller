namespace PadControl;

internal sealed record KeyboardBindings
{
    public GamepadButtons Select { get; init; } = GamepadButtons.A;
    public GamepadButtons Close { get; init; } = GamepadButtons.B;
    public GamepadButtons Erase { get; init; } = GamepadButtons.X;
    public GamepadButtons Space { get; init; } = GamepadButtons.Y;
    public GamepadButtons Language { get; init; } = GamepadButtons.LB;
    public GamepadButtons SecondLanguage { get; init; } = GamepadButtons.RB;
    public GamepadButtons Shift { get; init; } = GamepadButtons.None;

    internal static readonly GamepadButtons[] Choices =
    [
        GamepadButtons.A, GamepadButtons.B, GamepadButtons.X, GamepadButtons.Y,
        GamepadButtons.LB, GamepadButtons.RB, GamepadButtons.LS, GamepadButtons.RS,
        GamepadButtons.Menu, GamepadButtons.View
    ];

    internal bool IsValid()
    {
        GamepadButtons[] required = [Select, Close, Erase, Space, Language];
        GamepadButtons[] all = [.. required, SecondLanguage, Shift];
        return required.All(Choices.Contains) &&
            all.All(button => button == GamepadButtons.None || Choices.Contains(button)) &&
            all.Where(button => button != GamepadButtons.None).Distinct().Count() ==
                all.Count(button => button != GamepadButtons.None);
    }
}
