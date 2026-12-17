# Windows XP visual asset provenance

The bitmap files in this directory are Windows XP artwork owned by Microsoft
Corporation. They are bundled for a personal, non-commercial fan desktop shell
and are **not** licensed under the MIT License that covers the C# source.

## Files bundled here

- `bliss.jpg` — 4510×3627 Bliss image; `bliss.png` — 800×600 fallback.
- `start-button-sprite.png` — 99×99 strip of three 99×33 Luna Start-button
  background states (normal / hover / pressed), without text or flag.
- `start-logo.png` — 25×20 Windows flag used by the Start button.
- `icons/xp-*.png` — original XP shell/desktop icons at 16 / 32 / 48 px:
  my-computer, my-documents, folder, folder-open, hard-drive, cd-drive,
  network-drive, control-panel, recycle-bin-empty/full.
- `icons/xp-*.png` — 22 additional authentic XP `shell32.dll` icon groups
  exported from the ICO resources in `bartekl1/windows-ui-assets`
  (`Icons/Windows XP/ico/shell32.dll/`). Resource number → bundled name:
  236→my-pictures, 237→my-music, 21→recent-documents, 24→help, 23→search,
  25→run, 17→printer, 270→display, 220→user (User Accounts), 28→power,
  277→volume, 276→clock, 39→font, 175→folders, 256→folder-up,
  46→search-folder, 184→view, 18→network-places, 19→network (Network
  Connections), 166→add-remove,
  35→properties, 240→delete. Frames are stored at native 16/32/48 sizes
  when present; otherwise the largest original frame was resized.
- `icons/*.png` — application artwork used for Start-menu / Explorer icons:
  calculator, control-panel, internet-explorer, media-player,
  my-network-places, notepad, paint.

## Upstream archives consulted

- [wieslawsoltes/WinXp](https://github.com/wieslawsoltes/WinXp) — public
  archive of XP-era assets used as the main source for the copied files.
- [bartekl1/windows-ui-assets](https://github.com/bartekl1/windows-ui-assets)
  — public extraction notes for XP shell icons and wallpapers; its own README
  states that Microsoft retains ownership and that only repository
  text/structure is MIT.
- [dremin/RetroBar](https://github.com/dremin/RetroBar) — reference project for
  XP Start-button sprite research (Apache-2.0 code; Microsoft artwork remains
  distinct).
- [holylance98/WinXpIcons](https://github.com/holylance98/WinXpIcons) —
  reference redraws for application icons.
- [Microsoft Windows XP Visual Guidelines (Retrospace mirror)](https://www.retrospace.net/download/WebApplications/WindowsXPDesignGuidelines/)
  — original Start menu/taskbar screenshots used only as colour/layout
  references; no screenshots from this guide are shipped in the repository.
- [GUIdebook: Windows XP Professional screenshots](https://guidebookgallery.org/screenshots/winxppro)
  — layout and proportion references only.
- [XP.css](https://github.com/botoxparty/XP.css) — reference for approximate
  Luna measurements; no XP.css source is bundled.

## Careful-use note

Public archival availability is not a Microsoft redistribution license. The
original Windows artwork, wallpaper, icons and trademarks remain Microsoft
property. If you fork or redistribute this project, replace these assets with
your own artwork unless you have the rights to use them.
