# Android store build tooling

Android Release uses R8 with private-member obfuscation. Microsoft.Android workload **36.1.118 or newer** is required; older workloads ignore this setting. The project now fails early instead of silently producing an unobfuscated store package.

The warning-fix build uses .NET SDK 10.0.405 and Android workload 36.1.135 from the official workload set 10.0.116.1. The SDK was downloaded from Microsoft's release metadata and its SHA512 was verified. Workload and NuGet signature checks remain enabled.

For this Windows verification, the SDK is isolated at `E:/Projects/_BuildArtifacts/AlMithaq/toolchain-net10-verified`. System SDKs and iOS build settings were not changed. All temporary files, build output, and NuGet caches remain on E according to AGENTS.md.

On another development machine, install an official .NET 10 Android workload that meets the minimum. Microsoft's documented command for the validated workload set is `dotnet workload install android --version 10.0.116.1` (using a compatible .NET 10 SDK). Do not remove JNI/Java keep rules or suppress dependency constraints to obtain an obfuscation percentage.

Material is pinned to 1.14.0.6 for Android only. Its AndroidX companion packages are aligned explicitly so restore reports no NU1608 version-constraint conflicts. iOS package selection is unchanged.

Release verification must inspect the generated R8 inputs/mapping and exact AAB, then test that payload on Android API 30 and 36. Google Play Console remains the final authority for its optimization coverage metrics and recommendations after upload.
A project-level target in Properties/AndroidRelease.targets retains AAPT2-generated XML keep rules on every Release build (upstream .NET Android issue #12942). It regenerates linked resources if the rules are missing and refuses to build a package without them. This protects XML-inflated views without disabling R8 or adding broad keep-all rules. Verify initial and incremental builds.
