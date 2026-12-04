// Nookpad language: shared by the phone panel and the computer's pages (dashboard, settings).
// The panel's own texts are Malay, so they are the keys: English (EN) is looked up by the Malay text, and a few messages
// the agent sends in English are looked up in MS. Anything without an entry stays as it is. Add a language by adding a
// LANGUAGES row and a dictionary.
(function () {
  'use strict';
  var LANGUAGES = [
    { code: 'ms', name: 'Bahasa Melayu', locale: 'ms-MY' },
    { code: 'en', name: 'English', locale: 'en-GB' }
  ];
  var KEY = 'nookpad-lang';

  // Malay → English. A function value takes the argument given to tr() (a count, say).
  var EN = {
    // ---- panel: connection, pairing in a phone's browser
    'Bersambung': 'Connected', 'Menyambung…': 'Connecting…',
    'Tak bersambung · tekan untuk pair': 'Not connected · tap to pair', 'Tak bersambung dengan komputer': 'Not connected to the computer',
    'Komputer tak kenal telefon ni lagi. Pair semula.': 'The computer no longer knows this phone. Pair again.',
    'Mencari komputer…': 'Looking for the computer…', 'Buka macam app: ': 'Open it like an app: ',
    'tekan Share (kotak dengan anak panah) › Add to Home Screen, kemudian buka Nookpad dari Home Screen dan pair di sana. Pair di sini cuma untuk Safari.': 'tap Share (the box with an arrow) › Add to Home Screen, then open Nookpad from the Home Screen and pair there. Pairing here only works in Safari.',
    'Di komputer, buka page Nookpad dan tekan "Pair dengan PIN". Taip PIN tu di sini:': 'On the computer, open the Nookpad page and press "Pair with PIN". Type the PIN here:',
    'PIN 6 digit': '6-digit PIN', 'Komputer: ': 'Computer: ', 'Kod semakan: ': 'Check code: ',
    ' (mesti sama dengan page Nookpad di komputer)': ' (must match the Nookpad page on the computer)',
    'Tak dapat sambung ke komputer. Pastikan Wi-Fi sama.': 'Could not reach the computer. Make sure you are on the same Wi-Fi.',
    'PIN salah atau dah tamat. PIN cuma sah 2 minit; minta PIN baru di komputer.': 'Wrong or expired PIN. A PIN works for 2 minutes; ask the computer for a new one.',
    'Tak berjaya (': 'Failed (',
    // ---- panel: PC and music
    'Rangkaian': 'Network', 'Tiada bacaan': 'No reading', 'Muzik': 'Music', 'Tiada yang dimainkan': 'Nothing playing',
    'Mainkan lagu di komputer': 'Play something on the computer', 'Lagu sebelum': 'Previous track', 'Main atau jeda': 'Play or pause',
    'Lagu seterusnya': 'Next track', 'Jeda': 'Pause', 'Main': 'Play', 'Tak dapat': 'Could not', 'Tak dapat hantar arahan ke komputer': 'Could not send the command to the computer',
    'Page ni kosong. Tambah widget di dashboard komputer.': 'This page is empty. Add widgets in the dashboard on the computer.',
    // ---- panel: windows
    'Memuatkan…': 'Loading…', 'Tak tersedia': 'Not available', 'Tiada monitor dijumpai.': 'No monitors found.', 'Tiada window': 'No windows',
    'Tak nampak di skrin': 'Not on screen', 'minimize': 'minimized', 'hide': 'hidden', 'desktop lain': 'other desktop',
    'Keluar ': 'Quit ', 'Keluar app?': 'Quit app?', 'Keluar…': 'Quitting…', 'Memaksa…': 'Forcing…', 'Paksa keluar?': 'Force quit?',
    ' masih terbuka (mungkin tanya nak save di komputer). Tekan Paksa keluar untuk tutup terus.': ' is still open (it may be asking to save on the computer). Tap Force quit to close it now.',
    ' dah ditutup': ' was closed', 'Tak dapat keluar app': 'Could not quit the app', 'Tak dapat pindah window': 'Could not move the window',
    'Tak dapat bawa window ke depan': 'Could not bring the window to the front',
    'Ke kiri': 'Left', 'Ke kanan': 'Right',
    // ---- panel: tabs
    'Tiada window browser dibuka.': 'No browser windows are open.', ' tab': function (n) { return n === 1 ? ' tab' : ' tabs'; },
    'Tutup tab ': 'Close tab ', 'Tak dapat buka tab': 'Could not open the tab', 'Tak dapat tutup tab': 'Could not close the tab',
    // ---- panel: AI
    'Sesi 5 jam': '5-hour session', 'Mingguan': 'Weekly', 'Mingguan · ': 'Weekly · ', '5j': '5h', 'Mgg': 'Wk',
    'Reset sekarang': 'Resets now', ' · pukul ': ' · at ', 'Reset dalam ': 'Resets in ', 'Reset ': 'Resets ', 'Tiada had dilaporkan.': 'No limits reported.',
    'Disemak ': 'Checked ', 'Extra usage hidup · ': 'Extra usage on · ',
    // ---- dashboard (layout.html)
    'Tiada telefon bersambung': 'No phone connected', 'Batal perubahan': 'Discard changes', 'Simpan': 'Save',
    'Bahagian': 'Sections', 'Page': 'Pages', 'Rupa': 'Look', 'Peranti': 'Devices', 'Pair telefon': 'Pair a phone', 'tetapan': 'settings',
    'Setiap page ialah grid 12 × 6. Pilih page di kiri, susun widget di atas telefon di bawah, dan simpan. Di telefon, swipe atas/bawah atau tekan rail di kanan untuk tukar page.': 'Each page is a 12 × 6 grid. Pick a page on the left, arrange its widgets on the phone below, and save. On the phone, swipe up or down, or tap the rail on the right, to change page.',
    'Nama page': 'Page name', 'Ditunjuk': 'Shown', 'Naikkan page': 'Move page up', 'Turunkan page': 'Move page down',
    'Kosongkan': 'Clear', 'Buang page': 'Delete page', 'Paparan': 'View', 'Susun': 'Arrange', 'Pratonton langsung': 'Live preview', 'Grid page': 'Page grid',
    'Buang': 'Remove', 'Lajur': 'Column', 'Baris': 'Row', 'Lebar': 'Width', 'Tinggi': 'Height',
    'Tiada widget dipilih': 'No widget selected', 'Klik widget di atas telefon untuk ubah kedudukan dan saiznya, atau tambah widget dari senarai sebelah.': 'Click a widget on the phone to change its place and size, or add one from the list beside it.',
    'Tambah widget': 'Add a widget', 'Cari widget…': 'Search widgets…', 'Cari widget': 'Search widgets',
    'Bahan dan bucu kad, warna, dan latar belakang. Pratonton di sebelah ikut perubahan terus; telefon berubah bila kau simpan.': 'Card material and corners, colours and the background. The preview beside it follows every change; the phone changes when you save.',
    'Kad': 'Cards', 'Bahan': 'Material', 'Bahan kad': 'Card material', 'Bucu': 'Corners', 'Bucu kad': 'Card corners', 'Warna': 'Colours',
    'Latar belakang': 'Background', 'Jenis': 'Type', 'Pertama': 'First', 'Kedua': 'Second', 'Gambar': 'Picture', 'Pilih gambar…': 'Choose a picture…',
    'Set semula semua ke asal': 'Reset everything to the original',
    'Telefon dan browser yang guna panel ni.': 'Phones and browsers that use this panel.',
    'Semua telefon kongsi satu kunci, jadi ✕ cuma buang peranti dari senarai (ia muncul semula bila bersambung lagi). Untuk putuskan semua telefon, guna': 'All phones share one key, so ✕ only takes a device off the list (it comes back when it connects again). To disconnect every phone, use',
    'Lupakan semua telefon': 'Forget all phones', 'Bahasa': 'Language', 'Ikut sistem': 'Follow system',
    'Sistem': 'System', 'Media': 'Media', 'Komputer': 'Computer', 'Tab browser': 'Browser tabs', 'Kuota Claude': 'Claude quota',
    'Aksen': 'Accent',
    'Beban CPU dan nama pemproses.': 'CPU load and the processor name.', 'Beban GPU.': 'GPU load.', 'Memori yang dipakai daripada jumlahnya.': 'Memory used out of the total.',
    'Kelajuan muat turun dan muat naik sekarang.': 'Download and upload speed right now.',
    'Lagu yang dimainkan, kulit album, dan main/jeda/seterusnya.': 'The track playing, its cover, and play/pause/next.',
    'Window di setiap monitor: bawa ke depan, pindah monitor, keluar app.': 'The windows on each monitor: bring to the front, move to another monitor, quit the app.',
    'Tab Chrome, Edge dan Brave: buka atau tutup tab di komputer.': 'Chrome, Edge and Brave tabs: open or close them on the computer.',
    'Berapa banyak had sesi 5 jam dan mingguan Claude dah dipakai.': 'How much of Claude\'s 5-hour session and weekly limits is used.',
    'Kaca': 'Glass', 'Solid': 'Solid', 'Outline': 'Outline', 'Tanpa latar': 'No fill', 'Gambar asal': 'Original picture', 'Gradien': 'Gradient', 'Gambar sendiri': 'Your own picture',
    'Seret widget untuk alih, tarik bucu kanan bawah untuk ubah saiz. Widget tak boleh bertindih. Klik satu widget untuk pilihan.': 'Drag a widget to move it, drag its bottom-right corner to resize it. Widgets cannot overlap. Click a widget for its options.',
    'Pratonton dengan data sebenar, termasuk perubahan yang belum disimpan.': 'A preview with real data, including changes not saved yet.',
    ' Page ni tersorok, jadi telefon tak tunjuk.': ' This page is hidden, so the phone does not show it.',
    'Pratonton panel': 'Panel preview', 'Page ni kosong. Tambah widget dari senarai di bawah.': 'This page is empty. Add a widget from the list below.',
    '+ Page baru': '+ New page', ' (tersorok di telefon)': ' (hidden on the phone)', 'Buang page "{t}"?': 'Delete the page "{t}"?',
    'Dah ada di page "{t}"': 'Already on the page "{t}"', 'Tiada widget sepadan.': 'No widget matches.',
    'Belum disimpan': 'Not saved', 'Disimpan · telefon ikut dalam 20 saat': 'Saved · phones follow within 20 seconds', 'Tak dapat simpan: ': 'Could not save: ',
    'Perubahan dibatalkan': 'Changes discarded', 'Set semula semua page dan rupa panel ke asal (PC, Windows, Tabs, AI)?': 'Reset every page and the look of the panel to the original (PC, Windows, Tabs, AI)?',
    'Panel dah kembali ke asal': 'The panel is back to the original',
    'Sekurang-kurangnya satu page mesti ditunjuk': 'At least one page must be shown', 'Tak muat di situ: keluar dari grid atau bertindih': 'It does not fit there: outside the grid or overlapping',
    'Page ni dah penuh: kecilkan atau buang widget dulu': 'This page is full: make a widget smaller or remove one first', 'Gambar tu tak dapat dibaca': 'That picture could not be read',
    'baru tadi': 'just now', ' min lalu': ' min ago', ' jam lalu': ' h ago', ' bersambung': ' connected', ' telefon bersambung': ' phones connected',
    '{on} sedang bersambung · {n} pernah guna panel ni.': '{on} connected now · {n} have used this panel.', 'Belum ada telefon guna panel ni.': 'No phone has used this panel yet.',
    'Pair telefon di "Pair telefon & tetapan".': 'Pair a phone in "Pair a phone & settings".', 'Kali terakhir ': 'Last seen ',
    'Buang dari senarai': 'Take off the list', 'Buang {n} dari senarai': 'Take {n} off the list', 'Tak dapat baca susun atur: ': 'Could not read the layout: ',
    'Pair telefon & tetapan': 'Pair a phone & settings',
    // ---- settings page
    'Panel meja untuk komputer ni: window ikut monitor, tab browser, statistik PC dan muzik di telefon kau.': 'A desk panel for this computer: windows by monitor, browser tabs, PC stats and music on your phone.',
    'Telefon dan komputer mesti dalam Wi-Fi yang sama (atau Tailscale).': 'The phone and the computer must be on the same Wi-Fi (or Tailscale).',
    'Pair dengan PIN': 'Pair with PIN', 'Cara pair': 'Way to pair', 'Tunjuk QR': 'Show QR', 'Tutup': 'Close',
    'Di telefon, buka Nookpad (app, atau ikon di Home Screen) dan pilih': 'On the phone, open Nookpad (the app, or the Home Screen icon) and choose',
    'Pilih': 'Choose', 'komputer ni': 'this computer', 'dan taip PIN di atas.': 'and type the PIN above.',
    'Scan QR ni dengan kamera telefon. Ia buka app Nookpad dan pair terus.': 'Scan this QR code with the phone\'s camera. It opens the Nookpad app and pairs straight away.',
    'Kamera tak boleh? Salin pautan ni dan tampal dalam app:': 'No camera? Copy this link and paste it in the app:',
    'Salin': 'Copy', 'Disalin': 'Copied', 'Telefon dah pair': 'Phone paired', 'Kau boleh tutup ni. Telefon dah boleh guna Nookpad.': 'You can close this. The phone can use Nookpad now.',
    'Kod semakan di telefon mesti sama': 'The check code on the phone must match', 'Menunggu telefon…': 'Waiting for the phone…',
    'Guna telefon tanpa app': 'Use a phone without the app', 'iPhone atau Android mana-mana, dalam browser. Tak perlu pasang app Nookpad.': 'Any iPhone or Android, in its browser. No Nookpad app to install.',
    'Buka Tailscale › DNS': 'Open Tailscale › DNS', 'Semak semula': 'Check again', 'Telefon ada Tailscale?': 'Does the phone have Tailscale?',
    'Wi-Fi sahaja': 'Wi-Fi only', 'Telefon ada Tailscale': 'The phone has Tailscale', 'Telefon mesti ada app': 'The phone needs the',
    'dan disambungkan (akaun yang sama dengan komputer ni).': 'app, signed in to the same account as this computer.',
    'Scan QR ni dengan kamera telefon, atau taip alamat ni dalam Safari/Chrome:': 'Scan this QR code with the phone\'s camera, or type this address in Safari/Chrome:',
    'Kali pertama, browser beri amaran sijil ("not private"). Tekan': 'The first time, the browser warns about the certificate ("not private"). Press',
    '(iPhone) atau': '(iPhone) or', '(Android). Ini sijil komputer kau sendiri; kod semakan nanti mesti': '(Android). It is this computer\'s own certificate; the check code must be',
    'iPhone: tekan': 'iPhone: press', ', kemudian buka Nookpad dari Home Screen. Android: menu ⋮ ›': ', then open Nookpad from the Home Screen. Android: menu ⋮ ›',
    'Tekan': 'Press', 'di atas dan taip PIN tu dalam telefon.': 'above and type the PIN on the phone.',
    'Pasang app Android (kabel USB)': 'Install the Android app (USB cable)',
    'Komputer ni pasang app Nookpad terus ke telefon Android. Tak kena sekatan "unknown apps", Auto Blocker atau kata laluan akaun vivo.': 'This computer installs the Nookpad app straight onto an Android phone. It avoids the "unknown apps" block, Auto Blocker and the vivo account password.',
    'Sediakan telefon (sekali je)': 'Set up the phone (once)', 'Settings › About phone: tekan': 'Settings › About phone: tap', '7 kali (Vivo:': '7 times (Vivo:',
    ') untuk buka Developer options.': ') to open Developer options.', ', hidupkan': ', switch on', '. Vivo, Xiaomi, OPPO: hidupkan juga': '. Vivo, Xiaomi, OPPO: also switch on',
    'Cucuk telefon ke komputer ni dengan kabel. Bila telefon tanya': 'Plug the phone into this computer with a cable. When the phone asks', ', tekan': ', press',
    'USB debugging bagi komputer yang kau benarkan kawal telefon. Benarkan komputer sendiri je; tarik balik di Developer options › Revoke USB debugging authorisations.': 'USB debugging lets a computer you allow control the phone. Allow only your own computer; take it back under Developer options › Revoke USB debugging authorisations.',
    'Mencari telefon…': 'Looking for the phone…', 'Rupa panel': 'Panel look',
    'Nama dan susunan page, widget dalam setiap page, bahan dan bucu kad, warna, dan latar belakang telefon.': 'The pages\' names and order, the widgets on each page, card material and corners, colours and the phone\'s background.',
    'Buka dashboard': 'Open the dashboard', 'Sambungan': 'Connection', 'Alamat untuk telefon': 'Address for the phone', 'Kod semakan': 'Check code',
    'Di Mac: benarkan Nookpad dalam': 'On a Mac: allow Nookpad in', '(untuk pindah window) dan': '(to move windows) and', '(untuk tab Chrome) bila diminta.': '(for Chrome tabs) when asked.',
    'Mula bila login': 'Start at login', 'Buka Nookpad bila aku login ke komputer ni': 'Open Nookpad when I log in to this computer',
    'Tukar kunci telefon. Semua telefon yang dah pair perlu pair semula.': 'Changes the phone key. Every phone that is paired has to pair again.',
    'Menyediakan…': 'Getting ready…', 'QR code untuk pair telefon': 'QR code to pair a phone', 'Dah pair': 'Paired', 'PIN baru': 'New PIN', 'QR baru': 'New QR',
    ' dah tamat.': ' has expired.', 'Menunggu telefon · tamat dalam ': 'Waiting for the phone · expires in ',
    'Tekan sekali lagi untuk sahkan': 'Press again to confirm', 'Semua telefon dilupakan. Pair semula telefon yang kau nak guna.': 'Every phone is forgotten. Pair again the ones you want to use.',
    'Hidup. Berkuat kuasa pada login seterusnya.': 'On. It takes effect at the next login.', 'Tutup. Nookpad tak akan buka sendiri bila login.': 'Off. Nookpad will not open by itself at login.',
    ' Ia buka salinan lain: ': ' It opens another copy: ', '. Tekan dua kali untuk tukar ke salinan ni.': '. Switch it off and on again to use this copy.',
    ' Ni salinan development (dotnet run): kalau folder build tu dipadam, ia tak boleh buka. Guna ./setup.sh untuk pasang betul-betul.': ' This is a development copy (dotnet run): if its build folder is deleted it cannot open. Use ./setup.sh to install it properly.',
    'Tak berjaya: ': 'Failed: ', 'Selamat melalui Tailscale': 'Secure through Tailscale',
    'Komputer ni guna sijil sebenar untuk ': 'This computer uses a real certificate for ', '. Browser terus percaya: takde amaran, dan takde orang dalam Wi-Fi boleh menyamar jadi komputer ni.': '. The browser trusts it at once: no warning, and nobody on the Wi-Fi can pose as this computer.',
    ' Sijil diperbaharui sendiri (sekarang sah hingga ': ' The certificate renews by itself (valid until now ',
    'Satu langkah lagi untuk sambungan selamat': 'One more step for a secure connection', 'Tak dapat sijil Tailscale': 'Could not get a Tailscale certificate',
    'Tailscale dah jalan (': 'Tailscale is running (', '), tapi HTTPS belum dihidupkan. Di Tailscale admin › DNS, tekan "Enable HTTPS" (sekali je untuk semua komputer), kemudian tekan Semak semula.': '), but HTTPS is not switched on. In the Tailscale admin › DNS, press "Enable HTTPS" (once for all computers), then press Check again.',
    'HTTPS dah hidup tapi "tailscale cert" gagal. Cuba Semak semula sekejap lagi; Nookpad akan cuba sendiri setiap 2 minit.': 'HTTPS is on but "tailscale cert" failed. Try Check again in a moment; Nookpad also tries by itself every 2 minutes.',
    'Nak buang amaran sijil?': 'Want to remove the certificate warning?', 'Pasang Tailscale di komputer ni dan di telefon, dan hidupkan HTTPS di Tailscale admin › DNS. Nookpad akan guna sijil sebenar dengan sendiri.': 'Install Tailscale on this computer and on the phone, and switch on HTTPS in the Tailscale admin › DNS. Nookpad then uses the real certificate by itself.',
    'Tiada Wi-Fi': 'No Wi-Fi', 'Telefon mesti dalam Wi-Fi yang sama dengan komputer ni.': 'The phone must be on the same Wi-Fi as this computer.', ' Alamat lain: ': ' Other addresses: ',
    'Alamat lain (contoh Tailscale): ': 'Other addresses (Tailscale, for example): ', 'QR code alamat Nookpad untuk telefon': 'QR code of the Nookpad address for the phone',
    'Menyemak…': 'Checking…',
    'Komputer ni tiada adb (Android platform-tools). Mac: brew install android-platform-tools. Windows: pasang "SDK Platform Tools" dari developer.android.com, kemudian buka semula page ni.': 'This computer has no adb (Android platform-tools). Mac: brew install android-platform-tools. Windows: install "SDK Platform Tools" from developer.android.com, then reopen this page.',
    'Fail app Android belum ada di sini. Jalankan setup sekali lagi (./setup.sh atau setup.ps1) untuk bina dia.': 'The Android app file is not here yet. Run setup again (./setup.sh or setup.ps1) to build it.',
    'Tiada telefon. Cucuk telefon Android dengan kabel dan hidupkan USB debugging (tengok "Sediakan telefon").': 'No phone. Plug in an Android phone with a cable and switch on USB debugging (see "Set up the phone").',
    'Buka kunci telefon dan tekan Allow pada "Allow USB debugging?".': 'Unlock the phone and press Allow on "Allow USB debugging?".',
    'Telefon belum sedia (': 'The phone is not ready (', '). Cabut dan cucuk semula kabel.': '). Unplug and plug the cable in again.', 'Sedia': 'Ready',
    'Pasang Nookpad': 'Install Nookpad', 'Memasang…': 'Installing…', 'Memasang… Kalau telefon tanya "Install via USB?", tekan Install.': 'Installing… If the phone asks "Install via USB?", press Install.',
    // ---- messages from the agent's USB install
    'Nookpad dah dipasang dan dibuka di telefon. Pair dengan PIN: tekan "Pair dengan PIN" di atas.': 'Nookpad is installed and open on the phone. Pair with a PIN: press "Pair with PIN" above.',
    'Telefon dah ada Nookpad lain (dibina di komputer lain). Uninstall Nookpad di telefon dulu, kemudian cuba lagi.': 'The phone already has another Nookpad (built on another computer). Uninstall Nookpad on the phone first, then try again.',
    'Telefon tolak pemasangan. Di Developer options hidupkan "Install via USB" (Vivo, Xiaomi, OPPO), dan tekan Allow/Install bila telefon tanya.': 'The phone refused the install. In Developer options switch on "Install via USB" (Vivo, Xiaomi, OPPO), and press Allow/Install when the phone asks.',
    'Play Protect atau pemeriksaan telefon tolak app ni. Di Developer options matikan "Verify apps over USB", kemudian cuba lagi.': 'Play Protect or the phone\'s check refused this app. In Developer options switch off "Verify apps over USB", then try again.',
    'Storan telefon penuh.': 'The phone\'s storage is full.',
    'Telefon belum benarkan komputer ni. Buka kunci telefon dan tekan Allow pada "Allow USB debugging?".': 'The phone has not allowed this computer yet. Unlock the phone and press Allow on "Allow USB debugging?".',
    'Telefon tak jawab. Buka kunci telefon dan tengok kalau ada soalan di skrin.': 'The phone did not answer. Unlock it and look for a question on its screen.',
    'adb tak dijumpai di komputer ni.': 'adb was not found on this computer.', 'Fail APK tiada. Jalankan setup sekali lagi untuk bina app Android.': 'The APK file is missing. Run setup again to build the Android app.'
  };

  // English → Malay: what the agent sends in English (windows, Claude quota) for a panel in Malay
  var MS = {
    'The window is gone': 'Window tu dah tiada', 'Unknown window': 'Window tak dikenali', 'That monitor is not connected': 'Monitor tu tak bersambung',
    'The app does not answer': 'App tak menjawab', 'The app is not running any more': 'App dah tak berjalan',
    'Allow Nookpad in System Settings › Privacy & Security › Accessibility': 'Benarkan Nookpad dalam System Settings › Privacy & Security › Accessibility',
    'Allow Nookpad in System Settings › Privacy & Security › Accessibility to see titles and move windows': 'Benarkan Nookpad dalam System Settings › Privacy & Security › Accessibility untuk nampak tajuk dan pindah window',
    'Allow Nookpad to control the browser in System Settings › Privacy & Security › Automation': 'Benarkan Nookpad kawal browser dalam System Settings › Privacy & Security › Automation',
    'macOS would not let Nookpad move this window': 'macOS tak benarkan Nookpad pindah window ni', 'macOS would not let Nookpad bring this window forward': 'macOS tak benarkan Nookpad bawa window ni ke depan',
    'Leave full screen first: a full-screen window has its own space': 'Keluar dari skrin penuh dulu: window skrin penuh ada ruang sendiri',
    'macOS would not open the app': 'macOS tak dapat buka app tu', 'macOS did not answer': 'macOS tak menjawab', 'macOS listed no monitors': 'macOS tak jumpa monitor',
    'Windows by monitor needs macOS': 'Window ikut monitor perlukan macOS', 'Browser tabs are only on macOS for now': 'Tab browser buat masa ni di macOS sahaja',
    'Open the app first: Nookpad closes windows, not apps': 'Buka app dulu: Nookpad tutup window, bukan app',
    'Windows would not let Nookpad move this window': 'Windows tak benarkan Nookpad pindah window ni', 'Windows would not let Nookpad close this window': 'Windows tak benarkan Nookpad tutup window ni',
    'Windows listed no monitors': 'Windows tak jumpa monitor',
    'Claude Code is not signed in on this computer (run `claude` and log in).': 'Claude Code belum sign in di komputer ni (jalankan `claude` dan login).',
    'Anthropic asked to wait a while; showing the last values.': 'Anthropic minta tunggu sekejap; nilai terakhir ditunjuk.',
    'Claude Code\'s sign-in was refused. Open `claude` once so it renews the sign-in.': 'Sign-in Claude Code ditolak. Buka `claude` sekali supaya ia sambung sign-in.',
    'Could not reach Anthropic; showing the last values.': 'Tak dapat sambung ke Anthropic; nilai terakhir ditunjuk.',
    // ---- computer tools (batch B)
    'Processes': 'Proses', 'Volume': 'Kelantangan', 'Batteries': 'Bateri', 'On air': 'Siaran', 'Shortcuts': 'Pintasan', 'App console': 'Konsol app',
    'End': 'Tamat', 'Sure?': 'Pasti?', 'Mute': 'Senyap', 'Unmute': 'Bunyi', 'Muted': 'Senyap', 'ON AIR': 'ON AIR', 'Off air': 'Tiada siaran', 'Microphone': 'Mikrofon', 'Camera': 'Kamera',
    'No connection to the computer': 'Tiada sambungan dengan komputer', 'Works on macOS for now': 'Buat masa ini hanya di macOS', 'No batteries found': 'Tiada bateri ditemui',
    'Failed': 'Gagal', 'That process is protected': 'Proses itu dilindungi', 'That process is gone': 'Proses itu sudah tiada', 'Could not end it': 'Tidak dapat ditamatkan',
    'Could not change the volume': 'Tidak dapat tukar kelantangan', 'Unknown shortcut': 'Pintasan tidak dikenali', 'Could not open that app': 'Tidak dapat buka app itu', 'Could not open it': 'Tidak dapat dibuka',
    'Not supported on this computer': 'Tidak disokong di komputer ini', 'Nothing is playing': 'Tiada yang sedang dimainkan',
    'Add shortcuts in the dashboard: Widget settings': 'Tambah pintasan di dashboard: Widget settings',
    'No shortcuts for this app. Give a shortcut an app name in the dashboard.': 'Tiada pintasan untuk app ini. Letakkan nama app pada pintasan di dashboard.',
    'Open an app': 'Buka app', 'Open a website': 'Buka laman web', 'Media key': 'Kekunci media', 'Play / pause': 'Main / jeda', 'Previous': 'Sebelumnya', 'Volume up': 'Naikkan bunyi', 'Volume down': 'Turunkan bunyi', 'Mute / unmute': 'Senyap / bunyi',
    'Button name': 'Nama butang', 'Kind': 'Jenis', 'Action': 'Tindakan', 'App (optional)': 'App (pilihan)', 'App name, for example Notes': 'Nama app, contoh Notes', 'Remove shortcut': 'Buang pintasan', 'At most 24 shortcuts': 'Maksimum 24 pintasan', 'Add shortcut': 'Tambah pintasan',
    'Buttons for the Shortcuts widget. Phones can only press these, never type a command. Fill in "App" to also show a button in the App console while that app is in front (for example Safari).': 'Butang untuk widget Pintasan. Telefon hanya boleh menekannya, tidak boleh menaip arahan. Isi "App" untuk turut tunjukkan butang di Konsol app semasa app itu di hadapan (contoh Safari).',
    'The apps using the most CPU and memory, with a two-tap End button (system processes are locked).': 'App yang paling banyak guna CPU dan memori, dengan butang Tamat dua ketukan (proses sistem dikunci).',
    'A slider and a mute button for this computer\'s sound.': 'Peluncur dan butang senyap untuk bunyi komputer ini.',
    'This Mac and its connected Bluetooth devices (AirPods, mouse, keyboard).': 'Mac ini dan peranti Bluetooth yang bersambung (AirPods, tetikus, papan kekunci).',
    'Lights up when a microphone or camera is in use on this computer.': 'Menyala apabila mikrofon atau kamera sedang digunakan di komputer ini.',
    'A grid of buttons you set in Widget settings: open an app or website, media keys, volume.': 'Grid butang yang anda tetapkan di Widget settings: buka app atau laman web, kekunci media, bunyi.',
    'Shows the app in front on this computer with the shortcuts you tied to it.': 'Menunjukkan app di hadapan komputer ini dengan pintasan yang anda kaitkan.',
    // ---- computer tools (batch C)
    'Control deck': 'Dek kawalan', 'Emergency mute': 'Senyap kecemasan', 'Mics off': 'Mik mati', 'Mics on': 'Mik hidup', 'Sleep display': 'Tidurkan skrin',
    'Claude wants to use': 'Claude mahu guna', 'Allow': 'Benarkan', 'Deny': 'Tolak',
    'Press keys': 'Tekan kekunci', 'Keys, for example cmd+shift+4': 'Kekunci, contoh cmd+shift+4', 'Could not press the keys': 'Tidak dapat menekan kekunci', 'Could not change the sound': 'Tidak dapat tukar bunyi', 'Could not sleep the display': 'Tidak dapat tidurkan skrin', 'Unknown action': 'Tindakan tidak dikenali',
    'Rules': 'Peraturan', 'Add rule': 'Tambah peraturan', 'Rule name': 'Nama peraturan', 'Remove rule': 'Buang peraturan', 'At most 20 rules': 'Maksimum 20 peraturan', 'Enabled': 'Aktif', 'App name': 'Nama app', 'Notice text': 'Teks notis',
    'Microphone in use': 'Mikrofon digunakan', 'Camera in use': 'Kamera digunakan', 'Something is playing': 'Sesuatu sedang dimainkan', 'An app is in front': 'Sesuatu app di hadapan',
    'CPU at or above (%) for 15 s': 'CPU pada atau melebihi (%) selama 15 s', 'Mac battery at or below (%)': 'Bateri Mac pada atau di bawah (%)', 'Calendar event starts within (min)': 'Acara kalendar bermula dalam (min)', 'A pushed value (name=text, name>=5)': 'Nilai yang dihantar (nama=teks, nama>=5)',
    'Show a notice': 'Tunjuk notis', 'Switch to a page': 'Tukar ke halaman', 'Run a shortcut': 'Jalankan pintasan', 'Microphone is on': 'Mikrofon sedang hidup',
    'Claude Code approvals': 'Kelulusan Claude Code', 'Answer Claude Code\'s permission prompts from the phone. Add this to ': 'Jawab permintaan kebenaran Claude Code dari telefon. Tambah ini pada ',
    'If nobody answers within a minute, Claude Code asks on the computer as usual.': 'Jika tiada yang menjawab dalam seminit, Claude Code bertanya di komputer seperti biasa.',
    'Emergency mute, microphones off and on, and sleep the display.': 'Senyap kecemasan, mikrofon mati dan hidup, dan tidurkan skrin.',
    // ---- panel behaviour (batch D)
    'All pages': 'Semua halaman', 'Close': 'Tutup', 'widget': 'widget', 'widgets': 'widget', 'Touch to wake': 'Sentuh untuk bangun', 'Custom HTML': 'HTML tersuai',
    'Add your HTML in the dashboard: Widget settings': 'Tambah HTML anda di dashboard: Widget settings',
    'Panel behaviour': 'Tingkah laku panel', 'Switch page every (seconds)': 'Tukar halaman setiap (saat)', 'Back to the first page after (seconds)': 'Kembali ke halaman pertama selepas (saat)', 'Standby clock after (minutes)': 'Jam siap sedia selepas (minit)',
    'How the phone moves by itself. 0 turns a feature off. Touching the screen pauses auto-switching.': 'Cara telefon bergerak sendiri. 0 mematikan ciri itu. Menyentuh skrin menjeda pertukaran automatik.',
    'On Android the volume keys flip pages and Back returns to the first page. The ▦ button in the top bar shows all pages.': 'Di Android, kekunci kelantangan menukar halaman dan Kembali ke halaman pertama. Butang ▦ di bar atas menunjukkan semua halaman.',
    'Your own HTML, CSS and script, in a sandbox, written in Widget settings.': 'HTML, CSS dan skrip anda sendiri, dalam kotak pasir, ditulis di Widget settings.',
    'For the Custom HTML widget. It runs in a sandbox: it can draw and run script, but it cannot read the panel, the phone key or this computer. At most 20,000 characters. Scripts may be blocked when the panel is opened in a phone\'s browser instead of the app.': 'Untuk widget HTML tersuai. Ia berjalan dalam kotak pasir: boleh melukis dan menjalankan skrip, tetapi tidak boleh membaca panel, kunci telefon atau komputer ini. Maksimum 20,000 aksara. Skrip mungkin disekat apabila panel dibuka dalam pelayar telefon dan bukan app.',
    // ---- phone features (batch E)
    'Next alarm': 'Penggera seterusnya', 'Dictation': 'Dikte', 'Open alarms': 'Buka penggera', 'New alarm': 'Penggera baharu', 'Works in the Android app': 'Berfungsi dalam app Android', 'No alarm set': 'Tiada penggera ditetapkan',
    'Auto-type: on': 'Taip auto: hidup', 'Auto-type: off': 'Taip auto: mati', 'Type on computer': 'Taip di komputer', 'Clear text': 'Kosongkan', 'Listening…': 'Mendengar…', 'Tap the microphone and speak': 'Ketik mikrofon dan bercakap',
    'Typed on the computer': 'Ditaip di komputer', 'Could not listen': 'Tidak dapat mendengar', 'Add the Dictation widget first': 'Tambah widget Dikte dahulu', 'Could not type': 'Tidak dapat menaip',
    'Phone bridge': 'Jambatan telefon', 'Phone text goes to this computer\'s clipboard': 'Teks dari telefon masuk ke papan keratan komputer ini', 'Show the phone\'s notifications on this computer': 'Tunjuk notifikasi telefon di komputer ini',
    'Let the Android app send things to this computer. Both are off until you turn them on here, and the phone has its own switches too (Phone bridge screen in the app). Nothing is stored. macOS only for now.': 'Benarkan app Android hantar sesuatu ke komputer ini. Kedua-duanya mati sehingga anda hidupkan di sini, dan telefon ada suis sendiri (skrin Phone bridge dalam app). Tiada apa disimpan. Buat masa ini hanya macOS.',
    'The phone\'s next alarm and how long until it rings. Android app only; the alarm stays in the Clock app.': 'Penggera seterusnya telefon dan berapa lama lagi ia berbunyi. App Android sahaja; penggera kekal dalam app Jam.',
    'Speak into the phone and type the words into the app in front on this computer. Android app only.': 'Bercakap ke telefon dan taip perkataan itu ke app di hadapan komputer ini. App Android sahaja.',
    // ---- microphone switch
    'Microphone': 'Mikrofon', 'Live': 'Hidup', 'Every app hears silence': 'Semua app mendengar senyap', 'An app is using the microphone': 'Ada app sedang guna mikrofon', 'No app is using it': 'Tiada app menggunakannya',
    'Microphone mute / unmute': 'Mikrofon senyap / hidup',
    'One switch that mutes this computer\'s microphone for every app (Zoom, Meet, browsers…) and turns it back on at the same level.': 'Satu suis yang mensenyapkan mikrofon komputer ini untuk semua app (Zoom, Meet, pelayar…) dan menghidupkannya semula pada tahap yang sama.',
    // ---- profiles
    'Profile': 'Profil', 'New profile': 'Profil baharu', 'Rename profile': 'Namakan semula profil', 'Delete profile': 'Padam profil',
    'Unsaved changes will be lost. Switch profile?': 'Perubahan yang belum disimpan akan hilang. Tukar profil?', 'Save your changes first': 'Simpan perubahan dahulu',
    'Name of the new profile': 'Nama profil baharu', 'Start the new profile as a copy of the current one? (Cancel = start empty)': 'Mulakan profil baharu sebagai salinan profil semasa? (Batal = mulakan kosong)',
    'New name': 'Nama baharu', 'Delete the profile "{name}"? This cannot be undone.': 'Padam profil "{name}"? Ini tidak boleh dibatalkan.',
    'Give it a name (at most 12 profiles)': 'Beri nama (maksimum 12 profil)', 'The last profile cannot be deleted': 'Profil terakhir tidak boleh dipadam', 'No such profile': 'Profil tidak wujud', 'No connection': 'Tiada sambungan',
    // ---- templates
    'Templates': 'Templat', 'Use as new profile': 'Guna sebagai profil baharu', 'No such template': 'Templat tidak wujud',
    'A template becomes a new profile, so your current setup stays as it is. Your look, language, place and calendars come along.': 'Templat menjadi profil baharu, jadi setup semasa anda kekal. Rupa, bahasa, tempat dan kalendar anda dibawa bersama.',
    'Home': 'Utama', 'System': 'Sistem', 'Planner': 'Perancang', 'Focus': 'Fokus', 'Control deck': 'Dek kawalan', 'Meetings': 'Mesyuarat', 'Desk clock': 'Jam meja',
    'The classic: PC stats and music, Windows, browser tabs and the AI quota.': 'Yang klasik: statistik PC dan muzik, Windows, tab pelayar dan kuota AI.',
    'Everything about how the computer is doing: load, processes, batteries, sound.': 'Semua tentang keadaan komputer: beban, proses, bateri, bunyi.',
    'Your day: calendar, what is next, the weather and prayer times.': 'Hari anda: kalendar, apa seterusnya, cuaca dan waktu solat.',
    'A pomodoro with its history, a timer and a stopwatch; the mic and shortcuts close at hand.': 'Pomodoro dengan sejarahnya, pemasa dan jam randik; mikrofon dan pintasan dekat di tangan.',
    'A big board of buttons: shortcuts, sound, microphone, emergency mute and the app in front.': 'Papan butang besar: pintasan, bunyi, mikrofon, senyap kecemasan dan app di hadapan.',
    'Mic and camera status, a one-tap mute, what is coming up and the volume.': 'Status mikrofon dan kamera, senyap satu ketikan, apa akan datang dan kelantangan.',
    'A calm panel: next event, weather and prayer times, with a dim clock when idle.': 'Panel tenang: acara seterusnya, cuaca dan waktu solat, dengan jam malap bila tidak digunakan.',
    // ---- clocks and small widgets
    'World clock': 'Jam dunia', 'Checklist': 'Senarai semak', 'Note': 'Nota', 'Counter': 'Pembilang', 'Time progress': 'Kemajuan masa', 'Add cities in the dashboard: Widget settings': 'Tambah bandar di dashboard: Widget settings',
    'Tomorrow': 'Esok', 'Yesterday': 'Semalam', 'Add a task…': 'Tambah tugasan…', 'Clear done': 'Buang yang siap', 'Nothing to do': 'Tiada apa untuk dibuat', 'Write a note…': 'Tulis nota…',
    'Day': 'Hari', 'Week': 'Minggu', 'Month': 'Bulan', 'Year': 'Tahun',
    'Clock': 'Jam', 'Analog clock': 'Jam analog', 'Quote': 'Petikan', 'Icon': 'Ikon', 'Colour': 'Warna', 'City': 'Bandar', 'Time zone': 'Zon masa', 'Add city': 'Tambah bandar', 'Remove city': 'Buang bandar', 'World clocks': 'Jam dunia',
    'Computer': 'Komputer', 'Screen off': 'Skrin mati', 'Lock': 'Kunci',
    'Setups (a new profile)': 'Setup (profil baharu)', 'Pages (added to this profile)': 'Halaman (ditambah ke profil ini)', 'Add this page': 'Tambah halaman ini', 'Page added': 'Halaman ditambah', 'hidden': 'tersorok', 'Classic': 'Klasik',
    'Added; {n} widget(s) skipped because they are already on another page': 'Ditambah; {n} widget dilangkau kerana sudah ada di halaman lain',
    'No such template (or 8 pages already)': 'Templat tiada (atau sudah 8 halaman)',
    'A setup becomes a new profile, so your current setup stays as it is (your look, language, place and calendars come along). A page is added to the end of the profile you are in.': 'Setup menjadi profil baharu, jadi setup semasa kekal (rupa, bahasa, tempat dan kalendar dibawa bersama). Halaman ditambah di hujung profil yang anda gunakan.',
    'Cities for the World clock widget: a name and a time zone such as Asia/Tokyo or Europe/London. At most 8.': 'Bandar untuk widget Jam dunia: nama dan zon masa seperti Asia/Tokyo atau Europe/London. Maksimum 8.',
    'The time and the date, large.': 'Masa dan tarikh, besar.', 'The time in the cities set in Widget settings.': 'Masa di bandar yang ditetapkan di Widget settings.', 'A round clock face with a second hand.': 'Muka jam bulat dengan jarum saat.',
    'A short quote that changes every day.': 'Petikan pendek yang berubah setiap hari.', 'A to-do list kept on the phone: add, tick and clear.': 'Senarai tugasan disimpan di telefon: tambah, tanda dan buang.',
    'A scratch note kept on the phone.': 'Nota ringkas disimpan di telefon.', 'Tap + or − to count something.': 'Ketik + atau − untuk mengira sesuatu.', 'How far through the day, week, month and year you are.': 'Sejauh mana hari, minggu, bulan dan tahun berlalu.',
    'Default': 'Lalai', 'Nookpad classic': 'Nookpad klasik', 'Work day': 'Hari kerja', 'Calm desk': 'Meja tenang', 'Meetings': 'Mesyuarat',
    'Sun': 'Matahari', 'Moon': 'Bulan', 'Word clock': 'Jam perkataan', 'Breathe': 'Bernafas', 'This phone': 'Telefon ini', 'Gauge': 'Tolok', 'Claude quota ring': 'Gelang kuota Claude', 'Top processes': 'Proses teratas',
    'Agenda': 'Agenda', 'Pushed value': 'Nilai ditolak', 'Inbox': 'Peti masuk', 'Exchange rate': 'Kadar tukaran', 'Crypto price': 'Harga kripto', 'Sky and calm': 'Langit dan tenang', 'Gauges': 'Tolok', 'Plans': 'Rancangan',
    'Automation': 'Automasi', 'Markets and news': 'Pasaran dan berita', 'Sunrise, sunset and daylight left, for your place.': 'Matahari terbit, terbenam dan baki siang, untuk tempat anda.',
    'Today\'s moon phase and days to the full moon.': 'Fasa bulan hari ini dan hari ke bulan penuh.', 'The time said in words, to the nearest five minutes.': 'Masa dalam perkataan, ke lima minit terdekat.',
    'A slow breathing guide: in 4, hold 4, out 6.': 'Panduan bernafas perlahan: tarik 4, tahan 4, hembus 6.', 'This phone\'s own battery level and charging state.': 'Paras bateri telefon ini dan status mengecas.',
    'A ring for CPU, GPU, RAM or network. Choose which; add several.': 'Gelang untuk CPU, GPU, RAM atau rangkaian. Pilih satu; boleh tambah beberapa.',
    'The 5-hour or weekly Claude limit as a ring. Add one of each.': 'Had Claude 5 jam atau mingguan sebagai gelang. Tambah satu untuk setiap.',
    'The five biggest users of CPU or memory, as bars.': 'Lima pengguna CPU atau memori terbesar, sebagai bar.', 'Today\'s and tomorrow\'s events from your calendars.': 'Acara hari ini dan esok daripada kalendar anda.',
    'A value your scripts pushed (/api/hook); name it to show one.': 'Nilai yang skrip anda tolak (/api/hook); namakannya untuk papar satu.',
    'The last notices your scripts and rules sent, kept after the banner fades.': 'Notis terakhir daripada skrip dan peraturan anda, disimpan selepas sepanduk hilang.',
    'Your automation rules and which ones are active right now.': 'Peraturan automasi anda dan yang mana sedang aktif sekarang.',
    'A currency pair with its change and a 10-day line (no key needed).': 'Pasangan mata wang dengan perubahan dan garisan 10 hari (tanpa kunci).',
    'A coin\'s price in USD and its 24-hour change (no key needed).': 'Harga syiling dalam USD dan perubahan 24 jam (tanpa kunci).', 'The top stories on Hacker News right now.': 'Cerita teratas di Hacker News sekarang.',
    'Shows': 'Papar', 'Limit': 'Had', 'Sort by': 'Isih ikut', 'Value name (empty shows all)': 'Nama nilai (kosong papar semua)', 'Pair': 'Pasangan', 'Coin (CoinGecko id)': 'Syiling (id CoinGecko)', '5-hour': '5 jam',
    'Weekly': 'Mingguan', 'Memory': 'Memori', 'Sunset': 'Terbenam', 'Daylight': 'Siang', 'sets in': 'terbenam dalam', 'rises in': 'terbit dalam', 'rose': 'terbit',
    'No sunrise or sunset today': 'Tiada matahari terbit atau terbenam hari ini', 'lit': 'bercahaya', 'full moon in': 'bulan penuh dalam', 'Breathe in': 'Tarik nafas', 'Hold': 'Tahan', 'Breathe out': 'Hembus nafas',
    'Not available here': 'Tidak tersedia di sini', 'Charging': 'Mengecas', 'On battery': 'Guna bateri', 'Top by memory': 'Teratas ikut memori', 'Top by CPU': 'Teratas ikut CPU',
    'Nothing today or tomorrow': 'Tiada acara hari ini atau esok', 'Pushed values': 'Nilai ditolak', 'Nothing pushed yet': 'Belum ada nilai ditolak', 'No notices yet': 'Belum ada notis',
    'No rules yet. Add them in the dashboard.': 'Belum ada peraturan. Tambah di dashboard.', 'Rule': 'Peraturan', 'active': 'aktif', 'idle': 'rehat', 'No data. Check the connection.': 'Tiada data. Semak sambungan.',
    'No such coin': 'Syiling tiada', 'No data for this pair': 'Tiada data untuk pasangan ini', 'No Claude usage found': 'Tiada penggunaan Claude ditemui', 'resets in': 'set semula dalam', 'New moon': 'Bulan baru',
    'Waxing crescent': 'Sabit membesar', 'First quarter': 'Suku pertama', 'Waxing gibbous': 'Cembung membesar', 'Full moon': 'Bulan penuh', 'Waning gibbous': 'Cembung mengecil', 'Last quarter': 'Suku akhir',
    'Waning crescent': 'Sabit mengecil', 'Status': 'Status', 'Nightstand': 'Meja tepi katil', 'News': 'Berita', 'Markets': 'Pasaran',
    'Rings for CPU, memory and both Claude limits, the busiest apps and your rules.': 'Gelang untuk CPU, memori dan kedua-dua had Claude, app tersibuk dan peraturan anda.',
    'A breathing guide with the sun and the moon.': 'Panduan bernafas dengan matahari dan bulan.', 'A big clock, this phone\'s battery, the moon and sunrise.': 'Jam besar, bateri telefon ini, bulan dan matahari terbit.',
    'Hacker News, a quote and the notice inbox.': 'Hacker News, petikan dan peti masuk notis.', 'Exchange rates and crypto prices, with the day\'s top stories.': 'Kadar tukaran dan harga kripto, dengan cerita teratas hari ini.',
    'Next event, the agenda, this month and a daily checklist.': 'Acara seterusnya, agenda, bulan ini dan senarai semak harian.',
    'The on-air sign, batteries, your rules, the app console and the notice inbox.': 'Tanda on-air, bateri, peraturan anda, konsol app dan peti masuk notis.',
    'A big clock for the bedside table, a breathing guide, and the screen dims after 5 minutes idle.': 'Jam besar untuk meja tepi katil, panduan bernafas, dan skrin malap selepas 5 minit tidak aktif.',
    'Status rings, the busiest apps, your rules and the notice inbox.': 'Gelang status, app tersibuk, peraturan anda dan peti masuk notis.', 'News and markets': 'Berita dan pasaran', 'Monitor': 'Pemantau',
    'Hacker News, exchange rates and crypto prices.': 'Hacker News, kadar tukaran dan harga kripto.',
    'Filter settings': 'Tapis tetapan', 'No setting matches': 'Tiada tetapan sepadan', 'Layout': 'Susun atur', 'Widgets & data': 'Widget dan data', 'Connections': 'Sambungan', 'Behaviour': 'Tingkah laku',
    // ---- time and weather widgets (widgets.js)
    '+1m': '+1m', '7 days': '7 hari', 'Add a calendar address in the dashboard: Widget settings': 'Tambah alamat kalendar di dashboard: Widget settings',
    'Air quality': 'Kualiti udara', 'All day': 'Sepanjang hari', 'Asr': 'Asar', 'Clear': 'Cerah', 'Dhuhr': 'Zohor', 'Drizzle': 'Gerimis', 'European AQI': 'AQI Eropah',
    'Extremely poor': 'Sangat teruk', 'Fair': 'Sederhana baik', 'Fajr': 'Subuh', 'Focus history': 'Sejarah fokus', 'Fog': 'Kabus', 'Good': 'Baik', 'Isha': 'Isyak',
    'Lap': 'Pusingan', 'Loading…': 'Memuatkan…', 'Maghrib': 'Maghrib', 'Moderate': 'Sederhana', 'Mostly clear': 'Kebanyakan cerah', 'Next': 'Seterusnya', 'Next up': 'Seterusnya',
    'Nothing coming up': 'Tiada acara akan datang', 'Nothing on this day': 'Tiada acara hari ini', 'Overcast': 'Mendung', 'Partly cloudy': 'Separa berawan', 'Poor': 'Teruk',
    'Prayer times': 'Waktu solat', 'Quick timer': 'Pemasa pantas', 'Rain': 'Hujan', 'Reset': 'Set semula', 'Set a place in the dashboard: Widget settings': 'Tetapkan tempat di dashboard: Widget settings',
    'Showers': 'Hujan sekejap', 'Skip': 'Langkau', 'Snow': 'Salji', 'Start': 'Mula', 'Stopwatch': 'Jam randik', 'Streak': 'Berturut-turut', 'Sunrise': 'Syuruk', 'Thunderstorm': 'Ribut petir',
    'Timer finished': 'Pemasa tamat', 'Today': 'Hari ini', 'Very poor': 'Teruk sangat', 'feels like': 'terasa seperti', 'in': 'dalam', 'now': 'sekarang', 'today': 'hari ini',
    'Focus': 'Fokus', 'Short break': 'Rehat singkat', 'Long break': 'Rehat panjang', 'Pause': 'Jeda', 'Stop': 'Henti', 'session': 'sesi', 'sessions': 'sesi', 'day': 'hari', 'days': 'hari',
    'Focus session done. Take a break.': 'Sesi fokus tamat. Berehatlah.', 'Break over. Back to focus.': 'Rehat tamat. Sambung fokus.',
    // ---- dashboard: widget settings
    'Widget settings': 'Tetapan widget', 'Place': 'Tempat', 'Search a city…': 'Cari bandar…', 'Search': 'Cari', 'No place chosen': 'Tiada tempat dipilih',
    'The weather, air quality and prayer times follow this place.': 'Cuaca, kualiti udara dan waktu solat mengikut tempat ini.', 'Clear place': 'Buang tempat',
    'Nothing found': 'Tiada hasil', 'Units': 'Unit', 'Temperature': 'Suhu', 'Celsius': 'Celsius', 'Fahrenheit': 'Fahrenheit', 'Prayer times method': 'Kaedah waktu solat',
    'JAKIM (Malaysia)': 'JAKIM (Malaysia)', 'Muslim World League': 'Liga Dunia Islam', 'ISNA (North America)': 'ISNA (Amerika Utara)', 'Egyptian authority': 'Pihak berkuasa Mesir', 'Karachi': 'Karachi', 'Umm al-Qura (Makkah)': 'Umm al-Qura (Makkah)',
    'Pomodoro': 'Pomodoro', 'Focus (min)': 'Fokus (min)', 'Short break (min)': 'Rehat singkat (min)', 'Long break (min)': 'Rehat panjang (min)',
    'Calendars': 'Kalendar', 'Calendar name': 'Nama kalendar', 'ICS address': 'Alamat ICS', 'Add calendar': 'Tambah kalendar', 'Remove calendar': 'Buang kalendar',
    'Paste the secret ICS address of a calendar (Google Calendar › Settings › Integrate calendar › Secret address in iCal format; Outlook and iCloud have a similar link). Only this computer reads it; the phones get the events.': 'Tampal alamat ICS rahsia sesuatu kalendar (Google Calendar › Settings › Integrate calendar › Secret address in iCal format; Outlook dan iCloud ada pautan serupa). Hanya komputer ini membacanya; telefon dapat acara sahaja.',
    'Time and weather': 'Masa dan cuaca', 'Calendar': 'Kalendar', 'Weather forecast': 'Ramalan cuaca',
    'Add a calendar': 'Tambah kalendar', 'At most 8 calendars': 'Paling banyak 8 kalendar', 'Use https:// addresses only': 'Guna alamat https:// sahaja',
    'Saved': 'Disimpan', 'Not set': 'Belum ditetapkan', 'Could not search. Is this computer online?': 'Tak dapat cari. Komputer ni ada internet?',
    'What the time and weather widgets need. Saved with the pages; phones follow within 20 seconds.': 'Apa yang diperlukan widget masa dan cuaca. Disimpan bersama page; telefon ikut dalam 20 saat.',
    'Next up': 'Seterusnya', 'Pomodoro': 'Pomodoro', 'Forecast': 'Ramalan', 'Time and weather': 'Masa dan cuaca',
    'A month with a dot on the days that have events, and the events of the day you tap.': 'Satu bulan dengan titik pada hari yang ada acara, dan acara hari yang kau ketik.',
    'Your next calendar events, with how long until each.': 'Acara kalendar seterusnya, dengan berapa lama lagi.',
    'Today\'s prayer times, worked out on the phone, with a countdown to the next.': 'Waktu solat hari ini, dikira di telefon, dengan kiraan detik ke waktu seterusnya.',
    'Focus and break rounds with a progress ring.': 'Pusingan fokus dan rehat dengan cincin kemajuan.',
    'Focus minutes today, the last 7 days and your streak.': 'Minit fokus hari ini, 7 hari lepas dan rekod berturut-turut.',
    'A stopwatch with laps.': 'Jam randik dengan pusingan.', 'One tap for 1, 5, 10, 15, 30 or 60 minutes.': 'Satu ketikan untuk 1, 5, 10, 15, 30 atau 60 minit.',
    'The weather now, the next hours and the next 7 days.': 'Cuaca sekarang, beberapa jam akan datang dan 7 hari akan datang.',
    'European air quality index, PM2.5, PM10, ozone and nitrogen dioxide.': 'Indeks kualiti udara Eropah, PM2.5, PM10, ozon dan nitrogen dioksida.'
  };

  var pref = 'auto', active = 'ms', locales = {};
  LANGUAGES.forEach(function (l) { locales[l.code] = l.locale; });

  // what the phone or browser prefers: Malay (and only Malay) is Malay, the rest English
  function resolve(p) {
    if (p === 'ms' || p === 'en') return p;
    var list = (navigator.languages && navigator.languages.length) ? navigator.languages : [navigator.language || 'en'];
    for (var i = 0; i < list.length; i++) {
      var base = String(list[i] || '').toLowerCase().split('-')[0];
      if (base === 'ms') return 'ms';
      if (base === 'en') return 'en';
    }
    return 'en';
  }
  function setLang(next) {
    pref = next === 'ms' || next === 'en' ? next : 'auto';
    var before = active;
    active = resolve(pref);
    try { document.documentElement.lang = active; } catch (_) {}
    return active !== before;
  }
  // the preference is kept so the next page load draws in the right language before the computer has answered
  function remember() { try { localStorage.setItem(KEY, pref); } catch (_) {} }
  try { setLang(localStorage.getItem(KEY) || 'en'); } catch (_) { setLang('en'); }

  // vars: an object fills {name} in the text; a number or anything else goes to a function entry
  function tr(text, vars) {
    var s = text;
    if (text != null && active === 'en') { var e = Object.prototype.hasOwnProperty.call(EN, text) ? EN[text] : undefined; if (e !== undefined) s = typeof e === 'function' ? e(vars) : e; }
    else if (text != null && active === 'ms' && Object.prototype.hasOwnProperty.call(MS, text)) s = MS[text];
    if (vars && typeof vars === 'object' && typeof s === 'string') Object.keys(vars).forEach(function (k) { s = s.split('{' + k + '}').join(vars[k]); });
    return s;
  }

  // static markup: every text node and the placeholder / title / aria-label / alt of every element, translated from its
  // original text (kept, so a language change goes back and forth). Pieces around inline <b> are translated one by one.
  var origText = new WeakMap(), ATTRS = ['placeholder', 'title', 'aria-label', 'alt'];
  function applyDom(root) {
    root = root || document.body; if (!root) return;
    var w = document.createTreeWalker(root, NodeFilter.SHOW_TEXT, null), n, nodes = [];
    while ((n = w.nextNode())) { var p = n.parentNode && n.parentNode.nodeName; if (p !== 'SCRIPT' && p !== 'STYLE' && p !== 'TEXTAREA' && !(n.parentNode.closest && n.parentNode.closest('[data-i18n-skip]'))) nodes.push(n); }
    nodes.forEach(function (t) {
      if (!origText.has(t)) origText.set(t, t.nodeValue);
      var src = origText.get(t), core = src.trim(); if (!core) return;
      var lead = src.slice(0, src.indexOf(core)), trail = src.slice(lead.length + core.length), out = tr(core);
      if (out !== core || t.nodeValue !== src) t.nodeValue = lead + out + trail;
    });
    var els = root.querySelectorAll ? root.querySelectorAll('[placeholder],[title],[aria-label],[alt]') : [];
    Array.prototype.forEach.call(els, function (e) {
      var kept = e.__i18n || (e.__i18n = {});
      ATTRS.forEach(function (a) {
        if (!e.hasAttribute(a)) return;
        if (kept[a] === undefined) kept[a] = e.getAttribute(a);
        e.setAttribute(a, tr(kept[a]));
      });
    });
  }

  // a <select> of the languages, with "follow the system" first
  function populateSelect(sel) {
    if (!sel) return;
    sel.replaceChildren();
    var auto = document.createElement('option'); auto.value = 'auto'; auto.textContent = tr('Ikut sistem'); sel.appendChild(auto);
    LANGUAGES.forEach(function (l) { var o = document.createElement('option'); o.value = l.code; o.textContent = l.name; o.lang = l.code; sel.appendChild(o); });
    sel.value = pref;
  }

  window.NookpadI18n = {
    LANGUAGES: LANGUAGES, tr: tr, setLang: setLang, remember: remember, applyDom: applyDom, populateSelect: populateSelect,
    getLang: function () { return active; }, getPref: function () { return pref; },
    locale: function () { return locales[active] || 'en-GB'; }
  };
})();
