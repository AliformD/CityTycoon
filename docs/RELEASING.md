# Making a release

A **release** is a snapshot of the game that has a name and a version number, so players (and you) know exactly which build they have. On GitHub a release is made from a **tag**: a label stuck on one commit, such as `v1.0.0-beta`, that never moves.

## Version numbers

Versions look like `1.0.0`: **major.minor.patch**.
- **Patch** (1.0.**1**): small fixes only.
- **Minor** (1.**1**.0): new features or content, old saves still fine.
- **Major** (**2**.0.0): big changes.
- A `-beta` on the end means "test release, not final yet".

## Steps

1. In `Directory.Build.props`, change `Version` (for example `1.0.1-beta`) and `ReleaseName` (for example `Beta Release 1.0.1`). The main menu shows the release name, so you can check it.
2. Add a section at the top of `CHANGELOG.md` saying what changed.
3. Open a pull request, let CI pass, and merge it.
4. Make the download: `dotnet publish src/CityTycoon.Web -c Release -o publish`, then zip the `publish/wwwroot` folder.
5. On GitHub, go to **Releases > Draft a new release**. Type the tag (for example `v1.0.1-beta`), choose `main`, use the release name as the title, paste the changelog section, attach the zip, and tick **Set as a pre-release** for betas.

## Playing a downloaded zip

The game is a web page, but browsers block it from running straight from a file. Unzip it and serve the folder with any small web server, for example:

```bash
dotnet tool install --global dotnet-serve   # once
dotnet serve -d path/to/unzipped/folder -o   # opens the game in your browser
```

Or use the source code instead: `dotnet run --project src/CityTycoon.Web`.
