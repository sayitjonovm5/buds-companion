# Buds Companion

A native Windows 11 companion for Xiaomi and Redmi earbuds. The app uses C#, WinUI 3 with Mica, and the Windows Bluetooth stack. Version 0.2 is a multi-model preview with 30 named device profiles. Redmi Buds 6 Play is the hardware-tested baseline. See the [compatibility matrix](COMPATIBILITY.md) for all models, firmware evidence, and testing instructions.

## Run on Windows 11 x64

Get the portable Windows x64 ZIP from the [0.2.5 preview release](https://github.com/sayitjonovm5/buds-companion/releases/tag/v0.2.5) and extract its contents. The release notes describe what's new.

1. Pair your earbuds in Windows **Settings → Bluetooth & devices** and connect them.
2. Run **RedmiBudsCompanion.exe**. The app detects paired Xiaomi and Redmi earbuds and automatically reconnects. Use the device selector in **Overview** to pick one set, or leave it on **Automatic**.
3. Open **Sound** or **Touch controls** and select **Apply** to send changes. Controls become available when the model profile and a live device reply both support them. The app checks each change by reading it back.

On supported models, the app provides EQ presets, gaming mode, noise cancellation, transparency, and independent left/right gesture assignments. The **Overview** shows reported left, right and case battery. On devices without an accessible control session, the app can show a single headset battery level if Windows provides one. The shipping app uses real device readings and has no demo mode. Use Xiaomi's mobile app for firmware updates.

When Windows detects returning earbuds, Buds Companion opens a centered popup and fills in battery readings as they arrive. It uses the same Xiaomi product renders as the gallery. For Redmi Buds 6 Play, it animates the lid on the official render when that image is ready, and starts with the bundled opening animation if the image still has to load. The first connection of each pair establishes recognition. The popup works from the tray and respects Windows animation settings.

Open **Devices** to search the 30 profiles by name or model number. The gallery loads product renders from Xiaomi. Select a model to see app capabilities, pairing steps, and the link to Xiaomi support or the product guide. The hardware-tested label distinguishes the Redmi Buds 6 Play from community profiles.

Closing the window keeps monitoring active in the Windows notification area. Click the tray icon to reopen the window, or right-click and select **Exit** to quit. Low-battery notifications are enabled by default and trigger when a reported, non-charging component reaches 20% or less. Windows notification settings can affect delivery.

The portable executable bundles .NET and the Windows App SDK, which are extracted to the user temp directory on first launch. Use or redistribution of the bundled Windows App SDK components requires accepting and following the [Microsoft Windows App SDK Software License Terms](licenses/Windows-App-SDK-License.txt). Preferences are stored in %LOCALAPPDATA%\RedmiBudsCompanion. **Start with Windows** is off by default. Toggling it on registers the current executable location for your Windows account. If you move or replace the executable, toggle startup off and on to update that path.

## Build and test

Build on Windows x64 with the .NET 10 SDK and access to NuGet. Run these commands from the source directory.

```powershell
dotnet build src/Companion/Companion.csproj -c Release
dotnet run --project tests/ProtocolChecks -c Release
dotnet publish src/Companion/Companion.csproj -c Release -p:PublishPortable=true -o publish
```

Keep the executable filename `RedmiBudsCompanion.exe`. WinUI resources are bundled under that name.

The protocol tests cover native route selection, model and firmware matching, framing, partial reads, battery decoding, gesture validation, and both authentication formats. The hardware probe is read-only by default. A separate `--verify-writes` option is available for Redmi Buds 6 Play. It exercises temporary changes and verifies restoration.

```powershell
dotnet run --project tools/Probe -c Release -- "Redmi Buds 6 Play"
dotnet run --project tools/Probe -c Release -- "Redmi Buds 6 Play" --verify-writes
```

## Local MSIX testing

Build the x64 package using the development identity in `src/Companion/Package.appxmanifest`.

```powershell
dotnet build src/Companion/Companion.csproj -c Release -p:BuildMsix=true -p:DebugType=none
```

The build produces an unsigned MSIX. Sign it with a development code-signing
certificate whose subject matches the manifest publisher. On the test computer,
trust the public leaf certificate in Local Machine → Trusted People, install
the package with `Add-AppxPackage`, and launch Buds Companion from Start.

The package declares an opt-in Windows startup task and stores preferences in
its package data folder. The portable configuration continues to use its
existing startup registration and preference location. For a Store submission,
replace the development package identity with the Partner Center identity.

For a local Redmi Buds 6 Play hardware check, build with
`-p:MsixHardwareCheck=true`. Place an empty file named `run-hardware-check`
in the installed package's LocalState folder before launch. The app consumes
the file, reads the real device, temporarily changes the EQ preset, restores
the previous preset, and writes `hardware-check.json` in that folder. The
standard MSIX build leaves this test option disabled.
## Microsoft Store upload

Build the x64 Store package with the assigned Partner Center identity.

```powershell
dotnet build src/Companion/Companion.csproj -c Release -p:BuildMsix=true -p:StorePackage=true -p:DebugType=none
```

Use the generated upload package in the Store submission. This configuration
selects `Package.Store.appxmanifest` and excludes the development-only hardware check.
## Source and licenses

The app source is AGPL-3.0-only. See [LICENSE](LICENSE), [NOTICE](NOTICE), and [redistributable licenses](licenses). The corresponding source, tests and build commands are included here.

- The protocol and Winsock transport were adapted from [iefedev/redmi-buds-settings](https://github.com/iefedev/redmi-buds-settings/tree/95d8ead37af64ae3b43703f8c5f63bafebf2b9dc), with the original copyright and Gadgetbridge attribution retained.
- Model records and wire behavior were cross-checked against the public catalogs and documentation from [MiBudsClient](https://github.com/CesurPolat/MiBudsClient/tree/5594aa35a2e6c293e1f99683db3a66014e24ab9e), [TWS-Pods-PC](https://github.com/Zhaoyi-ya/TWS-Pods-PC/tree/3350f424c1ab69c4bc6cff92dd7b603fb0025db2), and [XiaomayEarbudsWin](https://github.com/Apechi/XiaomayEarbudsWin/tree/d290b4f857b15040a3af3d42f227147454078f71). The app implements its own C# additions, based on protocol behavior and factual model data.

Buds Companion is unofficial. Xiaomi, Redmi and Mi are trademarks of their respective owners.
