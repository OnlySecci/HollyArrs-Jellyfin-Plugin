# Contributing

Use .NET SDK 10, Node.js 24 and Python 3.11+. The server project follows the [Jellyfin plugin template](https://github.com/jellyfin/jellyfin-plugin-template) with Jellyfin 12.4 references excluded from the runtime package.

```sh
dotnet build -c Release
npm install --no-save --ignore-scripts jsdom@27.4.0
node --check holyarrs.js
node tests/dialog.cjs
node tests/settings.cjs
```

The dialog test uses simulated responses. For an integration test, use isolated services and a dedicated member account with manual approval. Verify the correct requester in HolyArrs, missing episodes, a duplicate, an unauthorized folder selection and anonymous access. Never commit server data.

## Packaging

Update the version in the project and build.yaml together. Update the changelog and download links. Build Release and run `python3 package.py`. Commit the new versioned ZIP and manifest together. Keep previous packages available. Jellyfin checks the MD5 digest of the exact archive referenced by the manifest.

The catalog reads the versioned ZIP from this repository. Release attachments are separate downloads. When forking, adapt the repository owner and paths before generating a package.

## Pull requests

Explain the user-facing change and include test results. If a UI change depends on Jellyfin markup, list the web versions checked. Keep access decisions in HolyArrs.
