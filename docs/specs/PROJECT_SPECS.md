Here are written the complete specs of a future music library manager & music player application.

The original specs are written on Windows 10 machine, adjustment them for cross-platform support when required.


# 1. Overview: basics
1.1) Project codename: "MusicWaffle".
1.2) Project designation: digital media player and music library manager.
1.3) Project type: desktop application with GUI.


# 2. Overview: project development
2.1) primary programming language - C#.
2.2) license: fully open-source (FOSS), GPL-3, affects any and all sub/child-projects.
2.3) no "portable" application would be available, "system-wide-install-to-use" option only.
2.4) version numbering - semantic type. Explanation/example: X.Y.Z: 
2.4.1) X - major release (UI overhauls and redisign, addition or removal of OS support, major changes to internal database, major functionality additions);
2.4.2) Y - minor release (new features, tools, minor UI tweaks);
2.4.3) Z - patches, hotfixes and UI text corrections.
2.5) target platforms: Windows (10, 11), Linux (prioritizing Ubuntu and Ubuntu-based distributions, version 24.x and higher).
2.6) version control: git.
2.7) branching: similar to paragraph 2.4.
2.8) integrated database: SQLite.
2.9) audio engines: DirectSound, WASAPI, ASIO [I suspect adjustments would be needed for Linux distributions].
2.10) dev cycle: break down project into smaller pieces (modules), work only on 1 or 2 modules at the same time.


# 3. Overview: core features

# 3.1. Media Library Management
3.1.1) Audio File Support: MP3, WMA, WAV, FLAC, AAC, M4A, OGG, OPUS, AIFF, AU, MP4, WMA, M4B, M4R, M4V, MOV, MP3PRO, DTS, AC3, DTS-HD, TrueHD, ALAC, APE, TAK, WavPack, DSD, and more.
3.1.2) Database Management: Organize music collection with metadata tagging.
3.1.3) Smart Playlists: Create dynamic playlists based on criteria.
3.1.4) Album Art Support: Download and display album artwork on demand.

# 3.2. Audio Playback
3.2.1) Playback Controls: Play, pause, stop, next, previous, shuffle, repeat.
3.2.2) Equalizer: 10-band graphic equalizer with preset settings.
3.2.3) Audio Enhancements: Crossfader, gapless playback, audio normalization.
3.2.4) Volume Control: Adjustable volume with mute function.
3.2.5) Playback Speed: Variable playback speed control (0.01x - 4x).

# 3.3. Audio Processing
3.3.1) Audio Effects: Bass boost, treble boost, stereo widening, room correction.
3.3.2) Audio Conversion: Convert between audio formats.
3.3.3) Audio Normalization: Automatic audio level adjustment (default="on").
3.3.4) Gapless Playback: Seamless track transitions.

# 3.4. User Interface
3.4.1) Skin Support: Customizable interface themes and skins, with 2 presets: "day mode" and "night mode".
3.4.2) Multiple Views: Grid, list, and detailed views.
3.4.3) Mini Player: Compact playback window (default="off").
3.4.4) Lyrics Display: Show lyrics / show lyrics with synchronization when available.
3.4.5) Visualizations: Basic/Simplistic audio visualization effects.


# 4. Overview: advanced features

# 4.1. Network Integration
4.1.1) Internet Radio: Stream internet radio stations (toggleable feature, default="on").
4.1.2) Podcast Support: Download and manage podcast feeds (toggleable feature, default="off").
4.2.3) Cloud Integration: Sync with cloud storage services (toggleable feature, default="off").
4.2.4) Web Streaming: Stream audio from web sources (toggleable feature, default="off").

# 4.2. Audio Quality
4.2.1) High-Resolution Audio: Support for high-quality audio files.
4.2.2) DSD Support: Native support for Direct Stream Digital.
4.2.3) Bitrate Control: Adjust audio quality settings.
4.2.4) Sample Rate Conversion: Convert between different sample rates.

# 4.3. Metadata Management
4.3.1) Tag Editing: Edit ID3 tags, Vorbis comments, lyrics and other metadata.
4.3.2) Batch Processing: Apply changes to multiple files simultaneously (e.g. for selected album or manually selected number of audio tracks).
4.3.3) Metadata Templates: Predefined metadata structures.
4.3.4) Auto-Tagging: Automatic metadata retrieval from online databases on demand.

# 4.4. Advanced customization
4.4.1) Full app localization (drop-down menu), initial language (fallback) = "english", default language = <<user's OS locale (language)>>; users can contribute (suggest) translations to the project on github/gitlab; easy-to-add translation contributions.
4.4.2) Full user plugin support, easy-to-use plugin API.
4.4.3) Integrated theme (skin) generator with ability to share the theme file.


# 5. Overview: technical specifications

# 5.1. File formats
5.1.1) Audio: MP3, WMA, WAV, FLAC, AAC, M4A, OGG, OPUS, AIFF, AU, MP4, M4B, M4R, M4V, MOV, MP3PRO, DTS, AC3, DTS-HD, TrueHD, ALAC, APE, TAK, WavPack, DSD.
5.1.2) Playlist: M3U, M3U8, PLS, WPL, ASX, XSPF.
5.1.3) Cover Art: JPG, PNG, BMP, GIF (static image), TIF, WebP.

# 5.2. Audio Engine Features
5.2.1) Sample Rates: 8000 Hz to 192000 Hz.
5.2.2) Bit Depths: 8, 16, 24, 32 bit.
5.2.3) Channels: Mono, Stereo, 5.1, 7.1 surround.
5.2.4) Output APIs: DirectSound, WASAPI, ASIO, WASAPI Exclusive Mode [might need adjustments for native Linux suport].


# 6. Installation procedure (from the end-user perspective)
6.1) download the "exe" file from official github repository.
6.2) run exe file and follow the steps, adjust settings if needed (such as "installation path").
6.3) after the installer is finished: optionally, toggle "Run MusicWaffle" checkbox to run the application after the install is closed; default="off" (do not run, just close the installer).

[I suspect the installation process would require a 3rd party tool, such as 'Qt installer framework' (its cross-platform)]


# 7. User interface components

# 7.1. General description
7.1.1) single window application, maximized by default; application remembers the last state (maximized or restored).
7.1.2) basic window controls: right top corner: "minimize, maximize, close"; left top corner: "menu" icon (button).
7.1.3) skin: follows the current OS theme, either "dark" or "light", default/fallback to "night theme" ("dark").
7.1.4) minimal main window size: 800px by 600px [for both Windows and Linux].
7.2.1) layout type (default): fixed grid, UI elements cannot be dragged/moved, but width and height of [most] elements can be adjusted by hand.

# 7.2. Layout
7.2.1) Left side, full window height panel, 20% of total window width by default: Library Panel: Music collection browser, adjustable width (Title: "Library - MusicWaffle").
7.2.2) Bottom side, fixed size panel, 100% of window width, 2.5% of total window height (overrules other panels heights): Now Playing Panel: Current track information.
7.2.3) Part of the "Now Playing Panel" (p.7.2.2), right side of main panel: Equalizer Panel: Audio adjustment controls (horizontal volume slider, equalizer button (opens equlizer child window), repeat: on/off, shuffle mode: off/on).
7.2.4) Part of the "Now Playing Panel" (p.7.2.2), left side of main panel: Playback Controls: Play/pause, next, previous buttons.
7.2.5) Right side, top, panel that takes 30% of total window height, 20% of total window width by default: Playlist Panel: Current playback queue (Title: "Upcoming Tracks").
7.2.6) Right side, bottom panel, below p.7.2.5, 20% of total window width, 60% of total height: Dual-Tab Info panel (only displays one tab at the time, remebers which tab selection state across restarts): "Track Information", "Lyrics".
7.2.7) Central panel (takes about 60% of full window width, takes full window height minus the "Now Playing Panel" (p.7.2.2)): table of items in currently selected node, e.g. all items inside "F:\Audio\Carpenter Brut - Trilogy\", in a table format, with headers (shown, modifyable): filename - title - artist - album - time - lyrics (yes/yes (synced)/no/<empty>) - play count - date added - date modified.

# 7.3. Details: Library panel (p.7.2.1)
7.3.1) tree-like navigation with groups with multi-level Support: up to 4 levels of nesting.
7.3.2) group one (main group), named "Music", contains elements: "Music", "Podcasts", "Audiobooks", "Radio", "History".
7.3.3) group two, named "Playlists", contains elements: "Playlist Explorer", "Recently Played", "Top 25 Most Played".
7.3.4) group three, named "Services", contains elements: "SoundCloud Search", "Upcoming Releases".
7.3.5) group four, named "Computer", has hierarchical organization: expandable/collapsible tree view, unlimited level of nesting, root node is "/home" directory (Linux OS) or "My Computer" (Windows OS) directory.
7.3.5.1) keyboard navigation: arrow keys for tree navigation.
7.3.5.2) context menu: right-click menu options for each node, options: "Play Now", "Play Shuffled", "Queue Next", "Queue Last", "Include In Playlist...", "Cut", "Copy", "Delete", "Rename".
7.3.5.3) visual indicators: ">" (expand) and "V" (collapse) icons (buttons) of left side of each node.
7.3.5.4) view indicators only for drives and folders, files are not shown; if node has no sub-nodes (end-point with files in it) - "expand" indicator is not shown.
7.3.5.5) if the folder (node) contains subfolders with audio files (i.e. subnodes) - there is an additional option inside right-click menu: "Browse From Here", which sets root directory to that folder for the app.
7.3.5.5) initial view (root node) is "My Computer" or "Home" (the "/home/" directory); if the user selects different "root node" - a new option is added to the right-click menu "Reset Computer View".
7.3.5.6) if different root node is selected - the setting is carried between program launages, until the user resets the view.

# 7.4. Details: Now Playing panel (p.7.2.2)
7.4.1) panel name (title) is not shown.
7.4.2) internal grid layout, 3 parts: top left, top right, bottom.
7.4.2.1) top-left: <artist> - <track name> <newline> <album>.
7.4.2.2) top-right: <current time MM:ss> / <total track length MM:ss>.
7.4.2.3) bottom: horizontral slider, in full 60% width of the panel, used to display and manually adjust <current time> (current playback time).

# 7.5. Details: Equalizer panel (p.7.2.3)
7.5.1) panel name (title) is not shown, the panel is seamlessly integrated into "Now Playing" panel.
7.5.2) same-size, same-style buttons, same horizonal and vertical level, centered inside the container, internal layout (left to right): "mute/unmute" icon (button) (changes icon and function on click), volume slider (horizontal) (0% to 100%, default - 100%, remembers last state between app launches), "equalizer" icon (button) (opens separate equalizer window), "repeat on/repeat off" icon (button) (changes icon and function on click), "shuffle on/shuffle off" icon (button) (changes icon and function on click).

# 7.6. Details: Playback panel (p.7.2.4)
7.6.1) panel name (title) is not shown, the panel is seamlessly integrated into "Now Playing" panel.
7.6.2) same-size, same-style buttons, same horizonal and vertical level, same padding/margin, centered inside the container, internal layout (left to right): "previous track" icon (button); middle - "Play/Pause" icon (button) (clicking changes the button icon and it's function); "next track" icon (button).
7.6.3) additional playback controls from keyboard: pressing SPACEBAR while the app is highlighted (selected/focused) pauses/resumes the playback.

# 7.7. Details: Playlist panel (p.7.2.5)
7.7.1) Displays current playing queue (upcoming tracks), including currently playing track.

# 7.8. Details: Dual-Tab Info panel (p.7.2.6)

# 7.8.1. Information tab:
7.8.1.1) displays information: track name, artist, album, year of release, file format, technical specs (e.g. "44.1 kHz, 956k, Stereo, <<track length in MM:ss>>");
7.8.1.2) such information is pulled from the file metadata/meta tags, if certain property is not available - it is not shown.

# 7.8.2. Lyrics tab:
7.8.2.1) displays song lyrics in a text field with word-wrap="on" (constant/non-modifyable).
7.8.2.2) lyrics are read directly from the file (embedded lyrics), lyrics field displays "No lyrics found" if not found. 
7.8.2.3) by default, text field is read-only: user cannot write, select text or copy from the lyrics field.
7.8.2.4) lyrics field "writing mode" can be enabled by either: double-clicking the field - or by clicking "Edit Displayed Lyrics" option in right-click submenu over the lyrics field.
7.8.2.4.1) when inside "writing mode": user can write, select text, copy, paste into the lyrics field.
7.8.2.4.2) in order to exit "writing mode" user must press key combination "CTRL S" - to save - or "ESC" key to exit
7.8.2.4.3) alternatively, the user can exit "writing mode" by clicking "Cancel Edit" option (cancels changes) or "Save Lyrics into Music File" option inside right-click submenu over the lyrics field.
7.8.2.4.4) in case of user is "out of control": display popup window, title: "Confirmation", text: "CONFIRMATION: Save lyrics?", options: "Yes/No", clicking popup window "close" button falls back to "No" option; when popup window is active rest of the GUI is shielded (active, but blocked) from all user clicks.

# 7.9. Details: Central panel (p7.2.7)
7.9.1) only supported audio files are shown in the table, anything not related is hidden.
7.9.2) when user double-clicks the audio file - the app begins a playback of that file.
7.9.2.1) if the file is not the last element on the table and there are other tracks "below" (based on current ordering) that file - the app places all of these items in the current queue, changing playlist to "current node"; item order is the same as in the table view.
7.9.2.1) otherwise (the file is last element of that node) - the current playlist still changes to "current node" with queue that only has currently playing item.

