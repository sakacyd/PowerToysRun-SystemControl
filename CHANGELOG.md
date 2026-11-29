# Changelog

## 1.1.0 - 2026-11-28

Segoe Fluent Icons untuk ketujuh hasil query, dengan ikon dinamis sesuai status Windows.

- Ikon dirender sebagai glyph `Segoe Fluent Icons` pada bitmap 48×48 @192 DPI, di tengah kolom ikon.
- Baterai: `Battery0`–`Battery10` atau `BatteryCharging0`–`BatteryCharging10`, termasuk perbaikan `BatteryCharging9` (`U+E83E`) saat baterai 91% sedang dicharge.
- Wi-Fi: `Wifi`, `Wifi1`, `Wifi2`, atau `Wifi3` dari `wlanSignalQuality` yang terbaca benar (offset struct `WLAN_CONNECTION_ATTRIBUTES` diperbaiki).
- Volume: `Volume0`–`Volume3` atau `Mute`.
- Notifikasi: `ActionCenterNotification` atau `ActionCenterQuietNotification`; `notification` menjadi alias penuh `notifications`.
- `battery` menampilkan persentase sebagai Title; Enter membuka Quick Settings, Ctrl+C menyalin angka.
- Tema light/dark mengikuti host PowerToys Run.

Verifikasi: 73 tes lulus (Debug dan Release), build Release 0 warning, dan tampilan diperiksa di PowerToys Run.
