---
name: upgrade-rimworld-1.7
description: >
  Upgrade a Better Rimworlds C# mod so Release v1.7 compiles against RimWorld 1.7
  (Waylith, .NET 10). Use when the user says upgrade to RimWorld 1.7, fix 1.7
  compilation, add v1.7, Waylith, UnityStubs, or RIMWORLD17.
---

# Upgrade a Better Rimworlds mod to RimWorld 1.7

RimWorld 1.7 is the Waylith engine on .NET 10. There is no `RimWorldLinux_Data/Managed` folder and no `UnityEngine*.dll`. Game assemblies live in the install root. Older configurations stay on .NET Framework and the Unity managed folder.

Local install root: `/rimworld/1.7-steam` (symlink to the Steam `common/RimWorld` tree).

Leave 1.2–1.6 configurations, hint paths, and `RIMWORLD12`–`RIMWORLD16` alone. Add 1.7 beside them.

## Before editing

1. Confirm the SDK is .NET 10: `dotnet --version` starts with `10.`.
2. Confirm these files exist:
   - `/rimworld/1.7-steam/Assembly-CSharp.dll`
   - `/rimworld/1.7-steam/UnityStubs.dll`
   - `/rimworld/1.7-steam/Waylith.dll`
   - `/rimworld/1.7-steam/Mods/Harmony/v1.7/Assemblies/0Harmony.dll`
3. Read `Source/*.csproj`, `Source/*.sln`, `build.sh`, and `About/About.xml` (sometimes nested one folder down, as `SavegameShrinker/About/About.xml`).
4. If the mod depends on Prepatcher, stop. Prepatcher itself has to be updated before that mod can load on 1.7. Still add the 1.7 compile target only if the user asks to compile anyway.

## Project file

The default `<TargetFramework>` stays `net48` or `net480`. Override it only in the 1.7 property group so a later conditional group replaces it.

```xml
<PropertyGroup Condition=" '$(Configuration)' == 'Release v1.7' ">
  <TargetFramework>net10.0</TargetFramework>
  <DefineConstants>RIMWORLD17</DefineConstants>
  <GenerateDependencyFile>false</GenerateDependencyFile>
  <!-- keep this mod's existing output pattern, with 1.7 -->
  <OutputPath>/rimworld/1.2/Mods/MODNAME/1.7/Assemblies</OutputPath>
</PropertyGroup>
```

Mods that already use `RimWorldVersion` / `RimWorldInstall` / `ModOutputRoot` (ChickenBatteryCage, PoluxKeeper) set those in the 1.7 property group and keep the shared `OutputPath` line:

```xml
<PropertyGroup Condition=" '$(Configuration)' == 'Release v1.7' ">
  <TargetFramework>net10.0</TargetFramework>
  <RimWorldVersion>1.7</RimWorldVersion>
  <RimWorldInstall>/rimworld/1.7-steam</RimWorldInstall>
  <DefineConstants>RIMWORLD17</DefineConstants>
  <GenerateDependencyFile>false</GenerateDependencyFile>
</PropertyGroup>
```

`AppendTargetFrameworkToOutputPath` is already `false` in these projects. Leave it false so the DLL is not written under an extra `net10.0` directory.

The 1.7 reference item group is separate from the 1.6 group. Drop every `UnityEngine*.dll` reference. Keep `using UnityEngine;` in C#. `UnityStubs.dll` provides that namespace.

```xml
<ItemGroup Condition=" '$(Configuration)' == 'Release v1.7' ">
  <Reference Include="Assembly-CSharp">
    <HintPath>/rimworld/1.7-steam/Assembly-CSharp.dll</HintPath>
    <Private>False</Private>
  </Reference>
  <Reference Include="UnityStubs">
    <HintPath>/rimworld/1.7-steam/UnityStubs.dll</HintPath>
    <Private>False</Private>
  </Reference>
  <Reference Include="Waylith">
    <HintPath>/rimworld/1.7-steam/Waylith.dll</HintPath>
    <Private>False</Private>
  </Reference>
  <Reference Include="0Harmony">
    <HintPath>/rimworld/1.7-steam/Mods/Harmony/v1.7/Assemblies/0Harmony.dll</HintPath>
    <Private>False</Private>
  </Reference>
</ItemGroup>
```

For `$(RimWorldInstall)` projects, use `$(RimWorldInstall)/Assembly-CSharp.dll` and the matching stubs. Do not append `RimWorldLinux_Data/Managed` on 1.7. Gate the old Unity hint paths with a condition that excludes 1.7, and gate the stub paths with `$(RimWorldVersion) == '1.7'`.

Do not put `Microsoft.NETFramework.ReferenceAssemblies` on the 1.7 item group. If that package is an unconditional `ItemGroup`, condition it so the net10.0 build does not consume it:

```xml
<ItemGroup Condition=" '$(TargetFramework)' != 'net10.0' ">
  <PackageReference Include="Microsoft.NETFramework.ReferenceAssemblies" Version="1.0.2" PrivateAssets="all" />
</ItemGroup>
```

`Private` stays `False` on game and Harmony references. The mod folder ships only this mod's DLL.

Harmony: reference the DLL from the 1.7 game's `Mods/Harmony`. RimWorld 1.7 loads Harmony 3. A simple `new Harmony(id); PatchAll()` also compiles against the older 2.4.1 net472 DLL if that is what is installed. Do not add a Lib.Harmony package unless that file is missing or the 1.7 build fails on Harmony types. Harmony 3 rejects a patch whose `__instance` or `__result` type does not match the target method. Fix the patch signature. Do not weaken the patch to force it through.

## Solution

Mirror the existing `Release v1.6` entries. In `SolutionConfigurationPlatforms` add:

```
Release v1.7|Any CPU = Release v1.7|Any CPU
```

In `ProjectConfigurationPlatforms` add `ActiveCfg` and `Build.0` for `Release v1.7|Any CPU`, using the same project GUID as 1.6.

## About.xml

Inside `<supportedVersions>`, after 1.6:

```xml
<li>1.7</li>
```

RimWorld loads `1.7/Assemblies` when that folder is present. Do not add `LoadFolders.xml` unless the mod already uses one.

## build.sh

1.2–1.6 stay on `net48` or `net480` and share one `dotnet restore`. `Release v1.7` changes `TargetFramework` to `net10.0`. NuGet writes one `obj/project.assets.json` for the framework that was restored. A `--no-restore` build of the other framework fails with `NETSDK1005` (`doesn't have a target for 'net10.0'`, or the reverse after a 1.7 restore).

Do not append `v1.7` to the array that builds with `--no-restore`. Restore the default framework, build 1.2–1.6 in parallel, then build 1.7 with restore after those jobs finish:

```bash
net48_configurations=("v1.2" "v1.3" "v1.4" "v1.5" "v1.6")

dotnet restore "$solutionPath"

# inside build(), after the parallel --no-restore loop and wait:
dotnet build "$solutionPath" --configuration "Release v1.7"
```

Wait for the 1.2–1.6 jobs and skip `sync_mod` if any of them fail. Skip `sync_mod` if the 1.7 build fails.

In `sync_mod`, `rm -rf` and `cp -af` the mod into `/rimworld/1.7-steam/Mods`, the same way 1.6 is copied. `/rimworld/1.6-steam` no longer exists. Delete any `rm` or `cp` that targets it. Keep the copy to `/rimworld/1.6/Mods`.

`RimWorldInstall` scripts that require `RimWorldLinux_Data/Managed/Assembly-CSharp.dll`: when the install is 1.7, require `${install}/Assembly-CSharp.dll` instead, and pass configuration `Release v1.7`. Copy the built mod to that install's `Mods` directory as the script already does for 1.6. The 1.7 invocation must restore, because its assets target is `net10.0`.

## Source

Rebuild before editing C#. Most mods compile unchanged. `using UnityEngine;` stays.

On errors, fix the call against the 1.7 API. Wrap a change in `#if RIMWORLD17` only when the 1.6 call would not compile with the same source. Do not retarget older defines to `RIMWORLD17`.

## Verify

From the mod root, with `MOD` equal to the solution name:

```bash
dotnet build "Source/${MOD}.sln" --configuration "Release v1.7"
dotnet build "Source/${MOD}.sln" --configuration "Release v1.6"
```

Both commands restore. Do not add `--no-restore`. See build.sh: one assets file cannot serve both `net48`/`net480` and `net10.0`.

Both must succeed with 0 errors. The 1.7 DLL's target framework is `.NETCoreApp,Version=v10.0`:

```bash
strings path/to/1.7/Assemblies/${MOD}.dll | grep NETCoreApp
```

`strings` on the 1.6 DLL still shows `.NETFramework`. The 1.7 output directory contains the mod DLL and PDB only, not `UnityStubs.dll`, `Waylith.dll`, `0Harmony.dll`, or a `.deps.json`.

If 1.7 fails because `Assembly-CSharp.dll` was not found, the hint path still points into `RimWorldLinux_Data/Managed`. Point it at the install root.
