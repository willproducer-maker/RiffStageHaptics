English · [Guía en español](README.es.md)

# Riff Stage Haptics

A local Windows app that sends USB vibration to a DualSense Edge when you strum a RiffMaster PS4 guitar. It can run alongside Stage Tour.

## Quick start

1. Connect the RiffMaster PS4 and DualSense Edge to the PC via USB.
2. Download `RiffStageHaptics.exe` from this repository and open it.
3. Leave the mode on **Rasgueo inmediato** and intensity at **100%**, or adjust the intensity in the panel.
4. Click **Iniciar**, then return to the game.
5. Press **Ctrl+Shift+F10** to stop the bridge and reopen the panel. You can also click **Detener**.

To start the bridge automatically when opening the executable, pass `--auto` as a command-line argument. You can add this argument to the target of a Windows shortcut.

Close other haptic bridges before starting. The USB connection is required. Use **Probar pulso USB** to send an 800 ms test pulse from the panel.

## How vibration works

- In **Rasgueo inmediato**, strumming while holding one or more frets starts vibration. It continues until the held fret combination changes. An open strum produces a 110 ms pulse.
- The bridge follows the physical fret buttons. Holding the same chord between notes also keeps the vibration on. It does not know the actual note duration in the game.
- **Aciertos estimados** uses increases in the visible Stage Tour score. This experimental mode can miss rapid changes or include points from sustained notes. It has not been validated for exact hit-only feedback.
- If the guitar sends a short HID report without fret data, the bridge uses a 110 ms pulse.

Windows accepting a USB report does not guarantee that the controller will physically vibrate. Use the test button to check the output.

## Build from source

Run `Compilar.bat` on Windows with .NET Framework 4 installed. It uses the framework's C# compiler to build `RiffStageHaptics.exe`. The repository also includes source files for hardware-independent tests.

The app does not install drivers, modify the game, or save screenshots. The experimental score reader requires the game to be in the foreground and its HUD to be capturable.
