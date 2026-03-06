# Infinitefirepower

`Infinitefirepower` is an open-source RocketMod plugin for Unturned that keeps weapon ammo full for player-held guns and vehicle weapons.

## Highlights

- Applies infinite ammo at the asset layer for `ItemGunAsset`
- Refreshes already-equipped weapons after plugin load/unload
- Patches `UseableGun.fire` to keep single-shot and disposable weapons full
- Supports include/exclude overrides by weapon ID
- Ships with Harmony-based runtime behavior for edge-case weapons

## Repository Layout

```text
.
|-- docs/
|   `-- DESIGN.md
|-- src/
|   `-- Infinitefirepower/
|       |-- Core/
|       |-- Plugin/
|       |-- Services/
|       `-- Infinitefirepower.csproj
|-- .gitignore
|-- LICENSE
|-- README.md
`-- infinitefirepower.slnx
```

## How It Works

The plugin combines three layers:

1. Asset mutation: marks eligible `ItemGunAsset` entries as infinite-ammo capable.
2. Equipment refresh: rebinds currently equipped player weapons and mounted vehicle weapons after plugin load.
3. Runtime refill: patches `UseableGun.fire` so special weapons keep a full usable state even when they would normally delete or exhaust their magazine state.

## Configuration

RocketMod generates the plugin configuration file from `InfinitefirepowerConfiguration`.
Default behavior enables both player weapons and vehicle weapons.

```xml
<infinitefirepowerConfiguration xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xsi:noNamespaceSchemaLocation="infinitefirepowerConfiguration.xsd">
  <Enabled>true</Enabled>
  <ApplyToPlayerWeapons>true</ApplyToPlayerWeapons>
  <ApplyToVehicleTurrets>true</ApplyToVehicleTurrets>
  <IncludeIds />
  <ExcludeIds />
</infinitefirepowerConfiguration>
```

- `IncludeIds`: always enable matching IDs.
- `ExcludeIds`: always skip matching IDs.

## Build

```powershell
dotnet build .\src\Infinitefirepower\Infinitefirepower.csproj
```

Build output:

- `bin/Debug/net48/infinitefirepower.dll`
- `bin/Debug/net48/0Harmony.dll`

## Install

1. Build the project.
2. Copy both `infinitefirepower.dll` and `0Harmony.dll` from `bin/Debug/net48/` into your server `Rocket/Plugins` directory.
3. Start or hot-reload the server.
4. Check the RocketMod log for the plugin configuration summary and runtime patch installation message.

## Notes

- Vehicle support relies on runtime equipment rebinding and `UseableGun.fire` state refill logic.
- Some heavily customized modded weapons may still require additional state-specific handling.
- The plugin is intentionally server-side and works from runtime asset/state data rather than parsing workshop XML files directly.

## License

This project is licensed under the MIT License. See [LICENSE](LICENSE).
