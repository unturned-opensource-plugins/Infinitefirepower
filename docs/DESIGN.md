# DESIGN

## Goal

Provide a practical infinite-ammo plugin for Unturned that covers:

- player-held guns
- vehicle weapons
- single-shot and disposable weapons
- hot-reload scenarios where weapons are already equipped

## Architecture

The codebase is organized into three layers.

### Plugin layer

`src/Plugin/` owns RocketMod lifecycle.
It loads configuration, applies asset changes, installs Harmony patches, refreshes equipped weapons, and restores state on unload.

### Core layer

`src/Core/` contains small domain and policy types:

- `GunAssetMetadata`
- `InfiniteAmmoApplyResult`
- `EquippedWeaponRefreshResult`
- `WeaponAmmoPolicy`

### Service layer

`src/Services/` contains runtime behavior:

- `InfiniteAmmoAssetService`: toggles `ItemGunAsset` infinite-ammo behavior.
- `EquippedWeaponRefreshService`: refreshes held and mounted weapons after plugin load/unload.
- `UseableGunFirePatchService`: patches `UseableGun.fire` and keeps the weapon state full.

## Runtime Strategy

### 1. Asset mutation

The plugin marks eligible `ItemGunAsset` entries as infinite-ammo capable and remembers original values for unload rollback.

### 2. Equipment refresh

After plugin load, currently equipped weapons are refreshed.
For mounted vehicle weapons the plugin uses turret-specific rebinding.
For hand-held weapons it replays equip/update behavior.

### 3. Full-state refill

Single-shot and disposable weapons are handled by patching `UseableGun.fire`.
Instead of only restoring a couple of ammo bytes, the plugin now snapshots and restores the entire `PlayerEquipment.state` array and then normalizes magazine/ammo values.
This makes the runtime refill path more tolerant of modded weapon state layouts.

## Design Tradeoffs

- Runtime asset/state access is preferred over parsing workshop XML directly because it keeps behavior aligned with what the server is actually using.
- Harmony patching is intentionally narrow and currently targets `UseableGun.fire` rather than patching many unrelated paths.
- Vehicle support is handled separately because mounted weapons do not behave like ordinary inventory-slot equips during hot reload.

## Known Limits

- Some heavily customized mod weapons may still require weapon-specific state handling beyond the generic `UseableGun.fire` path.
- The code relies on internal runtime members that can change between Unturned versions.
- Harmony is a required runtime dependency and must be deployed with the plugin DLL.

## Change History

### 2026-03-06

- Reorganized the repository into `src/`, `docs/`, and repository-level metadata files.
- Added MIT licensing and open-source README.
- Kept the current runtime strategy centered on asset mutation, equipment refresh, and `UseableGun.fire` patching.
