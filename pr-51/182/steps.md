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
| 21 | Settings › Appearance › New tab background: a GIF chosen in the file dialog plays behind the empty tab's orb and field | pass | dialog True, chosen True, named in Settings True, 12 frames True ([23:45:41.996] backdrop shown: 12 frame(s), 480x300), visible True, picture pixels 2400, pixels that moved 2232 · 22-settings-new-tab-background.png · 23-new-tab-background-gif.png |
| 22 | Remove takes the background away: the empty tab is plain again and the copy in the data folder is deleted | pass | remove found True, bgRemoved True, bgGone True, file deleted True · 24-new-tab-background-bgRemoved.png |
| 23 | Type http://example.com: it loads over https:// | pass | 25-https-upgrade.png |
| 24 | Type http://httpforever.com (no https there): it still loads, as written | pass | tab url: http://httpforever.com/ · 26-https-fallback.png |
| 25 | Open a link to a zip: it downloads to the Downloads folder and the downloads card floats up | pass | 1 file(s) in C:\Users\runneradmin\Downloads · 27-download-float.png |
| 26 | Ctrl+N: a second window opens | pass | 2 windows · 28-new-window.png |
| 27 | Close the second window: the first stays | pass | 29-back-to-first.png |
| 28 | Start Search again with a link: the running one opens it, no second copy stays | pass | 30-one-copy.png |
| 29 | Alt+F4: the window closes and the session is saved | pass | {"tabs":[{"url":"https://www.google.com/search?q=weather%20paris\u0026sei=43Mka5ejK4aoptQPmKSV4Qg","title":"weather paris - Google Search","pinId":"61798c4f-9cb |
| 30 | Open Search again: pinned page and tabs come back, pin keeps its icon | pass | pin saved: True, icons cached: True · 31-restored.png |
| 31 | Spaces on: the foot shows the space icons, Personal selected | pass | 32-spaces-strip.png |
| 32 | The foot has the Library at the left, Settings at the right, and the space you are in centred between them | pass | library ends 46, Personal centred at 127 (middle 126), settings starts 206 · 33-foot-centred.png |
| 33 | Ctrl+Alt+2: the foot's spaces slide so Work is in the middle | pass | library ends 46, Work centred at 127 (middle 126), settings starts 206 · 34-foot-work-centred.png |
| 34 | Ctrl+Alt+2: the Work space opens with its own empty row; a page opened there loads | pass | 35-space-work.png |
| 35 | Ctrl+Alt+1: back to Personal with its own tabs (the search, the pin) while Work's file holds only its own page | pass | 36-space-personal.png |
| 36 | Settings open in Personal, then Ctrl+Alt+2: Work shows only its own page, Settings does not stay on top | pass | [23:47:16.440] stage shows 1 page(s) in Work, live https://example.org/ · 37-space-settings-open.png · 38-space-settings-left.png |
| 37 | Ctrl+Alt+1: back in Personal, its Settings page is there again and alone | pass | [23:47:19.888] stage shows 1 page(s) in Personal, live search://settings/appearance · 39-space-settings-back.png |
| 38 | Split View of two pages in Personal, then click Work in the foot: Work shows only its own page, neither split page stays on top | pass | in Personal: [23:47:32.992] stage check: 2 visible (native 2) in Personal, live https://example.com/: https://example.net/ + https://example.com/ · in Work: [23:47:39.006] stage check: 1 visible (native 1) in Work, live https://example.org/: https://example.org/ · 40-space-split-open.png · 41-space-split-left.png |
| 39 | Ctrl+Alt+1: back in Personal, the split's two pages are there again, side by side | pass | [23:47:41.605] stage check: 2 visible (native 2) in Personal, live https://example.com/: https://example.net/ + https://example.com/ · 42-space-split-back.png |
| 40 | A split in each space: Ctrl+Alt+1 from Work's split shows Personal's two pages only | pass | in Work: [23:47:50.866] stage check: 2 visible (native 2) in Work, live https://example.com/#work: https://example.org/ + https://example.com/#work · in Personal: [23:47:56.863] stage check: 2 visible (native 2) in Personal, live https://example.com/: https://example.net/ + https://example.com/ · 43-space-split-to-split.png |
| 41 | History page open in Personal, then Ctrl+Alt+2: Work shows only its own page, History does not stay on top | pass | [23:48:14.351] stage check: 1 visible (native 1) in Work, live https://example.org/: https://example.org/ · 44-space-history-open.png · 45-space-history-left.png |
| 42 | Downloads page open in Personal, then Ctrl+Alt+2: Work shows only its own page, Downloads does not stay on top | pass | [23:48:25.150] stage check: 1 visible (native 1) in Work, live https://example.org/: https://example.org/ · 46-space-downloads-open.png · 47-space-downloads-left.png |
| 43 | Click Personal's pin, then Ctrl+Alt+2: Work shows only its own page, the pinned page does not stay on top | pass | on the pin: [23:48:32.039] stage check: 1 visible (native 1) in Personal, live https://www.google.com/search?q=weather%20paris&sei=43Mka5ejK4aoptQPmKSV4Qg: https://www.google.com/search?q=weather%20paris&sei=43Mka5ejK4aoptQPmKSV4Qg · in Work: [23:48:35.039] stage check: 1 visible (native 1) in Work, live https://example.org/: https://example.org/ · 48-space-pin-open.png · 49-space-pin-left.png |
| 44 | Pin Work's page and switch to Personal: only Personal's page shows | pass | [23:48:40.964] stage check: 1 visible (native 1) in Personal, live https://www.google.com/search?q=weather%20paris&sei=43Mka5ejK4aoptQPmKSV4Qg: https://www.google.com/search?q=weather%20paris&sei=43Mka5ejK4aoptQPmKSV4Qg · 50-space-workpin-left.png |
| 45 | A long page, scrolled: a slim bar (at most 6 px) shows over the page at its right edge, with no arrows | pass | bar columns from the edge [5,4,3,2] · 51-scrollbar-page.png |
| 46 | Leave the page alone for two seconds: the bar fades away | pass | columns still differing after idle [] · 52-scrollbar-page-idle.png |
| 47 | Point at the page's edge: the bar comes back wider and a step in from the edge, easy to grab | pass | hover columns [11,10,9,8,7,6,5,4] vs scrolled [5,4,3,2] · 53-scrollbar-page-hover.png |
| 48 | Many tabs in the column, scrolled: its bar shows over the list (no gutter, at most 14 px to grab), then fades after a second | pass | bar width 14, shown True, hidden True · 54-scrollbar-side.png · 55-scrollbar-side-idle.png |
| 49 | Point at the column's bar: it shows again, wider and a step in from the edge | pass | 56-scrollbar-side-hover.png |
| 50 | Scroll the column's list up until the tab you are on is out of sight: a pill with its icon and a down arrow springs out at the foot of the list, centred | **FAIL** | shown down: False, pill , list {X=10,Y=106,Width=232,Height=540} · 57-jump-pill.png |
| 51 | Rest the pointer on the pill: "Scroll to tab" opens beside the icon | **FAIL** | width 0 → 0 · 58-jump-pill-open.png |
| 52 | Press the pill: the list scrolls back to the tab you are on and the pill goes away | **FAIL** | hidden again: False · 59-jump-pill-back.png |
| 53 | A new tab while the list is scrolled away: the list follows it to the end, and no pill is left behind | **FAIL** | pill back after scrolling away: False, last pill line: [23:49:54.964] jump pill hidden · 60-jump-pill-new-tab.png |
| 54 | New Space popup: name it Travel, Enter: the space is made and opened | pass | 61-space-popup.png · 62-space-new.png |
| 55 | The new space's empty tab is not covered by a page from the space you came from | pass | [23:50:25.751] stage shows 0 page(s) in Travel, live blank |
| 56 | Layout Top, pins as rows: tabs run along the top strip with the space icons, the column is gone | pass | 63-layout-top.png |
| 57 | An update that is ready shows as a disc in the strip, just before Settings | pass | update 832..858, settings at 860 · 64-strip-update-ready.png |
| 58 | The top strip has Windows' own window buttons at the top right: minimise, maximise, close, left to right | pass | min 920, max 954, close 988..1020 of a window ending at 1031 · 65-strip-caption-buttons.png |
| 59 | The top strip has Settings and the Library, and no Home or Downloads | pass | TopSettings True, TopLibraryDoor True |
| 60 | With more tabs open along the top the tabs get narrower than their full width, and not narrower than a tab can read | pass | 1 resizes, last: 72px for 10 tabs (172 when there is room) · 66-strip-tabs-narrower.png |
| 61 | With tabs past the strip's width, the plus stays at the strip's right edge, no scrolling to reach it | pass | plus at 798..828, window right 1031 · 67-strip-many-tabs.png |
| 62 | Top strip: click a tab, Shift+click the one two further: the three tabs are selected | pass | 7 tabs found, trace: [23:51:13.928] picked 3 · 68-strip-tabs-picked.png |
| 63 | Pressing the pinned plus opens one more tab | pass | 69-strip-plus-pressed.png |
| 64 | The strip's Settings button opens Settings, where Spaces & Profiles has a section of its own | pass | 70-settings-spaces-section.png |
| 65 | Right-click a space: its menu offers the Studio profile (there is no profile button in the strip) | pass | 71-profile-menu.png |
| 66 | Open the Studio profile: it opens in a window of its own with its own spaces | pass | 2 windows · 72-profile-window.png |
| 67 | A tab left alone for years, with Close tabs left alone set to a day: it is closed into the archive, the other stays | pass | archive.json holds: example.net · 73-archived-on-start.png |
| 68 | search://archive: the Archived Tabs page lists it, with Open and Remove | pass | 74-archive-page.png |
| 69 | Ctrl+Alt+N on a lone page: an empty page opens beside it, the address field ready; example.com loads in it | pass | splits: [2] · 75-split-two.png |
| 70 | Ctrl+Alt+Left: the left page takes the focus ring | pass | 76-split-focus-left.png |
| 71 | Drag the line between the pages: the left one gets narrower, the right one wider | pass | before 0.50/0.50, after 0.24/0.76 · 77-split-resized.png |
| 72 | Alt+click two more tabs: they join the split; four pages share the room | pass | splits: [4] · 78-split-four.png |
| 73 | Ctrl+Alt+N inside a split: the pages come apart and stay as tabs | pass | 79-split-separated.png |
| 74 | Shift+click a link: its page opens over this one in a panel, the page behind dimmed | pass | link found: True, panel with Open as tab: True, browser started:  · 80-peek.png |
| 75 | Esc: the peek goes away | pass | 81-peek-closed.png |
| 76 | Alt+click a link (Settings › Alt+click opens in Split View): the link loads beside the page | pass | splits: [2] · 82-split-link.png |
| 77 | A link from another app, with Little windows on: it opens in a small window, not a tab | pass | small window with Open in Search: True · 83-little-window.png |
| 78 | Snap layouts: asked what is under the pointer over the maximise button, the window says HTMAXBUTTON (9) | pass | over the button: 9, elsewhere: 1 |
| 79 | Quit with two windows (Ctrl+Shift+Q), open Search again: both windows come back, each with its own tabs | pass | windows.json lists one: True, windows open: 2, window session files: 1 · 84-windows-restored.png |
| 80 | Drag a tab from the column onto the middle of another: the two are shown side by side in Split View | pass | splits before 0, after [2] trace: page drop ready / drag hits 135 Border:T@107 Border:T@107 Border:T@107 / drag hits 133 Border:T@107 Border:T@107 Border:T@107 / drag hits 131 Border:T@107 Border:T@107 Border:T@107 / drag hits 129 TextBlock:T@113 Border:T@107 Border:T@107 Border:T@107 / drag hits 127 TextBlock:T@113 Border:T@107 Border:T@107 Border:T@107 / drag hits 127 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 126 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 125 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 124 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 123 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 122 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 121 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / drag hits 120 TextBlock:T@112 Border:T@108 Border:T@108 Border:T@107 / split by drop Example Domain beside Example Domain / drag ended Move · 85-split-drag-over.png · 86-split-by-drag.png |
| 81 | Drag a tab from the column onto the right of the page: a zone shows the half it will take, and it opens there in Split View | pass | splits [2] trace: [23:53:58.380] page drop ready / [23:54:00.445] page drop over 0 / [23:54:02.734] page drop over 1 / [23:54:05.651] split by page drop Example Domain at 1 of 2 · 87-split-page-drop-over.png · 88-split-page-drop.png |
| 82 | Right-click a tab › Split with New Tab: the tab on the left, the new-tab field in an empty pane on the right | pass | splits [2], tabs 3 → 4 · 89-split-new-tab.png |
| 83 | Type "example" in that field, pick the open tab offered: it comes into the pane, the empty tab is gone | pass | splits [2], tabs 3 → 3, trace: [23:54:16.229] brought Example Domain into the split · 90-split-new-tab-offers.png · 91-split-new-tab-brought.png |
| 84 | Split with New Tab, then Escape with nothing typed: the empty pane goes, the tab is on its own again | pass | splits [], tabs 3 · 92-split-new-tab-escape.png |
| 85 | Click the first tab, Shift+click the third: all three are selected | pass | trace: [23:54:31.937] picked 3 · 93-tabs-picked-range.png |
| 86 | Ctrl+click the second: it is taken out, two stay selected | pass | trace: [23:54:33.387] picked 2 · 94-tabs-picked-ctrl.png |
| 87 | Right-click a selected tab: the menu is for both ("2 Tabs Selected"); Open 2 Tabs in Split View shows them side by side | pass | menu entry found: True, splits [2] · 95-tabs-picked-menu.png · 96-tabs-picked-split.png |
| 88 | Ctrl+click two tabs, drag one of them onto the left of the page: both are carried and open on the left of a split of three | pass | picks: [23:54:46.043] picked 2, splits [3], trace: [23:53:45.128] drag start Example Domain / [23:53:58.358] drag start Example Domain / [23:54:47.615] drag start Example Domain with 1 more / [23:54:05.651] split by page drop Example Domain at 1 of 2 / [23:54:47.632] page drop ready / [23:54:50.506] page drop over 0 / [23:54:54.086] split by page drop Example Domain at 0 of 3 · 97-tabs-picked-drag-over.png · 98-tabs-picked-drag-split.png |
| 89 | Tab menu › Add to Group › New Group, type Research: a heading appears above the tab, the group is saved | pass | groups: [{"id":"ad171ee9-39c8-449f-9a2d-0450b433bffd","name":"Research","collapsed":false}] · 99-group-new.png |
| 90 | Add the third tab to Research from its menu: two tabs sit under the heading | pass | members: 2 · 100-group-two.png |
| 91 | Click the heading: the group folds to its name and a count | pass | collapsed saved: True, tab rows left: 3 · 101-group-folded.png |
| 92 | Drag a loose tab onto the Research heading: it joins the group | pass | members: 3 · from {X=110,Y=72} to {X=123,Y=69} trace: drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drag hits 153 TextBoxView:H@137 Grid:H@137 ScrollViewer:H@137 Border:H@137 TextBlock:H@141 Border:H@137 / drag over heading / drop on heading / drag ended Move · 102-group-dragging.png · 103-group-drop.png |
| 93 | Pin a tab, its menu › Move to Folder › New Folder, type Work: a folder heading holds the pin | pass | folders: [{"id":"10c0f79c-90e1-4112-8e2b-300fe062ed02","name":"Work","collapsed":false}] · 104-folder-new.png |
| 94 | Right-click the folder › New Folder Inside, type Deep: a folder inside a folder, set further in | pass | folders: [{"id":"10c0f79c-90e1-4112-8e2b-300fe062ed02","name":"Work","collapsed":false},{"id":"876e7173-31c7-4f86-9397-d2e1876ec75f","name":"Deep","parent":"10c0f79c-90e1-4112-8e2b-300fe062ed02","collapsed":false}] · 105-folder-nested.png |
| 95 | Quit and open again: the group, the folder and the folder inside it are still there | pass | headings found: Research True, Work True, Deep True · 106-groups-restored.png |
| 96 | Ctrl+Shift+S: the column folds away (a still shot straight after, then settled) | pass | column gone: True · 107-column-folding.png · 108-column-folded.png |
| 97 | Ctrl+Shift+S again: the column comes back | pass | 109-column-back.png |
| 98 | Ctrl+Alt+2: the rows of the next space slide in from the side (a still straight after, then settled) | pass | 110-space-swiping.png · 111-space-swiped.png |
| 99 | Ctrl+2: the page dips as the next tab comes up, its row takes the wash (a still straight after, then settled) | pass | 112-tab-switching.png · 113-tab-switched.png |
| 100 | A page asks for your location: a card over the page asks, Allow is kept for that site | pass | card shown: True, kept: {"sites":{"http://localhost:18975":{"Location":0}}} · 114-permission-card.png |
| 101 | Asked again: no card, the kept answer is used | pass | 115-permission-remembered.png |
| 102 | A page asks to show notifications, then sends one: the card names the site and the message | pass | asked: True, shown: True · 116-notification.png |
| 103 | Block trackers on: a page asking for a doubleclick.net address is never sent it | pass | trace: tracker blocked https://doubleclick.net/x |
| 104 | Tab menu › Site Information: the site, how it is connected and what it may use | pass | 117-site-information.png |
| 105 | Settings › Sites lists what the site was allowed | pass | 118-settings-sites.png |
| 106 | Forget takes the answer back | pass | permissions.json: {"sites":{}} |
| 107 | Ctrl+Alt+Shift+C on a page with utm_ and fbclid in its address, pasted into a new tab: only id=7 is left | pass | session: http://localhost:18975/?id=7 · 119-clean-link.png |
| 108 | Type youtube, Tab, cats, Enter: YouTube's own search for cats opens | pass | 120-site-search-chip.png · 121-site-search-result.png |
| 109 | A style kept for localhost (Settings › Sites) is on its pages: the background reads rgb(1, 2, 3) | pass | 122-site-style.png |
| 110 | Ctrl+Alt+Shift+R on an article: reading mode opens with its three paragraphs, the links around it left out | pass | paragraphs: 3 · 123-reading-mode.png |
| 111 | Ctrl+Shift+P on a page with a playing video: it floats in a picture-in-picture window | pass | [23:57:44.952] pip {"result":{"type":"string","value":"opened"}} · 124-picture-in-picture.png |
| 112 | A live folder (pin folder with a feed address): its latest posts fill it a few seconds after launch | pass | feed: http://localhost:18975/feed.xml · 125-live-folder.png |
| 113 | Click a post: its page opens in a new tab | pass | session has /post1: True · 126-live-folder-post.png |
| 114 | Heading menu › New Live Folder Inside…, a site's address (not the feed's): the feed it points to is found and a folder named after it is made | pass | address box: True, folder made: True · 127-live-folder-new.png |
| 115 | A sign-in sent and settled: a card offers to keep the password; Save puts it in the vault, protected, never in the file as written | pass | card: True, kept: True, file shows the password: False, trace: form form.focus sign-in localhost / form form.focus sign-in localhost / form form.submit  localhost / form form.submit  localhost · 128-password-save-card.png |
| 116 | Back on the sign-in: the caret in the box offers the kept account; Fill puts the name and password in through the field's own setter | pass | card: True, page title shows both filled: True · 129-password-fill-card.png |
| 117 | Settings › Passwords: the account is listed; Show (Windows Hello, or straight through where none is set up) reveals the password | pass | listed: True, shown: True · 130-settings-passwords.png |
| 118 | Settings › Passwords › Passkeys reports whether this PC can hold passkeys (the web engine's WebAuthn answers; the signing itself needs a person at Windows Hello) | pass | status: Windows Hello is not set up on this PC; a security key still works. Passkeys are offered in sign-in boxes |
| 119 | Forget removes it from the vault | pass | vault.json: {   "items": [],   "never": [] } |
| 120 | A sign-up's new-password box: a strong password is offered and fills both boxes | pass | card: True, both boxes hold the same 20 characters: True, trace: form form.focus sign-in localhost / password fill done / form form.focus sign-in localhost / form form.focus sign-in localhost / form form.focus sign-in localhost / form form.focus sign-in localhost / form form.focus sign-in localhost / form form.focus new localhost · 131-password-strong.png |
| 121 | A contact form's email box offers your card (Settings › Passwords › My card); Fill puts name, email and postal code in the empty boxes and leaves the one already typed alone | pass | card: True, boxes: True · 132-card-offer.png · 133-card-filled.png |
| 122 | Settings › Import lists Chrome; Import brings over its bookmarks (a folder keeps its name), history and saved passwords; the vault holds the password protected, not as written | pass | sources listed: True, imported: True, folder kept: True, file shows the password: False · 134-import-sources.png · 135-import-chrome.png |
| 123 | The same for Zen (a Firefox-family profile in the roaming folder): its bookmarks come over | pass | bookmark kept: True · 136-import-zen.png |
| 124 | Zen's sidebar comes too: its space is a space here, and the page pinned inside its folder is pinned in that space, in a folder of the same name | pass | space: True, pin in folder: True · 137-import-zen-spaces.png |
| 125 | Sync through a folder: at launch another PC's bookmark, space, pin and setting are here, and this PC's own file is written beside it | pass | bookmark/space/setting: True, pin in the space's session: True, own files written: True · 138-sync-applied.png |
| 126 | Settings › General says who it synced with | pass | status shown: True · 139-sync-settings.png |
| 127 | Settings › Keyboard & Mouse lists the commands with their keys | pass | New Tab listedKey: True · 140-shortcuts-page.png |
| 128 | Click a key: the box waits for the new one | pass | 141-shortcuts-waiting.png |
| 129 | Press Ctrl+Alt+K: New Tab is kept on that key, and the key is not taken as a command meanwhile | pass | shortcuts.json: {"file.newTab":"Ctrl\u002BAlt\u002BK"} · 142-shortcuts-changed.png |
| 130 | Ctrl+T no longer opens a tab; Ctrl+Alt+K does | pass | on Settings before: True, after Ctrl+T: True, after Ctrl+Alt+K: False · 143-shortcuts-works.png |
| 131 | Put every key back: the keys are as they came | pass | shortcuts.json: {} |
| 132 | Hover the tab: a copy-link button sits at the far right of the row, no second address bar above the pages | pass | copy button on row: True · 144-column-address.png |
| 133 | Clicking the tab you are on changes its address right there, no new tab; Copy link copied it | pass | tab titled Sign up: True, copied: True · 145-column-address-edit.png |
| 134 | The tab's right-click menu has Bookmark, Screenshot, Share and Style This Site; Bookmark saves the page | pass | items: True, bookmarked: True · 146-column-actions.png |
| 135 | Take Screenshot from the tab menu: the page is saved to Pictures › Screenshots and a card says so | pass | card: True, file: True · 147-column-screenshot.png |
| 136 | The screenshot went into the Trove by itself, sorted under Screenshots | pass | kept: True · trace: [00:00:10.300] trove saved screenshot "Sign up" under Screenshots |
| 137 | The tab's right-click menu has Save to Trove; it keeps the page | pass | item: True, kept: True · 148-trove-tab-menu.png |
| 138 | Right-click on the page: Save Page to Trove is the menu's first item and keeps it | pass | saved: True · [00:00:13.970] trove menu Save Page to Trove / [00:00:15.471] trove saved link "Sign up" under Localhost · 149-trove-page-menu.png |
| 139 | Hovering the Trove's door lights it up, plays its tiles, and the newest things rise over the bottom of the tabs (at most four) | pass | lit: True, stack: True, rows: 2 · 150-trove-hover.png |
| 140 | Moving away: the stack sinks back and the tabs come back whole | pass | hidden: True · 151-trove-hover-gone.png |
| 141 | Dragging the column's edge as narrow as it goes: the reload button stays whole with a little space before the next one | pass | column's right button moved from 232 to 224, gap after reload: 4px · 152-column-narrowest.png |
| 142 | The foot has Settings at the right, and Update beside it when one is ready | pass | update at 170, settings at 198 · 153-column-foot.png |
| 143 | Hovering the update button: a small window shows the version and what is different | pass | popup shown: True · 154-update-popup.png |
| 144 | Clicking it downloads the update with a bar filling up | pass | downloading text shown: True · 155-update-downloading.png |
| 145 | When the download is done it says it is ready; a second click would restart | pass | ready text shown: True · 156-update-ready.png |
| 146 | Settings at the foot opens Settings | pass | Settings page shown: True |
| 147 | The Trove door opens the Trove first: what was kept, as cards under topics (Screenshots among them) | pass | trove shown: True, screenshot card: True · 157-trove-open.png |
| 148 | The Trove door in the foot widens the column: a rail of seven sections down its left, Spaces with the space as a card | pass | rail buttons: 7, space card: True, invoked at {X=10,Y=729,Width=26,Height=26}; trace: [00:00:39.429] library trove · 158-library-spaces.png |
| 149 | History in the rail: the history list shows inside the column, no tab opened | pass | search box shown: True · 159-library-history.png |
| 150 | Downloads in the rail: the downloads list shows inside the column | pass | search box shown: True · 160-library-downloads.png |
| 151 | Bookmarks in the rail: the saved page is listed inside the column | pass | search box shown: True · 161-library-bookmarks.png |
| 152 | The back arrow closes the Library: the column narrows to what it was and the tabs are back | pass | closed: True, reload at 158 then 158 · 162-library-closed.png |
| 153 | Ctrl+Shift+L opens the Library at the section it was left on, and again closes it | pass | opened: True, closed: True |
| 154 | The hide button takes the column away; the pointer at the window's edge brings it back and it leaves again with the pointer | pass | hidden: True, shown from the edge: True, left again: True · 163-column-hidden.png · 164-column-edge.png |
| 155 | Pressing the button while the column is out from the edge keeps it open | pass | still there after the pointer left: True · 165-column-kept.png |
| 156 | An extension kept in Search's folder is loaded: its content script has marked the page's title | pass | tab shows [ext]: True · 166-extension-content-script.png |
| 157 | Ctrl+Shift+E opens the Library at Extensions: the extension is listed with its switch | pass | library at Extensions: True, listed: True · 167-extension-hub.png |
| 158 | Open: the extension's popup appears in a small window | pass | popup text shown: True · 168-extension-popup.png |
| 159 | An address to a .crx in the box, Add: the package is downloaded, unpacked and listed | pass | listed: True · 169-extension-added.png |
| 160 | A Chrome Web Store link in the box, Add: the real store's package is downloaded, unpacked and listed | **FAIL** | not listed; page says:  · 170-extension-store.png |
| 161 | The switch turns an extension off | pass | kept as off: True · 171-extension-off.png |
| 162 | Remove takes the extension and its folder away | pass | gone: True; folders left:  · 172-extension-removed.png |
| 163 | Settings › Privacy › Proxy set to a server of its own: a page for a name that exists nowhere loads through it | pass | the proxy saw: GET http://proxy-probe.test/ HTTP/1.1 / GET http://proxy-probe.test/favicon.ico HTTP/1.1 · 173-proxy.png |
| 164 | Settings › Privacy › Proxy › User name and Password typed: the name is vaulted in prefs, the password protected in its own file and nowhere else | pass | settings has the fields: True, protected file: True · 174-proxy-credentials.png |
| 165 | A proxy that answers 407: Search signs in with the kept name and password, and the page loads | pass | the proxy saw: asked who / signed in / signed in · 175-proxy-signed-in.png |
| 166 | A site that asks for a certificate: a card lists yours, Continue sends it, and the site sees it | pass | card: True, server saw the certificate: True, page shows it: True · 176-client-certificate-card.png · 177-client-certificate-sent.png |
| 167 | Crash log is empty | pass |  |
