# Better-controller

![Better-controller logo](Assets/logo.png)

[Русская версия](#русская-версия) · [Support the author](#support-the-author)

Better-controller is a Windows utility for using an Xbox One or Xbox Series controller as a mouse and keyboard. It runs locally with SDL 3 and accepts supported Microsoft Xbox device IDs.

![Xbox controller settings with button and stick assignments](docs/screenshots/controller.png)

## Quick start

- Hold **View + Menu** for one second to switch modes. On supported controllers, Game Mode gives two strong vibration pulses, Desktop Mode gives three, and opening the keyboard gives two medium pulses.
- In **Desktop Mode**, move the pointer with the left stick and scroll with the right stick. A/B click by default, LB switches windows, RB opens Start, and the D-pad sends arrow keys. Mouse, keyboard and Windows actions are assignable, including on L3/R3.
- Press **View + Y** to open the on-screen keyboard from either mode. The D-pad and left stick navigate by key. The right stick moves a pointer inside the keyboard. **A** types and **B** closes by default. Physical **Esc** also closes it.
- Hold **View + LB** for one second to restore the settings window. You can choose **View + RB** instead. The **×** button hides the window in the system tray. Double-click the tray icon to reopen it, or choose **Exit** from its menu to quit.
- **Options** contains the guide, the author support link, the window shortcut, startup and the interface language. The EN/RU language choice applies immediately. On a fresh installation, the app opens in Russian if Windows uses Russian, and in English otherwise.
- The main window has cursor and scroll speed controls, a stick dead zone and a reset for each set of bindings. You can swap the sticks' tilt actions independently of their L3/R3 press actions.

![Options dialog over the blurred controller screen](docs/screenshots/options.png)

## On-screen keyboard

The globe shows the current layout. Xbox-style badges on the globe, Space, Backspace and Shift reflect the current assignments. Press Shift once for the next uppercase letter or symbol, twice quickly for Caps Lock. Shift defaults to **L3**. On the **Keyboard mode** page, change each button's action next to its callout on the controller diagram. The keyboard preview updates as you edit bindings.

![Keyboard mode bindings page](docs/screenshots/keyboard-bindings.png)

![On-screen keyboard with remapped badges and a right-stick pointer](docs/screenshots/on-screen-keyboard.png)

The keyboard sends text to the active window and closes if focus changes. Games can still receive physical controller input. Compatibility depends on the game, display mode and Windows permissions.

## Install

Download and run the Windows x64 setup from [GitHub Releases](../../releases).

## Build and run

The Windows x64 setup includes the .NET runtime. Its final page offers to launch Better-controller. On first launch the app offers optional startup at Windows sign-in.

Requires Windows x64 and the .NET 10 SDK. The app targets Windows 10 build 19041 or later. NuGet restores SDL 3 and the Windows SDK references. Framework-dependent builds require .NET Desktop Runtime 10 x64. Keep the executable beside its build files.

```powershell
dotnet build .\Better-controller.csproj -c Release
dotnet run --project .\Better-controller.csproj
```

With Inno Setup installed, build the setup program with `pwsh -File installer/Build-Installer.ps1 -Compiler <path-to-ISCC.exe>`. The installer is written to `bin/installer`.

If you move the executable, save the startup option again from the new location.

## Support the author

If you find the app useful, you can support [@chop0r](https://github.com/chop0r) on [DonationAlerts](https://www.donationalerts.com/r/chopor).

## AI assistance and license

Better-controller was built with the help of AI. The project is licensed under the [MIT License](LICENSE).

[Technical research (RU)](RESEARCH.md) · [Roadmap (RU)](TASKS.md)

---

# Русская версия

[↑ English](#better-controller) · [Поддержать автора](#поддержать-автора)

Better-controller позволяет управлять Windows с геймпада Xbox One или Xbox Series. Программа работает локально через SDL 3 и принимает поддерживаемые идентификаторы устройств Microsoft Xbox.

![Настройки и схема геймпада Xbox](docs/screenshots/ru/controller.png)

## Быстрый старт

- Удерживайте **View + Menu** секунду для смены режима. При поддержке вибрации Game Mode даёт два сильных импульса, Desktop Mode — три, а вызов клавиатуры — два средних.
- В **Desktop Mode** левый стик двигает курсор, правый прокручивает. По умолчанию A/B нажимают кнопки мыши, LB переключает окно, RB открывает «Пуск», крестовина отправляет стрелки. Действия можно переназначать, включая нажатия L3/R3.
- Нажмите **View + Y**, чтобы открыть экранную клавиатуру из любого режима. ✚ и левый стик перемещают выделение по клавишам. Правый стик двигает указатель внутри клавиатуры. По умолчанию **A** вводит символ, **B** закрывает клавиатуру. Закрыть её можно и физической клавишей **Esc**.
- Удерживайте **View + LB** секунду, чтобы восстановить окно настроек. Сочетание можно заменить на **View + RB**. Крестик **×** скрывает окно в системный трей. Двойной щелчок по значку открывает окно, пункт **«Выход»** в меню завершает приложение.
- В меню **«Опции»** находятся подсказка, ссылка поддержки автора, сочетание вызова окна, автозапуск и язык интерфейса. Язык применяется сразу. При первом запуске программа использует русский, если он выбран в Windows, и английский в остальных случаях.
- Скорость курсора и прокрутки, мёртвая зона и сброс назначений доступны в основном окне. Наклоны стиков можно поменять местами независимо от действий нажатий L3/R3.

![Окно опций поверх размытой схемы геймпада](docs/screenshots/ru/options.png)

## Экранная клавиатура

Глобус показывает текущую раскладку. Значки Xbox на глобусе, пробеле, Backspace и Shift обновляются вместе с назначениями. Одно нажатие Shift включает верхний регистр для следующего символа, два быстрых включают Caps Lock. По умолчанию Shift назначен на **L3**. На странице **«Режим клавиатуры»** действие каждой кнопки выбирается в выноске на схеме Xbox. Миниатюра клавиатуры обновляется при выборе.

![Настройки кнопок экранной клавиатуры](docs/screenshots/ru/keyboard-bindings.png)

![Экранная клавиатура с подсказками и указателем](docs/screenshots/ru/on-screen-keyboard.png)

Клавиатура вводит текст в активное окно и закрывается при смене фокуса. Игра может продолжать получать физический ввод с геймпада. Совместимость зависит от игры, режима отображения и разрешений Windows.

## Установка

Скачайте и запустите установщик Windows x64 из раздела [GitHub Releases](../../releases).

## Сборка и запуск

Установщик Windows x64 включает среду .NET. На последнем экране он предлагает запустить Better-controller. При первом запуске программа предлагает включить автозапуск при входе в Windows.

Нужны Windows x64 и .NET 10 SDK. Минимальная целевая версия Windows — Windows 10, сборка 19041. NuGet загружает SDL 3 и ссылки Windows SDK. Готовой сборке без встроенной среды выполнения нужен .NET Desktop Runtime 10 x64. Запускайте EXE вместе с файлами из папки сборки.

```powershell
dotnet build .\Better-controller.csproj -c Release
dotnet run --project .\Better-controller.csproj
```

Чтобы собрать установщик, запустите `pwsh -File installer/Build-Installer.ps1 -Compiler <путь-к-ISCC.exe>` с установленным Inno Setup. Готовый файл появится в `bin/installer`.

Если перенесёте EXE, снова сохраните автозапуск из новой папки.

## Поддержать автора

Если программа пригодилась, автора [@chop0r](https://github.com/chop0r) можно поддержать через [DonationAlerts](https://www.donationalerts.com/r/chopor).

## Использование ИИ и лицензия

Better-controller создан с помощью ИИ. Проект распространяется по [лицензии MIT](LICENSE).

[Техническое исследование](RESEARCH.md) · [План разработки](TASKS.md)
