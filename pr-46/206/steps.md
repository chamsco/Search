| # | Step | Result | Note / screenshot |
|---|---|---|---|
| 1 | Launch Search.exe with an empty data folder | pass | Search |
| 2 | Empty tab shows the centred address field with the Ripple orb (thinking: creases chasing over a ball of dots) above it and a microphone in the field | pass | mic True, still False, dots drawn 321, pixels that moved 758 · 01-new-tab.png |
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
| 21 | Settings › Appearance › New tab background: a GIF chosen in the file dialog plays behind the empty tab's orb and field | pass | dialog True, chosen True, named in Settings True, 12 frames True ([00:03:42.550] backdrop shown: 12 frame(s), 480x300), visible True, picture pixels 2400, pixels that moved 2232 · 22-settings-new-tab-background.png · 23-new-tab-background-gif.png |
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
| 32 | Alt+F4: the window closes and the session is saved | pass | {"tabs":[{"url":"https://www.google.com/search?q=weather%20paris\u0026sei=HRsna7P5F5_B0PEPx72Y6Ac","title":"weather paris - Google Search","pinId":"ce2b81d3-e2b |
| 33 | Open Search again: pinned page and tabs come back, pin keeps its icon | pass | pin saved: True, icons cached: True · 36-restored.png |
| 34 | Spaces on: the foot shows the space icons, Personal selected | pass | 37-spaces-strip.png |
| 35 | The foot has the Library at the left, Settings at the right, and the space you are in centred between them | pass | library ends 46, Personal centred at 127 (middle 126), settings starts 206 · 38-foot-centred.png |
| 36 | Ctrl+Alt+2: the foot's spaces slide so Work is in the middle | pass | library ends 46, Work centred at 127 (middle 126), settings starts 206 · 39-foot-work-centred.png |
| 37 | Ctrl+Alt+2: the Work space opens with its own empty row; a page opened there loads | pass | 40-space-work.png |
| 38 | Ctrl+Alt+1: back to Personal with its own tabs (the search, the pin) while Work's file holds only its own page | pass | 41-space-personal.png |
| 39 | Settings open in Personal, then Ctrl+Alt+2: Work shows only its own page, Settings does not stay on top | pass | [00:05:31.177] stage shows 1 page(s) in Work, live https://example.org/ · 42-space-settings-open.png · 43-space-settings-left.png |
| 40 | Ctrl+Alt+1: back in Personal, its Settings page is there again and alone | pass | [00:05:34.611] stage shows 1 page(s) in Personal, live search://settings/appearance · 44-space-settings-back.png |
| 41 | Split View of two pages in Personal, then click Work in the foot: Work shows only its own page, neither split page stays on top | pass | in Personal: [00:05:47.666] stage check: 2 visible (native 2) in Personal, live https://example.com/: https://example.net/ + https://example.com/ · in Work: [00:05:53.665] stage check: 1 visible (native 1) in Work, live https://example.org/: https://example.org/ · 45-space-split-open.png · 46-space-split-left.png |
| 42 | Ctrl+Alt+1: back in Personal, the split's two pages are there again, side by side | pass | [00:05:56.260] stage check: 2 visible (native 2) in Personal, live https://example.com/: https://example.net/ + https://example.com/ · 47-space-split-back.png |
| 43 | A split in each space: Ctrl+Alt+1 from Work's split shows Personal's two pages only | pass | in Work: [00:06:05.506] stage check: 2 visible (native 2) in Work, live https://example.com/#work: https://example.org/ + https://example.com/#work · in Personal: [00:06:11.601] stage check: 2 visible (native 2) in Personal, live https://example.com/: https://example.net/ + https://example.com/ · 48-space-split-to-split.png |
| 44 | History page open in Personal, then Ctrl+Alt+2: Work shows only its own page, History does not stay on top | pass | [00:06:28.958] stage check: 1 visible (native 1) in Work, live https://example.org/: https://example.org/ · 49-space-history-open.png · 50-space-history-left.png |
| 45 | Downloads page open in Personal, then Ctrl+Alt+2: Work shows only its own page, Downloads does not stay on top | pass | [00:06:39.724] stage check: 1 visible (native 1) in Work, live https://example.org/: https://example.org/ · 51-space-downloads-open.png · 52-space-downloads-left.png |
| 46 | Click Personal's pin, then Ctrl+Alt+2: Work shows only its own page, the pinned page does not stay on top | pass | on the pin: [00:06:46.587] stage check: 1 visible (native 1) in Personal, live https://www.google.com/search?q=weather%20paris&sei=HRsna7P5F5_B0PEPx72Y6Ac: https://www.google.com/search?q=weather%20paris&sei=HRsna7P5F5_B0PEPx72Y6Ac · in Work: [00:06:49.635] stage check: 1 visible (native 1) in Work, live https://example.org/: https://example.org/ · 53-space-pin-open.png · 54-space-pin-left.png |
| 47 | Pin Work's page and switch to Personal: only Personal's page shows | pass | [00:06:55.508] stage check: 1 visible (native 1) in Personal, live https://www.google.com/search?q=weather%20paris&sei=HRsna7P5F5_B0PEPx72Y6Ac: https://www.google.com/search?q=weather%20paris&sei=HRsna7P5F5_B0PEPx72Y6Ac · 55-space-workpin-left.png |
| 48 | A long page, scrolled: a slim bar (at most 6 px) shows over the page at its right edge, with no arrows | pass | bar columns from the edge [5,4,3,2] · 56-scrollbar-page.png |
| 49 | Leave the page alone for two seconds: the bar fades away | pass | columns still differing after idle [] · 57-scrollbar-page-idle.png |
| 50 | Point at the page's edge: the bar comes back wider and a step in from the edge, easy to grab | pass | hover columns [11,10,9,8,7,6,5,4] vs scrolled [5,4,3,2] · 58-scrollbar-page-hover.png |
| 51 | Many tabs in the column, scrolled: its bar shows over the list (no gutter, at most 14 px to grab), then fades after a second | pass | bar width 14, shown True, hidden True · 59-scrollbar-side.png · 60-scrollbar-side-idle.png |
| 52 | Point at the column's bar: it shows again, wider and a step in from the edge | pass | 61-scrollbar-side-hover.png |
| 53 | Scroll the column's list up until the tab you are on is out of sight: a pill with its icon and a down arrow springs out at the foot of the list, centred | pass | shown down: True, pill {X=102,Y=610,Width=47,Height=28}, list {X=10,Y=106,Width=232,Height=540} · 62-jump-pill.png |
| 54 | Rest the pointer on the pill: "Scroll to tab" opens beside the icon | pass | width 47 → 120 · 63-jump-pill-open.png |
| 55 | Press the pill: the list scrolls back to the tab you are on and the pill goes away | pass | hidden again: True · 64-jump-pill-back.png |
| 56 | A new tab while the list is scrolled away: the list follows it to the end, and no pill is left behind | pass | pill back after scrolling away: True, last pill line: [00:08:24.284] jump pill hidden · 65-jump-pill-new-tab.png |
| 57 | New Space popup: name it Travel, Enter: the space is made and opened | pass | 66-space-popup.png · 67-space-new.png |
| 58 | The new space's empty tab is not covered by a page from the space you came from | pass | [00:09:08.825] stage shows 0 page(s) in Travel, live blank |
| 59 | Layout Top, pins as rows: tabs run along the top strip with the space icons, the column is gone | pass | 68-layout-top.png |
| 60 | An update that is ready shows as a disc in the strip, just before Settings | pass | update 832..858, settings at 860 · 69-strip-update-ready.png |
| 61 | The top strip has Windows' own window buttons at the top right: minimise, maximise, close, left to right | pass | min 920, max 954, close 988..1020 of a window ending at 1031 · 70-strip-caption-buttons.png |
| 62 | The top strip has Settings and the Library, and no Home or Downloads | pass | TopSettings True, TopLibraryDoor True |
| 63 | With more tabs open along the top the tabs get narrower than their full width, and not narrower than a tab can read | pass | 1 resizes, last: 72px for 10 tabs (172 when there is room) · 71-strip-tabs-narrower.png |
| 64 | With tabs past the strip's width, the plus stays at the strip's right edge, no scrolling to reach it | pass | plus at 798..828, window right 1031 · 72-strip-many-tabs.png |
| 65 | Top strip: click a tab, Shift+click the one two further: the three tabs are selected | pass | 7 tabs found, trace: [00:09:55.253] picked 3 · 73-strip-tabs-picked.png |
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
| 84 | Drag a tab from the column onto the right of the page: a zone shows the half it will take, and it opens there in Split View | pass | splits [2] trace: [00:12:34.936] page drop ready / [00:12:36.985] page drop over 0 / [00:12:39.274] page drop over 1 / [00:12:42.174] split by page drop Example Domain at 1 of 2 · 92-split-page-drop-over.png · 93-split-page-drop.png |
| 85 | Right-click a tab › Split with New Tab: the tab on the left, the new-tab field in an empty pane on the right | pass | splits [2], tabs 3 → 4 · 94-split-new-tab.png |
| 86 | Type "example" in that field, pick the open tab offered: it comes into the pane, the empty tab is gone | pass | splits [2], tabs 3 → 3, trace: [00:12:52.527] brought Example Domain into the split · 95-split-new-tab-offers.png · 96-split-new-tab-brought.png |
| 87 | Split with New Tab, then Escape with nothing typed: the empty pane goes, the tab is on its own again | pass | splits [], tabs 3 · 97-split-new-tab-escape.png |
| 88 | Click the first tab, Shift+click the third: all three are selected | pass | trace: [00:13:08.203] picked 3 · 98-tabs-picked-range.png |
| 89 | Ctrl+click the second: it is taken out, two stay selected | pass | trace: [00:13:09.638] picked 2 · 99-tabs-picked-ctrl.png |
| 90 | Right-click a selected tab: the menu is for both ("2 Tabs Selected"); Open 2 Tabs in Split View shows them side by side | pass | menu entry found: True, splits [2] · 100-tabs-picked-menu.png · 101-tabs-picked-split.png |
| 91 | Ctrl+click two tabs, drag one of them onto the left of the page: both are carried and open on the left of a split of three | pass | picks: [00:13:22.081] picked 2, splits [3], trace: [00:12:21.881] drag start Example Domain / [00:12:34.901] drag start Example Domain / [00:13:23.654] drag start Example Domain with 1 more / [00:12:42.174] split by page drop Example Domain at 1 of 2 / [00:13:23.671] page drop ready / [00:13:26.536] page drop over 0 / [00:13:30.123] split by page drop Example Domain at 0 of 3 · 102-tabs-picked-drag-over.png · 103-tabs-picked-drag-split.png |
| 92 | Tab menu › Add to Group › New Group, type Research: a heading appears above the tab, the group is saved | pass | groups: [{"id":"7c92fdec-6922-4843-b061-14863f3d7b20","name":"Research","collapsed":false}] · 104-group-new.png |
| 93 | Add the third tab to Research from its menu: two tabs sit under the heading | pass | members: 2 · 105-group-two.png |
| 94 | Click the heading: the group folds to its name and a count | pass | collapsed saved: True, tab rows left: 3 · 106-group-folded.png |
| 95 | Drag a loose tab onto the Research heading: it joins the group | pass | members: 3 · from {X=110,Y=72} to {X=123,Y=69} trace: drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drop on heading / drag ended Move · 107-group-dragging.png · 108-group-drop.png |
| 96 | Pin a tab, its menu › Move to Folder › New Folder, type Work: a folder heading holds the pin | pass | folders: [{"id":"b212b521-bf0e-4710-810d-bb39e9bda44b","name":"Work","collapsed":false}] · 109-folder-new.png |
| 97 | Right-click the folder › New Folder Inside, type Deep: a folder inside a folder, set further in | pass | folders: [{"id":"b212b521-bf0e-4710-810d-bb39e9bda44b","name":"Work","collapsed":false},{"id":"f85c4213-81af-4344-ac9d-3adf642009da","name":"Deep","parent":"b212b521-bf0e-4710-810d-bb39e9bda44b","collapsed":false}] · 110-folder-nested.png |
| 98 | Quit and open again: the group, the folder and the folder inside it are still there | pass | headings found: Research True, Work True, Deep True · 111-groups-restored.png |
| 99 | Ctrl+Shift+S: the column folds away (a still shot straight after, then settled) | pass | column gone: True · 112-column-folding.png · 113-column-folded.png |
| 100 | Ctrl+Shift+S again: the column comes back | pass | 114-column-back.png |
| 101 | Ctrl+Alt+2: the rows of the next space slide in from the side (a still straight after, then settled) | pass | 115-space-swiping.png · 116-space-swiped.png |
| 102 | Ctrl+2: the page dips as the next tab comes up, its row takes the wash (a still straight after, then settled) | pass | 117-tab-switching.png · 118-tab-switched.png |
| 103 | A page asks for your location: a card over the page asks, Allow is kept for that site | pass | card shown: True, kept: {"sites":{"http://localhost:18976":{"Location":0}}} · 119-permission-card.png |
| 104 | Asked again: no card, the kept answer is used | pass | 120-permission-remembered.png |
| 105 | A page asks to show notifications, then sends one: the card names the site and the message | pass | asked: True, shown: True · 121-notification.png |
| 106 | Block trackers on: a page asking for a doubleclick.net address is never sent it | pass | trace: tracker blocked https://doubleclick.net/x |
| 107 | Tab menu › Site Information: the site, how it is connected and what it may use | pass | 122-site-information.png |
| 108 | Settings › Sites lists what the site was allowed | pass | 123-settings-sites.png |
| 109 | Forget takes the answer back | pass | permissions.json: {"sites":{}} |
| 110 | Ctrl+Alt+Shift+C on a page with utm_ and fbclid in its address, pasted into a new tab: only id=7 is left | pass | session: http://localhost:18976/?id=7 · 124-clean-link.png |
| 111 | Type youtube, Tab, cats, Enter: YouTube's own search for cats opens | pass | 125-site-search-chip.png · 126-site-search-result.png |
| 112 | A style kept for localhost (Settings › Sites) is on its pages: the background reads rgb(1, 2, 3) | pass | 127-site-style.png |
| 113 | Ctrl+Alt+Shift+R on an article: reading mode opens with its three paragraphs, the links around it left out | pass | paragraphs: 3 · 128-reading-mode.png |
| 114 | Ctrl+Shift+P on a page with a playing video: it floats in a picture-in-picture window | pass | [00:16:16.618] pip {"result":{"type":"string","value":"opened"}} · 129-picture-in-picture.png |
| 115 | A live folder (pin folder with a feed address): its latest posts fill it a few seconds after launch | pass | feed: http://localhost:18976/feed.xml · 130-live-folder.png |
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
| 139 | The screenshot went into the Trove by itself, sorted under Screenshots | pass | kept: True · trace: [00:18:42.345] trove saved screenshot "Sign up" under Screenshots |
| 140 | The tab's right-click menu has Save to Trove; it keeps the page | pass | item: True, kept: True · 153-trove-tab-menu.png |
| 141 | Right-click on the page: Save Page to Trove is the menu's first item and keeps it | pass | saved: True · [00:18:50.864] trove menu Save Page to Trove / [00:18:52.354] trove saved link "Sign up" under Localhost · 154-trove-page-menu.png |
| 142 | Hovering the Trove's door lights it up, plays its tiles, and the newest things rise over the bottom of the tabs (at most four) | pass | lit: True, stack: True, rows: 2 · 155-trove-hover.png |
| 143 | Moving away: the stack sinks back and the tabs come back whole | pass | hidden: True · 156-trove-hover-gone.png |
| 144 | Dragging the column's edge as narrow as it goes: the reload button stays whole with a little space before the next one | pass | column's right button moved from 232 to 224, gap after reload: 4px · 157-column-narrowest.png |
| 145 | The foot has Settings at the right, and Update beside it when one is ready | pass | update at 170, settings at 198 · 158-column-foot.png |
| 146 | Hovering the update button: a small window shows the version and what is different | pass | popup shown: True · 159-update-popup.png |
| 147 | Clicking it downloads the update with a bar filling up | pass | downloading text shown: True · 160-update-downloading.png |
| 148 | When the download is done it says it is ready; a second click would restart | pass | ready text shown: True · 161-update-ready.png |
| 149 | Settings at the foot opens Settings | pass | Settings page shown: True |
| 150 | The Trove door opens the Trove first: what was kept, as cards under topics (Screenshots among them) | pass | trove shown: True, screenshot card: True · 162-trove-open.png |
| 151 | The Trove door in the foot widens the column: a rail of seven sections down its left, Spaces with the space as a card | pass | rail buttons: 7, space card: True, invoked at {X=10,Y=729,Width=26,Height=26}; trace: [00:19:15.599] library trove · 163-library-spaces.png |
| 152 | History in the rail: the history list shows inside the column, no tab opened | pass | search box shown: True · 164-library-history.png |
| 153 | Downloads in the rail: the downloads list shows inside the column | pass | search box shown: True · 165-library-downloads.png |
| 154 | Bookmarks in the rail: the saved page is listed inside the column | pass | search box shown: True · 166-library-bookmarks.png |
| 155 | The back arrow closes the Library: the column narrows to what it was and the tabs are back | pass | closed: True, reload at 158 then 158 · 167-library-closed.png |
| 156 | Ctrl+Shift+L opens the Library at the section it was left on, and again closes it | pass | opened: True, closed: True |
| 157 | The hide button takes the column away; the pointer at the window's edge brings it back and it leaves again with the pointer | pass | hidden: True, shown from the edge: True, left again: True · 168-column-hidden.png · 169-column-edge.png |
| 158 | Pressing the button while the column is out from the edge keeps it open | pass | still there after the pointer left: True · 170-column-kept.png |
| 159 | An extension kept in Search's folder is loaded: its content script has marked the page's title | pass | tab shows [ext]: True · 171-extension-content-script.png |
| 160 | Ctrl+Shift+E opens the Library at Extensions: the extension is listed with its switch | pass | library at Extensions: True, listed: True · 172-extension-hub.png |
| 161 | Open: the extension's popup appears in a small window | pass | popup text shown: True · 173-extension-popup.png |
| 162 | An address to a .crx in the box, Add: the package is downloaded, unpacked and listed | pass | listed: True · 174-extension-added.png |
| 163 | A Chrome Web Store link in the box, Add: the real store's package is downloaded, unpacked and listed | pass | listed · 175-extension-store.png |
| 164 | The switch turns an extension off | pass | kept as off: True · 176-extension-off.png |
| 165 | Remove takes the extension and its folder away | pass | gone: True; folders left: seeded0001 · 177-extension-removed.png |
| 166 | Settings › Privacy › Proxy set to a server of its own: a page for a name that exists nowhere loads through it | pass | the proxy saw: GET http://proxy-probe.test/ HTTP/1.1 · 178-proxy.png |
| 167 | Settings › Privacy › Proxy › User name and Password typed: the name is vaulted in prefs, the password protected in its own file and nowhere else | pass | settings has the fields: True, protected file: True · 179-proxy-credentials.png |
| 168 | A proxy that answers 407: Search signs in with the kept name and password, and the page loads | pass | the proxy saw: asked who / signed in / signed in · 180-proxy-signed-in.png |
| 169 | A site that asks for a certificate: a card lists yours, Continue sends it, and the site sees it | pass | card: True, server saw the certificate: True, page shows it: True · 181-client-certificate-card.png · 182-client-certificate-sent.png |
| 170 | search-cli ships beside Search.exe; with Settings › General › Let agents control Search off (the default), status answers and every other command is refused | pass | status: Search 1.0.19.206 is running: 1 window(s), 1 tab(s). Agent control is off (Settings › General › Let agents control Search) · snapshot: exit 1, ✗ Agent control is off. Turn on Settings › General › Let agents control Search, then run the command again (control_off) |
| 171 | Settings › General › Let agents control Search: the switch turns agent control on | pass | 183-cli-settings-switch.png |
| 172 | search-cli open <url>: the page opens in a tab of its own, the answer lists what can be clicked or typed in (with refs) and the page's text, and a pill over the page says "Claude Code is controlling Search · Stop" | pass | exit 0: ✓ opened ⏎ url: http://localhost:19376/ ⏎ title: Agent form ⏎ - textbox "Name" [ref=e1] ⏎ - combobox "Plan" [ref=e2]: Free ⏎ - checkbox "I agree" [ref=e3] ⏎ - button "Create account" [ref=e4] ⏎ - link "Go next" [ref=e5] ⏎ text: ⏎ Sign up ⏎  ⏎ Name  ⏎  ⏎ Plan  … · pill traced True, on screen True · 184-cli-open-with-pill.png |
| 173 | search-cli snapshot -i: one line per control, role, name, state and ref | pass | refs: name @e1, plan @e2, terms @e3, button @e4 · page: Agent form — http://localhost:19376/ ⏎ - textbox "Name" [ref=e1] ⏎ - combobox "Plan" [ref=e2]: Free ⏎ - checkbox "I agree" [ref=e3] ⏎ - button "Create account" [ref=e4] ⏎ - link "Go next" [ref=e5] |
| 174 | search-cli batch: fill, select, check and a real click in one call; the click's answer reports the new "Start tour" button with its ref, and the page shows what was entered | pass | page says: Welcome Ana Ruiz on pro (agreed) · batch: > fill @e1 "Ana Ruiz" ⏎ ✓ filled textbox "Name" [@e1] with "Ana Ruiz" ⏎ changes: ⏎ ~ textbox "Name" [focused, ref=e1]: Ana Ruiz (was: textbox "Name") ⏎  ⏎ > select @e2 Pro ⏎ ✓ selected "Pro" in @e2 ⏎ changes: ⏎ ~ textbox "Name" [ref=e1]: Ana Ruiz (was: textbox… · 185-cli-batch-filled.png |
| 175 | search-cli type adds to a field; press sends real keys (Control+a, then Backspace empties it) | pass | after type: "Ana Ruiz Jr", after Control+a Backspace: "" |
| 176 | search-cli screenshot <file>: a PNG of the page, saved where asked | pass | 13045 bytes · cli-screenshot-by-search-cli.png |
| 177 | search-cli --json tabs: one JSON object with success and the tabs (id, url, title, active) | pass | {"success":true,"data":[{"id":"t-586d8da9","index":1,"title":"Settings","url":"search://settings","active":false,"pinned":false,"asleep":false,"space":"Personal","window":"main"},{"id":"t-d6525293","index":2,"title":"Agent form","url":"http://localhost:19376/"… |
| 178 | A click that navigates reports the new address and page; a ref from the old page is refused as vocab_superseded; eval runs in the page | pass | click: ✓ clicked link "Go next" [@e5] ⏎ changes: ⏎ url: http://localhost:19376/ → http://localhost:19376/next ⏎ url: http://localhost:19376/next ⏎ title: Next page ⏎ - link "Back home" [ref=e7] ⏎ text: ⏎ Next ⏎  ⏎ You made it. ⏎  ⏎ Back home · stale: {"success":false,"error":"@e1 is from a page this tab has left (it navigated or reloaded). Run snapshot -i again","code":"vocab_superseded"} · eval: Next page |
| 179 | Search's own pages are off limits to agents | pass | ✗ Agents can't open Search's own pages (Settings, Passwords, History…) (policy_refused) |
| 180 | Stop on the pill turns agent control off at once: the next command is refused | pass | stop button True, setting off True, then: ✗ Agent control is off. Turn on Settings › General › Let agents control Search, then run the command again (control_off) · 186-cli-pill-stop.png · 187-cli-stopped.png |
| 181 | Bookmark All Tabs: asks for a folder name, Save puts the space's 5 tabs in a new folder | pass | asked: True, bookmarks with example.*: 5, trace: [00:20:56.566] bookmarked 5 tab(s) in Personal tabs, 20 Dec · 188-bookmark-all-tabs.png |
| 182 | Export History: saves every page in History as a CSV (title, address, visits, last visited) | pass | Search history 2026-12-20.csv: 2 line(s); [00:20:58.045] history exported: 1 page(s) to Search history 2026-12-20.csv |
| 183 | Keep Window on Top: its key puts the window above others; the window menu has it too and turns it off again | pass | on: True, menu item picked by keyboard (not in the UIA tree), off again: True · 189-keep-on-top-menu.png |
| 184 | A tab's menu › Open in Another Browser lists the browsers installed on this PC | pass | browsers: Google Chrome, Internet Explorer, Microsoft Edge, Mozilla Firefox · 190-open-in-another-browser.png |
| 185 | A tab's menu › Close Tabs Below, then Close Tabs Above: only that tab is left | pass | tabs 5 → 2 → 1 · 191-close-tabs-below.png · 192-close-tabs-above.png |
| 186 | A page that can't be reached shows Search's own error page: heading, the address, a hint for a local server, Try again | pass | [00:21:18.600] error page shown for http://localhost:5999/: Unknown; Try again button: True · 193-error-page.png |
| 187 | Try again loads the address again (still nothing there: the error page comes back) | pass | [00:21:19.562] error page shown for http://localhost:5999/: ConnectionAborted |
| 188 | A file already downloaded (still in Downloads): opening its link again asks Download Again / Show in Folder / Cancel; Cancel downloads nothing | pass | asked: True, answer: [00:21:34.245] download again answer: 2, zips 2 → 2 · 194-download-again.png |
| 189 | Space menu › Lock Space, then Lock Spaces Now: the Work space hides behind a locked card; Unlock asks Windows Hello and shows its tabs again | pass | space button: {X=0,Y=0,Width=0,Height=0}, menu item: True, lock on: True, cover: True, unlocked: True, trace: [00:21:45.441] space Work open · 195-space-locked.png · 196-space-unlocked.png |
| 190 | Crash log is empty | pass |  |
