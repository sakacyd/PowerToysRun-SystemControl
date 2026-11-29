# SystemControl

A [PowerToys Run](https://learn.microsoft.com/en-us/windows/powertoys/run) plugin that shows live Windows status values directly in the launcher. Type a command, read the value, press <kbd>Enter</kbd> to open the relevant Windows panel, or <kbd>Ctrl</kbd>+<kbd>C</kbd> to copy the value.

![SystemControl showing battery percentage in PowerToys Run](docs/images/usage.png)

## Requirements

- Windows 11 with PowerToys Run enabled
- .NET 10 Windows Desktop Runtime (the plugin targets `net10.0-windows`)
- x64. ARM64 is not built or tested yet.

## Installation
1. Download `SystemControl-1.1.0-x64.zip` from the [latest release](https://github.com/sakacyd/PowerToysRun-SystemControl/releases/latest).
2. Close PowerToys.
3. Extract the archive into `%LocalAppData%\Microsoft\PowerToys\PowerToys Run\Plugins`, so the `SystemControl` folder sits alongside the other plugin folders.
4. Start PowerToys. The plugin is global: no action keyword or setup is needed.

To build from source, open `src/SystemControl/SystemControl.csproj` with the .NET 10 SDK. It references `Wox.Plugin.dll`, `PowerToys.ManagedCommon.dll`, and `PowerToys.Common.UI.dll` from your local PowerToys installation; adjust the `HintPath` entries if PowerToys is installed elsewhere.

## Usage

Open PowerToys Run with <kbd>Alt</kbd>+<kbd>Space</kbd> (or your configured hotkey) and type one of these commands:

| Command | Result | <kbd>Enter</kbd> | <kbd>Ctrl</kbd>+<kbd>C</kbd> |
| --- | --- | --- | --- |
| `percentage` / `percentages` | Battery percentage only | Copy the percentage | Copy the percentage |
| `battery` | Battery percentage with charging icon | Open Quick Settings | Copy the percentage |
| `wifi` | Connected network name, or "No connected Wi-Fi network" | Open Quick Settings | Copy the network name |
| `volume` | Master volume percent, with `(muted)` when muted | Open Quick Settings | Copy the displayed value |
| `notification` / `notifications` | Latest notification summary, or "No new notification" | Open Notification Center | Copy the summary |

Results use Segoe Fluent Icons glyphs whose color follows the PowerToys Run theme. If the flyout cannot be opened (`Win+A` for Quick Settings, `Win+N` for Notifications), the plugin falls back to the matching `ms-settings:` page. Right-click a result for extra actions such as opening the corresponding Settings page directly.

## Configuration

No configuration is required. `percentage` and `percentages` are aliases, as are `notification` and `notifications`. Action keyword is `*` with `IsGlobal: true` by design, so all commands work without a prefix; PowerToys may report this as a non-unique keyword.

## License

[MIT](LICENSE). Community plugin listing: [awesome-powertoys-run-plugins](https://github.com/hlaueriksson/awesome-powertoys-run-plugins).
