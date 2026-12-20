| # | Step | Result | Note / screenshot |
|---|---|---|---|
| 1 | Launch Search.exe with an empty data folder | pass | Search |
| 2 | Empty tab shows the centred address field with the Ripple orb (thinking: creases chasing over a ball of dots) above it and a microphone in the field | pass | mic True, still False, dots drawn 329, pixels that moved 751 · 01-new-tab.png |
| 3 | Type "you": popular sites suggested, youtube.com completed inline | pass | 6 rows · 02-suggestions-known-sites.png |
| 4 | Type "weather paris": search row plus Google's own suggestions | pass | 03-suggestions-engine.png |
| 5 | Press Enter: Google search loads and the app stays open (reported crash) | pass | 04-google-search.png |
| 6 | Ctrl+T, type example.com, Enter: opens in a second tab | pass | 05-second-tab.png |
| 7 | The field has a Search / Ask switch; a question in Ask mode is sent to the AI site chosen in Settings (Claude), in a tab | pass | switch True, sent True · 06-ask-mode.png · 07-ask-typed.png |
| 8 | The Search / Ask pill is whole: no taller than the field's row, so nothing is cut off | pass | mode pill 28 tall in a field row of 28 · 06-ask-mode.png |
| 9 | Hover the first tab: soft grey row and a close button, no tooltip box | pass | 08-hover-tab.png |
| 10 | Right-click the tab: Search-styled menu with Pin, Rename, Duplicate… | pass | 09-tab-menu.png |
| 11 | Choose Pin: the tab becomes a square at the top of the column | pass | 10-pinned.png |
| 12 | Ctrl+L on a page: address editable in its row, suggestions over the page | pass | 11-edit-address.png |
| 13 | Ctrl+F, type domain: matches are highlighted on the page and counted | pass | popup says: 1 of 2, box had the keys on the first Ctrl+F: True · 12-find.png |
| 14 | Ctrl+Shift+B: a card to name the bookmark opens, and the page is saved | pass | card says: Bookmark added · 13-bookmark-card.png |
| 15 | Ctrl+Alt+B: the bookmarks bar appears above the page with the bookmark in it | pass | 14-bookmarks-bar.png |
| 16 | Ctrl+= twice: the page is zoomed in | pass | 15-zoomed.png |
| 17 | Ctrl+Y: History opens as a page in a tab | pass | 16-history-page.png |
| 18 | Ctrl+Shift+J: Downloads opens as a page in a tab | pass | 17-downloads-page.png |
| 19 | Ctrl+, : Settings opens as a page in a tab | pass | 18-settings-page.png |
| 20 | Settings › General › Ask with AI off hides the empty tab's Search / Ask switch; on brings it back | pass | switch found True, hidden traced True, gone True, back on True, returned True · 19-settings-ask-off.png · 20-ask-switch-hidden.png · 21-ask-switch-back.png |
| 21 | Settings › Appearance › New tab background: a GIF chosen in the file dialog plays behind the empty tab's orb and field | pass | dialog True, chosen True, named in Settings True, 12 frames True ([00:45:09.325] backdrop shown: 12 frame(s), 480x300), visible True, picture pixels 2400, pixels that moved 2232 · 22-settings-new-tab-background.png · 23-new-tab-background-gif.png |
| 22 | Remove takes the background away: the empty tab is plain again and the copy in the data folder is deleted | pass | remove found True, bgRemoved True, bgGone True, file deleted True · 24-new-tab-background-bgRemoved.png |
| 23 | Theme panel on the new tab: Dark then Dusk tints the window purple-dark, wiped in behind a ribbon of dust | pass | panel True, dark True, dusk True, wipe ran True, ground 41,38,51 purple True · 25-theme-panel.png · 26-theme-wipe-dust.png · 27-theme-dusk.png |
| 24 | The panel's colour picker: a press in its green sets the accent (with its hex) and the window leans green | pass | picker opened True, found theme picker at 715,548,260,104, accent traced True, ground 45,54,46 · 28-theme-any-colour.png |
| 25 | Reset in the theme panel: back to Auto and the plain Ask theme | pass | reset True, traced True · 29-theme-reset.png |
| 26 | Type http://example.com: it loads over https:// | pass | 30-https-upgrade.png |
| 27 | Type http://httpforever.com (no https there): it still loads, as written | pass | tab url: http://httpforever.com/ · 31-https-fallback.png |
| 28 | Open a link to a zip: it downloads to the Downloads folder and the downloads card floats up | pass | 1 file(s) in C:\Users\runneradmin\Downloads · 32-download-float.png |
| 29 | Ctrl+N: a second window opens | pass | 2 windows · 33-new-window.png |
| 30 | Close the second window: the first stays | pass | 34-back-to-first.png |
| 31 | Start Search again with a link: the running one opens it, no second copy stays | pass | 35-one-copy.png |
| 32 | Alt+F4: the window closes and the session is saved | pass | {"tabs":[{"url":"https://www.google.com/search?q=weather%20paris\u0026sei=1yQna9izG_uo5NoPrcXasA0","title":"weather paris - Google Search","pinId":"d8278928-503 |
| 33 | Open Search again: pinned page and tabs come back, pin keeps its icon | pass | pin saved: True, icons cached: True · 36-restored.png |
| 34 | Spaces on: the foot shows the space icons, Personal selected | pass | 37-spaces-strip.png |
| 35 | The foot has the Library at the left, Settings at the right, and the space you are in centred between them | pass | library ends 46, Personal centred at 127 (middle 126), settings starts 206 · 38-foot-centred.png |
| 36 | Ctrl+Alt+2: the foot's spaces slide so Work is in the middle | pass | library ends 46, Work centred at 127 (middle 126), settings starts 206 · 39-foot-work-centred.png |
| 37 | Ctrl+Alt+2: the Work space opens with its own empty row; a page opened there loads | pass | 40-space-work.png |
| 38 | Ctrl+Alt+1: back to Personal with its own tabs (the search, the pin) while Work's file holds only its own page | pass | 41-space-personal.png |
| 39 | Settings open in Personal, then Ctrl+Alt+2: Work shows only its own page, Settings does not stay on top | pass | [00:47:04.235] stage shows 1 page(s) in Work, live https://example.org/ (Chromium) · 42-space-settings-open.png · 43-space-settings-left.png |
| 40 | Ctrl+Alt+1: back in Personal, its Settings page is there again and alone | pass | [00:47:07.673] stage shows 1 page(s) in Personal, live search://settings/appearance (Chromium) · 44-space-settings-back.png |
| 41 | Split View of two pages in Personal, then click Work in the foot: Work shows only its own page, neither split page stays on top | pass | in Personal: [00:47:20.856] stage check: 2 visible (native 2) in Personal, live https://example.com/: https://example.net/ + https://example.com/ · in Work: [00:47:26.835] stage check: 1 visible (native 1) in Work, live https://example.org/: https://example.org/ · 45-space-split-open.png · 46-space-split-left.png |
| 42 | Ctrl+Alt+1: back in Personal, the split's two pages are there again, side by side | pass | [00:47:29.419] stage check: 2 visible (native 2) in Personal, live https://example.com/: https://example.net/ + https://example.com/ · 47-space-split-back.png |
| 43 | A split in each space: Ctrl+Alt+1 from Work's split shows Personal's two pages only | pass | in Work: [00:47:38.765] stage check: 2 visible (native 2) in Work, live https://example.com/#work: https://example.org/ + https://example.com/#work · in Personal: [00:47:44.612] stage check: 2 visible (native 2) in Personal, live https://example.com/: https://example.net/ + https://example.com/ · 48-space-split-to-split.png |
| 44 | History page open in Personal, then Ctrl+Alt+2: Work shows only its own page, History does not stay on top | pass | [00:48:02.101] stage check: 1 visible (native 1) in Work, live https://example.org/: https://example.org/ · 49-space-history-open.png · 50-space-history-left.png |
| 45 | Downloads page open in Personal, then Ctrl+Alt+2: Work shows only its own page, Downloads does not stay on top | pass | [00:48:12.904] stage check: 1 visible (native 1) in Work, live https://example.org/: https://example.org/ · 51-space-downloads-open.png · 52-space-downloads-left.png |
| 46 | Click Personal's pin, then Ctrl+Alt+2: Work shows only its own page, the pinned page does not stay on top | pass | on the pin: [00:48:19.759] stage check: 1 visible (native 1) in Personal, live https://www.google.com/search?q=weather%20paris&sei=1yQna9izG_uo5NoPrcXasA0: https://www.google.com/search?q=weather%20paris&sei=1yQna9izG_uo5NoPrcXasA0 · in Work: [00:48:22.803] stage check: 1 visible (native 1) in Work, live https://example.org/: https://example.org/ · 53-space-pin-open.png · 54-space-pin-left.png |
| 47 | Pin Work's page and switch to Personal: only Personal's page shows | pass | [00:48:28.680] stage check: 1 visible (native 1) in Personal, live https://www.google.com/search?q=weather%20paris&sei=1yQna9izG_uo5NoPrcXasA0: https://www.google.com/search?q=weather%20paris&sei=1yQna9izG_uo5NoPrcXasA0 · 55-space-workpin-left.png |
| 48 | A long page, scrolled: a slim bar (at most 6 px) shows over the page at its right edge, with no arrows | pass | bar columns from the edge [5,4,3,2] · 56-scrollbar-page.png |
| 49 | Leave the page alone for two seconds: the bar fades away | pass | columns still differing after idle [] · 57-scrollbar-page-idle.png |
| 50 | Point at the page's edge: the bar comes back wider and a step in from the edge, easy to grab | pass | hover columns [11,10,9,8,7,6,5,4] vs scrolled [5,4,3,2] · 58-scrollbar-page-hover.png |
| 51 | A page shows the address over its top: a frosted strip, the site in a centred pill, back, forward and reload at the left | pass | bar shown: True, pill 380 px wide, site in pill: True · 59-topbar-full.png |
| 52 | Scrolling down minimises it and keeps it: the pill shrinks and narrows inside a thinner frosted strip | pass | state minimised, pill 380 then 150 px · 60-topbar-minimised.png |
| 53 | Scrolling up a little brings it back full size | pass | state full, pill back to 380 px · 61-topbar-scrolled-up.png |
| 54 | Minimised, the pointer at the top of the page brings the bar back | pass | minimised first: True, then full with the pointer at y 23 · 62-topbar-hover.png |
| 55 | Clicking the pill edits the address right there; Enter goes | pass | editing: True, pill shows the new page: True · 63-topbar-edited.png |
| 56 | Many tabs in the column, scrolled: its bar shows over the list (no gutter, at most 14 px to grab), then fades after a second | pass | bar width 14, shown True, hidden True · 64-scrollbar-side.png · 65-scrollbar-side-idle.png |
| 57 | Point at the column's bar: it shows again, wider and a step in from the edge | pass | 66-scrollbar-side-hover.png |
| 58 | Scroll the column's list up until the tab you are on is out of sight: a pill with its icon and a down arrow springs out at the foot of the list, centred | pass | shown down: True, pill {X=102,Y=610,Width=47,Height=28}, list {X=10,Y=106,Width=232,Height=540} · 67-jump-pill.png |
| 59 | Rest the pointer on the pill: "Scroll to tab" opens beside the icon | pass | width 47 → 120 · 68-jump-pill-open.png |
| 60 | Press the pill: the list scrolls back to the tab you are on and the pill goes away | pass | hidden again: True · 69-jump-pill-back.png |
| 61 | A new tab while the list is scrolled away: the list follows it to the end, and no pill is left behind | pass | pill back after scrolling away: True, last pill line: [00:50:11.605] jump pill hidden · 70-jump-pill-new-tab.png |
| 62 | New Space popup: name it Travel, Enter: the space is made and opened | pass | 71-space-popup.png · 72-space-new.png |
| 63 | The new space's empty tab is not covered by a page from the space you came from | pass | [00:50:56.178] stage shows 0 page(s) in Travel, live blank (Chromium) |
| 64 | Layout Top, pins as rows: tabs run along the top strip with the space icons, the column is gone | pass | 73-layout-top.png |
| 65 | An update that is ready shows as a disc in the strip, just before Settings | pass | update 832..858, settings at 860 · 74-strip-update-ready.png |
| 66 | The top strip has Windows' own window buttons at the top right: minimise, maximise, close, left to right | pass | min 920, max 954, close 988..1020 of a window ending at 1031 · 75-strip-caption-buttons.png |
| 67 | The top strip has Settings and the Library, and no Home or Downloads | pass | TopSettings True, TopLibraryDoor True |
| 68 | With more tabs open along the top the tabs get narrower than their full width, and not narrower than a tab can read | pass | 1 resizes, last: 72px for 10 tabs (172 when there is room) · 76-strip-tabs-narrower.png |
| 69 | With tabs past the strip's width, the plus stays at the strip's right edge, no scrolling to reach it | pass | plus at 798..828, window right 1031 · 77-strip-many-tabs.png |
| 70 | Top strip: click a tab, Shift+click the one two further: the three tabs are selected | pass | 7 tabs found, trace: [00:51:43.125] picked 3 · 78-strip-tabs-picked.png |
| 71 | Pressing the pinned plus opens one more tab | pass | 79-strip-plus-pressed.png |
| 72 | The strip's Settings button opens Settings, where Spaces & Profiles has a section of its own | pass | 80-settings-spaces-section.png |
| 73 | Right-click a space: its menu offers the Studio profile (there is no profile button in the strip) | pass | 81-profile-menu.png |
| 74 | Open the Studio profile: it opens in a window of its own with its own spaces | pass | 2 windows · 82-profile-window.png |
| 75 | A tab left alone for years, with Close tabs left alone set to a day: it is closed into the archive, the other stays | pass | archive.json holds: example.net · 83-archived-on-start.png |
| 76 | search://archive: the Archived Tabs page lists it, with Open and Remove | pass | 84-archive-page.png |
| 77 | Ctrl+Alt+N on a lone page: an empty page opens beside it, the address field ready; example.com loads in it | pass | splits: [2] · 85-split-two.png |
| 78 | Ctrl+Alt+Left: the left page takes the focus ring | pass | 86-split-focus-left.png |
| 79 | Drag the line between the pages: the left one gets narrower, the right one wider | pass | before 0.50/0.50, after 0.24/0.76 · 87-split-resized.png |
| 80 | Alt+click two more tabs: they join the split; four pages share the room | pass | splits: [4] · 88-split-four.png |
| 81 | Ctrl+Alt+N inside a split: the pages come apart and stay as tabs | pass | 89-split-separated.png |
| 82 | Shift+click a link: its page opens over this one in a panel, the page behind dimmed | pass | link found: True, panel with Open as tab: True, browser started:  · 90-peek.png |
| 83 | Esc: the peek goes away | pass | 91-peek-closed.png |
| 84 | Alt+click a link (Settings › Alt+click opens in Split View): the link loads beside the page | pass | splits: [2] · 92-split-link.png |
| 85 | A link from another app, with Little windows on: it opens in a little window, not a tab | pass | little window: True, pill: example.com · 93-little-window.png |
| 86 | Ctrl+Alt+L: a little window opens on its own with the address field waiting; its bar has back, the address pill, Open in and close | pass | little window: True, field has the keys: True, bar parts: 4/4, heard from anywhere: True · 94-little-key.png |
| 87 | Type example.com/?little-one, Enter: the page loads in the little window, the pill shows its site | pass | pill: example.com, in History: True · 95-little-typed.png |
| 88 | Go to another page, then the back button: the first page again | pass | pill: example.com · 96-little-back.png |
| 89 | Open in: the little window closes and its page joins the row still running (nothing loaded again) | pass | [00:53:55.756] little: moved into Personal running, 0 loads since · little windows left: 0, tab saved: True · 97-little-moved-in.png |
| 90 | Alt+Shift+click a link: it opens in a little window, the page behind stays | pass | link found: True, little window: True, pill: iana.org · 98-little-link-click.png |
| 91 | Snap layouts: asked what is under the pointer over the maximise button, the window says HTMAXBUTTON (9) | pass | over the button: 9, elsewhere: 1 |
| 92 | Quit with two windows (Ctrl+Shift+Q), open Search again: both windows come back, each with its own tabs | pass | windows.json lists one: True, windows open: 2, window session files: 1 · 99-windows-restored.png |
| 93 | Drag a tab from the column onto the middle of another: the two are shown side by side in Split View | pass | splits before 0, after [2] trace: page drop ready / drag hits 135 Border:T@107 Border:T@107 Border:T@107 / drag hits 133 Border:T@107 Border:T@107 Border:T@107 / drag hits 131 Border:T@107 Border:T@107 Border:T@107 / drag hits 129 TextBlock:T@113 Border:T@107 Border:T@107 Border:T@107 / drag hits 127 TextBlock:T@113 Border:T@107 Border:T@107 Border:T@107 / drag hits 127 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 126 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 125 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 124 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 123 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 122 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 121 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 120 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / split by drop Example Domain beside Example Domain / drag ended Move · 100-split-drag-over.png · 101-split-by-drag.png |
| 94 | Drag a tab from the column onto the right of the page: a zone shows the half it will take, and it opens there in Split View | pass | splits [2] trace: [00:54:59.777] page drop ready / [00:55:01.857] page drop over 0 / [00:55:04.070] page drop over 1 / [00:55:07.018] split by page drop Example Domain at 1 of 2 · 102-split-page-drop-over.png · 103-split-page-drop.png |
| 95 | Right-click a tab › Split with New Tab: the tab on the left, the new-tab field in an empty pane on the right | pass | splits [2], tabs 3 → 4 · 104-split-new-tab.png |
| 96 | Type "example" in that field, pick the open tab offered: it comes into the pane, the empty tab is gone | pass | splits [2], tabs 3 → 3, trace: [00:55:17.488] brought Example Domain into the split · 105-split-new-tab-offers.png · 106-split-new-tab-brought.png |
| 97 | Split with New Tab, then Escape with nothing typed: the empty pane goes, the tab is on its own again | pass | splits [], tabs 3 · 107-split-new-tab-escape.png |
| 98 | Click the first tab, Shift+click the third: all three are selected | pass | trace: [00:55:33.183] picked 3 · 108-tabs-picked-range.png |
| 99 | Ctrl+click the second: it is taken out, two stay selected | pass | trace: [00:55:34.625] picked 2 · 109-tabs-picked-ctrl.png |
| 100 | Right-click a selected tab: the menu is for both ("2 Tabs Selected"); Open 2 Tabs in Split View shows them side by side | pass | menu entry found: True, splits [2] · 110-tabs-picked-menu.png · 111-tabs-picked-split.png |
| 101 | Ctrl+click two tabs, drag one of them onto the left of the page: both are carried and open on the left of a split of three | pass | picks: [00:55:47.228] picked 2, splits [3], trace: [00:54:46.615] drag start Example Domain / [00:54:59.758] drag start Example Domain / [00:55:48.803] drag start Example Domain with 1 more / [00:55:07.018] split by page drop Example Domain at 1 of 2 / [00:55:48.819] page drop ready / [00:55:51.696] page drop over 0 / [00:55:55.273] split by page drop Example Domain at 0 of 3 · 112-tabs-picked-drag-over.png · 113-tabs-picked-drag-split.png |
| 102 | Tab menu › Add to Group › New Group, type Research: a heading appears above the tab, the group is saved | pass | groups: [{"id":"c6bcf9ed-648a-44a7-afbc-319ea6c72211","name":"Research","collapsed":false}] · 114-group-new.png |
| 103 | Add the third tab to Research from its menu: two tabs sit under the heading | pass | members: 2 · 115-group-two.png |
| 104 | Click the heading: the group folds to its name and a count | pass | collapsed saved: True, tab rows left: 3 · 116-group-folded.png |
| 105 | Drag a loose tab onto the Research heading: it joins the group | pass | members: 3 · from {X=110,Y=72} to {X=123,Y=69} trace: drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drop on heading / drag ended Move · 117-group-dragging.png · 118-group-drop.png |
| 106 | Pin a tab, its menu › Move to Folder › New Folder, type Work: a folder heading holds the pin | pass | folders: [{"id":"ecd064d3-89bd-4dc1-9f44-327f9c80d828","name":"Work","collapsed":false}] · 119-folder-new.png |
| 107 | Right-click the folder › New Folder Inside, type Deep: a folder inside a folder, set further in | pass | folders: [{"id":"ecd064d3-89bd-4dc1-9f44-327f9c80d828","name":"Work","collapsed":false},{"id":"f12e3bf6-49b7-4f6a-bb8b-e0184c1c0427","name":"Deep","parent":"ecd064d3-89bd-4dc1-9f44-327f9c80d828","collapsed":false}] · 120-folder-nested.png |
| 108 | Quit and open again: the group, the folder and the folder inside it are still there | pass | headings found: Research True, Work True, Deep True · 121-groups-restored.png |
| 109 | Ctrl+Shift+S: the column folds away (a still shot straight after, then settled) | pass | column gone: True · 122-column-folding.png · 123-column-folded.png |
| 110 | Ctrl+Shift+S again: the column comes back | pass | 124-column-back.png |
| 111 | Ctrl+Alt+2: the rows of the next space slide in from the side (a still straight after, then settled) | pass | 125-space-swiping.png · 126-space-swiped.png |
| 112 | Ctrl+2: the page dips as the next tab comes up, its row takes the wash (a still straight after, then settled) | pass | 127-tab-switching.png · 128-tab-switched.png |
| 113 | A page asks for your location: a card over the page asks, Allow is kept for that site | pass | card shown: True, kept: {"sites":{"http://localhost:18963":{"Location":0}}} · 129-permission-card.png |
| 114 | Asked again: no card, the kept answer is used | pass | 130-permission-remembered.png |
| 115 | A page asks to show notifications, then sends one: the card names the site and the message | pass | asked: True, shown: True · 131-notification.png |
| 116 | Block trackers on: a page asking for a doubleclick.net address is never sent it | pass | trace: tracker blocked https://doubleclick.net/x |
| 117 | Tab menu › Site Information: the site, how it is connected and what it may use | pass | 132-site-information.png |
| 118 | Settings › Sites lists what the site was allowed | pass | 133-settings-sites.png |
| 119 | Forget takes the answer back | pass | permissions.json: {"sites":{}} |
| 120 | Ctrl+Alt+Shift+C on a page with utm_ and fbclid in its address, pasted into a new tab: only id=7 is left | pass | session: http://localhost:18963/?id=7 · 134-clean-link.png |
| 121 | Type youtube, Tab, cats, Enter: YouTube's own search for cats opens | pass | 135-site-search-chip.png · 136-site-search-result.png |
| 122 | A style kept for localhost (Settings › Sites) is on its pages: the background reads rgb(1, 2, 3) | pass | 137-site-style.png |
| 123 | Ctrl+Alt+Shift+R on an article: reading mode opens with its three paragraphs, the links around it left out | pass | paragraphs: 3 · 138-reading-mode.png |
| 124 | Ctrl+Shift+P on a page with a playing video: it floats in a picture-in-picture window | pass | [00:58:43.761] pip {"result":{"type":"string","value":"opened"}} · 139-picture-in-picture.png |
| 125 | A live folder (pin folder with a feed address): its latest posts fill it a few seconds after launch | pass | feed: http://localhost:18963/feed.xml · 140-live-folder.png |
| 126 | Click a post: its page opens in a new tab | pass | session has /post1: True · 141-live-folder-post.png |
| 127 | Heading menu › New Live Folder Inside…, a site's address (not the feed's): the feed it points to is found and a folder named after it is made | pass | address box: True, folder made: True · 142-live-folder-new.png |
| 128 | A sign-in sent and settled: a card offers to keep the password; Save puts it in the vault, protected, never in the file as written | pass | card: True, kept: True, file shows the password: False, trace: form form.focus sign-in localhost / form form.focus sign-in localhost / form form.submit  localhost / form form.submit  localhost · 143-password-save-card.png |
| 129 | Back on the sign-in: the caret in the box offers the kept account; Fill puts the name and password in through the field's own setter | pass | card: True, page title shows both filled: True · 144-password-fill-card.png |
| 130 | Settings › Passwords: the account is listed; Show (Windows Hello, or straight through where none is set up) reveals the password | pass | listed: True, shown: True · 145-settings-passwords.png |
| 131 | Settings › Passwords › Passkeys reports whether this PC can hold passkeys (the web engine's WebAuthn answers; the signing itself needs a person at Windows Hello) | pass | status: Windows Hello is not set up on this PC; a security key still works. Passkeys are offered in sign-in boxes |
| 132 | Forget removes it from the vault | pass | vault.json: {   "items": [],   "never": [] } |
| 133 | A sign-up's new-password box: a strong password is offered and fills both boxes | pass | card: True, both boxes hold the same 20 characters: True, trace: form form.focus sign-in localhost / password fill done / form form.focus sign-in localhost / form form.focus sign-in localhost / form form.focus sign-in localhost / form form.focus sign-in localhost / form form.focus sign-in localhost / form form.focus new localhost · 146-password-strong.png |
| 134 | A contact form's email box offers your card (Settings › Passwords › My card); Fill puts name, email and postal code in the empty boxes and leaves the one already typed alone | pass | card: True, boxes: True · 147-card-offer.png · 148-card-filled.png |
| 135 | Settings › Import lists Chrome; Import brings over its bookmarks (a folder keeps its name), history and saved passwords; the vault holds the password protected, not as written | pass | sources listed: True, imported: True, folder kept: True, file shows the password: False · 149-import-sources.png · 150-import-chrome.png |
| 136 | The same for Zen (a Firefox-family profile in the roaming folder): its bookmarks come over | pass | bookmark kept: True · 151-import-zen.png |
| 137 | Zen's sidebar comes too: its space is a space here, and the page pinned inside its folder is pinned in that space, in a folder of the same name | pass | space: True, pin in folder: True · 152-import-zen-spaces.png |
| 138 | Sync through a folder: at launch another PC's bookmark, space, pin and setting are here, and this PC's own file is written beside it | pass | bookmark/space/setting: True, pin in the space's session: True, own files written: True · 153-sync-applied.png |
| 139 | Settings › General says who it synced with | pass | status shown: True · 154-sync-settings.png |
| 140 | Settings › Keyboard & Mouse lists the commands with their keys | pass | New Tab listedKey: True · 155-shortcuts-page.png |
| 141 | Click a key: the box waits for the new one | pass | 156-shortcuts-waiting.png |
| 142 | Press Ctrl+Alt+K: New Tab is kept on that key, and the key is not taken as a command meanwhile | pass | shortcuts.json: {"file.newTab":"Ctrl\u002BAlt\u002BK"} · 157-shortcuts-changed.png |
| 143 | Ctrl+T no longer opens a tab; Ctrl+Alt+K does | pass | on Settings before: True, after Ctrl+T: True, after Ctrl+Alt+K: False · 158-shortcuts-works.png |
| 144 | Put every key back: the keys are as they came | pass | shortcuts.json: {} |
| 145 | Hover the tab: a copy-link button sits at the far right of the row | pass | copy button on row: True · 159-column-address.png |
| 146 | Clicking the tab you are on edits its address in the pill, no new tab; Copy link copied it | pass | tab titled Sign up: True, copied: True · 160-column-address-edit.png |
| 147 | The tab's right-click menu has Bookmark, Screenshot, Share and Style This Site; Bookmark saves the page | pass | items: True, bookmarked: True · 161-column-actions.png |
| 148 | Take Screenshot from the tab menu: the page is saved to Pictures › Screenshots and a card says so | pass | card: True, file: True · 162-column-screenshot.png |
| 149 | The screenshot went into the Trove by itself, sorted under Screenshots | pass | kept: True · trace: [01:01:12.092] trove saved screenshot "Sign up" under Screenshots |
| 150 | The tab's right-click menu has Save to Trove; it keeps the page | pass | item: True, kept: True · 163-trove-tab-menu.png |
| 151 | Right-click on the page: Save Page to Trove is the menu's first item and keeps it | pass | saved: True · [01:01:15.646] trove menu Save Page to Trove / [01:01:17.141] trove saved link "Sign up" under Localhost · 164-trove-page-menu.png |
| 152 | Hovering the Trove's door lights it up, plays its tiles, and the newest things rise over the bottom of the tabs (at most four) | pass | lit: True, stack: True, rows: 2 · 165-trove-hover.png |
| 153 | Moving away: the stack sinks back and the tabs come back whole | pass | hidden: True · 166-trove-hover-gone.png |
| 154 | Dragging the column's edge as narrow as it goes: the reload button stays whole with a little space before the next one | pass | column's right button moved from 232 to 224, gap after reload: 4px · 167-column-narrowest.png |
| 155 | The foot has Settings at the right, and Update beside it when one is ready | pass | update at 170, settings at 198 · 168-column-foot.png |
| 156 | Hovering the update button: a small window shows the version and what is different | pass | popup shown: True · 169-update-popup.png |
| 157 | Clicking it downloads the update with a bar filling up | pass | downloading text shown: True · 170-update-downloading.png |
| 158 | When the download is done it says it is ready; a second click would restart | pass | ready text shown: True · 171-update-ready.png |
| 159 | Settings at the foot opens Settings | pass | Settings page shown: True |
| 160 | The Trove door opens the Trove first: what was kept, as cards under topics (Screenshots among them) | pass | trove shown: True, screenshot card: True · 172-trove-open.png |
| 161 | The Trove door in the foot widens the column: a rail of seven sections down its left, Spaces with the space as a card | pass | rail buttons: 7, space card: True, invoked at {X=10,Y=729,Width=26,Height=26}; trace: [01:01:40.664] library trove · 173-library-spaces.png |
| 162 | History in the rail: the history list shows inside the column, no tab opened | pass | search box shown: True · 174-library-history.png |
| 163 | Downloads in the rail: the downloads list shows inside the column | pass | search box shown: True · 175-library-downloads.png |
| 164 | Bookmarks in the rail: the saved page is listed inside the column | pass | search box shown: True · 176-library-bookmarks.png |
| 165 | The back arrow closes the Library: the column narrows to what it was and the tabs are back | pass | closed: True, reload at 158 then 158 · 177-library-closed.png |
| 166 | Ctrl+Shift+L opens the Library at the section it was left on, and again closes it | pass | opened: True, closed: True |
| 167 | The hide button takes the column away; the pointer at the window's edge brings it back and it leaves again with the pointer | pass | hidden: True, shown from the edge: True, left again: True · 178-column-hidden.png · 179-column-edge.png |
| 168 | Pressing the button while the column is out from the edge keeps it open | pass | still there after the pointer left: True · 180-column-kept.png |
| 169 | An extension kept in Search's folder is loaded: its content script has marked the page's title | pass | tab shows [ext]: True · 181-extension-content-script.png |
| 170 | Ctrl+Shift+E opens the Library at Extensions: the extension is listed with its switch | pass | library at Extensions: True, listed: True · 182-extension-hub.png |
| 171 | Open: the extension's popup appears in a small window | pass | popup text shown: True · 183-extension-popup.png |
| 172 | An address to a .crx in the box, Add: the package is downloaded, unpacked and listed | pass | listed: True · 184-extension-added.png |
| 173 | A Chrome Web Store link in the box, Add: the real store's package is downloaded, unpacked and listed | pass | listed · 185-extension-store.png |
| 174 | The switch turns an extension off | pass | kept as off: True · 186-extension-off.png |
| 175 | Remove takes the extension and its folder away | pass | gone: True; folders left: seeded0001 · 187-extension-removed.png |
| 176 | Settings › Privacy › Proxy set to a server of its own: a page for a name that exists nowhere loads through it | pass | the proxy saw: GET http://proxy-probe.test/ HTTP/1.1 / GET http://proxy-probe.test/favicon.ico HTTP/1.1 · 188-proxy.png |
| 177 | Settings › Privacy › Proxy › User name and Password typed: the name is vaulted in prefs, the password protected in its own file and nowhere else | pass | settings has the fields: True, protected file: True · 189-proxy-credentials.png |
| 178 | A proxy that answers 407: Search signs in with the kept name and password, and the page loads | pass | the proxy saw: asked who / signed in · 190-proxy-signed-in.png |
| 179 | A site that asks for a certificate: a card lists yours, Continue sends it, and the site sees it | pass | card: True, server saw the certificate: True, page shows it: True · 191-client-certificate-card.png · 192-client-certificate-sent.png |
| 180 | Search not running, a link from another app: only a little window opens (no browser window), and the tray icon is there | pass | little windows: 1, other windows: 0, pill: example.com, tray: True · 193-tray-cold-link.png |
| 181 | Open in, with no window open: a window opens and takes the page still running | pass | [01:03:03.822] little: moved into Personal running, 0 loads since, window: Example Domain - Search · 194-tray-cold-moved-in.png |
| 182 | Close the last window: Search keeps running in the tray | pass | running: True, windows: 0, tab kept for next time: True · 195-tray-no-windows.png |
| 183 | Ctrl+Alt+L with no window open: a little window opens at once and loads what is typed | pass | little window: True, pill: example.org · 196-tray-key.png |
| 184 | A link from another app while Search is in the tray: a second little window, a step in from the first | pass | little windows: 2, second copy gone: True · 197-tray-link.png |
| 185 | A little window left alone past Settings' time closes itself; its page stays in History | pass | closed: True, little windows now: 1, in History: True · 198-tray-swept.png |
| 186 | search-cli ships beside Search.exe; with Settings › General › Let agents control Search off (the default), status answers and every other command is refused | pass | status: Search 1.0.19.213 is running: 1 window(s), 1 tab(s). Agent control is off (Settings › General › Let agents control Search) · snapshot: exit 1, ✗ Agent control is off. Turn on Settings › General › Let agents control Search, then run the command again (control_off) |
| 187 | Settings › General › Let agents control Search: the switch turns agent control on | pass | 199-cli-settings-switch.png |
| 188 | search-cli open <url>: the page opens in a tab of its own, the answer lists what can be clicked or typed in (with refs) and the page's text, and a pill over the page says "Claude Code is controlling Search · Stop" | pass | exit 0: ✓ opened ⏎ url: http://localhost:19363/ ⏎ title: Agent form ⏎ - textbox "Name" [ref=e1] ⏎ - combobox "Plan" [ref=e2]: Free ⏎ - checkbox "I agree" [ref=e3] ⏎ - button "Create account" [ref=e4] ⏎ - link "Go next" [ref=e5] ⏎ text: ⏎ Sign up ⏎  ⏎ Name  ⏎  ⏎ Plan  … · pill traced True, on screen True · 200-cli-open-with-pill.png |
| 189 | search-cli snapshot -i: one line per control, role, name, state and ref | pass | refs: name @e1, plan @e2, terms @e3, button @e4 · page: Agent form — http://localhost:19363/ ⏎ - textbox "Name" [ref=e1] ⏎ - combobox "Plan" [ref=e2]: Free ⏎ - checkbox "I agree" [ref=e3] ⏎ - button "Create account" [ref=e4] ⏎ - link "Go next" [ref=e5] |
| 190 | search-cli batch: fill, select, check and a real click in one call; the click's answer reports the new "Start tour" button with its ref, and the page shows what was entered | pass | page says: Welcome Ana Ruiz on pro (agreed) · batch: > fill @e1 "Ana Ruiz" ⏎ ✓ filled textbox "Name" [@e1] with "Ana Ruiz" ⏎ changes: ⏎ ~ textbox "Name" [focused, ref=e1]: Ana Ruiz (was: textbox "Name") ⏎  ⏎ > select @e2 Pro ⏎ ✓ selected "Pro" in @e2 ⏎ changes: ⏎ ~ textbox "Name" [ref=e1]: Ana Ruiz (was: textbox… · 201-cli-batch-filled.png |
| 191 | search-cli type adds to a field; press sends real keys (Control+a, then Backspace empties it) | pass | after type: "Ana Ruiz Jr", after Control+a Backspace: "" |
| 192 | search-cli screenshot <file>: a PNG of the page, saved where asked | pass | 23288 bytes · cli-screenshot-by-search-cli.png |
| 193 | search-cli --json tabs: one JSON object with success and the tabs (id, url, title, active) | pass | {"success":true,"data":[{"id":"t-01e9e2bc","index":1,"title":"Settings","url":"search://settings","active":false,"pinned":false,"asleep":false,"space":"Personal","window":"main"},{"id":"t-57031d85","index":2,"title":"Agent form","url":"http://localhost:19363/"… |
| 194 | A click that navigates reports the new address and page; a ref from the old page is refused as vocab_superseded; eval runs in the page | pass | click: ✓ clicked link "Go next" [@e5] ⏎ changes: ⏎ url: http://localhost:19363/ → http://localhost:19363/next ⏎ url: http://localhost:19363/next ⏎ title: Next page ⏎ - link "Back home" [ref=e7] ⏎ text: ⏎ Next ⏎  ⏎ You made it. ⏎  ⏎ Back home · stale: {"success":false,"error":"@e1 is from a page this tab has left (it navigated or reloaded). Run snapshot -i again","code":"vocab_superseded"} · eval: Next page |
| 195 | Search's own pages are off limits to agents | pass | ✗ Agents can't open Search's own pages (Settings, Passwords, History…) (policy_refused) |
| 196 | Stop on the pill turns agent control off at once: the next command is refused | pass | stop button True, setting off True, then: ✗ Agent control is off. Turn on Settings › General › Let agents control Search, then run the command again (control_off) · 202-cli-pill-stop.png · 203-cli-stopped.png |
| 197 | Bookmark All Tabs: asks for a folder name, Save puts the space's 5 tabs in a new folder | pass | asked: True, bookmarks with example.*: 5, trace: [01:04:04.365] bookmarked 5 tab(s) in Personal tabs, 20 Dec · 204-bookmark-all-tabs.png |
| 198 | Export History: saves every page in History as a CSV (title, address, visits, last visited) | pass | Search history 2026-12-20.csv: 2 line(s); [01:04:05.846] history exported: 1 page(s) to Search history 2026-12-20.csv |
| 199 | Keep Window on Top: its key puts the window above others; the window menu has it too and turns it off again | pass | on: True, menu item picked by keyboard (not in the UIA tree), off again: True · 205-keep-on-top-menu.png |
| 200 | A tab's menu › Open in Another Browser lists the browsers installed on this PC | pass | browsers: Google Chrome, Internet Explorer, Microsoft Edge, Mozilla Firefox · 206-open-in-another-browser.png |
| 201 | A tab's menu › Close Tabs Below, then Close Tabs Above: only that tab is left | pass | tabs 5 → 2 → 1 · 207-close-tabs-below.png · 208-close-tabs-above.png |
| 202 | A page that can't be reached shows Search's own error page: heading, the address, a hint for a local server, Try again | pass | [01:04:27.663] error page shown for http://localhost:5999/: ConnectionAborted; Try again button: True · 209-error-page.png |
| 203 | Try again loads the address again (still nothing there: the error page comes back) | pass | [01:04:27.663] error page shown for http://localhost:5999/: ConnectionAborted |
| 204 | A file already downloaded (still in Downloads): opening its link again asks Download Again / Show in Folder / Cancel; Cancel downloads nothing | pass | asked: True, answer: [01:04:42.882] download again answer: 2, zips 2 → 2 · 210-download-again.png |
| 205 | Unexpected error | **FAIL** | An event was unable to invoke any of the subscribers (0x80040201) |
| 206 | Crash log is empty | pass |  |
