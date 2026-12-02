# NEXO Android APK build

The `Build NEXO Android APK` workflow builds an ARM64 Android APK with Unity 2022.3.62f1 and uploads `NEXO-Android.zip` as a workflow artifact.

## Required GitHub secret

The workflow cannot activate Unity until a Unity license is supplied. In the repository settings, open **Settings → Secrets and variables → Actions → New repository secret** and add:

- `UNITY_LICENSE`: the contents of the Unity license file exported for the Unity account/license used for this build.

The workflow currently reads `UNITY_EMAIL` and `UNITY_PASSWORD` as optional environment inputs too, but the license file is the required item for the current activation path. Never commit a license file, password, or token into the repository.

## Run the build

After adding the secret, open **Actions → Build NEXO Android APK → Run workflow**. Wait for the run to complete successfully. The ZIP is available under that run's **Artifacts** section for 14 days.

A failed run does not produce an APK. A successful CI build still needs installation and device testing before it can be called verified.
