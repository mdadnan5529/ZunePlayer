# ZunePlayer — Offline-Only Windows Phone 8.1 / Zune Music Player for WinDroid

A lightweight **offline-only** Windows 10 Mobile (`10.0.15254.0` ARM64/ARM32) UWP `.appx` music player modeled directly after **Zune / Windows Phone 8.1 Music**.

## Features
- **Strictly Offline:** No `internetClient` capability in `Package.appxmanifest`. Only requests `musicLibrary`.
- **Authentic Zune / Metro UI:**
  - Pure pitch-black `#000000` background, sharp `0px` corners, Zune Magenta `#FF0097` accent.
  - Giant sweeping lowercase **`music`** Panorama header.
  - Swipeable **`collection | history | now playing`** Pivot navigation.
  - `songs | albums | artists | genres` sorting inside `collection`.
  - Sharp square album art, ultra-thin `2px` seek bar, and flat circular white-outlined transport buttons.
- **Native Playback:** Scans `KnownFolders.MusicLibrary` (`.mp3`, `.flac`, `.m4a`, `.aac`, `.wav`, `.wma`, `.ogg`) and plays via `Windows.Media.Playback.MediaPlayer`.

## Building the `.appx`
> Because UWP XAML/AppX packaging requires the Windows SDK (`msbuild` + `makeappx`), build this project on Windows with Visual Studio 2019/2022 (Universal Windows Platform workload + Windows 10 SDK):

1. Open `ZunePlayer.csproj` in Visual Studio.
2. Add placeholder PNGs in `Assets\` (`StoreLogo.png`, `Square44x44Logo.png`, `Square150x150Logo.png`, `Wide310x150Logo.png`, `SplashScreen.png`).
3. Set Configuration to **Release** and Platform to **ARM64** (or **ARM**).
4. **Project → Publish → Create App Packages…** → select **Sideloading** to generate the `.appx` package.

## Installing Inside WinDroid
1. Copy the built `.appx` file into WinDroid's shared Windows storage (visible in Android's Files app).
2. Inside WinDroid (Windows 10 Mobile), open **Settings → Update & security → For developers** and turn on **Developer mode**.
3. Open **File Explorer** inside WinDroid and tap the `.appx` file to install.
4. Put your `.mp3` / `.flac` / `.m4a` files in Windows' **Music** folder, then open **music**.
