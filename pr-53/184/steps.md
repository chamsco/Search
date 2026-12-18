| # | Step | Result | Note / screenshot |
|---|---|---|---|
| 1 | Launch Search.exe with an empty data folder | pass | Search |
| 2 | Empty tab shows the centred address field with the Ripple orb (thinking: creases chasing over a ball of dots) above it and a microphone in the field | pass | mic True, still False, dots drawn 325, pixels that moved 754 · 01-new-tab.png |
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
| 21 | Settings › Appearance › New tab background: a GIF chosen in the file dialog plays behind the empty tab's orb and field | pass | dialog True, chosen True, named in Settings True, 12 frames True ([00:09:41.134] backdrop shown: 12 frame(s), 480x300), visible True, picture pixels 2400, pixels that moved 2232 · 22-settings-new-tab-background.png · 23-new-tab-background-gif.png |
| 22 | Remove takes the background away: the empty tab is plain again and the copy in the data folder is deleted | pass | remove found True, bgRemoved True, bgGone True, file deleted True · 24-new-tab-background-bgRemoved.png |
| 23 | Theme panel on the new tab: Dark then Dusk tints the window purple-dark, wiped in behind a ribbon of dust | pass | panel True, dark True, dusk True, wipe ran True, ground 41,38,51 purple True · 25-theme-panel.png · 26-theme-wipe-dust.png · 27-theme-dusk.png |
| 24 | The panel's colour picker: a press in its green sets the accent (with its hex) and the window leans green | **FAIL** | picker opened True, found theme picker at 715,692,260,104, accent traced False, ground 28,28,28 · 28-theme-any-colour.png |
| 25 | Reset in the theme panel: back to Auto and the plain Ask theme | **FAIL** | reset False, traced False · 29-theme-reset.png |
| 26 | Type http://example.com: it loads over https:// | pass | 30-https-upgrade.png |
| 27 | Type http://httpforever.com (no https there): it still loads, as written | pass | tab url: http://httpforever.com/ · 31-https-fallback.png |
| 28 | Open a link to a zip: it downloads to the Downloads folder and the downloads card floats up | pass | 1 file(s) in C:\Users\runneradmin\Downloads · 32-download-float.png |
| 29 | Ctrl+N: a second window opens | pass | 2 windows · 33-new-window.png |
| 30 | Close the second window: the first stays | pass | 34-back-to-first.png |
| 31 | Start Search again with a link: the running one opens it, no second copy stays | pass | 35-one-copy.png |
| 32 | Alt+F4: the window closes and the session is saved | pass | {"tabs":[{"url":"https://www.google.com/search?q=weather%20paris\u0026sei=hXkka7_6B8e5mLQPh8PtsQs","title":"weather paris - Google Search","pinId":"b4263a3b-aea |
| 33 | Open Search again: pinned page and tabs come back, pin keeps its icon | pass | pin saved: True, icons cached: True · 36-restored.png |
| 34 | Spaces on: the foot shows the space icons, Personal selected | pass | 37-spaces-strip.png |
| 35 | The foot has the Library at the left, Settings at the right, and the space you are in centred between them | pass | library ends 46, Personal centred at 127 (middle 126), settings starts 206 · 38-foot-centred.png |
| 36 | Ctrl+Alt+2: the foot's spaces slide so Work is in the middle | pass | library ends 46, Work centred at 127 (middle 126), settings starts 206 · 39-foot-work-centred.png |
| 37 | Ctrl+Alt+2: the Work space opens with its own empty row; a page opened there loads | pass | 40-space-work.png |
| 38 | Ctrl+Alt+1: back to Personal with its own tabs (the search, the pin) while Work's file holds only its own page | pass | 41-space-personal.png |
| 39 | Settings open in Personal, then Ctrl+Alt+2: Work shows only its own page, Settings does not stay on top | pass | [00:11:42.120] stage shows 1 page(s) in Work, live https://example.org/ · 42-space-settings-open.png · 43-space-settings-left.png |
| 40 | Ctrl+Alt+1: back in Personal, its Settings page is there again and alone | pass | [00:11:45.556] stage shows 1 page(s) in Personal, live search://settings · 44-space-settings-back.png |
| 41 | Split View of two pages in Personal, then click Work in the foot: Work shows only its own page, neither split page stays on top | pass | in Personal: [00:11:58.616] stage check: 2 visible (native 2) in Personal, live https://example.com/: https://example.net/ + https://example.com/ · in Work: [00:12:04.610] stage check: 1 visible (native 1) in Work, live https://example.org/: https://example.org/ · 45-space-split-open.png · 46-space-split-left.png |
| 42 | Ctrl+Alt+1: back in Personal, the split's two pages are there again, side by side | pass | [00:12:07.213] stage check: 2 visible (native 2) in Personal, live https://example.com/: https://example.net/ + https://example.com/ · 47-space-split-back.png |
| 43 | A split in each space: Ctrl+Alt+1 from Work's split shows Personal's two pages only | pass | in Work: [00:12:16.455] stage check: 2 visible (native 2) in Work, live https://example.com/#work: https://example.org/ + https://example.com/#work · in Personal: [00:12:22.460] stage check: 2 visible (native 2) in Personal, live https://example.com/: https://example.net/ + https://example.com/ · 48-space-split-to-split.png |
| 44 | History page open in Personal, then Ctrl+Alt+2: Work shows only its own page, History does not stay on top | pass | [00:12:39.922] stage check: 1 visible (native 1) in Work, live https://example.org/: https://example.org/ · 49-space-history-open.png · 50-space-history-left.png |
| 45 | Downloads page open in Personal, then Ctrl+Alt+2: Work shows only its own page, Downloads does not stay on top | pass | [00:12:50.692] stage check: 1 visible (native 1) in Work, live https://example.org/: https://example.org/ · 51-space-downloads-open.png · 52-space-downloads-left.png |
| 46 | Click Personal's pin, then Ctrl+Alt+2: Work shows only its own page, the pinned page does not stay on top | pass | on the pin: [00:12:57.570] stage check: 1 visible (native 1) in Personal, live https://www.google.com/search?q=weather%20paris&sei=hXkka7_6B8e5mLQPh8PtsQs: https://www.google.com/search?q=weather%20paris&sei=hXkka7_6B8e5mLQPh8PtsQs · in Work: [00:13:00.579] stage check: 1 visible (native 1) in Work, live https://example.org/: https://example.org/ · 53-space-pin-open.png · 54-space-pin-left.png |
| 47 | Pin Work's page and switch to Personal: only Personal's page shows | pass | [00:13:06.473] stage check: 1 visible (native 1) in Personal, live https://www.google.com/search?q=weather%20paris&sei=hXkka7_6B8e5mLQPh8PtsQs: https://www.google.com/search?q=weather%20paris&sei=hXkka7_6B8e5mLQPh8PtsQs · 55-space-workpin-left.png |
| 48 | A long page, scrolled: a slim bar (at most 6 px) shows over the page at its right edge, with no arrows | **FAIL** | bar columns from the edge [77,76,75,74,73,72,71,70,69,68,67,66,65,64,63,62,61,60,59,58,57,56,55,54,53,52,51,50,49,48,47,46,45,44,43,42,41,40,39,35,34,33,5,4,3,2] · 56-scrollbar-page.png |
| 49 | Leave the page alone for two seconds: the bar fades away | **FAIL** | columns still differing after idle [5,4,3,2] · 57-scrollbar-page-idle.png |
| 50 | Point at the page's edge: the bar comes back wider and a step in from the edge, easy to grab | **FAIL** | hover columns [11,10,9,8,7,6,5,4,3,2] vs scrolled [77,76,75,74,73,72,71,70,69,68,67,66,65,64,63,62,61,60,59,58,57,56,55,54,53,52,51,50,49,48,47,46,45,44,43,42,41,40,39,35,34,33,5,4,3,2] · 58-scrollbar-page-hover.png |
| 51 | Many tabs in the column, scrolled: its bar shows over the list (no gutter, at most 14 px to grab), then fades after a second | pass | bar width 14, shown True, hidden True · 59-scrollbar-side.png · 60-scrollbar-side-idle.png |
| 52 | Point at the column's bar: it shows again, wider and a step in from the edge | pass | 61-scrollbar-side-hover.png |
| 53 | Scroll the column's list up until the tab you are on is out of sight: a pill with its icon and a down arrow springs out at the foot of the list, centred | **FAIL** | shown down: False, pill , list {X=10,Y=106,Width=232,Height=540} · 62-jump-pill.png |
| 54 | Rest the pointer on the pill: "Scroll to tab" opens beside the icon | **FAIL** | width 0 → 0 · 63-jump-pill-open.png |
| 55 | Press the pill: the list scrolls back to the tab you are on and the pill goes away | **FAIL** | hidden again: False · 64-jump-pill-back.png |
| 56 | A new tab while the list is scrolled away: the list follows it to the end, and no pill is left behind | **FAIL** | pill back after scrolling away: False, last pill line: [00:14:20.018] jump pill hidden · 65-jump-pill-new-tab.png |
| 57 | New Space popup: name it Travel, Enter: the space is made and opened | pass | 66-space-popup.png · 67-space-new.png |
| 58 | The new space's empty tab is not covered by a page from the space you came from | pass | [00:14:50.753] stage shows 0 page(s) in Travel, live blank |
| 59 | Layout Top, pins as rows: tabs run along the top strip with the space icons, the column is gone | pass | 68-layout-top.png |
| 60 | An update that is ready shows as a disc in the strip, just before Settings | pass | update 832..858, settings at 860 · 69-strip-update-ready.png |
| 61 | The top strip has Windows' own window buttons at the top right: minimise, maximise, close, left to right | pass | min 920, max 954, close 988..1020 of a window ending at 1031 · 70-strip-caption-buttons.png |
| 62 | The top strip has Settings and the Library, and no Home or Downloads | pass | TopSettings True, TopLibraryDoor True |
| 63 | With more tabs open along the top the tabs get narrower than their full width, and not narrower than a tab can read | pass | 1 resizes, last: 72px for 11 tabs (172 when there is room) · 71-strip-tabs-narrower.png |
| 64 | With tabs past the strip's width, the plus stays at the strip's right edge, no scrolling to reach it | pass | plus at 798..828, window right 1031 · 72-strip-many-tabs.png |
| 65 | Top strip: click a tab, Shift+click the one two further: the three tabs are selected | pass | 7 tabs found, trace: [00:15:37.428] picked 3 · 73-strip-tabs-picked.png |
| 66 | Pressing the pinned plus opens one more tab | pass | 74-strip-plus-pressed.png |
| 67 | The strip's Settings button opens Settings, where Spaces & Profiles has a section of its own | pass | 75-settings-spaces-section.png |
| 68 | Right-click a space: its menu offers the Studio profile (there is no profile button in the strip) | pass | 76-profile-menu.png |
| 69 | Open the Studio profile: it opens in a window of its own with its own spaces | pass | 2 windows · 77-profile-window.png |
| 70 | A tab left alone for years, with Close tabs left alone set to a day: it is closed into the archive, the other stays | pass | archive.json holds: example.net · 78-archived-on-start.png |
| 71 | search://archive: the Archived Tabs page lists it, with Open and Remove | pass | 79-archive-page.png |
| 72 | Ctrl+Alt+N on a lone page: an empty page opens beside it, the address field ready; example.com loads in it | pass | splits: [2] · 80-split-two.png |
| 73 | Ctrl+Alt+Left: the left page takes the focus ring | pass | 81-split-focus-left.png |
| 74 | Drag the line between the pages: the left one gets narrower, the right one wider | pass | before 0.50/0.50, after 0.24/0.76 · 82-split-resized.png |
| 75 | Alt+click two more tabs: they join the split; four pages share the room | pass | splits: [4] · 83-split-four.png |
| 76 | Ctrl+Alt+N inside a split: the pages come apart and stay as tabs | pass | 84-split-separated.png |
| 77 | Shift+click a link: its page opens over this one in a panel, the page behind dimmed | pass | link found: True, panel with Open as tab: True, browser started:  · 85-peek.png |
| 78 | Esc: the peek goes away | pass | 86-peek-closed.png |
| 79 | Alt+click a link (Settings › Alt+click opens in Split View): the link loads beside the page | pass | splits: [2] · 87-split-link.png |
| 80 | A link from another app, with Little windows on: it opens in a small window, not a tab | pass | small window with Open in Search: True · 88-little-window.png |
| 81 | Snap layouts: asked what is under the pointer over the maximise button, the window says HTMAXBUTTON (9) | pass | over the button: 9, elsewhere: 1 |
| 82 | Quit with two windows (Ctrl+Shift+Q), open Search again: both windows come back, each with its own tabs | pass | windows.json lists one: True, windows open: 2, window session files: 1 · 89-windows-restored.png |
| 83 | Drag a tab from the column onto the middle of another: the two are shown side by side in Split View | pass | splits before 0, after [2] trace: page drop ready / drag hits 135 Border:T@107 Border:T@107 Border:T@107 / drag hits 133 Border:T@107 Border:T@107 Border:T@107 / drag hits 131 Border:T@107 Border:T@107 Border:T@107 / drag hits 129 TextBlock:T@113 Border:T@107 Border:T@107 Border:T@107 / drag hits 127 TextBlock:T@113 Border:T@107 Border:T@107 Border:T@107 / drag hits 127 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 126 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 125 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 124 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 123 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 122 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 121 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 120 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / split by drop Example Domain beside Example Domain / drag ended Move · 90-split-drag-over.png · 91-split-by-drag.png |
| 84 | Drag a tab from the column onto the right of the page: a zone shows the half it will take, and it opens there in Split View | pass | splits [2] trace: [00:18:18.632] page drop ready / [00:18:20.714] page drop over 0 / [00:18:22.955] page drop over 1 / [00:18:25.856] split by page drop Example Domain at 1 of 2 · 92-split-page-drop-over.png · 93-split-page-drop.png |
| 85 | Right-click a tab › Split with New Tab: the tab on the left, the new-tab field in an empty pane on the right | pass | splits [2], tabs 3 → 4 · 94-split-new-tab.png |
| 86 | Type "example" in that field, pick the open tab offered: it comes into the pane, the empty tab is gone | pass | splits [2], tabs 3 → 3, trace: [00:18:36.229] brought Example Domain into the split · 95-split-new-tab-offers.png · 96-split-new-tab-brought.png |
| 87 | Split with New Tab, then Escape with nothing typed: the empty pane goes, the tab is on its own again | pass | splits [], tabs 3 · 97-split-new-tab-escape.png |
| 88 | Click the first tab, Shift+click the third: all three are selected | pass | trace: [00:18:51.910] picked 3 · 98-tabs-picked-range.png |
| 89 | Ctrl+click the second: it is taken out, two stay selected | pass | trace: [00:18:53.332] picked 2 · 99-tabs-picked-ctrl.png |
| 90 | Right-click a selected tab: the menu is for both ("2 Tabs Selected"); Open 2 Tabs in Split View shows them side by side | pass | menu entry found: True, splits [2] · 100-tabs-picked-menu.png · 101-tabs-picked-split.png |
| 91 | Ctrl+click two tabs, drag one of them onto the left of the page: both are carried and open on the left of a split of three | pass | picks: [00:19:05.790] picked 2, splits [3], trace: [00:18:05.575] drag start Example Domain / [00:18:18.613] drag start Example Domain / [00:19:07.378] drag start Example Domain with 1 more / [00:18:25.856] split by page drop Example Domain at 1 of 2 / [00:19:07.411] page drop ready / [00:19:10.262] page drop over 0 / [00:19:13.834] split by page drop Example Domain at 0 of 3 · 102-tabs-picked-drag-over.png · 103-tabs-picked-drag-split.png |
| 92 | Tab menu › Add to Group › New Group, type Research: a heading appears above the tab, the group is saved | pass | groups: [{"id":"55588da7-791c-4d1f-972e-b22121d07da2","name":"Research","collapsed":false}] · 104-group-new.png |
| 93 | Add the third tab to Research from its menu: two tabs sit under the heading | pass | members: 2 · 105-group-two.png |
| 94 | Click the heading: the group folds to its name and a count | pass | collapsed saved: True, tab rows left: 3 · 106-group-folded.png |
| 95 | Drag a loose tab onto the Research heading: it joins the group | pass | members: 3 · from {X=110,Y=72} to {X=123,Y=69} trace: drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drop on heading / drag ended Move · 107-group-dragging.png · 108-group-drop.png |
| 96 | Pin a tab, its menu › Move to Folder › New Folder, type Work: a folder heading holds the pin | pass | folders: [{"id":"d650820f-c780-4ce5-923c-987b18325085","name":"Work","collapsed":false}] · 109-folder-new.png |
| 97 | Right-click the folder › New Folder Inside, type Deep: a folder inside a folder, set further in | pass | folders: [{"id":"d650820f-c780-4ce5-923c-987b18325085","name":"Work","collapsed":false},{"id":"df5b0c73-e22a-43b5-919a-126014de95d1","name":"Deep","parent":"d650820f-c780-4ce5-923c-987b18325085","collapsed":false}] · 110-folder-nested.png |
| 98 | Quit and open again: the group, the folder and the folder inside it are still there | pass | headings found: Research True, Work True, Deep True · 111-groups-restored.png |
| 99 | Ctrl+Shift+S: the column folds away (a still shot straight after, then settled) | pass | column gone: True · 112-column-folding.png · 113-column-folded.png |
| 100 | Ctrl+Shift+S again: the column comes back | pass | 114-column-back.png |
| 101 | Ctrl+Alt+2: the rows of the next space slide in from the side (a still straight after, then settled) | pass | 115-space-swiping.png · 116-space-swiped.png |
| 102 | Ctrl+2: the page dips as the next tab comes up, its row takes the wash (a still straight after, then settled) | pass | 117-tab-switching.png · 118-tab-switched.png |
| 103 | A page asks for your location: a card over the page asks, Allow is kept for that site | pass | card shown: True, kept: {"sites":{"http://localhost:18932":{"Location":0}}} · 119-permission-card.png |
| 104 | Asked again: no card, the kept answer is used | pass | 120-permission-remembered.png |
| 105 | A page asks to show notifications, then sends one: the card names the site and the message | pass | asked: True, shown: True · 121-notification.png |
| 106 | Block trackers on: a page asking for a doubleclick.net address is never sent it | pass | trace: tracker blocked https://doubleclick.net/x |
| 107 | Tab menu › Site Information: the site, how it is connected and what it may use | pass | 122-site-information.png |
| 108 | Settings › Sites lists what the site was allowed | pass | 123-settings-sites.png |
| 109 | Forget takes the answer back | pass | permissions.json: {"sites":{}} |
| 110 | Ctrl+Alt+Shift+C on a page with utm_ and fbclid in its address, pasted into a new tab: only id=7 is left | pass | session: http://localhost:18932/?id=7 · 124-clean-link.png |
| 111 | Type youtube, Tab, cats, Enter: YouTube's own search for cats opens | pass | 125-site-search-chip.png · 126-site-search-result.png |
| 112 | A style kept for localhost (Settings › Sites) is on its pages: the background reads rgb(1, 2, 3) | pass | 127-site-style.png |
| 113 | Ctrl+Alt+Shift+R on an article: reading mode opens with its three paragraphs, the links around it left out | pass | paragraphs: 3 · 128-reading-mode.png |
| 114 | Ctrl+Shift+P on a page with a playing video: it floats in a picture-in-picture window | pass | [00:22:00.900] pip {"result":{"type":"string","value":"opened"}} · 129-picture-in-picture.png |
| 115 | A live folder (pin folder with a feed address): its latest posts fill it a few seconds after launch | pass | feed: http://localhost:18932/feed.xml · 130-live-folder.png |
| 116 | Click a post: its page opens in a new tab | pass | session has /post1: True · 131-live-folder-post.png |
| 117 | Heading menu › New Live Folder Inside…, a site's address (not the feed's): the feed it points to is found and a folder named after it is made | pass | address box: True, folder made: True · 132-live-folder-new.png |
| 118 | A sign-in sent and settled: a card offers to keep the password; Save puts it in the vault, protected, never in the file as written | pass | card: True, kept: True, file shows the password: False, trace: form form.focus sign-in localhost / form form.focus sign-in localhost / form form.submit  localhost / form form.submit  localhost · 133-password-save-card.png |
| 119 | Back on the sign-in: the caret in the box offers the kept account; Fill puts the name and password in through the field's own setter | pass | card: True, page title shows both filled: True · 134-password-fill-card.png |
| 120 | Settings › Passwords: the account is listed; Show (Windows Hello, or straight through where none is set up) reveals the password | pass | listed: True, shown: True · 135-settings-passwords.png |
| 121 | Settings › Passwords › Passkeys reports whether this PC can hold passkeys (the web engine's WebAuthn answers; the signing itself needs a person at Windows Hello) | pass | status: Windows Hello is not set up on this PC; a security key still works. Passkeys are offered in sign-in boxes |
| 122 | Forget removes it from the vault | pass | vault.json: {   "items": [],   "never": [] } |
| 123 | A sign-up's new-password box: a strong password is offered and fills both boxes | pass | card: True, both boxes hold the same 20 characters: True, trace: form form.focus sign-in localhost / password fill done / form form.focus sign-in localhost / form form.focus sign-in localhost / form form.focus sign-in localhost / form form.focus sign-in localhost / form form.focus sign-in localhost / form form.focus new localhost · 136-password-strong.png |
| 124 | A contact form's email box offers your card (Settings › Passwords › My card); Fill puts name, email and postal code in the empty boxes and leaves the one already typed alone | pass | card: True, boxes: True · 137-card-offer.png · 138-card-filled.png |
| 125 | Settings › Import lists Chrome; Import brings over its bookmarks (a folder keeps its name), history and saved passwords; the vault holds the password protected, not as written | pass | sources listed: True, imported: True, folder kept: True, file shows the password: False · 139-import-sources.png · 140-import-chrome.png |
| 126 | The same for Zen (a Firefox-family profile in the roaming folder): its bookmarks come over | pass | bookmark kept: True · 141-import-zen.png |
| 127 | Zen's sidebar comes too: its space is a space here, and the page pinned inside its folder is pinned in that space, in a folder of the same name | pass | space: True, pin in folder: True · 142-import-zen-spaces.png |
| 128 | Sync through a folder: at launch another PC's bookmark, space, pin and setting are here, and this PC's own file is written beside it | pass | bookmark/space/setting: True, pin in the space's session: True, own files written: True · 143-sync-applied.png |
| 129 | Settings › General says who it synced with | pass | status shown: True · 144-sync-settings.png |
| 130 | Settings › Keyboard & Mouse lists the commands with their keys | pass | New Tab listedKey: True · 145-shortcuts-page.png |
| 131 | Click a key: the box waits for the new one | pass | 146-shortcuts-waiting.png |
| 132 | Press Ctrl+Alt+K: New Tab is kept on that key, and the key is not taken as a command meanwhile | pass | shortcuts.json: {"file.newTab":"Ctrl\u002BAlt\u002BK"} · 147-shortcuts-changed.png |
| 133 | Ctrl+T no longer opens a tab; Ctrl+Alt+K does | pass | on Settings before: True, after Ctrl+T: True, after Ctrl+Alt+K: False · 148-shortcuts-works.png |
| 134 | Put every key back: the keys are as they came | pass | shortcuts.json: {} |
| 135 | Hover the tab: a copy-link button sits at the far right of the row, no second address bar above the pages | pass | copy button on row: True · 149-column-address.png |
| 136 | Clicking the tab you are on changes its address right there, no new tab; Copy link copied it | pass | tab titled Sign up: True, copied: True · 150-column-address-edit.png |
| 137 | The tab's right-click menu has Bookmark, Screenshot, Share and Style This Site; Bookmark saves the page | pass | items: True, bookmarked: True · 151-column-actions.png |
| 138 | Take Screenshot from the tab menu: the page is saved to Pictures › Screenshots and a card says so | pass | card: True, file: True · 152-column-screenshot.png |
| 139 | Dragging the column's edge as narrow as it goes: the reload button stays whole with a little space before the next one | pass | column's right button moved from 222 to 214, gap after reload: 4px · 153-column-narrowest.png |
| 140 | The foot has Settings at the right, and Update beside it when one is ready | pass | update at 160, settings at 188 · 154-column-foot.png |
| 141 | Hovering the update button: a small window shows the version and what is different | pass | popup shown: True · 155-update-popup.png |
| 142 | Clicking it downloads the update with a bar filling up | pass | downloading text shown: True · 156-update-downloading.png |
| 143 | When the download is done it says it is ready; a second click would restart | pass | ready text shown: True · 157-update-ready.png |
| 144 | Settings at the foot opens Settings | pass | Settings page shown: True |
| 145 | The Library door in the foot widens the column: a rail of six sections down its left, Spaces first with the space as a card | pass | rail buttons: 6, space card: True, invoked at {X=10,Y=729,Width=26,Height=26}; trace: [00:24:49.546] library spaces · 158-library-spaces.png |
| 146 | History in the rail: the history list shows inside the column, no tab opened | pass | search box shown: True · 159-library-history.png |
| 147 | Downloads in the rail: the downloads list shows inside the column | pass | search box shown: True · 160-library-downloads.png |
| 148 | Bookmarks in the rail: the saved page is listed inside the column | pass | search box shown: True · 161-library-bookmarks.png |
| 149 | The back arrow closes the Library: the column narrows to what it was and the tabs are back | pass | closed: True, reload at 158 then 158 · 162-library-closed.png |
| 150 | Ctrl+Shift+L opens the Library at the section it was left on, and again closes it | pass | opened: True, closed: True |
| 151 | The hide button takes the column away; the pointer at the window's edge brings it back and it leaves again with the pointer | pass | hidden: True, shown from the edge: True, left again: True · 163-column-hidden.png · 164-column-edge.png |
| 152 | Pressing the button while the column is out from the edge keeps it open | pass | still there after the pointer left: True · 165-column-kept.png |
| 153 | An extension kept in Search's folder is loaded: its content script has marked the page's title | pass | tab shows [ext]: True · 166-extension-content-script.png |
| 154 | Ctrl+Shift+E opens the Library at Extensions: the extension is listed with its switch | pass | library at Extensions: True, listed: True · 167-extension-hub.png |
| 155 | Open: the extension's popup appears in a small window | pass | popup text shown: True · 168-extension-popup.png |
| 156 | An address to a .crx in the box, Add: the package is downloaded, unpacked and listed | pass | listed: True · 169-extension-added.png |
| 157 | A Chrome Web Store link in the box, Add: the real store's package is downloaded, unpacked and listed | pass | listed · 170-extension-store.png |
| 158 | The switch turns an extension off | pass | kept as off: True · 171-extension-off.png |
| 159 | Remove takes the extension and its folder away | pass | gone: True; folders left: seeded0001 · 172-extension-removed.png |
| 160 | Settings › Privacy › Proxy set to a server of its own: a page for a name that exists nowhere loads through it | pass | the proxy saw: GET http://proxy-probe.test/ HTTP/1.1 / GET http://proxy-probe.test/favicon.ico HTTP/1.1 · 173-proxy.png |
| 161 | Settings › Privacy › Proxy › User name and Password typed: the name is vaulted in prefs, the password protected in its own file and nowhere else | pass | settings has the fields: True, protected file: True · 174-proxy-credentials.png |
| 162 | A proxy that answers 407: Search signs in with the kept name and password, and the page loads | pass | the proxy saw: asked who / signed in / signed in · 175-proxy-signed-in.png |
| 163 | A site that asks for a certificate: a card lists yours, Continue sends it, and the site sees it | pass | card: True, server saw the certificate: True, page shows it: True · 176-client-certificate-card.png · 177-client-certificate-sent.png |
| 164 | Crash log is empty | pass |  |
