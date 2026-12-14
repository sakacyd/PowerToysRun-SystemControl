# Changelog

## 1.1.1 - 2026-12-15

- Partial prefixes (`bat`, `per`, `wi`, `vol`, `not`) now match commands incrementally instead of requiring the full keyword.
- Prefix matches now rank by completeness: exact matches score 100, and shorter prefixes score lower.

## 1.1.0 - 2026-11-28

Segoe Fluent Icons for all seven query results, with icons that change with the current Windows status.

- Icons are rendered as `Segoe Fluent Icons` glyphs on a 48×48 bitmap at 192 DPI, centered in the icon column.
- Battery: `Battery0`–`Battery10` or `BatteryCharging0`–`BatteryCharging10`, including the fix for `BatteryCharging9` (`U+E83E`) when the battery is at 91% and charging.
- Wi-Fi: `Wifi`, `Wifi1`, `Wifi2`, or `Wifi3`, from a correctly read `wlanSignalQuality` (the `WLAN_CONNECTION_ATTRIBUTES` struct offset was fixed).
- Volume: `Volume0`–`Volume3` or `Mute`.
- Notifications: `ActionCenterNotification` or `ActionCenterQuietNotification`; `notification` became a full alias of `notifications`.
- `battery` now shows the percentage as the title; Enter opens Quick Settings and Ctrl+C copies the number.
- Light/dark themes follow the PowerToys Run host.

Verified with 73 passing tests (Debug and Release), a warning-free Release build, and a visual check in PowerToys Run.
