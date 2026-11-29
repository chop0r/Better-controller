# Better-controller

[Русская версия](README.ru.md) · [Support the author](#support-the-author)

Better-controller is a Windows utility for using an Xbox One or Xbox Series controller as a mouse and keyboard. It runs locally with SDL 3 and accepts supported Microsoft Xbox device IDs.

![Xbox controller settings with button and stick assignments](docs/screenshots/controller.png)

## Quick start

- Hold **View + Menu** for one second to switch between Game and Desktop modes. Two vibration pulses confirm the switch when supported.
- In **Desktop Mode**, move the pointer with the left stick and scroll with the right stick. A/B click by default, LB switches windows, RB opens Start, and the D-pad sends arrow keys. Mouse, keyboard and Windows actions are assignable, including on L3/R3.
- Press **View + Y** to open the on-screen keyboard from either mode. The D-pad and left stick navigate by key. The right stick moves a pointer inside the keyboard. **A** types and **B** closes by default.
- Hold **View + LB** for one second to restore the settings window. You can choose **View + RB** instead. Minimize the app to keep it running in the background.
- The settings include an EN/RU interface, cursor and scroll speeds, a stick dead zone, a reset for each set of bindings, and optional minimized startup at Windows sign-in.

## On-screen keyboard

The globe shows the current layout. Its button badges, and those on Space, Backspace and Shift, reflect the current assignments. Press Shift once for the next uppercase letter or symbol, twice quickly for Caps Lock. The **Keyboard mode** page lets you change the bindings independently of Desktop Mode.

![Keyboard mode bindings page](docs/screenshots/keyboard-bindings.png)

![On-screen keyboard with remapped badges and a right-stick pointer](docs/screenshots/on-screen-keyboard.png)

The keyboard sends text to the active window and closes if focus changes. Games can still receive physical controller input. Compatibility depends on the game, display mode and Windows permissions.

## Build and run

Requires Windows x64 and the .NET 10 SDK. The app targets Windows 10 build 19041 or later. NuGet restores SDL 3 and the Windows SDK references. Framework-dependent builds require .NET Desktop Runtime 10 x64. Keep the executable beside its build files.

```powershell
dotnet build .\Better-controller.csproj -c Release
dotnet run --project .\Better-controller.csproj
```

If you move the executable, save the startup option again from the new location.

## Support the author

If you find the app useful, you can support [@chop0r](https://github.com/chop0r) on [DonationAlerts](https://www.donationalerts.com/r/chopor).

[Technical research (RU)](RESEARCH.md) · [Roadmap (RU)](TASKS.md)
