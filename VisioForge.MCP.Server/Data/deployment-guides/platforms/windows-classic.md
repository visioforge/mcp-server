---
id: windows-classic
title: Windows Classic Engines Deployment (VideoCaptureCore, MediaPlayerCore, VideoEditCore)
category: platform
platforms:
  - Windows
projectTypes:
  - WPF
  - WinForms
  - Console
sdkTypes:
  - VideoCapture
  - MediaPlayer
  - VideoEdit
tags:
  - desktop
  - windows
  - nuget
  - classic
difficulty: beginner
summary: Redist packages, silent installers and manual deployment for the Windows-only classic engines VideoCaptureCore, MediaPlayerCore and VideoEditCore. They do not use the CrossPlatform.* packages of the X engines.
---

# Windows Classic Engines Deployment

## Overview

Each of the three products has two engines. `VideoCaptureCoreX`, `MediaPlayerCoreX` and
`VideoEditCoreX` (and Media Blocks) run on GStreamer and take the `VisioForge.CrossPlatform.*`
packages described in `windows-desktop`. The classic engines `VideoCaptureCore`,
`MediaPlayerCore` and `VideoEditCore` run on DirectShow, only on Windows, and need the
`VisioForge.DotNet.Core.Redist.*` packages listed here instead. An app that uses a classic
engine with only the X-engine packages builds, then fails at runtime when it cannot find
the engine's filters.

The managed package is the same for both engines: `VisioForge.DotNet.VideoCapture`,
`VisioForge.DotNet.MediaPlayer` or `VisioForge.DotNet.VideoEdit`.

You can deploy the redists in three ways:

1. NuGet packages: no administrator rights needed, the files are copied to the output folder on build.
2. Silent installers: need administrator rights, register the filters system-wide.
3. Manual copy and registration: full control, the most work.

## NuGet Packages

Add the managed package and the redist of your product. `Redist.Base` comes in as a
dependency of each product redist. Use the `.x64` packages for an x64 app and the `.x86`
twins for an x86 app. An AnyCPU app needs both sets, because it can run as either process.

### Video Capture (VideoCaptureCore)

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
    <PlatformTarget>x64</PlatformTarget>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="VisioForge.DotNet.VideoCapture" Version="2026.12.15" />
    <PackageReference Include="VisioForge.DotNet.Core.Redist.VideoCapture.x64" Version="2026.12.15" />
    <!-- MP4 output (MP4HWOutput and the other Media Foundation outputs) -->
    <PackageReference Include="VisioForge.DotNet.Core.Redist.MP4.x64" Version="2026.12.15" />
  </ItemGroup>
</Project>
```

### Media Player (MediaPlayerCore)

```xml
<ItemGroup>
  <PackageReference Include="VisioForge.DotNet.MediaPlayer" Version="2026.12.15" />
  <PackageReference Include="VisioForge.DotNet.Core.Redist.MediaPlayer.x64" Version="2026.12.15" />
  <!-- The default FFMPEG source mode: files, network and memory streams, thumbnails -->
  <PackageReference Include="VisioForge.DotNet.Core.Redist.FFMPEG.x64" Version="2026.12.15" />
</ItemGroup>
```

### Video Edit (VideoEditCore)

```xml
<ItemGroup>
  <PackageReference Include="VisioForge.DotNet.VideoEdit" Version="2026.12.15" />
  <PackageReference Include="VisioForge.DotNet.Core.Redist.VideoEdit.x64" Version="2026.12.15" />
  <!-- VideoEditCore opens its input files through the FFMPEG Source; FastEdit_* needs it too -->
  <PackageReference Include="VisioForge.DotNet.Core.Redist.FFMPEG.x64" Version="2026.12.15" />
  <!-- MP4 output -->
  <PackageReference Include="VisioForge.DotNet.Core.Redist.MP4.x64" Version="2026.12.15" />
</ItemGroup>
```

### Optional packages

| Package | Add it when |
|---------|-------------|
| `VisioForge.DotNet.Core.Redist.FFMPEG.x64` | Video Capture: IP cameras with the default `Auto_FFMPEG` engine, H.264 camera formats, `WebMOutput`, `FLACOutput`, `OGGVorbisOutput`, `SpeexOutput`, network streaming |
| `VisioForge.DotNet.Core.Redist.MP4.x64` | Media Player: MP4 output |
| `VisioForge.DotNet.Core.Redist.VLC.x64` | VLC source for files and IP cameras |
| `VisioForge.DotNet.Core.Redist.VirtualCamera.x64` | Virtual camera output. Other apps see the camera only after its filters are registered (see Manual Deployment) |

All of them ship at the SDK version and have `.x86` twins. The WebM and XIPH redist
packages are no longer needed or updated: the FFMPEG package covers WebM, FLAC, Ogg
Vorbis and Speex. Remove them when you update the SDK, because they pin an older
`Redist.Base` and NuGet reports a version conflict.

> **Target a `-windows` framework.** Set `TargetFramework` to `net10.0-windows`, or use
> .NET Framework 4.7.2 or later (`net472`). The classic engines are Windows-only.

> **Windows ARM64.** Most DirectShow filters of the classic engines have no ARM64 build,
> and there is no ARM64 `Redist.VideoCapture`, `Redist.MediaPlayer` or `Redist.VideoEdit`
> package. On ARM64 Windows, build the app for x64 (`PlatformTarget` set to `x64`, it runs
> under emulation), or use the X engine of the product instead.

## Silent Installers

With administrator rights you can run the redist installers from your setup instead of
shipping NuGet redists. Each comes in x86 and x64; run both for an AnyCPU app.

| Installer | Use |
|-----------|-----|
| [Base x86](https://files.visioforge.com/redists_net/redist_dotnet_base_x86.exe), [Base x64](https://files.visioforge.com/redists_net/redist_dotnet_base_x64.exe) | Always required |
| [FFMPEG x86](https://files.visioforge.com/redists_net/redist_dotnet_ffmpeg_x86.exe), [FFMPEG x64](https://files.visioforge.com/redists_net/redist_dotnet_ffmpeg_x64.exe) | FFMPEG sources and outputs, WebM, FLAC, Ogg Vorbis, Speex |
| [MP4 x86](https://files.visioforge.com/redists_net/redist_dotnet_mp4_x86.exe), [MP4 x64](https://files.visioforge.com/redists_net/redist_dotnet_mp4_x64.exe) | MP4 output |
| [VLC x86](https://files.visioforge.com/redists_net/redist_dotnet_vlc_x86.exe), [VLC x64](https://files.visioforge.com/redists_net/redist_dotnet_vlc_x64.exe) | VLC source |

To uninstall, run the same installer as administrator with `/x //`. The .NET assemblies can
go to the GAC or stay in the app folder.

## Manual Deployment

1. Install or copy the VC++ 2022 (v143) runtime and the OpenMP runtime DLLs for each architecture you ship.
2. Copy the `VisioForge_MFP` and `VisioForge_MFPX` DLLs (or their x64 versions) from `Redist\Filters` to the app folder.
3. Copy the .NET assemblies to the app folder, or install them to the GAC.
4. Copy the DirectShow filters the app uses to the app folder or to a redist folder, then either register them, or call `CustomRedist_Enable(true)` and set `CustomRedist_Path` (Video Capture) before you start the engine.
5. The FFmpeg DLLs have the same names for x86 and x64: keep a separate folder per architecture.
6. If the filters are not next to the executable, add their folder to `PATH`.

To register every filter in a folder at once, copy `reg_special.exe` from the SDK into
that folder and run it as administrator.

The full per-feature filter lists are on the help site:

- [Video Capture SDK deployment](https://www.visioforge.com/help/docs/dotnet/videocapture/deployment/)
- [Media Player SDK deployment](https://www.visioforge.com/help/docs/dotnet/mediaplayer/deployment/)
- [Video Edit SDK deployment](https://www.visioforge.com/help/docs/dotnet/videoedit/deployment/)

## Troubleshooting

- **The app works on the dev machine and fails on a clean one.** The SDK setup registered the filters on the dev machine. Add the redist packages above, or run the silent installers on the target.
- **The `CrossPlatform.*` packages are referenced but the classic engine still fails.** Those packages serve only the X engines. Add `VisioForge.DotNet.Core.Redist.<Product>.x64`.
- **AnyCPU app fails on some machines.** Add the `.x86` and `.x64` redists, or set `PlatformTarget` to `x64`.
- **NuGet version conflict on `Redist.Base`.** Remove the old WebM or XIPH redist packages.

## Next Steps

- `windows-desktop` for the X engines and Media Blocks on Windows
- `wpf-netcore` and `winforms-netcore` for the UI project setup
