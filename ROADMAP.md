# Release checklist and next steps

## Before sharing a release

- Include the MIT license with distributions. Preserve design credits. Review source, screenshots and issue templates for personal data. Publish only the prepared source directory.
- Set matching assembly and installer versions. Run the build and test scripts on a clean Windows desktop. Inspect the saved previews at 100%, 125%, 150% and 200% scaling.
- Test a first sign-in, incorrect window match, cancelled second launch, missing monitor, tray exit and upgrade from a prior version. Use test profiles and avoid interrupting important games.
- Try offline startup, a failed thumbnail request, public pack import, a private link rejection and the shared folder check from a second PC. Test GitHub release discovery against a real public repository.
- Verify a signed file, unsigned file and mismatched signer fingerprint. Check that a rejected file never launches.
- If signing, use the publisher’s own trusted code-signing certificate. Sign the launcher before embedding it in setup, then sign the installer. Recheck both and the extracted payload. Keep certificates and keys out of the repository.
- Package only the final launcher in the portable ZIP. Publish setup and the portable ZIP together with SHA-256 file checksums, signing status and known issues. Use a numeric stable release tag such as `v4.0.0` for GitHub notifications. Provide the signer certificate fingerprint through a separate trusted channel if available.

## What to investigate next

1. Test profile removal and sign-out with first-time users. Make leftover Edge data easier to understand.
2. Finish Spanish dialogs and review keyboard navigation, high contrast, screen readers and mixed-DPI displays.
3. Measure startup time, idle CPU and memory with a large library, snow disabled and the app hidden. Compare against the last release before choosing performance work.
4. Evaluate update rollback and installer removal that preserves user data. Require an explicit choice for any data cleanup.

## Optional signing helper

Use Windows PowerShell with a trusted certificate in the current user’s Personal store. The helper asks for a certificate thumbprint, never a private key file. Use the same publisher certificate for both stages. Choose a compatible timestamp service from the certificate provider. First run with `-WhatIf` to review the target. Remove that switch only when you are ready to sign.

```powershell
$thumb = Read-Host 'Windows certificate thumbprint'
$server = Read-Host 'Timestamp service URL'
.\Sign-Release.ps1 -Target Launcher -Thumbprint $thumb -TimestampServer $server -WhatIf
# After signing the launcher, build setup with that signed payload.
.\installer\build-installer.cmd
.\Sign-Release.ps1 -Target Setup -Thumbprint $thumb -TimestampServer $server -WhatIf
```

The Windows store thumbprint selects the certificate. For OrbitDock’s optional signer verification, publish the distinct SHA-256 signer certificate fingerprint printed after signing. See [Microsoft’s Authenticode reference](https://learn.microsoft.com/en-us/powershell/module/microsoft.powershell.security/set-authenticodesignature?view=powershell-5.1).

