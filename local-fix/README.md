# Precalc skipped-frame regression

Base revision [242a88d](https://github.com/mockingbirdnest/Principia/commit/242a88d95867b9d39557ed1a40269f51d979cdea) corresponds to Principia Lie 2026110907. This fork clears `time_is_advancing_` when entering `Precalc()`. The source edit is present in this branch. The file `precalc-skipped-frame.patch` is a reference for an unmodified checkout.

On Windows with KSP 1.12.5 and .NET Framework installed, run the following in the repository root.

```powershell
$ksp = 'C:\Games\Kerbal Space Program'
.\local-fix\Build-Patch.ps1 -KspDir $ksp
.\local-fix\Build-Patch.ps1 -KspDir $ksp -Original "$ksp\GameData\Principia\ksp_plugin_adapter.dll"
```

The first command compiles a test fixture and verifies both the original failure and the corrected skipped-frame, resumed, paused and disabled paths. The second repeats those checks and writes `local-fix/build/ksp_plugin_adapter.dll` for the exact original Windows adapter only. The tool uses KSP's local Mono.Cecil and verifies the original instructions. Output is separate from the installation. With KSP closed, back up the original adapter outside GameData, then replace only that DLL. Restore the backup to roll back. Keep both native libraries unchanged.

Recompiling the entire upstream solution is a separate option documented in the root README. The fixture tests the transition in isolation and does not simulate a complete flight.
