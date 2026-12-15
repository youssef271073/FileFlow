# Installer status

No installer executable is included because WiX, Inno Setup, and NSIS are not installed in the verified build environment. The supported distribution is the self-contained portable folder.

To create an installer later with Inno Setup:

1. Publish `src/FileFlow/FileFlow.csproj` using the `Portable` profile.
2. Install files from `dist/FileFlow-Portable` to `{localappdata}\Programs\FileFlow`.
3. Create Start Menu and optional desktop shortcuts to `FileFlow.exe`.
4. Do not create a startup entry unless the user explicitly selects it.
5. Remove the `portable.mode` marker from the installed copy so settings use `%LOCALAPPDATA%\FileFlow`.
6. Include all published files in uninstallation.
