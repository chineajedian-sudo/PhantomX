# PhantomX

WPF (.NET 8, Windows) app: autoclicker, system/Roblox cleaner, Roblox launcher.

## Build & run
Requires Windows + .NET 8 SDK.

    dotnet run -c Release

Publish a single exe:

    dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true

## Layout
- `Models/` settings, clean targets, ObservableObject
- `Services/` autoclicker, cleaner, hotkey, Roblox, settings, logging, effects state
- `MainWindow.xaml(.cs)` UI; `App.xaml(.cs)` startup + theme
- Optional: drop Cinzel `.ttf` files into `Assets/Fonts` (falls back to Georgia)

Settings: `%LocalAppData%\PhantomX\settings.json`, log: `phantomx.log` in the same folder.
Windows temp/Prefetch/Update cleaning needs admin for full access.
