# Windows installer

[Download setup](https://github.com/alvin-cmd/powershell-dotfiles/releases/latest/download/PowerShell-Dotfiles-Setup.exe) · [Installation and recovery](../docs/setup.md) · [Manual install](../docs/manual.md)

The WPF wizard bundles the files in [config](../config). Both installers use the same [PowerShell profile](../config/Microsoft.PowerShell_profile.ps1). The wizard includes only the selected sections, while `install.ps1` links the whole file.

## Build and test

On 64-bit Windows with PowerShell 7 and .NET Framework 4.8, run this command from the repository root.

```powershell
.\installer\build.ps1 -Test
```

The first build downloads [Json.NET 13.0.4](https://www.nuget.org/packages/Newtonsoft.Json/13.0.4) from NuGet and checks the package hash. The build uses the Windows .NET Framework C# compiler and embeds Json.NET and its MIT license in the executable. No .NET SDK is required.

- `installer\bin\PowerShell-Dotfiles-Setup.exe` is the standalone release build.
- `installer\bin\PowerShell-Dotfiles-Setup.exe.sha256` records the hash of that build.
- `installer\bin\Tests.exe` runs the test suite. Tests use temporary homes under `%TEMP%` and a simulated package manager. They render the wizard screens to `installer\obj`, exercise setup and maintenance, and test rollback. Test code is excluded from the release.

## Source

| Path | Contents |
| :--- | :--- |
| [src](src) | Application entry point, wizard, package detection and file installation |
| [tests](tests) | Installation, rollback and interface tests |
| [build.ps1](build.ps1) | Compile, package and optionally run the tests |
| [Set-Acrylic.ps1](Set-Acrylic.ps1) | Windows Terminal appearance helper for the [manual installer](../install.ps1) |

## Windows signing

The [Windows installer workflow](../.github/workflows/installer.yml) builds and tests on a GitHub-hosted Windows runner. Automatic builds have no access to the signing token. Signing is a separate, manual job on `main` and requires [SignPath Foundation approval](https://signpath.org/terms).

1. Connect the approved project to this repository using [SignPath’s GitHub integration](https://docs.signpath.io/trusted-build-systems/github). Restrict the signing policy to the installer workflow on `main` and require maintainer approval.
2. Use the following [artifact configuration](https://docs.signpath.io/artifact-configuration/examples) as the project default. It accepts only the setup executable at the root of the uploaded ZIP and checks its Windows metadata.

```xml
<artifact-configuration xmlns="http://signpath.io/artifact-configuration/v1">
  <parameters>
    <parameter name="version" required="true" />
  </parameters>
  <zip-file>
    <pe-file path="PowerShell-Dotfiles-Setup.exe" original-filename="PowerShell-Dotfiles-Setup.exe"
             product-name="PowerShell dotfiles" company-name="alvin-cmd"
             product-version="${version}" file-version="${version}">
      <authenticode-sign />
    </pe-file>
  </zip-file>
</artifact-configuration>
```

3. Set the Actions secret `SIGNPATH_API_TOKEN` to a submitter token. Set repository variables `SIGNPATH_ORGANIZATION_ID`, `SIGNPATH_PROJECT_SLUG` and `SIGNPATH_SIGNING_POLICY_SLUG` to the values from SignPath.
4. Run **Windows installer** from `main` with signing selected. Check the commit and build in SignPath before approving the request. The workflow verifies the Windows signature, timestamp, publisher and version before generating a fresh checksum.
5. Download `signed-setup`. Publish the two files inside it together on a new release tagged at the reviewed commit. Never publish the intermediate `unsigned-setup` artifact.

## Release verification

Run [Attest installer release](../.github/workflows/attest-release.yml) from `main` with the published tag and the SHA-256 of the final executable you reviewed before upload. The workflow checks both downloads and signs their hashes using Sigstore. Follow the [verification steps](../docs/setup.md#verify-the-download) on a fresh download. Link the release record and [code signing policy](../docs/setup.md#code-signing-policy) in the release notes.
