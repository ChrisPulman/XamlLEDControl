# Releasing XamlLED

Pushes run BuildOnly. Start **Actions → BuildDeploy → Run workflow** from `main` to prepare a release. The default bump is **major**. Choose patch or minor for smaller updates. Leave `sourceRef` blank to build the selected main commit, or specify a reviewed branch, tag or SHA containing the release scripts and matching package layout.

## One-time setup

Configure the GitHub `release` environment with required reviewers and restrict deployment to `main`. Review the requested source commit before approving a signing job, including releases with a custom source ref.

| Secret | Value |
| --- | --- |
| `CERTUM_USER_ID` | SimplySign account email |
| `CERTUM_OTP_URI` | TOTP enrollment URI for that account |
| `CERTUM_CERT_FINGERPRINT` | SHA-256 fingerprint of the signing certificate, 64 hexadecimal characters |
| `NUGET_USER` | NuGet.org username associated with the trusted publishing policy |

Configure [NuGet trusted publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing) for `ChrisPulman/XamlLEDControl`, workflow `BuildDeploy.yml` and environment `release`. Ensure the account can publish all three package IDs. Keep signing credentials in GitHub secrets.

## Check and publish

1. Select the version bump and channel. The workflow increments the highest stable Git tag. A prerelease such as `2.0.6-rc.1` increments its sequence on each published release for that version and channel. Choose `none` for stable.
2. Enable **signing_only** for a rehearsal. The workflow stages a local tag, checks MinVer, builds and tests, then signs and verifies the packages. It uploads `signed-nuget` without publishing packages, tags or releases.
3. For a release, run again with the same source SHA and options and clear **signing_only**. The workflow rebuilds and signs, publishes via NuGet OIDC, then creates the GitHub release at the source commit. If a partial publish fails, check which package IDs already exist before retrying.

The release contains three NuGet packages with embedded debug information. Each DLL receives a timestamped Authenticode signature. The NuGet signature covers the complete archive, including XML documentation, resources, README, license and icon. Changes to target frameworks or package contents require a corresponding update to `scripts/ReleasePackages.ps1`.

To check a downloaded `signed-nuget` artifact on Windows, extract the three packages into an empty directory named `signed`. Install the Windows SDK and .NET SDK, set `CERTUM_CERT_FINGERPRINT` to the expected public certificate fingerprint and run from the repository root in PowerShell 7.

```powershell
./.github/scripts/ReleasePackages.ps1 -Directory signed -Version 2.0.6 -Verify
```

Replace `2.0.6` with the release version. Verification requires no signing credentials.

## Troubleshoot a SimplySign HTTP 401

Check the account label diagnostic in **Sign and verify assemblies and packages**. It compares the enrollment label with `CERTUM_USER_ID` without printing either value. A label is descriptive and cannot prove that the key belongs to the account.

- Use the registered email spelling. The script trims surrounding whitespace and removes invisible formatting marks. It rejects spaces inside the email.
- Store the complete `otpauth://totp/...` enrollment URI in `CERTUM_OTP_URI`. A bare Base32 key uses SafeSign’s defaults of SHA256, six digits and 30 seconds. Check those settings against the enrollment. A one-time code expires and cannot replace the enrollment secret.
- If the account differs or authentication still fails, verify the two secrets together in the GitHub `release` environment. Keep the enrollment URI and key out of logs and issues.

Run a new **signing_only** dispatch from the updated workflow to check the correction without publishing.
