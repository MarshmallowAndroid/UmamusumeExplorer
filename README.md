# Umamusume Explorer
[![CI](https://github.com/daftuyda/UmamusumeExplorer/actions/workflows/build.yml/badge.svg?branch=master)](https://github.com/daftuyda/UmamusumeExplorer/actions/workflows/build.yml)

A GUI utility for viewing certain assets from the game ウマ娘　プリティーダービー (Umamusume: Pretty Derby) developed by Cygames, Inc.

DISCLAIMER: You must have your own installation of the game from DMM Games or Steam to use this utility.
Game data such as stats are not modified in any way, and can be viewed with any SQLite database viewer.

## Functions included

* File browser with search and export
    * Select a file in the tree to see its **Preview**. For bundles, use the object selector to inspect textures, text, or structured fields. For ACB and AWB sound banks, choose a track and press **Play**. The **Export queue** tab shows queued files. **Export** converts queued Unity bundles by default and keeps their folder structure. Select **Raw bundles** to copy the original bundles instead.
    * Right-click a bundle, folder, or Root and choose **Browse Unity assets…** to inspect locally installed bundles. Filter by Unity class or search object names and bundle paths. Select a texture or text asset for a preview. Ctrl-click or Shift-click to select multiple objects, then choose **Export selected…**.
    * Textures export as PNG. Text assets and embedded fonts preserve their payload bytes, with extensions detected from the contents. Materials, game objects, and transforms export their fields as JSON. Other classes export as serialized Unity object bytes (`.bin`). The Export column shows the available representation.
* Audio player with export
* Live music player with export
* Race music simulator
* Character info
    * 5 main stats (speed, stamina, etc.) for each costume and its rarity
    * Skill view

![Screenshot](Docs/Images/window.png)

## Windows releases

A successful build on a push to `master` publishes a Windows x64 ZIP under [GitHub Releases](https://github.com/daftuyda/UmamusumeExplorer/releases). The CI workflow can also be run manually on `master`. It increments the patch number from the stable tags and project version, tags the built commit, and includes that version in the executable. Rerunning the same commit reuses its tag. Pull requests build the downloadable CI artifact only.

## Credits

* [sqlite-net](https://github.com/praeclarum/sqlite-net) and [SQLite3MultipleCiphers](https://github.com/utelle/SQLite3MultipleCiphers) for SQLite functionality
* [vgmstream](https://github.com/vgmstream/vgmstream) for the CRIWARE code
* [AssetsTools.NET](https://github.com/nesrak1/AssetsTools.NET) for reading Unity assets
