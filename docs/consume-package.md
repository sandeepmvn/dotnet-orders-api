# Consuming OrdersApi.Contracts from GitHub Packages

Slide topic: **Packages for code dependencies**.

1. Create a personal access token (classic) with the **read:packages** scope.
   Treat it like a password: never commit it, never paste it in chat or screenshots.

2. Add the feed (replace `OWNER` and `USER`):

   ```powershell
   dotnet nuget add source https://nuget.pkg.github.com/OWNER/index.json --name github --username USER --password <PAT with read:packages> --store-password-in-clear-text
   ```

   `--store-password-in-clear-text` is needed on Linux/macOS and is fine for a lab, but the token then sits in your NuGet config file.
   Alternative: copy `nuget.config.example` to `nuget.config` and use environment variables (`GITHUB_USERNAME`, `GITHUB_TOKEN`). Do not commit that file if it holds a real token.

3. Add the package to any project:

   ```powershell
   dotnet add package OrdersApi.Contracts --source github
   ```
