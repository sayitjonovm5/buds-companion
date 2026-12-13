# Device compatibility

Buds Companion 0.2 is a Windows preview for Xiaomi and Redmi earbuds. The table lists the capabilities the app can attempt. It confirms each control with a live read before enabling it. Features can vary with region, firmware and earbud state.

**Hardware tested with this build:** Redmi Buds 6 Play (M2420E1, Bluetooth ID 2717:509B, firmware 2.0.2.2). Windows discovery, mutual RFCOMM authentication, detailed left and right battery, headset-wide Windows battery, EQ, gaming and independent double-tap changes were confirmed. The unit supplied no case reading in this test. The other entries need Windows hardware reports.

An authenticated session can provide left, right and case battery when the device sends those values. A connected headset can also report one battery reading through Windows. That reading appears as **Headset battery** and has no side or case assignment. If a paired model exposes neither compatible protocol data nor a Windows battery level, the app has no reading to display.

| Model | Hardware ID | VID:PID | Profile capabilities |
| --- | --- | --- | --- |
| Redmi Buds 3 | M2104E1 | — | Windows battery |
| Redmi Buds 3 Lite | M2110E1 | — | Windows battery |
| Redmi Buds 3 Pro | TWSEJ01ZM | — | Battery and firmware |
| Redmi Buds 4 | M2137E1 | 2717:5037 | Battery and firmware, Gestures, ANC / transparency |
| Redmi Buds 4 Lite | M2231E1 | — | Windows battery |
| Redmi Buds 4 Pro | M2132E1 | 5A4D:EA0F | Battery and firmware, Gestures, ANC / transparency |
| Redmi Buds 4 Active | M2232E1 | 2717:505F | Battery and firmware, Gaming |
| Redmi Buds 5 | M2316E1 | 2717:5075 | Battery and firmware, EQ, Gestures, ANC / transparency |
| Redmi Buds 5 Pro | M2317E1 | 2717:506D | Battery and firmware, EQ, Gestures, ANC / transparency |
| Redmi Buds 6 | M2429E1 | 2717:50A0 | Battery and firmware, EQ, Gestures, ANC / transparency |
| Redmi Buds 6 Active | M2344E1 | 2717:5089 | Battery and firmware, EQ, Gestures |
| Redmi Buds 6 Lite | M2349E1 | 2717:508B | Battery and firmware, EQ, Gestures, ANC / transparency |
| Redmi Buds 6 Play | M2420E1 | 2717:509B | Battery and firmware, EQ, Gaming, Gestures |
| Redmi Buds 6 Pro | M2430E1 | 2717:509E | Battery and firmware, EQ, Gestures, ANC / transparency |
| Redmi Buds 8 | M2544E1 | 2717:50F3 | Battery and firmware, EQ, Gestures, ANC / transparency |
| Redmi Buds 8 Active | M2537E1 | 2717:50E2 | Battery and firmware, EQ, Gestures |
| Redmi Buds 8 Lite | M2539E1 | 2717:50EF | Battery and firmware, EQ, Gestures, ANC / transparency |
| Redmi Buds 8 Pro | M2535E1 | 2717:50E5 | Battery and firmware, EQ, Gestures, ANC / transparency |
| Xiaomi Buds 3 | M2111E1 | 2717:502B | Battery and firmware, Gestures, ANC / transparency |
| Xiaomi Buds 3 Star Wars | M2111E1 | 2717:505A | Battery and firmware, Gestures, ANC / transparency |
| Xiaomi Buds 3T Pro | M2115E1 | 2717:502D | Battery and firmware, Gestures, ANC / transparency |
| Xiaomi Buds 4 |  | — | Battery and firmware |
| Xiaomi Buds 4 Pro | M2126E1 | 2717:503B | Battery and firmware, EQ, Gestures, ANC / transparency |
| Xiaomi Buds 5 | M2341E1 | 2717:5082 | Battery and firmware, EQ, Gestures, ANC |
| Xiaomi Buds 5 Pro | M2437E1 | 2717:50B4 | Battery and firmware, EQ, Gestures, ANC / transparency |
| Xiaomi Buds 5 Pro Wi-Fi | M2438E1 | 2717:50AC | Battery and firmware, EQ, Gestures, ANC / transparency |
| Xiaomi Buds 6 | M2540E1 | 2717:50EB | Battery and firmware, EQ, Gestures, ANC |
| Xiaomi Clip | M2529E1 | — | Battery and firmware |
| Xiaomi OpenWear Stereo | M2319E1 | 2717:5080 | Battery and firmware, EQ, Gestures |
| Xiaomi OpenWear Stereo Pro | M2503E1 | 2717:50D7 | Battery and firmware, EQ, Gestures |

## Firmware and protocol evidence

- Xiaomi's compliance declarations, manuals and spec sheets confirm product names and model numbers. Bluetooth VID/PID is separate from the model number printed on the case. [Xiaomi declarations](https://www.mi.com/global/support/terms/declaration/) · [Redmi Buds 3 Lite manual](https://alsgp0.fds.api.xiaomi.com/xiaomi-b2c-i18n-upload/user-guides/30594ceed9dd75b52f959c167c8f6026.pdf) · [Redmi Buds 3 Pro manual](https://alsgp0.fds.api.xiaomi.com/xiaomi-b2c-i18n-upload/user-guides/92fb4ed32a736c2bc810daf09354dea3.pdf) · [Xiaomi Clip specs](https://www.mi.com/global/product/xiaomi-clip/specs/)
- Upstream reports reference Redmi Buds 6 Lite firmware **1.0.5.1** and **0.5.0.3**. Those are results from Gadgetbridge on Android. [Gadgetbridge Xiaomi headphone support](https://gadgetbridge.org/gadgets/headphones/xiaomi/)
- The app uses the Xiaomi Buds 5 EQ preset change documented for firmware **3.0.7.6** when it reads that version. Firmware for other regional builds may expose different options. Public records also mention Redmi Buds 6 custom EQ on **1.1.5.1** and Xiaomi Buds 4 Pro EQ on **2.5.6.4**. This app implements preset selection. [MiBudsClient device capabilities](https://github.com/CesurPolat/MiBudsClient/blob/5594aa35a2e6c293e1f99683db3a66014e24ab9e/docs/device-capabilities.md)
- The transport tries Xiaomi FD2D with framed authentication, plus vendor and standard SPP with raw authentication where profiled. The fixed channel 6 fallback is limited to Redmi Buds 6 Play. The app accepts a control session only after mutual authentication. [MiBudsClient command authentication](https://github.com/CesurPolat/MiBudsClient/blob/5594aa35a2e6c293e1f99683db3a66014e24ab9e/docs/command-auth.md) · [MiBudsClient raw SPP authentication](https://github.com/CesurPolat/MiBudsClient/blob/5594aa35a2e6c293e1f99683db3a66014e24ab9e/docs/raw-auth.md) · [XiaomayEarbudsWin protocol notes](https://github.com/Apechi/XiaomayEarbudsWin/blob/d290b4f857b15040a3af3d42f227147454078f71/docs/PROTOCOL.md)
- For the Windows battery fallback, the app reads a Windows Plug and Play battery property from the same device container. Windows can expose data it receives over the Bluetooth Hands-Free Profile. [Microsoft Bluetooth accessory guidance](https://learn.microsoft.com/en-us/windows-hardware/design/accessory-guidelines/bluetooth-accessory-guidelines/microsoft_bluetooth_accessory_guidelines_version_1.0.pdf) · [Windows Taskbar Battery property notes](https://github.com/renanleonel/windows-taskbar-battery)

## Reporting a test

Record the retail model, region, firmware, Windows version, app version, detected features, and which operations you verified. The probe reports the transport and VID/PID without printing the Bluetooth address. Close Buds Companion from the tray first.

```powershell
dotnet run --project tools/Probe -c Release -- --list
dotnet run --project tools/Probe -c Release -- "Xiaomi Buds 5 Pro"
```

For a new model, check automatic detection, reconnection after putting the buds in the case and taking them out, left/right/case readings, and which profile controls can be read. For each write you test, confirm the resulting behavior and restore your starting settings.
