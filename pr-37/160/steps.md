| # | Step | Result | Note / screenshot |
|---|---|---|---|
| 1 | Launch Search.exe with an empty data folder | pass | Search |
| 2 | Empty tab shows the centred address field with the Ripple orb (thinking: creases chasing over a ball of dots) above it and a microphone in the field | pass | mic True, still True, dots drawn 384, pixels that moved 0 · 01-new-tab.png |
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
| 21 | Settings › Appearance › New tab background: a GIF chosen in the file dialog plays behind the empty tab's orb and field | pass | dialog True, chosen True, named in Settings True, 12 frames True ([15:55:50.904] backdrop shown: 12 frame(s), 480x300), visible True, picture pixels 2400, pixels that moved 2232 · 22-settings-new-tab-background.png · 23-new-tab-background-gif.png |
| 22 | Remove takes the background away: the empty tab is plain again and the copy in the data folder is deleted | pass | remove found True, bgRemoved True, bgGone True, file deleted True · 24-new-tab-background-bgRemoved.png |
| 23 | Type http://example.com: it loads over https:// | pass | 25-https-upgrade.png |
| 24 | Type http://httpforever.com (no https there): it still loads, as written | pass | tab url: http://httpforever.com/ · 26-https-fallback.png |
| 25 | Open a link to a zip: it downloads to the Downloads folder and the downloads card floats up | pass | 1 file(s) in C:\Users\runneradmin\Downloads · 27-download-float.png |
| 26 | Ctrl+N: a second window opens | pass | 2 windows · 28-new-window.png |
| 27 | Close the second window: the first stays | pass | 29-back-to-first.png |
| 28 | Start Search again with a link: the running one opens it, no second copy stays | pass | 30-one-copy.png |
| 29 | Alt+F4: the window closes and the session is saved | pass | {"tabs":[{"url":"https://www.google.com/search?q=weather%20paris\u0026sei=QSgYa-ObMr7Q5NoP0aza-QM","title":"weather paris - Google Search","pinId":"f2fdab65-08e |
| 30 | Open Search again: pinned page and tabs come back, pin keeps its icon | pass | pin saved: True, icons cached: True · 31-restored.png |
| 31 | Spaces on: the foot shows the space icons, Personal selected | pass | 32-spaces-strip.png |
| 32 | The foot has the Library at the left, Settings at the right, and the space you are in centred between them | pass | library ends 46, Personal centred at 127 (middle 126), settings starts 206 · 33-foot-centred.png |
| 33 | Ctrl+Alt+2: the foot's spaces slide so Work is in the middle | pass | library ends 46, Work centred at 127 (middle 126), settings starts 206 · 34-foot-work-centred.png |
| 34 | Ctrl+Alt+2: the Work space opens with its own empty row; a page opened there loads | pass | 35-space-work.png |
| 35 | Ctrl+Alt+1: back to Personal with its own tabs (the search, the pin) while Work's file holds only its own page | pass | 36-space-personal.png |
| 36 | Settings open in Personal, then Ctrl+Alt+2: Work shows only its own page, Settings does not stay on top | pass | [15:57:25.376] stage shows 1 page(s) in Work, live https://example.org/ · 37-space-settings-open.png · 38-space-settings-left.png |
| 37 | Ctrl+Alt+1: back in Personal, its Settings page is there again and alone | pass | [15:57:28.823] stage shows 1 page(s) in Personal, live search://settings/appearance · 39-space-settings-back.png |
| 38 | Split View of two pages in Personal, then click Work in the foot: Work shows only its own page, neither split page stays on top | pass | in Personal: [15:57:41.943] stage check: 2 visible (native 2) in Personal, live https://example.com/: https://example.net/ + https://example.com/ · in Work: [15:57:47.965] stage check: 1 visible (native 1) in Work, live https://example.org/: https://example.org/ · 40-space-split-open.png · 41-space-split-left.png |
| 39 | Ctrl+Alt+1: back in Personal, the split's two pages are there again, side by side | pass | [15:57:50.577] stage check: 2 visible (native 2) in Personal, live https://example.com/: https://example.net/ + https://example.com/ · 42-space-split-back.png |
| 40 | A split in each space: Ctrl+Alt+1 from Work's split shows Personal's two pages only | pass | in Work: [15:57:59.893] stage check: 2 visible (native 2) in Work, live https://example.com/#work: https://example.org/ + https://example.com/#work · in Personal: [15:58:05.837] stage check: 2 visible (native 2) in Personal, live https://example.com/: https://example.net/ + https://example.com/ · 43-space-split-to-split.png |
| 41 | History page open in Personal, then Ctrl+Alt+2: Work shows only its own page, History does not stay on top | pass | [15:58:23.328] stage check: 1 visible (native 1) in Work, live https://example.org/: https://example.org/ · 44-space-history-open.png · 45-space-history-left.png |
| 42 | Downloads page open in Personal, then Ctrl+Alt+2: Work shows only its own page, Downloads does not stay on top | pass | [15:58:34.206] stage check: 1 visible (native 1) in Work, live https://example.org/: https://example.org/ · 46-space-downloads-open.png · 47-space-downloads-left.png |
| 43 | Click Personal's pin, then Ctrl+Alt+2: Work shows only its own page, the pinned page does not stay on top | pass | on the pin: [15:58:41.001] stage check: 1 visible (native 1) in Personal, live https://www.google.com/search?q=weather%20paris&sei=QSgYa-ObMr7Q5NoP0aza-QM: https://www.google.com/search?q=weather%20paris&sei=QSgYa-ObMr7Q5NoP0aza-QM · in Work: [15:58:44.050] stage check: 1 visible (native 1) in Work, live https://example.org/: https://example.org/ · 48-space-pin-open.png · 49-space-pin-left.png |
| 44 | Pin Work's page and switch to Personal: only Personal's page shows | pass | [15:58:49.970] stage check: 1 visible (native 1) in Personal, live https://www.google.com/search?q=weather%20paris&sei=QSgYa-ObMr7Q5NoP0aza-QM: https://www.google.com/search?q=weather%20paris&sei=QSgYa-ObMr7Q5NoP0aza-QM · 50-space-workpin-left.png |
| 45 | A long page, scrolled: a slim bar (at most 6 px) shows over the page at its right edge, with no arrows | pass | bar columns from the edge [5,4,3,2] · 51-scrollbar-page.png |
| 46 | Leave the page alone for two seconds: the bar fades away | pass | columns still differing after idle [] · 52-scrollbar-page-idle.png |
| 47 | Point at the page's edge: the bar comes back wider and a step in from the edge, easy to grab | pass | hover columns [11,10,9,8,7,6,5,4] vs scrolled [5,4,3,2] · 53-scrollbar-page-hover.png |
| 48 | Many tabs in the column, scrolled: its bar shows over the list (no gutter, at most 14 px to grab), then fades after a second | pass | bar width 14, shown True, hidden True · 54-scrollbar-side.png · 55-scrollbar-side-idle.png |
| 49 | Point at the column's bar: it shows again, wider and a step in from the edge | pass | 56-scrollbar-side-hover.png |
| 50 | New Space popup: name it Travel, Enter: the space is made and opened | pass | 57-space-popup.png · 58-space-new.png |
| 51 | The new space's empty tab is not covered by a page from the space you came from | pass | [16:00:18.789] stage shows 0 page(s) in Travel, live blank |
| 52 | Layout Top, pins as rows: tabs run along the top strip with the space icons, the column is gone | pass | 59-layout-top.png |
| 53 | An update that is ready shows as a disc in the strip, just before Settings | pass | update 832..858, settings at 860 · 60-strip-update-ready.png |
| 54 | The top strip has Windows' own window buttons at the top right: minimise, maximise, close, left to right | pass | min 920, max 954, close 988..1020 of a window ending at 1031 · 61-strip-caption-buttons.png |
| 55 | The top strip has Settings and the Library, and no Home or Downloads | pass | TopSettings True, TopLibraryDoor True |
| 56 | With more tabs open along the top the tabs get narrower than their full width, and not narrower than a tab can read | pass | 1 resizes, last: 72px for 10 tabs (172 when there is room) · 62-strip-tabs-narrower.png |
| 57 | With tabs past the strip's width, the plus stays at the strip's right edge, no scrolling to reach it | pass | plus at 798..828, window right 1031 · 63-strip-many-tabs.png |
| 58 | Top strip: click a tab, Shift+click the one two further: the three tabs are selected | pass | 7 tabs found, trace: [16:01:06.934] picked 3 · 64-strip-tabs-picked.png |
| 59 | Pressing the pinned plus opens one more tab | pass | 65-strip-plus-pressed.png |
| 60 | The strip's Settings button opens Settings, where Spaces & Profiles has a section of its own | pass | 66-settings-spaces-section.png |
| 61 | Right-click a space: its menu offers the Studio profile (there is no profile button in the strip) | pass | 67-profile-menu.png |
| 62 | Open the Studio profile: it opens in a window of its own with its own spaces | pass | 2 windows · 68-profile-window.png |
| 63 | A tab left alone for years, with Close tabs left alone set to a day: it is closed into the archive, the other stays | pass | archive.json holds: example.net · 69-archived-on-start.png |
| 64 | search://archive: the Archived Tabs page lists it, with Open and Remove | pass | 70-archive-page.png |
| 65 | Ctrl+Alt+N on a lone page: an empty page opens beside it, the address field ready; example.com loads in it | pass | splits: [2] · 71-split-two.png |
| 66 | Ctrl+Alt+Left: the left page takes the focus ring | pass | 72-split-focus-left.png |
| 67 | Drag the line between the pages: the left one gets narrower, the right one wider | pass | before 0.50/0.50, after 0.24/0.76 · 73-split-resized.png |
| 68 | Alt+click two more tabs: they join the split; four pages share the room | pass | splits: [4] · 74-split-four.png |
| 69 | Ctrl+Alt+N inside a split: the pages come apart and stay as tabs | pass | 75-split-separated.png |
| 70 | Shift+click a link: its page opens over this one in a panel, the page behind dimmed | pass | link found: True, panel with Open as tab: True, browser started:  · 76-peek.png |
| 71 | Esc: the peek goes away | pass | 77-peek-closed.png |
| 72 | Alt+click a link (Settings › Alt+click opens in Split View): the link loads beside the page | pass | splits: [2] · 78-split-link.png |
| 73 | A link from another app, with Little windows on: it opens in a small window, not a tab | pass | small window with Open in Search: True · 79-little-window.png |
| 74 | Snap layouts: asked what is under the pointer over the maximise button, the window says HTMAXBUTTON (9) | pass | over the button: 9, elsewhere: 1 |
| 75 | Quit with two windows (Ctrl+Shift+Q), open Search again: both windows come back, each with its own tabs | pass | windows.json lists one: True, windows open: 2, window session files: 1 · 80-windows-restored.png |
| 76 | Drag a tab from the column onto the middle of another: the two are shown side by side in Split View | pass | splits before 0, after [2] trace: page drop ready / drag hits 135 Border:T@107 Border:T@107 Border:T@107 / drag hits 133 Border:T@107 Border:T@107 Border:T@107 / drag hits 131 Border:T@107 Border:T@107 Border:T@107 / drag hits 129 TextBlock:T@113 Border:T@107 Border:T@107 Border:T@107 / drag hits 127 TextBlock:T@113 Border:T@107 Border:T@107 Border:T@107 / drag hits 127 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 126 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 125 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 124 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 123 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 122 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 121 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 120 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / split by drop Example Domain beside Example Domain / drag ended Move · 81-split-drag-over.png · 82-split-by-drag.png |
| 77 | Drag a tab from the column onto the right of the page: a zone shows the half it will take, and it opens there in Split View | pass | splits [2] trace: [16:03:50.524] page drop ready / [16:03:52.589] page drop over 0 / [16:03:54.814] page drop over 1 / [16:03:57.781] split by page drop Example Domain at 1 of 2 · 83-split-page-drop-over.png · 84-split-page-drop.png |
| 78 | Right-click a tab › Split with New Tab: the tab on the left, the new-tab field in an empty pane on the right | pass | splits [2], tabs 3 → 4 · 85-split-new-tab.png |
| 79 | Type "example" in that field, pick the open tab offered: it comes into the pane, the empty tab is gone | pass | splits [2], tabs 3 → 3, trace: [16:04:08.400] brought Example Domain into the split · 86-split-new-tab-offers.png · 87-split-new-tab-brought.png |
| 80 | Split with New Tab, then Escape with nothing typed: the empty pane goes, the tab is on its own again | pass | splits [], tabs 3 · 88-split-new-tab-escape.png |
| 81 | Click the first tab, Shift+click the third: all three are selected | pass | trace: [16:04:24.174] picked 3 · 89-tabs-picked-range.png |
| 82 | Ctrl+click the second: it is taken out, two stay selected | pass | trace: [16:04:25.662] picked 2 · 90-tabs-picked-ctrl.png |
| 83 | Right-click a selected tab: the menu is for both ("2 Tabs Selected"); Open 2 Tabs in Split View shows them side by side | pass | menu entry found: True, splits [2] · 91-tabs-picked-menu.png · 92-tabs-picked-split.png |
| 84 | Ctrl+click two tabs, drag one of them onto the left of the page: both are carried and open on the left of a split of three | pass | picks: [16:04:38.355] picked 2, splits [3], trace: [16:03:37.287] drag start Example Domain / [16:03:50.499] drag start Example Domain / [16:04:39.941] drag start Example Domain with 1 more / [16:03:57.781] split by page drop Example Domain at 1 of 2 / [16:04:39.958] page drop ready / [16:04:42.819] page drop over 0 / [16:04:46.396] split by page drop Example Domain at 0 of 3 · 93-tabs-picked-drag-over.png · 94-tabs-picked-drag-split.png |
| 85 | Tab menu › Add to Group › New Group, type Research: a heading appears above the tab, the group is saved | pass | groups: [{"id":"bbaa5ad3-3a49-4395-89b9-39fe60440e01","name":"Research","collapsed":false}] · 95-group-new.png |
| 86 | Add the third tab to Research from its menu: two tabs sit under the heading | pass | members: 2 · 96-group-two.png |
| 87 | Click the heading: the group folds to its name and a count | pass | collapsed saved: True, tab rows left: 3 · 97-group-folded.png |
| 88 | Drag a loose tab onto the Research heading: it joins the group | pass | members: 3 · from {X=110,Y=72} to {X=123,Y=69} trace: drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drop on heading / drag ended Move · 98-group-dragging.png · 99-group-drop.png |
| 89 | Pin a tab, its menu › Move to Folder › New Folder, type Work: a folder heading holds the pin | pass | folders: [{"id":"06f1c0c4-2f7e-4d6b-8dc5-394070b994a5","name":"Work","collapsed":false}] · 100-folder-new.png |
| 90 | Right-click the folder › New Folder Inside, type Deep: a folder inside a folder, set further in | pass | folders: [{"id":"06f1c0c4-2f7e-4d6b-8dc5-394070b994a5","name":"Work","collapsed":false},{"id":"781d3ed7-f68e-4597-8d0c-3f8c1b9badfd","name":"Deep","parent":"06f1c0c4-2f7e-4d6b-8dc5-394070b994a5","collapsed":false}] · 101-folder-nested.png |
| 91 | Quit and open again: the group, the folder and the folder inside it are still there | pass | headings found: Research True, Work True, Deep True · 102-groups-restored.png |
| 92 | Ctrl+Shift+S: the column folds away (a still shot straight after, then settled) | pass | column gone: True · 103-column-folding.png · 104-column-folded.png |
| 93 | Ctrl+Shift+S again: the column comes back | pass | 105-column-back.png |
| 94 | Ctrl+Alt+2: the rows of the next space slide in from the side (a still straight after, then settled) | pass | 106-space-swiping.png · 107-space-swiped.png |
| 95 | Ctrl+2: the page dips as the next tab comes up, its row takes the wash (a still straight after, then settled) | pass | 108-tab-switching.png · 109-tab-switched.png |
| 96 | A page asks for your location: a card over the page asks, Allow is kept for that site | pass | card shown: True, kept: {"sites":{"http://localhost:18963":{"Location":0}}} · 110-permission-card.png |
| 97 | Asked again: no card, the kept answer is used | pass | 111-permission-remembered.png |
| 98 | A page asks to show notifications, then sends one: the card names the site and the message | pass | asked: True, shown: True · 112-notification.png |
| 99 | Block trackers on: a page asking for a doubleclick.net address is never sent it | pass | trace: tracker blocked https://doubleclick.net/x |
| 100 | Tab menu › Site Information: the site, how it is connected and what it may use | pass | 113-site-information.png |
| 101 | Settings › Sites lists what the site was allowed | pass | 114-settings-sites.png |
| 102 | Forget takes the answer back | pass | permissions.json: {"sites":{}} |
| 103 | Ctrl+Alt+Shift+C on a page with utm_ and fbclid in its address, pasted into a new tab: only id=7 is left | pass | session: http://localhost:18963/?id=7 · 115-clean-link.png |
| 104 | Type youtube, Tab, cats, Enter: YouTube's own search for cats opens | pass | 116-site-search-chip.png · 117-site-search-result.png |
| 105 | A style kept for localhost (Settings › Sites) is on its pages: the background reads rgb(1, 2, 3) | pass | 118-site-style.png |
| 106 | Ctrl+Alt+Shift+R on an article: reading mode opens with its three paragraphs, the links around it left out | pass | paragraphs: 3 · 119-reading-mode.png |
| 107 | Ctrl+Shift+P on a page with a playing video: it floats in a picture-in-picture window | pass | [16:07:37.238] pip {"result":{"type":"string","value":"opened"}} · 120-picture-in-picture.png |
| 108 | A live folder (pin folder with a feed address): its latest posts fill it a few seconds after launch | pass | feed: http://localhost:18963/feed.xml · 121-live-folder.png |
| 109 | Click a post: its page opens in a new tab | pass | session has /post1: True · 122-live-folder-post.png |
| 110 | Heading menu › New Live Folder Inside…, a site's address (not the feed's): the feed it points to is found and a folder named after it is made | pass | address box: True, folder made: True · 123-live-folder-new.png |
| 111 | A sign-in sent and settled: a card offers to keep the password; Save puts it in the vault, protected, never in the file as written | pass | card: True, kept: True, file shows the password: False, trace: form form.focus sign-in localhost / form form.focus sign-in localhost / form form.submit  localhost / form form.submit  localhost · 124-password-save-card.png |
| 112 | Back on the sign-in: the caret in the box offers the kept account; Fill puts the name and password in through the field's own setter | pass | card: True, page title shows both filled: True · 125-password-fill-card.png |
| 113 | Settings › Passwords: the account is listed; Show (Windows Hello, or straight through where none is set up) reveals the password | pass | listed: True, shown: True · 126-settings-passwords.png |
| 114 | Settings › Passwords › Passkeys reports whether this PC can hold passkeys (the web engine's WebAuthn answers; the signing itself needs a person at Windows Hello) | pass | status: Windows Hello is not set up on this PC; a security key still works. Passkeys are offered in sign-in boxes |
| 115 | Forget removes it from the vault | pass | vault.json: {   "items": [],   "never": [] } |
| 116 | A sign-up's new-password box: a strong password is offered and fills both boxes | pass | card: True, both boxes hold the same 20 characters: True, trace: form form.focus sign-in localhost / password fill done / form form.focus sign-in localhost / form form.focus sign-in localhost / form form.focus sign-in localhost / form form.focus sign-in localhost / form form.focus sign-in localhost / form form.focus new localhost · 127-password-strong.png |
| 117 | A contact form's email box offers your card (Settings › Passwords › My card); Fill puts name, email and postal code in the empty boxes and leaves the one already typed alone | pass | card: True, boxes: True · 128-card-offer.png · 129-card-filled.png |
| 118 | Settings › Import lists Chrome; Import brings over its bookmarks (a folder keeps its name), history and saved passwords; the vault holds the password protected, not as written | pass | sources listed: True, imported: True, folder kept: True, file shows the password: False · 130-import-sources.png · 131-import-chrome.png |
| 119 | The same for Zen (a Firefox-family profile in the roaming folder): its bookmarks come over | pass | bookmark kept: True · 132-import-zen.png |
| 120 | Zen's sidebar comes too: its space is a space here, and the page pinned inside its folder is pinned in that space, in a folder of the same name | pass | space: True, pin in folder: True · 133-import-zen-spaces.png |
| 121 | Sync through a folder: at launch another PC's bookmark, space, pin and setting are here, and this PC's own file is written beside it | pass | bookmark/space/setting: True, pin in the space's session: True, own files written: True · 134-sync-applied.png |
| 122 | Settings › General says who it synced with | pass | status shown: True · 135-sync-settings.png |
| 123 | Settings › Keyboard & Mouse lists the commands with their keys | pass | New Tab listedKey: True · 136-shortcuts-page.png |
| 124 | Click a key: the box waits for the new one | pass | 137-shortcuts-waiting.png |
| 125 | Press Ctrl+Alt+K: New Tab is kept on that key, and the key is not taken as a command meanwhile | pass | shortcuts.json: {"file.newTab":"Ctrl\u002BAlt\u002BK"} · 138-shortcuts-changed.png |
| 126 | Ctrl+T no longer opens a tab; Ctrl+Alt+K does | pass | on Settings before: True, after Ctrl+T: True, after Ctrl+Alt+K: False · 139-shortcuts-works.png |
| 127 | Put every key back: the keys are as they came | pass | shortcuts.json: {} |
| 128 | Hover the tab: a copy-link button sits at the far right of the row, no second address bar above the pages | pass | copy button on row: True · 140-column-address.png |
| 129 | Clicking the tab you are on changes its address right there, no new tab; Copy link copied it | pass | tab titled Sign up: True, copied: True · 141-column-address-edit.png |
| 130 | The tab's right-click menu has Bookmark, Screenshot, Share and Style This Site; Bookmark saves the page | pass | items: True, bookmarked: True · 142-column-actions.png |
| 131 | Take Screenshot from the tab menu: the page is saved to Pictures › Screenshots and a card says so | pass | card: True, file: True · 143-column-screenshot.png |
| 132 | Dragging the column's edge as narrow as it goes: the reload button stays whole with a little space before the next one | pass | column's right button moved from 222 to 214, gap after reload: 4px · 144-column-narrowest.png |
| 133 | The foot has Settings at the right, and Update beside it when one is ready | pass | update at 160, settings at 188 · 145-column-foot.png |
| 134 | Hovering the update button: a small window shows the version and what is different | pass | popup shown: True · 146-update-popup.png |
| 135 | Clicking it downloads the update with a bar filling up | pass | downloading text shown: True · 147-update-downloading.png |
| 136 | When the download is done it says it is ready; a second click would restart | pass | ready text shown: True · 148-update-ready.png |
| 137 | Settings at the foot opens Settings | pass | Settings page shown: True |
| 138 | The Library door in the foot widens the column: a rail of six sections down its left, Spaces first with the space as a card | pass | rail buttons: 6, space card: True, invoked at {X=10,Y=729,Width=26,Height=26}; trace: [16:10:25.344] library spaces · 149-library-spaces.png |
| 139 | History in the rail: the history list shows inside the column, no tab opened | pass | search box shown: True · 150-library-history.png |
| 140 | Downloads in the rail: the downloads list shows inside the column | pass | search box shown: True · 151-library-downloads.png |
| 141 | Bookmarks in the rail: the saved page is listed inside the column | pass | search box shown: True · 152-library-bookmarks.png |
| 142 | The back arrow closes the Library: the column narrows to what it was and the tabs are back | pass | closed: True, reload at 158 then 158 · 153-library-closed.png |
| 143 | Ctrl+Shift+L opens the Library at the section it was left on, and again closes it | pass | opened: True, closed: True |
| 144 | The hide button takes the column away; the pointer at the window's edge brings it back and it leaves again with the pointer | pass | hidden: True, shown from the edge: True, left again: True · 154-column-hidden.png · 155-column-edge.png |
| 145 | Pressing the button while the column is out from the edge keeps it open | pass | still there after the pointer left: True · 156-column-kept.png |
| 146 | An extension kept in Search's folder is loaded: its content script has marked the page's title | pass | tab shows [ext]: True · 157-extension-content-script.png |
| 147 | Ctrl+Shift+E opens the Library at Extensions: the extension is listed with its switch | pass | library at Extensions: True, listed: True · 158-extension-hub.png |
| 148 | Open: the extension's popup appears in a small window | pass | popup text shown: True · 159-extension-popup.png |
| 149 | An address to a .crx in the box, Add: the package is downloaded, unpacked and listed | pass | listed: True · 160-extension-added.png |
| 150 | A Chrome Web Store link in the box, Add: the real store's package is downloaded, unpacked and listed | pass | listed · 161-extension-store.png |
| 151 | The switch turns an extension off | pass | kept as off: True · 162-extension-off.png |
| 152 | Remove takes the extension and its folder away | pass | gone: True; folders left: seeded0001 · 163-extension-removed.png |
| 153 | Settings › Privacy › Proxy set to a server of its own: a page for a name that exists nowhere loads through it | pass | the proxy saw: GET http://proxy-probe.test/ HTTP/1.1 / GET http://proxy-probe.test/favicon.ico HTTP/1.1 · 164-proxy.png |
| 154 | Settings › Privacy › Proxy › User name and Password typed: the name is vaulted in prefs, the password protected in its own file and nowhere else | pass | settings has the fields: True, protected file: True · 165-proxy-credentials.png |
| 155 | A proxy that answers 407: Search signs in with the kept name and password, and the page loads | pass | the proxy saw: asked who / signed in · 166-proxy-signed-in.png |
| 156 | A site that asks for a certificate: a card lists yours, Continue sends it, and the site sees it | pass | card: True, server saw the certificate: True, page shows it: True · 167-client-certificate-card.png · 168-client-certificate-sent.png |
| 157 | Crash log is empty | pass |  |
