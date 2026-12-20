| # | Step | Result | Note / screenshot |
|---|---|---|---|
| 1 | Launch Search.exe with an empty data folder | pass | Search |
| 2 | Empty tab shows the centred address field with the Ripple orb (thinking: creases chasing over a ball of dots) above it and a microphone in the field | pass | mic True, still False, dots drawn 324, pixels that moved 721 · 01-new-tab.png |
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
| 13 | Ctrl+F, type domain: matches are highlighted on the page and counted | pass | popup says: 1 of 2 · 12-find.png |
| 14 | Ctrl+Shift+B: a card to name the bookmark opens, and the page is saved | pass | card says: Bookmark added · 13-bookmark-card.png |
| 15 | Ctrl+Alt+B: the bookmarks bar appears above the page with the bookmark in it | pass | 14-bookmarks-bar.png |
| 16 | Ctrl+= twice: the page is zoomed in | pass | 15-zoomed.png |
| 17 | Ctrl+Y: History opens as a page in a tab | pass | 16-history-page.png |
| 18 | Ctrl+Shift+J: Downloads opens as a page in a tab | pass | 17-downloads-page.png |
| 19 | Ctrl+, : Settings opens as a page in a tab | pass | 18-settings-page.png |
| 20 | Settings › General › Ask with AI off hides the empty tab's Search / Ask switch; on brings it back | pass | switch found True, hidden traced True, gone True, back on True, returned True · 19-settings-ask-off.png · 20-ask-switch-hidden.png · 21-ask-switch-back.png |
| 21 | Settings › Appearance › New tab background: a GIF chosen in the file dialog plays behind the empty tab's orb and field | pass | dialog True, chosen True, named in Settings True, 12 frames True ([00:07:39.332] backdrop shown: 12 frame(s), 480x300), visible True, picture pixels 2400, pixels that moved 2232 · 22-settings-new-tab-background.png · 23-new-tab-background-gif.png |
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
| 32 | Alt+F4: the window closes and the session is saved | pass | {"tabs":[{"url":"https://www.google.com/search?q=weather%20paris\u0026sei=CRwna4bLL_ShptQPlJDE-Aw","title":"weather paris - Google Search","pinId":"45f3bce3-8cd |
| 33 | Open Search again: pinned page and tabs come back, pin keeps its icon | pass | pin saved: True, icons cached: True · 36-restored.png |
| 34 | Spaces on: the foot shows the space icons, Personal selected | pass | 37-spaces-strip.png |
| 35 | The foot has the Library at the left, Settings at the right, and the space you are in centred between them | pass | library ends 46, Personal centred at 127 (middle 126), settings starts 206 · 38-foot-centred.png |
| 36 | Ctrl+Alt+2: the foot's spaces slide so Work is in the middle | pass | library ends 46, Work centred at 127 (middle 126), settings starts 206 · 39-foot-work-centred.png |
| 37 | Ctrl+Alt+2: the Work space opens with its own empty row; a page opened there loads | pass | 40-space-work.png |
| 38 | Ctrl+Alt+1: back to Personal with its own tabs (the search, the pin) while Work's file holds only its own page | pass | 41-space-personal.png |
| 39 | Settings open in Personal, then Ctrl+Alt+2: Work shows only its own page, Settings does not stay on top | pass | [00:09:28.825] stage shows 1 page(s) in Work, live https://example.org/ (Chromium) · 42-space-settings-open.png · 43-space-settings-left.png |
| 40 | Ctrl+Alt+1: back in Personal, its Settings page is there again and alone | pass | [00:09:32.293] stage shows 1 page(s) in Personal, live search://settings/appearance (Chromium) · 44-space-settings-back.png |
| 41 | Split View of two pages in Personal, then click Work in the foot: Work shows only its own page, neither split page stays on top | pass | in Personal: [00:09:45.490] stage check: 2 visible (native 2) in Personal, live https://example.com/: https://example.net/ + https://example.com/ · in Work: [00:09:51.442] stage check: 1 visible (native 1) in Work, live https://example.org/: https://example.org/ · 45-space-split-open.png · 46-space-split-left.png |
| 42 | Ctrl+Alt+1: back in Personal, the split's two pages are there again, side by side | pass | [00:09:54.008] stage check: 2 visible (native 2) in Personal, live https://example.com/: https://example.net/ + https://example.com/ · 47-space-split-back.png |
| 43 | A split in each space: Ctrl+Alt+1 from Work's split shows Personal's two pages only | pass | in Work: [00:10:03.393] stage check: 2 visible (native 2) in Work, live https://example.com/#work: https://example.org/ + https://example.com/#work · in Personal: [00:10:09.236] stage check: 2 visible (native 2) in Personal, live https://example.com/: https://example.net/ + https://example.com/ · 48-space-split-to-split.png |
| 44 | History page open in Personal, then Ctrl+Alt+2: Work shows only its own page, History does not stay on top | pass | [00:10:26.724] stage check: 1 visible (native 1) in Work, live https://example.org/: https://example.org/ · 49-space-history-open.png · 50-space-history-left.png |
| 45 | Downloads page open in Personal, then Ctrl+Alt+2: Work shows only its own page, Downloads does not stay on top | pass | [00:10:37.511] stage check: 1 visible (native 1) in Work, live https://example.org/: https://example.org/ · 51-space-downloads-open.png · 52-space-downloads-left.png |
| 46 | Click Personal's pin, then Ctrl+Alt+2: Work shows only its own page, the pinned page does not stay on top | pass | on the pin: [00:10:44.391] stage check: 1 visible (native 1) in Personal, live https://www.google.com/search?q=weather%20paris&sei=CRwna4bLL_ShptQPlJDE-Aw: https://www.google.com/search?q=weather%20paris&sei=CRwna4bLL_ShptQPlJDE-Aw · in Work: [00:10:47.401] stage check: 1 visible (native 1) in Work, live https://example.org/: https://example.org/ · 53-space-pin-open.png · 54-space-pin-left.png |
| 47 | Pin Work's page and switch to Personal: only Personal's page shows | pass | [00:10:53.301] stage check: 1 visible (native 1) in Personal, live https://www.google.com/search?q=weather%20paris&sei=CRwna4bLL_ShptQPlJDE-Aw: https://www.google.com/search?q=weather%20paris&sei=CRwna4bLL_ShptQPlJDE-Aw · 55-space-workpin-left.png |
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
| 61 | A new tab while the list is scrolled away: the list follows it to the end, and no pill is left behind | pass | pill back after scrolling away: True, last pill line: [00:12:36.181] jump pill hidden · 70-jump-pill-new-tab.png |
| 62 | New Space popup: name it Travel, Enter: the space is made and opened | pass | 71-space-popup.png · 72-space-new.png |
| 63 | The new space's empty tab is not covered by a page from the space you came from | pass | [00:13:20.776] stage shows 0 page(s) in Travel, live blank (Chromium) |
| 64 | Layout Top, pins as rows: tabs run along the top strip with the space icons, the column is gone | pass | 73-layout-top.png |
| 65 | An update that is ready shows as a disc in the strip, just before Settings | pass | update 832..858, settings at 860 · 74-strip-update-ready.png |
| 66 | The top strip has Windows' own window buttons at the top right: minimise, maximise, close, left to right | pass | min 920, max 954, close 988..1020 of a window ending at 1031 · 75-strip-caption-buttons.png |
| 67 | The top strip has Settings and the Library, and no Home or Downloads | pass | TopSettings True, TopLibraryDoor True |
| 68 | With more tabs open along the top the tabs get narrower than their full width, and not narrower than a tab can read | pass | 1 resizes, last: 72px for 10 tabs (172 when there is room) · 76-strip-tabs-narrower.png |
| 69 | With tabs past the strip's width, the plus stays at the strip's right edge, no scrolling to reach it | pass | plus at 798..828, window right 1031 · 77-strip-many-tabs.png |
| 70 | Top strip: click a tab, Shift+click the one two further: the three tabs are selected | pass | 7 tabs found, trace: [00:14:07.665] picked 3 · 78-strip-tabs-picked.png |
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
| 85 | A link from another app, with Little windows on: it opens in a small window, not a tab | pass | small window with Open in Search: True · 93-little-window.png |
| 86 | Snap layouts: asked what is under the pointer over the maximise button, the window says HTMAXBUTTON (9) | pass | over the button: 9, elsewhere: 1 |
| 87 | Quit with two windows (Ctrl+Shift+Q), open Search again: both windows come back, each with its own tabs | pass | windows.json lists one: True, windows open: 2, window session files: 1 · 94-windows-restored.png |
| 88 | Drag a tab from the column onto the middle of another: the two are shown side by side in Split View | pass | splits before 0, after [2] trace: page drop ready / drag hits 135 Border:T@107 Border:T@107 Border:T@107 / drag hits 133 Border:T@107 Border:T@107 Border:T@107 / drag hits 131 Border:T@107 Border:T@107 Border:T@107 / drag hits 129 TextBlock:T@113 Border:T@107 Border:T@107 Border:T@107 / drag hits 127 TextBlock:T@113 Border:T@107 Border:T@107 Border:T@107 / drag hits 127 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 126 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 125 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 124 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 123 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 122 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 121 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 120 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / split by drop Example Domain beside Example Domain / drag ended Move · 95-split-drag-over.png · 96-split-by-drag.png |
| 89 | Drag a tab from the column onto the right of the page: a zone shows the half it will take, and it opens there in Split View | pass | splits [2] trace: [00:16:49.627] page drop ready / [00:16:51.675] page drop over 0 / [00:16:53.899] page drop over 1 / [00:16:56.881] split by page drop Example Domain at 1 of 2 · 97-split-page-drop-over.png · 98-split-page-drop.png |
| 90 | Right-click a tab › Split with New Tab: the tab on the left, the new-tab field in an empty pane on the right | pass | splits [2], tabs 3 → 4 · 99-split-new-tab.png |
| 91 | Type "example" in that field, pick the open tab offered: it comes into the pane, the empty tab is gone | pass | splits [2], tabs 3 → 3, trace: [00:17:07.318] brought Example Domain into the split · 100-split-new-tab-offers.png · 101-split-new-tab-brought.png |
| 92 | Split with New Tab, then Escape with nothing typed: the empty pane goes, the tab is on its own again | pass | splits [], tabs 3 · 102-split-new-tab-escape.png |
| 93 | Click the first tab, Shift+click the third: all three are selected | pass | trace: [00:17:22.997] picked 3 · 103-tabs-picked-range.png |
| 94 | Ctrl+click the second: it is taken out, two stay selected | pass | trace: [00:17:24.471] picked 2 · 104-tabs-picked-ctrl.png |
| 95 | Right-click a selected tab: the menu is for both ("2 Tabs Selected"); Open 2 Tabs in Split View shows them side by side | pass | menu entry found: True, splits [2] · 105-tabs-picked-menu.png · 106-tabs-picked-split.png |
| 96 | Ctrl+click two tabs, drag one of them onto the left of the page: both are carried and open on the left of a split of three | pass | picks: [00:17:37.037] picked 2, splits [3], trace: [00:16:36.469] drag start Example Domain / [00:16:49.594] drag start Example Domain / [00:17:38.612] drag start Example Domain with 1 more / [00:16:56.881] split by page drop Example Domain at 1 of 2 / [00:17:38.628] page drop ready / [00:17:41.506] page drop over 0 / [00:17:45.083] split by page drop Example Domain at 0 of 3 · 107-tabs-picked-drag-over.png · 108-tabs-picked-drag-split.png |
| 97 | Tab menu › Add to Group › New Group, type Research: a heading appears above the tab, the group is saved | pass | groups: [{"id":"de875d1b-8cd0-4795-90cb-28d3db3ecbe2","name":"Research","collapsed":false}] · 109-group-new.png |
| 98 | Add the third tab to Research from its menu: two tabs sit under the heading | pass | members: 2 · 110-group-two.png |
| 99 | Click the heading: the group folds to its name and a count | pass | collapsed saved: True, tab rows left: 3 · 111-group-folded.png |
| 100 | Drag a loose tab onto the Research heading: it joins the group | pass | members: 3 · from {X=110,Y=72} to {X=123,Y=69} trace: drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drop on heading / drag ended Move · 112-group-dragging.png · 113-group-drop.png |
| 101 | Pin a tab, its menu › Move to Folder › New Folder, type Work: a folder heading holds the pin | pass | folders: [{"id":"a173c227-eb38-4496-a296-1346d0c21e3c","name":"Work","collapsed":false}] · 114-folder-new.png |
| 102 | Right-click the folder › New Folder Inside, type Deep: a folder inside a folder, set further in | pass | folders: [{"id":"a173c227-eb38-4496-a296-1346d0c21e3c","name":"Work","collapsed":false},{"id":"abf7f4b9-b467-4549-977d-1b2ee939a033","name":"Deep","parent":"a173c227-eb38-4496-a296-1346d0c21e3c","collapsed":false}] · 115-folder-nested.png |
| 103 | Quit and open again: the group, the folder and the folder inside it are still there | pass | headings found: Research True, Work True, Deep True · 116-groups-restored.png |
| 104 | Ctrl+Shift+S: the column folds away (a still shot straight after, then settled) | pass | column gone: True · 117-column-folding.png · 118-column-folded.png |
| 105 | Ctrl+Shift+S again: the column comes back | pass | 119-column-back.png |
| 106 | Ctrl+Alt+2: the rows of the next space slide in from the side (a still straight after, then settled) | pass | 120-space-swiping.png · 121-space-swiped.png |
| 107 | Ctrl+2: the page dips as the next tab comes up, its row takes the wash (a still straight after, then settled) | pass | 122-tab-switching.png · 123-tab-switched.png |
| 108 | A page asks for your location: a card over the page asks, Allow is kept for that site | pass | card shown: True, kept: {"sites":{"http://localhost:18966":{"Location":0}}} · 124-permission-card.png |
| 109 | Asked again: no card, the kept answer is used | pass | 125-permission-remembered.png |
| 110 | A page asks to show notifications, then sends one: the card names the site and the message | pass | asked: True, shown: True · 126-notification.png |
| 111 | Block trackers on: a page asking for a doubleclick.net address is never sent it | pass | trace: tracker blocked https://doubleclick.net/x |
| 112 | Tab menu › Site Information: the site, how it is connected and what it may use | pass | 127-site-information.png |
| 113 | Settings › Sites lists what the site was allowed | pass | 128-settings-sites.png |
| 114 | Forget takes the answer back | pass | permissions.json: {"sites":{}} |
| 115 | Ctrl+Alt+Shift+C on a page with utm_ and fbclid in its address, pasted into a new tab: only id=7 is left | pass | session: http://localhost:18966/?id=7 · 129-clean-link.png |
| 116 | Type youtube, Tab, cats, Enter: YouTube's own search for cats opens | pass | 130-site-search-chip.png · 131-site-search-result.png |
| 117 | A style kept for localhost (Settings › Sites) is on its pages: the background reads rgb(1, 2, 3) | pass | 132-site-style.png |
| 118 | Ctrl+Alt+Shift+R on an article: reading mode opens with its three paragraphs, the links around it left out | pass | paragraphs: 3 · 133-reading-mode.png |
| 119 | Ctrl+Shift+P on a page with a playing video: it floats in a picture-in-picture window | pass | [00:20:34.668] pip {"result":{"type":"string","value":"opened"}} · 134-picture-in-picture.png |
| 120 | A live folder (pin folder with a feed address): its latest posts fill it a few seconds after launch | pass | feed: http://localhost:18966/feed.xml · 135-live-folder.png |
| 121 | Click a post: its page opens in a new tab | pass | session has /post1: True · 136-live-folder-post.png |
| 122 | Heading menu › New Live Folder Inside…, a site's address (not the feed's): the feed it points to is found and a folder named after it is made | pass | address box: True, folder made: True · 137-live-folder-new.png |
| 123 | A sign-in sent and settled: a card offers to keep the password; Save puts it in the vault, protected, never in the file as written | pass | card: True, kept: True, file shows the password: False, trace: form form.focus sign-in localhost / form form.focus sign-in localhost / form form.submit  localhost / form form.submit  localhost · 138-password-save-card.png |
| 124 | Back on the sign-in: the caret in the box offers the kept account; Fill puts the name and password in through the field's own setter | pass | card: True, page title shows both filled: True · 139-password-fill-card.png |
| 125 | Settings › Passwords: the account is listed; Show (Windows Hello, or straight through where none is set up) reveals the password | pass | listed: True, shown: True · 140-settings-passwords.png |
| 126 | Settings › Passwords › Passkeys reports whether this PC can hold passkeys (the web engine's WebAuthn answers; the signing itself needs a person at Windows Hello) | pass | status: Windows Hello is not set up on this PC; a security key still works. Passkeys are offered in sign-in boxes |
| 127 | Forget removes it from the vault | pass | vault.json: {   "items": [],   "never": [] } |
| 128 | A sign-up's new-password box: a strong password is offered and fills both boxes | pass | card: True, both boxes hold the same 20 characters: True, trace: form form.focus sign-in localhost / password fill done / form form.focus sign-in localhost / form form.focus sign-in localhost / form form.focus sign-in localhost / form form.focus sign-in localhost / form form.focus sign-in localhost / form form.focus new localhost · 141-password-strong.png |
| 129 | A contact form's email box offers your card (Settings › Passwords › My card); Fill puts name, email and postal code in the empty boxes and leaves the one already typed alone | pass | card: True, boxes: True · 142-card-offer.png · 143-card-filled.png |
| 130 | Settings › Import lists Chrome; Import brings over its bookmarks (a folder keeps its name), history and saved passwords; the vault holds the password protected, not as written | pass | sources listed: True, imported: True, folder kept: True, file shows the password: False · 144-import-sources.png · 145-import-chrome.png |
| 131 | The same for Zen (a Firefox-family profile in the roaming folder): its bookmarks come over | pass | bookmark kept: True · 146-import-zen.png |
| 132 | Zen's sidebar comes too: its space is a space here, and the page pinned inside its folder is pinned in that space, in a folder of the same name | pass | space: True, pin in folder: True · 147-import-zen-spaces.png |
| 133 | Sync through a folder: at launch another PC's bookmark, space, pin and setting are here, and this PC's own file is written beside it | pass | bookmark/space/setting: True, pin in the space's session: True, own files written: True · 148-sync-applied.png |
| 134 | Settings › General says who it synced with | pass | status shown: True · 149-sync-settings.png |
| 135 | Settings › Keyboard & Mouse lists the commands with their keys | pass | New Tab listedKey: True · 150-shortcuts-page.png |
| 136 | Click a key: the box waits for the new one | pass | 151-shortcuts-waiting.png |
| 137 | Press Ctrl+Alt+K: New Tab is kept on that key, and the key is not taken as a command meanwhile | pass | shortcuts.json: {"file.newTab":"Ctrl\u002BAlt\u002BK"} · 152-shortcuts-changed.png |
| 138 | Ctrl+T no longer opens a tab; Ctrl+Alt+K does | pass | on Settings before: True, after Ctrl+T: True, after Ctrl+Alt+K: False · 153-shortcuts-works.png |
| 139 | Put every key back: the keys are as they came | pass | shortcuts.json: {} |
| 140 | Hover the tab: a copy-link button sits at the far right of the row | pass | copy button on row: True · 154-column-address.png |
| 141 | Clicking the tab you are on edits its address in the pill, no new tab; Copy link copied it | pass | tab titled Sign up: True, copied: True · 155-column-address-edit.png |
| 142 | The tab's right-click menu has Bookmark, Screenshot, Share and Style This Site; Bookmark saves the page | pass | items: True, bookmarked: True · 156-column-actions.png |
| 143 | Take Screenshot from the tab menu: the page is saved to Pictures › Screenshots and a card says so | pass | card: True, file: True · 157-column-screenshot.png |
| 144 | The screenshot went into the Trove by itself, sorted under Screenshots | pass | kept: True · trace: [00:23:02.018] trove saved screenshot "Sign up" under Screenshots |
| 145 | The tab's right-click menu has Save to Trove; it keeps the page | pass | item: True, kept: True · 158-trove-tab-menu.png |
| 146 | Right-click on the page: Save Page to Trove is the menu's first item and keeps it | pass | saved: True · [00:23:05.585] trove menu Save Page to Trove / [00:23:07.069] trove saved link "Sign up" under Localhost · 159-trove-page-menu.png |
| 147 | Hovering the Trove's door lights it up, plays its tiles, and the newest things rise over the bottom of the tabs (at most four) | pass | lit: True, stack: True, rows: 2 · 160-trove-hover.png |
| 148 | Moving away: the stack sinks back and the tabs come back whole | pass | hidden: True · 161-trove-hover-gone.png |
| 149 | Dragging the column's edge as narrow as it goes: the reload button stays whole with a little space before the next one | pass | column's right button moved from 232 to 224, gap after reload: 4px · 162-column-narrowest.png |
| 150 | The foot has Settings at the right, and Update beside it when one is ready | pass | update at 170, settings at 198 · 163-column-foot.png |
| 151 | Hovering the update button: a small window shows the version and what is different | pass | popup shown: True · 164-update-popup.png |
| 152 | Clicking it downloads the update with a bar filling up | pass | downloading text shown: True · 165-update-downloading.png |
| 153 | When the download is done it says it is ready; a second click would restart | pass | ready text shown: True · 166-update-ready.png |
| 154 | Settings at the foot opens Settings | pass | Settings page shown: True |
| 155 | The Trove door opens the Trove first: what was kept, as cards under topics (Screenshots among them) | pass | trove shown: True, screenshot card: True · 167-trove-open.png |
| 156 | The Trove door in the foot widens the column: a rail of seven sections down its left, Spaces with the space as a card | pass | rail buttons: 7, space card: True, invoked at {X=10,Y=729,Width=26,Height=26}; trace: [00:23:30.984] library trove · 168-library-spaces.png |
| 157 | History in the rail: the history list shows inside the column, no tab opened | pass | search box shown: True · 169-library-history.png |
| 158 | Downloads in the rail: the downloads list shows inside the column | pass | search box shown: True · 170-library-downloads.png |
| 159 | Bookmarks in the rail: the saved page is listed inside the column | pass | search box shown: True · 171-library-bookmarks.png |
| 160 | The back arrow closes the Library: the column narrows to what it was and the tabs are back | pass | closed: True, reload at 158 then 158 · 172-library-closed.png |
| 161 | Ctrl+Shift+L opens the Library at the section it was left on, and again closes it | pass | opened: True, closed: True |
| 162 | The hide button takes the column away; the pointer at the window's edge brings it back and it leaves again with the pointer | pass | hidden: True, shown from the edge: True, left again: True · 173-column-hidden.png · 174-column-edge.png |
| 163 | Pressing the button while the column is out from the edge keeps it open | pass | still there after the pointer left: True · 175-column-kept.png |
| 164 | An extension kept in Search's folder is loaded: its content script has marked the page's title | pass | tab shows [ext]: True · 176-extension-content-script.png |
| 165 | Ctrl+Shift+E opens the Library at Extensions: the extension is listed with its switch | pass | library at Extensions: True, listed: True · 177-extension-hub.png |
| 166 | Open: the extension's popup appears in a small window | pass | popup text shown: True · 178-extension-popup.png |
| 167 | An address to a .crx in the box, Add: the package is downloaded, unpacked and listed | pass | listed: True · 179-extension-added.png |
| 168 | A Chrome Web Store link in the box, Add: the real store's package is downloaded, unpacked and listed | pass | listed · 180-extension-store.png |
| 169 | The switch turns an extension off | pass | kept as off: True · 181-extension-off.png |
| 170 | Remove takes the extension and its folder away | pass | gone: True; folders left: seeded0001 · 182-extension-removed.png |
| 171 | Settings › Privacy › Proxy set to a server of its own: a page for a name that exists nowhere loads through it | pass | the proxy saw: GET http://proxy-probe.test/ HTTP/1.1 / GET http://proxy-probe.test/favicon.ico HTTP/1.1 · 183-proxy.png |
| 172 | Settings › Privacy › Proxy › User name and Password typed: the name is vaulted in prefs, the password protected in its own file and nowhere else | pass | settings has the fields: True, protected file: True · 184-proxy-credentials.png |
| 173 | A proxy that answers 407: Search signs in with the kept name and password, and the page loads | pass | the proxy saw: asked who / signed in / signed in · 185-proxy-signed-in.png |
| 174 | A site that asks for a certificate: a card lists yours, Continue sends it, and the site sees it | pass | card: True, server saw the certificate: True, page shows it: True · 186-client-certificate-card.png · 187-client-certificate-sent.png |
| 175 | search-cli ships beside Search.exe; with Settings › General › Let agents control Search off (the default), status answers and every other command is refused | pass | status: Search 1.0.19.208 is running: 1 window(s), 1 tab(s). Agent control is off (Settings › General › Let agents control Search) · snapshot: exit 1, ✗ Agent control is off. Turn on Settings › General › Let agents control Search, then run the command again (control_off) |
| 176 | Settings › General › Let agents control Search: the switch turns agent control on | pass | 188-cli-settings-switch.png |
| 177 | search-cli open <url>: the page opens in a tab of its own, the answer lists what can be clicked or typed in (with refs) and the page's text, and a pill over the page says "Claude Code is controlling Search · Stop" | pass | exit 0: ✓ opened ⏎ url: http://localhost:19366/ ⏎ title: Agent form ⏎ - textbox "Name" [ref=e1] ⏎ - combobox "Plan" [ref=e2]: Free ⏎ - checkbox "I agree" [ref=e3] ⏎ - button "Create account" [ref=e4] ⏎ - link "Go next" [ref=e5] ⏎ text: ⏎ Sign up ⏎  ⏎ Name  ⏎  ⏎ Plan  … · pill traced True, on screen True · 189-cli-open-with-pill.png |
| 178 | search-cli snapshot -i: one line per control, role, name, state and ref | pass | refs: name @e1, plan @e2, terms @e3, button @e4 · page: Agent form — http://localhost:19366/ ⏎ - textbox "Name" [ref=e1] ⏎ - combobox "Plan" [ref=e2]: Free ⏎ - checkbox "I agree" [ref=e3] ⏎ - button "Create account" [ref=e4] ⏎ - link "Go next" [ref=e5] |
| 179 | search-cli batch: fill, select, check and a real click in one call; the click's answer reports the new "Start tour" button with its ref, and the page shows what was entered | pass | page says: Welcome Ana Ruiz on pro (agreed) · batch: > fill @e1 "Ana Ruiz" ⏎ ✓ filled textbox "Name" [@e1] with "Ana Ruiz" ⏎ changes: ⏎ ~ textbox "Name" [focused, ref=e1]: Ana Ruiz (was: textbox "Name") ⏎  ⏎ > select @e2 Pro ⏎ ✓ selected "Pro" in @e2 ⏎ changes: ⏎ ~ textbox "Name" [ref=e1]: Ana Ruiz (was: textbox… · 190-cli-batch-filled.png |
| 180 | search-cli type adds to a field; press sends real keys (Control+a, then Backspace empties it) | pass | after type: "Ana Ruiz Jr", after Control+a Backspace: "" |
| 181 | search-cli screenshot <file>: a PNG of the page, saved where asked | pass | 23288 bytes · cli-screenshot-by-search-cli.png |
| 182 | search-cli --json tabs: one JSON object with success and the tabs (id, url, title, active) | pass | {"success":true,"data":[{"id":"t-b7f822d7","index":1,"title":"Settings","url":"search://settings","active":false,"pinned":false,"asleep":false,"space":"Personal","window":"main"},{"id":"t-5692f4f1","index":2,"title":"Agent form","url":"http://localhost:19366/"… |
| 183 | A click that navigates reports the new address and page; a ref from the old page is refused as vocab_superseded; eval runs in the page | pass | click: ✓ clicked link "Go next" [@e5] ⏎ changes: ⏎ url: http://localhost:19366/ → http://localhost:19366/next ⏎ url: http://localhost:19366/next ⏎ title: Next page ⏎ - link "Back home" [ref=e7] ⏎ text: ⏎ Next ⏎  ⏎ You made it. ⏎  ⏎ Back home · stale: {"success":false,"error":"@e1 is from a page this tab has left (it navigated or reloaded). Run snapshot -i again","code":"vocab_superseded"} · eval: Next page |
| 184 | Search's own pages are off limits to agents | pass | ✗ Agents can't open Search's own pages (Settings, Passwords, History…) (policy_refused) |
| 185 | Stop on the pill turns agent control off at once: the next command is refused | pass | stop button True, setting off True, then: ✗ Agent control is off. Turn on Settings › General › Let agents control Search, then run the command again (control_off) · 191-cli-pill-stop.png · 192-cli-stopped.png |
| 186 | A page opens in Chromium by default and is signed in there (an HttpOnly cookie) | pass | window title: who:sid=abc\|chromium - Search · 193-engine-chromium.png |
| 187 | Ctrl+Shift+K: the same tab reloads in WebKit, and the server sees the cookie carried over from Chromium | pass | window title: who:sid=abc\|webkit - Search; trace: engine: carried 1 cookie(s) for localhost to WebKit / engine: switched http://localhost:19070/who from Chromium to WebKit / webkit: view 918308 made for default store, agent Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/27.2 Safari/605.1.15 / engine: http://localhost:19070/who opens in WebKit · 194-engine-webkit.png |
| 188 | The tab remembers it is a WebKit tab (kept in the session) | pass | engine: WebKit in session.json |
| 189 | Ctrl+F in a WebKit tab: matches are found and counted | pass | popup says: 1 of 2 · 195-engine-webkit-find.png |
| 190 | A tab switched to WebKit stays WebKit for the next site: an https page loads in WebKit | pass | window title: Example Domain - Search; [00:25:15.338] stage shows 1 page(s) in Personal, live https://example.com/ (WebKit) · 196-engine-webkit-https.png |
| 191 | Alt+Left with the WebKit page focused goes back, in WebKit | pass | window title: who:sid=abc\|webkit - Search · 197-engine-webkit-back.png |
| 192 | Signed in again in WebKit, then switched back: Chromium is sent WebKit's cookie too | pass | window title: who:sid=abc;wk=yes\|chromium - Search; trace: engine: switched http://localhost:19070/who from Chromium to WebKit / webkit: view 918308 made for default store, agent Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/27.2 Safari/605.1.15 / engine: http://localhost:19070/who opens in WebKit / engine: carrying 2 cookie(s) for localhost to Chromium / engine: switched http://localhost:19070/who from WebKit to Chromium / engine: set 2 cookie(s) from WebKit in Chromium (2 there now) · 198-engine-back-to-chromium.png |
| 193 | Settings › Sites › Web engine: set localhost to always use WebKit | pass | section shown: True, kept: {"sites":{"localhost":2}} · 199-engine-settings.png · 200-engine-site-set.png |
| 194 | A new tab for that site opens in WebKit on its own (the site's choice) | pass | window title: who:sid=abc;wk=yes\|webkit - Search · 201-engine-by-site.png |
| 195 | Other sites still open in Chromium (Auto), so tabs of both engines sit side by side in the column | pass | [00:25:28.064] stage shows 1 page(s) in Personal, live https://example.org/ (Chromium) · 202-engine-mixed.png |
| 196 | Crash log is empty | pass |  |
