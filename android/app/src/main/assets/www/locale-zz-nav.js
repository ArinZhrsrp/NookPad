// Nookpad interface translations for the settings index groups (Widgets, Apps, Phone) and the section descriptions
// rewritten since the other packs (these override them). See docs/DEVELOPMENT.md for locale checks.
// Merged deeply into the other packs (check-release.py parses the JSON literal below).
function pbNavMerge(prev, extra) {
  const next = { ...prev };
  for (const [lang, pack] of Object.entries(extra)) {
    const old = next[lang] || {};
    next[lang] = { ...old, ...(pack.strings && { strings: { ...old.strings, ...pack.strings } }) };
  }
  return next;
}
window.NookpadLocaleData = Object.assign(pbNavMerge(window.NookpadLocaleData || {}, {
  "tr": {
    "strings": {
      "s.area.widgets": "Widget'lar",
      "s.area.apps": "Uygulamalar",
      "s.area.phone": "Telefon",
      "s.pages.lead": "Her sayfa bir widget ızgarasıdır: telefonda 12 sütun × 6 satır (tablette daha fazla satır olur). Soldan bir sayfa seçin, aşağıdaki telefonda widget'larını yerleştirin ve seçeneklerini ayarlayın. Sayfaları sürükleyerek sıralayın; ilki, panelin boştayken döndüğü ana sayfadır. Her profilin kendi sayfaları vardır. Telefonda kaydırın, ses tuşlarını kullanın ya da bir noktaya dokunarak o sayfaya gidin (noktaların üzerinde parmağınızı kaydırarak da seçebilirsiniz); tüm sayfalara genel bakış için geçerli noktaya veya noktaların yanındaki ızgara düğmesine dokunun ya da sayfanın boş bir yerine basılı tutun.",
      "s.shortcuts.lead": "Kısayol ızgarası ve Büyük düğme widget'larının gösterdiği tuşlar. Bir tuş uygulama açabilir, komut çalıştırabilir, tuşlara basabilir, metin yazabilir, birkaç adımı art arda çalıştırabilir (makro), açılıp kapanabilir ya da başka tuşlar arasında sırayla geçebilir; bir tuşu basılı tutmak başka bir tuşu çalıştırabilir. Düzenlemek için bir tuşa tıklayın, sıralamak için sürükleyin. Her profilin kendi kısayolları vardır. Telefon yalnızca tuş kimliğini gönderir; komutlar bu bilgisayardan dışarı çıkmaz.",
      "s.general.lead": "Widget verileri ve bağlantılardan telefona, yapay zekâ ajanlarına ve sisteme kadar tüm ayarlar. Tek başına görmek için soldaki listeden birini seçin.",
      "s.kiosk.lead": "Telefonda panel açık kalsın. Bunların hiçbiri root gerektirmez.",
      "s.wifi.lead": "Bunu açtıktan (ve yeniden başlattıktan) sonra telefonu bir kez USB ile bağlayarak ya da kablosuz eşleyin: <b>Telefonu Wi-Fi ile eşleştir</b>, telefonun kamerasıyla taranacak bir QR kodu gösterir. Ardından telefon bu bilgisayarla HTTPS üzerinden konuşur, yalnızca bu bilgisayarın sertifikasına güvenir ve gizli bir anahtar sunmak zorundadır. Telefon ve bu bilgisayar aynı ağda olmalıdır &mdash; ya da ikisi de başka bir yerden veya ayrı Wi-Fi ağları arasında da çalışan <a href=\"https://tailscale.com\" target=\"_blank\" rel=\"noopener\">Tailscale</a> üzerinde olmalıdır. Bilgisayarın güvenlik duvarı bir kez sorabilir &mdash; izin verin (Windows'ta Tailscale'in kullandığı ağ türünü de işaretleyin)."
    }
  },
  "de": {
    "strings": {
      "s.area.widgets": "Widgets",
      "s.area.apps": "Apps",
      "s.area.phone": "Telefon",
      "s.pages.lead": "Jede Seite ist ein Raster aus Widgets: auf einem Telefon 12 Spalten mal 6 Zeilen (ein Tablet hat mehr Zeilen). Wählen Sie links eine Seite, ordnen Sie ihre Widgets unten auf dem Telefon an und legen Sie ihre Optionen fest. Ziehen Sie Seiten, um sie neu zu sortieren; die erste ist die Startseite, zu der das Panel im Leerlauf zurückkehrt. Jedes Profil hat eigene Seiten. Wischen Sie auf dem Telefon, nutzen Sie die Lautstärketasten oder tippen Sie auf einen Punkt, um zu seiner Seite zu gehen (oder fahren Sie über die Punkte, um eine auszuwählen); tippen Sie auf den aktuellen Punkt oder die Rastertaste neben den Punkten oder halten Sie eine leere Stelle einer Seite gedrückt, um eine Übersicht aller Seiten zu sehen.",
      "s.shortcuts.lead": "Die Tasten, die die Widgets „Shortcut grid“ und „Big button“ anzeigen. Eine Taste kann eine App öffnen, einen Befehl ausführen, Tasten drücken, Text eingeben, mehrere Schritte nacheinander ausführen (ein Makro), ein- und ausschalten oder reihum durch andere Tasten wechseln; das Gedrückthalten einer Taste kann eine weitere auslösen. Klicken Sie eine Taste zum Bearbeiten, ziehen Sie zum Umsortieren. Jedes Profil hat eigene Tasten. Das Telefon sendet nur die Kennung der Taste; Befehle verlassen diesen Computer nie.",
      "s.general.lead": "Alle Einstellungen, von Widget-Daten und Verbindungen über das Telefon und KI-Agenten bis zum System. Wählen Sie links in der Liste eine aus, um sie einzeln zu sehen.",
      "s.kiosk.lead": "Das Telefon bleibt auf dem Panel. Keine dieser Optionen braucht Root.",
      "s.wifi.lead": "Koppeln Sie ein Telefon, indem Sie es nach dem Einschalten dieser Option (und einem Neustart) einmal per USB anschließen, oder ohne Kabel: <b>Telefon per WLAN koppeln</b> zeigt einen QR-Code, den Sie mit der Kamera des Telefons scannen. Danach spricht das Telefon per HTTPS mit diesem Computer, vertraut nur dessen Zertifikat und muss einen geheimen Schlüssel vorweisen. Das Telefon und dieser Computer müssen im selben Netzwerk sein &mdash; oder beide in <a href=\"https://tailscale.com\" target=\"_blank\" rel=\"noopener\">Tailscale</a>, das auch von einem anderen Ort aus oder über getrennte WLANs hinweg funktioniert. Die Firewall des Computers fragt eventuell einmal nach &mdash; erlauben Sie den Zugriff (unter Windows auch den Netzwerktyp ankreuzen, den Tailscale nutzt)."
    }
  },
  "fr": {
    "strings": {
      "s.area.widgets": "Widgets",
      "s.area.apps": "Applications",
      "s.area.phone": "Téléphone",
      "s.pages.lead": "Chaque page est une grille de widgets : 12 colonnes sur 6 lignes sur un téléphone (une tablette ajoute des lignes). Choisissez une page à gauche, disposez ses widgets sur le téléphone ci-dessous et réglez leurs options. Faites glisser les pages pour les réordonner ; la première est la page d'accueil vers laquelle le panneau revient au repos. Chaque profil a ses propres pages. Sur le téléphone, balayez, utilisez les touches de volume ou touchez un point pour aller à sa page (ou glissez le long des points pour en choisir une) ; touchez le point actuel ou le bouton grille à côté des points, ou maintenez un endroit vide d'une page, pour avoir une vue de toutes les pages.",
      "s.shortcuts.lead": "Les touches affichées par les widgets « Shortcut grid » et « Big button ». Une touche peut ouvrir une application, exécuter une commande, appuyer sur des touches, saisir du texte, exécuter plusieurs étapes à la suite (une macro), s'activer et se désactiver, ou passer tour à tour par d'autres touches ; maintenir une touche peut en déclencher une autre. Cliquez sur une touche pour la modifier, faites-la glisser pour la réordonner. Chaque profil a ses propres raccourcis. Le téléphone n'envoie que l'identifiant de la touche ; les commandes ne quittent jamais cet ordinateur.",
      "s.general.lead": "Tous les réglages, des données des widgets et des connexions au téléphone, aux agents IA et au système. Choisissez-en un dans la liste à gauche pour l'afficher seul.",
      "s.kiosk.lead": "Gardez le panneau affiché sur le téléphone. Aucune de ces options ne nécessite le root.",
      "s.wifi.lead": "Jumelez un téléphone en le branchant une fois en USB après avoir activé cette option (et redémarré), ou sans câble : <b>Jumeler un téléphone en Wi-Fi</b> affiche un QR code à scanner avec l'appareil photo du téléphone. Le téléphone communique ensuite en HTTPS avec cet ordinateur, ne fait confiance qu'au certificat de cet ordinateur et doit présenter une clé secrète. Le téléphone et cet ordinateur doivent être sur le même réseau &mdash; ou tous deux sur <a href=\"https://tailscale.com\" target=\"_blank\" rel=\"noopener\">Tailscale</a>, qui fonctionne aussi depuis un autre lieu ou entre des réseaux Wi-Fi distincts. Le pare-feu de l'ordinateur peut demander une fois &mdash; autorisez-le (sous Windows, cochez aussi le type de réseau utilisé par Tailscale)."
    }
  },
  "es": {
    "strings": {
      "s.area.widgets": "Widgets",
      "s.area.apps": "Aplicaciones",
      "s.area.phone": "Teléfono",
      "s.pages.lead": "Cada página es una cuadrícula de widgets: 12 columnas por 6 filas en un teléfono (una tableta añade filas). Elige una página a la izquierda, organiza sus widgets en el teléfono de abajo y ajusta sus opciones. Arrastra las páginas para reordenarlas; la primera es la página de inicio a la que vuelve el panel en reposo. Cada perfil tiene sus propias páginas. En el teléfono, desliza, usa los botones de volumen o toca un punto para ir a su página (o desliza el dedo sobre los puntos para elegir una); toca el punto actual o el botón de cuadrícula junto a los puntos, o mantén pulsado un espacio vacío de una página, para ver todas las páginas.",
      "s.shortcuts.lead": "Las teclas que muestran los widgets «Shortcut grid» y «Big button». Una tecla puede abrir una aplicación, ejecutar un comando, pulsar teclas, escribir texto, ejecutar varios pasos uno tras otro (una macro), activarse y desactivarse, o ir pasando por otras teclas; mantener pulsada una tecla puede ejecutar otra. Haz clic en una tecla para editarla, arrástrala para reordenar. Cada perfil tiene sus propios atajos. El teléfono solo envía el id de la tecla; los comandos nunca salen de este ordenador.",
      "s.general.lead": "Todos los ajustes, desde los datos de los widgets y las conexiones hasta el teléfono, los agentes de IA y el sistema. Elige uno en la lista de la izquierda para verlo por separado.",
      "s.kiosk.lead": "Mantén el panel en el teléfono. Ninguna de estas opciones necesita root.",
      "s.wifi.lead": "Empareja un teléfono conectándolo una vez por USB después de activar esto (y reiniciar), o sin cable: <b>Emparejar teléfono por Wi-Fi</b> muestra un código QR para escanear con la cámara del teléfono. Después, el teléfono se comunica por HTTPS con este ordenador, solo confía en el certificado de este ordenador y tiene que presentar una clave secreta. El teléfono y este ordenador deben estar en la misma red &mdash; o ambos en <a href=\"https://tailscale.com\" target=\"_blank\" rel=\"noopener\">Tailscale</a>, que también funciona desde otro lugar o entre redes Wi-Fi distintas. El cortafuegos del ordenador puede preguntar una vez &mdash; permítelo (en Windows, marca también el tipo de red que usa Tailscale)."
    }
  },
  "it": {
    "strings": {
      "s.area.widgets": "Widget",
      "s.area.apps": "App",
      "s.area.phone": "Telefono",
      "s.pages.lead": "Ogni pagina è una griglia di widget: 12 colonne per 6 righe su un telefono (un tablet aggiunge righe). Scegli una pagina a sinistra, disponi i suoi widget sul telefono qui sotto e imposta le loro opzioni. Trascina le pagine per riordinarle; la prima è la home a cui il pannello torna da inattivo. Ogni profilo ha le sue pagine. Sul telefono scorri, usa i tasti del volume o tocca un punto per andare alla sua pagina (o fai scorrere il dito sui punti per sceglierne una); tocca il punto attuale o il pulsante a griglia accanto ai punti, o tieni premuto un punto vuoto di una pagina, per una panoramica di tutte le pagine.",
      "s.shortcuts.lead": "I tasti mostrati dai widget «Shortcut grid» e «Big button». Un tasto può aprire un'app, eseguire un comando, premere tasti, digitare testo, eseguire più passaggi uno dopo l'altro (una macro), attivarsi e disattivarsi, o passare a turno tra altri tasti; tenere premuto un tasto può eseguirne un altro. Fai clic su un tasto per modificarlo, trascinalo per riordinare. Ogni profilo ha le sue scorciatoie. Il telefono invia solo l'id del tasto; i comandi non escono mai da questo computer.",
      "s.general.lead": "Tutte le impostazioni, dai dati dei widget e dalle connessioni al telefono, agli agenti IA e al sistema. Scegline una nell'elenco a sinistra per vederla da sola.",
      "s.kiosk.lead": "Tieni il pannello sul telefono. Nessuna di queste opzioni richiede il root.",
      "s.wifi.lead": "Associa un telefono collegandolo una volta via USB dopo aver attivato questa opzione (e riavviato), oppure senza cavo: <b>Associa telefono via Wi-Fi</b> mostra un codice QR da inquadrare con la fotocamera del telefono. Il telefono comunica poi in HTTPS con questo computer, si fida solo del certificato di questo computer e deve presentare una chiave segreta. Il telefono e questo computer devono essere sulla stessa rete &mdash; oppure entrambi su <a href=\"https://tailscale.com\" target=\"_blank\" rel=\"noopener\">Tailscale</a>, che funziona anche da un altro luogo o tra reti Wi-Fi separate. Il firewall del computer potrebbe chiedere una volta &mdash; consenti (su Windows, spunta anche il tipo di rete usato da Tailscale)."
    }
  },
  "pt": {
    "strings": {
      "s.area.widgets": "Widgets",
      "s.area.apps": "Aplicações",
      "s.area.phone": "Telemóvel",
      "s.pages.lead": "Cada página é uma grelha de widgets: 12 colunas por 6 linhas num telemóvel (um tablet acrescenta linhas). Escolha uma página à esquerda, organize os seus widgets no telemóvel abaixo e defina as suas opções. Arraste as páginas para as reordenar; a primeira é a página inicial para onde o painel volta quando está parado. Cada perfil tem as suas próprias páginas. No telemóvel, deslize, use as teclas de volume ou toque num ponto para ir para a sua página (ou deslize o dedo pelos pontos para escolher uma); toque no ponto atual ou no botão de grelha ao lado dos pontos, ou mantenha premido um espaço vazio de uma página, para ver todas as páginas.",
      "s.shortcuts.lead": "As teclas mostradas pelos widgets «Shortcut grid» e «Big button». Uma tecla pode abrir uma aplicação, executar um comando, premir teclas, escrever texto, executar vários passos seguidos (uma macro), ligar e desligar, ou alternar entre outras teclas; manter uma tecla premida pode executar outra. Clique numa tecla para a editar, arraste para reordenar. Cada perfil tem os seus próprios atalhos. O telemóvel envia apenas o id da tecla; os comandos nunca saem deste computador.",
      "s.general.lead": "Todas as definições, desde os dados dos widgets e as ligações até ao telemóvel, aos agentes de IA e ao sistema. Escolha uma na lista à esquerda para a ver isoladamente.",
      "s.kiosk.lead": "Mantenha o painel no telemóvel. Nenhuma destas opções precisa de root.",
      "s.wifi.lead": "Emparelhe um telemóvel ligando-o uma vez por USB depois de ativar esta opção (e reiniciar), ou sem cabo: <b>Emparelhar telefone por Wi-Fi</b> mostra um código QR para ler com a câmara do telemóvel. Depois, o telemóvel comunica por HTTPS com este computador, confia apenas no certificado deste computador e tem de apresentar uma chave secreta. O telemóvel e este computador têm de estar na mesma rede &mdash; ou ambos no <a href=\"https://tailscale.com\" target=\"_blank\" rel=\"noopener\">Tailscale</a>, que também funciona a partir de outro local ou entre redes Wi-Fi separadas. A firewall do computador pode perguntar uma vez &mdash; permita (no Windows, assinale também o tipo de rede que o Tailscale usa)."
    }
  },
  "pt-BR": {
    "strings": {
      "s.area.widgets": "Widgets",
      "s.area.apps": "Apps",
      "s.area.phone": "Celular",
      "s.pages.lead": "Cada página é uma grade de widgets: 12 colunas por 6 linhas em um telefone (um tablet adiciona linhas). Escolha uma página à esquerda, organize seus widgets no telefone abaixo e defina suas opções. Arraste as páginas para reordená-las; a primeira é a página inicial para onde o painel volta quando está parado. Cada perfil tem suas próprias páginas. No telefone, deslize, use as teclas de volume ou toque em um ponto para ir para a página dele (ou deslize o dedo pelos pontos para escolher uma); toque no ponto atual ou no botão de grade ao lado dos pontos, ou mantenha pressionado um espaço vazio de uma página, para ver todas as páginas.",
      "s.shortcuts.lead": "As teclas mostradas pelos widgets “Shortcut grid” e “Big button”. Uma tecla pode abrir um app, executar um comando, pressionar teclas, digitar texto, executar várias etapas em sequência (uma macro), ligar e desligar, ou alternar entre outras teclas; segurar uma tecla pode executar outra. Clique em uma tecla para editá-la, arraste para reordenar. Cada perfil tem seus próprios atalhos. O telefone envia apenas o id da tecla; os comandos nunca saem deste computador.",
      "s.general.lead": "Todas as configurações, dos dados dos widgets e conexões ao telefone, aos agentes de IA e ao sistema. Escolha uma na lista à esquerda para vê-la separadamente.",
      "s.kiosk.lead": "Mantenha o telefone no painel. Nenhuma destas opções precisa de root.",
      "s.wifi.lead": "Pareie um telefone conectando-o uma vez via USB depois de ativar isto (e reiniciar), ou sem cabo: <b>Parear telefone via Wi-Fi</b> mostra um QR code para escanear com a câmera do telefone. O telefone então se comunica via HTTPS com este computador, confia apenas no certificado deste computador e precisa apresentar uma chave secreta. O telefone e este computador precisam estar na mesma rede &mdash; ou ambos no <a href=\"https://tailscale.com\" target=\"_blank\" rel=\"noopener\">Tailscale</a>, que também funciona de outro lugar ou entre redes Wi-Fi separadas. O firewall do computador pode perguntar uma vez &mdash; permita (no Windows, marque também o tipo de rede que o Tailscale usa)."
    }
  },
  "ro": {
    "strings": {
      "s.area.widgets": "Widgeturi",
      "s.area.apps": "Aplicații",
      "s.area.phone": "Telefon",
      "s.pages.lead": "Fiecare pagină este o grilă de widgeturi: 12 coloane pe 6 rânduri pe un telefon (o tabletă adaugă rânduri). Alege o pagină în stânga, aranjează-i widgeturile pe telefonul de mai jos și setează-le opțiunile. Trage paginile ca să le reordonezi; prima este pagina principală la care panoul revine când e inactiv. Fiecare profil are paginile lui. Pe telefon, glisează, folosește tastele de volum sau atinge un punct ca să mergi la pagina lui (sau glisează de-a lungul punctelor ca să alegi una); atinge punctul curent sau butonul grilă de lângă puncte, ori ține apăsat pe o zonă goală a unei pagini, pentru o privire de ansamblu asupra tuturor paginilor.",
      "s.shortcuts.lead": "Tastele afișate de widgeturile Grilă de scurtături și Buton mare. O tastă poate deschide o aplicație, rula o comandă, apăsa taste, tasta text, rula mai mulți pași unul după altul (un macro), comuta între pornit și oprit sau trece pe rând prin alte taste; ținerea apăsată a unei taste poate rula alta. Dă clic pe o tastă ca s-o editezi, trage ca să reordonezi. Fiecare profil are scurtăturile lui. Telefonul trimite doar id-ul tastei; comenzile nu părăsesc niciodată acest computer.",
      "s.general.lead": "Toate setările, de la datele widgeturilor și conexiuni la telefon, agenți AI și sistem. Alege una din lista din stânga ca s-o vezi separat.",
      "s.kiosk.lead": "Ține telefonul pe panou. Niciuna dintre acestea nu necesită root.",
      "s.wifi.lead": "Asociază un telefon conectându-l o dată prin USB după ce activezi opțiunea (și repornești) sau fără cablu: <b>Asociază un telefon prin Wi-Fi</b> afișează un cod QR de scanat cu camera telefonului. Apoi telefonul comunică prin HTTPS cu acest computer, are încredere doar în certificatul acestui computer și trebuie să prezinte o cheie secretă. Telefonul și acest computer trebuie să fie în aceeași rețea &mdash; sau amândouă în <a href=\"https://tailscale.com\" target=\"_blank\" rel=\"noopener\">Tailscale</a>, care funcționează și din alt loc sau între rețele Wi-Fi separate. Paravanul de protecție al computerului poate întreba o dată &mdash; permite accesul (pe Windows, bifează și tipul de rețea folosit de Tailscale)."
    }
  },
  "nl": {
    "strings": {
      "s.area.widgets": "Widgets",
      "s.area.apps": "Apps",
      "s.area.phone": "Telefoon",
      "s.pages.lead": "Elke pagina is een raster van widgets: 12 kolommen bij 6 rijen op een telefoon (een tablet voegt rijen toe). Kies links een pagina, rangschik haar widgets op de telefoon hieronder en stel hun opties in. Sleep pagina's om ze te herschikken; de eerste is de homepagina waarheen het paneel bij inactiviteit terugkeert. Elk profiel heeft eigen pagina's. Veeg op de telefoon, gebruik de volumetoetsen of tik op een puntje om naar die pagina te gaan (of schuif over de puntjes om er een te kiezen); tik op het huidige puntje of de rasterknop naast de puntjes, of houd een lege plek op een pagina ingedrukt, voor een overzicht van alle pagina's.",
      "s.shortcuts.lead": "De toetsen die de widgets „Shortcut grid” en „Big button” tonen. Een toets kan een app openen, een opdracht uitvoeren, toetsen indrukken, tekst typen, meerdere stappen na elkaar uitvoeren (een macro), aan- en uitschakelen, of om beurten door andere toetsen gaan; een toets ingedrukt houden kan een andere uitvoeren. Klik op een toets om die te bewerken, sleep om te herschikken. Elk profiel heeft eigen sneltoetsen. De telefoon stuurt alleen de id van de toets; opdrachten verlaten deze computer nooit.",
      "s.general.lead": "Alle instellingen, van widgetgegevens en verbindingen tot de telefoon, AI-agents en het systeem. Kies er links in de lijst een om die apart te bekijken.",
      "s.kiosk.lead": "Houd het paneel op de telefoon. Geen van deze opties heeft root nodig.",
      "s.wifi.lead": "Koppel een telefoon door hem na het inschakelen hiervan (en een herstart) één keer via USB aan te sluiten, of zonder kabel: <b>Telefoon koppelen via Wi-Fi</b> toont een QR-code om met de camera van de telefoon te scannen. Daarna praat de telefoon via HTTPS met deze computer, vertrouwt alleen het certificaat van deze computer en moet een geheime sleutel tonen. De telefoon en deze computer moeten op hetzelfde netwerk zitten &mdash; of allebei op <a href=\"https://tailscale.com\" target=\"_blank\" rel=\"noopener\">Tailscale</a>, dat ook werkt vanaf een andere plek of tussen aparte Wi-Fi-netwerken. De firewall van de computer kan één keer vragen &mdash; sta het toe (vink op Windows ook het netwerktype aan dat Tailscale gebruikt)."
    }
  },
  "pl": {
    "strings": {
      "s.area.widgets": "Widżety",
      "s.area.apps": "Aplikacje",
      "s.area.phone": "Telefon",
      "s.pages.lead": "Każda strona to siatka widżetów: 12 kolumn na 6 wierszy na telefonie (tablet dodaje wiersze). Wybierz stronę po lewej, rozmieść jej widżety na telefonie poniżej i ustaw ich opcje. Przeciągnij strony, by zmienić ich kolejność; pierwsza jest stroną główną, do której panel wraca po bezczynności. Każdy profil ma własne strony. Na telefonie przesuń palcem, użyj klawiszy głośności lub dotknij kropki, by przejść do jej strony (albo przesuń palcem po kropkach, by wybrać stronę); dotknij bieżącej kropki lub przycisku siatki obok kropek albo przytrzymaj puste miejsce na stronie, by zobaczyć przegląd wszystkich stron.",
      "s.shortcuts.lead": "Klawisze wyświetlane przez widżety „Shortcut grid” i „Big button”. Klawisz może otworzyć aplikację, uruchomić polecenie, nacisnąć klawisze, wpisać tekst, wykonać kilka kroków po kolei (makro), włączać się i wyłączać albo przełączać kolejno między innymi klawiszami; przytrzymanie klawisza może uruchomić inny. Kliknij klawisz, by go edytować, przeciągnij, by zmienić kolejność. Każdy profil ma własne skróty. Telefon wysyła tylko identyfikator klawisza; polecenia nigdy nie opuszczają tego komputera.",
      "s.general.lead": "Wszystkie ustawienia, od danych widżetów i połączeń po telefon, agentów AI i system. Wybierz jedno z listy po lewej, by zobaczyć je osobno.",
      "s.kiosk.lead": "Utrzymuj panel na telefonie. Żadna z tych opcji nie wymaga roota.",
      "s.wifi.lead": "Sparuj telefon, podłączając go raz przez USB po włączeniu tej opcji (i ponownym uruchomieniu), albo bez kabla: <b>Sparuj telefon przez Wi-Fi</b> pokazuje kod QR do zeskanowania aparatem telefonu. Telefon komunikuje się potem z tym komputerem przez HTTPS, ufa tylko certyfikatowi tego komputera i musi przedstawić tajny klucz. Telefon i ten komputer muszą być w tej samej sieci &mdash; albo oba w <a href=\"https://tailscale.com\" target=\"_blank\" rel=\"noopener\">Tailscale</a>, który działa też z innego miejsca lub między oddzielnymi sieciami Wi-Fi. Zapora komputera może raz zapytać &mdash; zezwól (w Windows zaznacz też typ sieci, którego używa Tailscale)."
    }
  },
  "ru": {
    "strings": {
      "s.area.widgets": "Виджеты",
      "s.area.apps": "Приложения",
      "s.area.phone": "Телефон",
      "s.pages.lead": "Каждая страница — сетка виджетов: 12 столбцов на 6 строк на телефоне (на планшете строк больше). Выберите страницу слева, разместите её виджеты на телефоне ниже и задайте их параметры. Перетащите страницы, чтобы изменить порядок; первая — домашняя, к ней панель возвращается после простоя. У каждого профиля свои страницы. На телефоне смахивайте, используйте клавиши громкости или коснитесь точки, чтобы перейти на её страницу (либо проведите пальцем по точкам, чтобы выбрать страницу); коснитесь текущей точки или кнопки-сетки рядом с точками либо удерживайте пустое место на странице, чтобы увидеть обзор всех страниц.",
      "s.shortcuts.lead": "Клавиши, которые показывают виджеты «Shortcut grid» и «Big button». Клавиша может открыть приложение, выполнить команду, нажать клавиши, ввести текст, выполнить несколько шагов подряд (макрос), включаться и выключаться или по очереди переключаться между другими клавишами; удержание клавиши может запустить другую. Щёлкните клавишу для правки, перетащите для изменения порядка. У каждого профиля свои клавиши. Телефон передаёт только id клавиши; команды никогда не покидают этот компьютер.",
      "s.general.lead": "Все настройки — от данных виджетов и подключений до телефона, ИИ-агентов и системы. Выберите пункт в списке слева, чтобы увидеть его отдельно.",
      "s.kiosk.lead": "Не давать телефону уходить с панели. Ни одна из этих настроек не требует root.",
      "s.wifi.lead": "Привяжите телефон, один раз подключив его по USB после включения этой настройки (и перезапуска), или без кабеля: <b>Привязать телефон по Wi-Fi</b> покажет QR-код, который нужно отсканировать камерой телефона. Затем телефон общается с этим компьютером по HTTPS, доверяет только его сертификату и должен предъявить секретный ключ. Телефон и этот компьютер должны быть в одной сети &mdash; или оба в <a href=\"https://tailscale.com\" target=\"_blank\" rel=\"noopener\">Tailscale</a>, который работает и из другого места, и между разными сетями Wi-Fi. Брандмауэр компьютера может спросить один раз &mdash; разрешите (в Windows отметьте также тип сети, который использует Tailscale)."
    }
  },
  "el": {
    "strings": {
      "s.area.widgets": "Γραφικά στοιχεία",
      "s.area.apps": "Εφαρμογές",
      "s.area.phone": "Τηλέφωνο",
      "s.pages.lead": "Κάθε σελίδα είναι ένα πλέγμα από widget: 12 στήλες επί 6 σειρές σε τηλέφωνο (ένα tablet προσθέτει σειρές). Διάλεξε μια σελίδα αριστερά, τακτοποίησε τα widget της στο τηλέφωνο παρακάτω και όρισε τις επιλογές τους. Σύρε τις σελίδες για να αλλάξεις τη σειρά τους· η πρώτη είναι η αρχική σελίδα, στην οποία επιστρέφει ο πίνακας όταν δεν τον αγγίζει κανείς. Κάθε προφίλ έχει τις δικές του σελίδες. Στο τηλέφωνο, σύρε το δάχτυλο, χρησιμοποίησε τα πλήκτρα έντασης ή πάτα μια τελεία για να πας στη σελίδα της (ή σύρε το δάχτυλο πάνω στις τελείες για να διαλέξεις μία)· πάτα την τρέχουσα τελεία ή το κουμπί πλέγματος δίπλα στις τελείες, ή κράτα πατημένο ένα κενό σημείο μιας σελίδας, για να δεις όλες τις σελίδες μαζί.",
      "s.shortcuts.lead": "Τα πλήκτρα που εμφανίζουν τα widget Πλέγμα συντομεύσεων και Μεγάλο κουμπί. Ένα πλήκτρο μπορεί να ανοίξει μια εφαρμογή, να εκτελέσει μια εντολή, να πατήσει πλήκτρα, να πληκτρολογήσει κείμενο, να εκτελέσει πολλά βήματα το ένα μετά το άλλο (μια μακροεντολή), να ενεργοποιείται και να απενεργοποιείται, ή να περνά διαδοχικά από άλλα πλήκτρα· το κράτημα ενός πλήκτρου μπορεί να εκτελέσει ένα άλλο. Κάνε κλικ σε ένα πλήκτρο για να το επεξεργαστείς και σύρε για να αλλάξεις τη σειρά. Κάθε προφίλ έχει τις δικές του συντομεύσεις. Το τηλέφωνο στέλνει μόνο το id του πλήκτρου· οι εντολές δεν φεύγουν ποτέ από αυτόν τον υπολογιστή.",
      "s.general.lead": "Όλες οι ρυθμίσεις, από τα δεδομένα των widget και τις συνδέσεις μέχρι το τηλέφωνο, τους πράκτορες AI και το σύστημα. Διάλεξε μία στη λίστα αριστερά για να τη δεις μόνη της.",
      "s.kiosk.lead": "Κράτα τον πίνακα μόνιμα στην οθόνη του τηλεφώνου. Καμία από αυτές τις επιλογές δεν χρειάζεται root.",
      "s.wifi.lead": "Κάνε σύζευξη ενός τηλεφώνου συνδέοντάς το μία φορά με USB, αφού ενεργοποιήσεις αυτή τη ρύθμιση (και κάνεις επανεκκίνηση), ή χωρίς καλώδιο: το κουμπί <b>Σύζευξη τηλεφώνου μέσω Wi-Fi</b> εμφανίζει έναν κωδικό QR για σάρωση με την κάμερα του τηλεφώνου. Στη συνέχεια το τηλέφωνο επικοινωνεί μέσω HTTPS με αυτόν τον υπολογιστή, εμπιστεύεται μόνο το πιστοποιητικό του και πρέπει να δείξει ένα μυστικό κλειδί. Το τηλέφωνο και αυτός ο υπολογιστής πρέπει να είναι στο ίδιο δίκτυο &mdash; ή και τα δύο στο <a href=\"https://tailscale.com\" target=\"_blank\" rel=\"noopener\">Tailscale</a>, που δουλεύει και από άλλο μέρος ή μεταξύ διαφορετικών δικτύων Wi-Fi. Το τείχος προστασίας του υπολογιστή μπορεί να ρωτήσει μία φορά &mdash; επίτρεψέ το (στα Windows, τσέκαρε και τον τύπο δικτύου που χρησιμοποιεί το Tailscale)."
    }
  },
  "vi": {
    "strings": {
      "s.area.widgets": "Tiện ích",
      "s.area.apps": "Ứng dụng",
      "s.area.phone": "Điện thoại",
      "s.pages.lead": "Mỗi trang là một lưới widget: 12 cột × 6 hàng trên điện thoại (máy tính bảng có thêm hàng). Chọn một trang ở bên trái, sắp xếp các widget của nó trên chiếc điện thoại bên dưới và đặt tùy chọn cho chúng. Kéo các trang để sắp xếp lại; trang đầu tiên là trang chủ mà bảng điều khiển quay về khi không hoạt động. Mỗi hồ sơ có các trang riêng. Trên điện thoại, vuốt, dùng phím âm lượng, hoặc chạm vào một chấm để đến trang của nó (hoặc trượt ngón tay dọc các chấm để chọn một trang); chạm vào chấm hiện tại hoặc nút lưới cạnh các chấm, hoặc nhấn giữ một chỗ trống trên trang, để xem tổng quan tất cả các trang.",
      "s.shortcuts.lead": "Các phím được hiển thị bởi widget Lưới phím tắt và Nút lớn. Một phím có thể mở ứng dụng, chạy lệnh, nhấn phím, gõ văn bản, chạy nhiều bước nối tiếp nhau (một macro), bật và tắt, hoặc lần lượt chuyển qua các phím khác; giữ một phím có thể chạy một phím khác. Nhấp vào một phím để chỉnh sửa, kéo để sắp xếp lại. Mỗi hồ sơ có các phím tắt riêng. Điện thoại chỉ gửi id của phím; các lệnh không bao giờ rời khỏi máy tính này.",
      "s.general.lead": "Mọi cài đặt, từ dữ liệu widget và kết nối đến điện thoại, tác nhân AI và hệ thống. Chọn một mục trong danh sách bên trái để xem riêng mục đó.",
      "s.kiosk.lead": "Giữ điện thoại ở bảng điều khiển. Không mục nào trong số này cần root.",
      "s.wifi.lead": "Ghép nối điện thoại bằng cách cắm USB một lần sau khi bật mục này (và khởi động lại), hoặc không cần cáp: <b>Ghép nối điện thoại qua Wi-Fi</b> hiện mã QR để quét bằng camera điện thoại. Sau đó điện thoại giao tiếp HTTPS với máy tính này, chỉ tin chứng chỉ của máy tính này và phải xuất trình một khóa bí mật. Điện thoại và máy tính này phải cùng một mạng &mdash; hoặc cùng dùng <a href=\"https://tailscale.com\" target=\"_blank\" rel=\"noopener\">Tailscale</a>, cách này cũng dùng được từ nơi khác hoặc qua các mạng Wi-Fi khác nhau. Tường lửa của máy tính có thể hỏi một lần &mdash; hãy cho phép (trên Windows, tích cả loại mạng mà Tailscale dùng)."
    }
  },
  "zh": {
    "strings": {
      "s.area.widgets": "小组件",
      "s.area.apps": "应用",
      "s.area.phone": "手机",
      "s.pages.lead": "每个页面是一个小组件网格：在手机上为 12 列 × 6 行（平板会增加行数）。在左侧选择一个页面，在下方手机上排列其小组件并设置选项。拖动页面可重新排序；第一页是面板闲置时返回的主页。每个配置文件都有自己的页面。在手机上滑动、使用音量键，或点按某个圆点前往对应页面（也可在圆点上滑动手指来选择）；点按当前圆点或圆点旁的网格按钮，或长按页面的空白处，即可查看所有页面的概览。",
      "s.shortcuts.lead": "「快捷方式网格」和「大按钮」小组件显示的按键。按键可以打开应用、运行命令、按下按键、输入文本、依次运行多个步骤（宏）、切换开关，或在其他按键之间轮换；按住按键还可以运行另一个按键。点击按键进行编辑，拖动以重新排序。每个配置文件都有自己的快捷方式。手机只发送按键 ID；命令不会离开这台电脑。",
      "s.general.lead": "所有设置，从小组件数据和连接到手机、AI 代理和系统。在左侧列表中选择一项即可单独查看。",
      "s.kiosk.lead": "让手机保持显示面板。这些选项都无需 root。",
      "s.wifi.lead": "打开此选项（并重新启动）后，用 USB 连接一次即可配对手机；也可以不用线缆：<b>通过 Wi-Fi 配对手机</b>会显示一个二维码，用手机相机扫描即可。之后手机通过 HTTPS 与这台电脑通信，只信任这台电脑的证书，并且必须出示密钥。手机和这台电脑必须在同一网络 &mdash; 或都接入 <a href=\"https://tailscale.com\" target=\"_blank\" rel=\"noopener\">Tailscale</a>，它也能在异地或跨不同 Wi-Fi 网络使用。电脑的防火墙可能会询问一次 &mdash; 请允许（在 Windows 上，还要勾选 Tailscale 使用的网络类型）。"
    }
  },
  "ja": {
    "strings": {
      "s.area.widgets": "ウィジェット",
      "s.area.apps": "アプリ",
      "s.area.phone": "スマートフォン",
      "s.pages.lead": "各ページはウィジェットのグリッドです。スマートフォンでは 12 列 × 6 行です（タブレットでは行が増えます）。左側でページを選び、下のスマートフォン上でウィジェットを配置してオプションを設定します。ページをドラッグすると並べ替えられます。最初のページは、操作がないときにパネルが戻るホームページです。プロファイルごとに独自のページがあります。スマートフォンではスワイプ、音量キーのほか、点をタップするとそのページに移動します（点の上で指をスライドして選ぶこともできます）。現在の点か点の横のグリッドボタンをタップするか、ページの空いている所を長押しすると、全ページの一覧が表示されます。",
      "s.shortcuts.lead": "ショートカットグリッドと大きなボタンウィジェットに表示されるキーです。キーでは、アプリを開く、コマンドを実行する、キーを押す、テキストを入力する、複数のステップを順に実行する（マクロ）、オン／オフを切り替える、他のキーを順番に切り替える、といった操作ができます。キーを長押しすると別のキーを実行することもできます。キーをクリックすると編集、ドラッグすると並べ替えができます。プロファイルごとに独自のショートカットがあります。スマートフォンはキーの id だけを送信し、コマンドがこのコンピューターの外に出ることはありません。",
      "s.general.lead": "ウィジェットのデータや接続から、スマートフォン、AI エージェント、システムまで、すべての設定です。左のリストから項目を選ぶと、その設定だけを表示できます。",
      "s.kiosk.lead": "スマートフォンにパネルを表示したままにします。どれも root は不要です。",
      "s.wifi.lead": "これをオンにして（再起動して）から USB で一度接続するとスマートフォンをペアリングできます。ケーブルなしでも可能です：<b>Wi-Fi でスマートフォンをペアリング</b> を押すと QR コードが表示されるので、スマートフォンのカメラで読み取ります。その後、スマートフォンはこのコンピューターと HTTPS で通信し、このコンピューターの証明書だけを信頼し、秘密鍵を提示する必要があります。スマートフォンとこのコンピューターは同じネットワーク上にある必要があります &mdash; または両方が <a href=\"https://tailscale.com\" target=\"_blank\" rel=\"noopener\">Tailscale</a> に接続していれば、別の場所からでも、別々の Wi-Fi ネットワーク間でも使えます。コンピューターのファイアウォールが一度確認を求めることがあります &mdash; 許可してください（Windows では Tailscale が使うネットワークの種類にもチェックを入れてください）。",
      "s.wifi.pair": "Wi-Fi でスマートフォンをペアリング"
    }
  },
  "ko": {
    "strings": {
      "s.area.widgets": "위젯",
      "s.area.apps": "앱",
      "s.area.phone": "휴대폰",
      "s.pages.lead": "각 페이지는 위젯 그리드입니다. 휴대폰에서는 12열 × 6행입니다(태블릿에서는 행이 늘어납니다). 왼쪽에서 페이지를 선택하고, 아래 휴대폰에서 위젯을 배치하고 옵션을 설정하세요. 페이지를 드래그하여 순서를 바꿀 수 있으며, 첫 번째 페이지는 패널이 유휴 상태일 때 돌아가는 홈 페이지입니다. 프로필마다 자체 페이지가 있습니다. 휴대폰에서 스와이프하거나 볼륨 키를 쓰거나, 점을 탭하면 그 페이지로 이동합니다(점 위로 손가락을 밀어 고를 수도 있습니다). 현재 점이나 점 옆의 격자 버튼을 탭하거나 페이지의 빈 곳을 길게 누르면 모든 페이지의 개요가 표시됩니다.",
      "s.shortcuts.lead": "단축키 격자와 큰 버튼 위젯에 나타나는 키입니다. 키로 앱 열기, 명령 실행, 키 누르기, 텍스트 입력, 여러 단계를 차례로 실행(매크로), 켜기/끄기 전환, 다른 키들을 순환하기를 할 수 있으며, 키를 길게 누르면 다른 키를 실행할 수도 있습니다. 키를 클릭하면 편집할 수 있고, 드래그하면 재정렬할 수 있습니다. 프로필마다 자체 단축키가 있습니다. 휴대폰은 키 ID만 보내며, 명령은 이 컴퓨터 밖으로 나가지 않습니다.",
      "s.general.lead": "위젯 데이터와 연결부터 휴대폰, AI 에이전트, 시스템까지 모든 설정입니다. 왼쪽 목록에서 하나를 선택하면 그 설정만 따로 볼 수 있습니다.",
      "s.kiosk.lead": "휴대폰에 패널을 계속 띄워 둡니다. 이 중 어느 것도 루트가 필요하지 않습니다.",
      "s.wifi.lead": "이 옵션을 켠 뒤(그리고 다시 시작한 뒤) 휴대폰을 USB로 한 번 연결하면 페어링됩니다. 케이블 없이도 가능합니다: <b>Wi-Fi로 휴대폰 페어링</b>을 누르면 휴대폰 카메라로 스캔할 QR 코드가 표시됩니다. 그 후 휴대폰은 이 컴퓨터와 HTTPS로 통신하고, 이 컴퓨터의 인증서만 신뢰하며, 비밀 키를 제시해야 합니다. 휴대폰과 이 컴퓨터는 같은 네트워크에 있어야 합니다 &mdash; 또는 둘 다 <a href=\"https://tailscale.com\" target=\"_blank\" rel=\"noopener\">Tailscale</a>에 연결되어 있으면 다른 장소에서나 서로 다른 Wi-Fi 네트워크 간에도 작동합니다. 컴퓨터의 방화벽이 한 번 물어볼 수 있습니다 &mdash; 허용하세요(Windows에서는 Tailscale이 사용하는 네트워크 유형도 체크하세요).",
      "s.wifi.pair": "Wi-Fi로 휴대폰 페어링"
    }
  },
  "id": {
    "strings": {
      "s.area.widgets": "Widget",
      "s.area.apps": "Aplikasi",
      "s.area.phone": "Ponsel",
      "s.pages.lead": "Setiap halaman adalah grid widget: 12 kolom kali 6 baris di ponsel (tablet menambah baris). Pilih halaman di sebelah kiri, atur widgetnya di ponsel di bawah, dan tetapkan opsinya. Seret halaman untuk mengubah urutannya; yang pertama adalah halaman utama yang dituju panel saat tidak digunakan. Setiap profil punya halamannya sendiri. Di ponsel, geser, gunakan tombol volume, atau ketuk sebuah titik untuk membuka halamannya (atau geser jari di sepanjang titik untuk memilih satu); ketuk titik saat ini atau tombol kisi di samping titik, atau tekan lama bagian kosong sebuah halaman, untuk melihat ikhtisar semua halaman.",
      "s.shortcuts.lead": "Tombol yang ditampilkan oleh widget grid Jalan Pintas dan Tombol besar. Sebuah tombol dapat membuka aplikasi, menjalankan perintah, menekan tombol keyboard, mengetik teks, menjalankan beberapa langkah berurutan (makro), menyala dan mati, atau bergiliran melalui tombol lain; menahan tombol dapat menjalankan tombol lain. Klik tombol untuk mengeditnya, seret untuk mengubah urutan. Setiap profil punya pintasannya sendiri. Ponsel hanya mengirim id tombol; perintah tidak pernah keluar dari komputer ini.",
      "s.general.lead": "Semua pengaturan, dari data widget dan koneksi hingga ponsel, agen AI, dan sistem. Pilih salah satu di daftar sebelah kiri untuk melihatnya secara terpisah.",
      "s.kiosk.lead": "Biarkan panel tetap tampil di ponsel. Tidak ada yang memerlukan root.",
      "s.wifi.lead": "Pasangkan ponsel dengan mencolokkannya sekali melalui USB setelah mengaktifkan ini (dan memulai ulang), atau tanpa kabel: <b>Pasangkan ponsel melalui Wi-Fi</b> menampilkan kode QR untuk dipindai dengan kamera ponsel. Setelah itu ponsel berkomunikasi lewat HTTPS dengan komputer ini, hanya memercayai sertifikat komputer ini, dan harus menunjukkan kunci rahasia. Ponsel dan komputer ini harus berada di jaringan yang sama &mdash; atau keduanya di <a href=\"https://tailscale.com\" target=\"_blank\" rel=\"noopener\">Tailscale</a>, yang juga berfungsi dari tempat lain atau antar jaringan Wi-Fi yang berbeda. Firewall komputer mungkin bertanya sekali &mdash; izinkan (di Windows, centang juga jenis jaringan yang digunakan Tailscale).",
      "s.wifi.pair": "Pasangkan ponsel melalui Wi-Fi"
    }
  },
  "th": {
    "strings": {
      "s.area.widgets": "วิดเจ็ต",
      "s.area.apps": "แอป",
      "s.area.phone": "โทรศัพท์",
      "s.pages.lead": "แต่ละหน้าเป็นตารางวิดเจ็ต: 12 คอลัมน์ × 6 แถวบนโทรศัพท์ (แท็บเล็ตจะมีแถวเพิ่มขึ้น) เลือกหน้าทางด้านซ้าย จัดวางวิดเจ็ตของหน้านั้นบนโทรศัพท์ด้านล่าง แล้วตั้งค่าตัวเลือกของวิดเจ็ต ลากหน้าเพื่อจัดลำดับใหม่ หน้าแรกคือหน้าหลักที่พาเนลจะกลับไปเมื่อไม่มีการใช้งาน แต่ละโปรไฟล์มีหน้าของตัวเอง บนโทรศัพท์ ให้ปัด ใช้ปุ่มปรับระดับเสียง หรือแตะจุดเพื่อไปยังหน้านั้น (หรือเลื่อนนิ้วไปตามจุดเพื่อเลือกหน้า) แตะจุดปัจจุบันหรือปุ่มตารางข้างจุด หรือกดค้างที่ส่วนว่างของหน้า เพื่อดูภาพรวมของทุกหน้า",
      "s.shortcuts.lead": "ปุ่มที่แสดงในวิดเจ็ตตารางทางลัดและปุ่มใหญ่ ปุ่มหนึ่งสามารถเปิดแอป เรียกใช้คำสั่ง กดแป้นพิมพ์ พิมพ์ข้อความ เรียกใช้หลายขั้นตอนต่อกัน (มาโคร) เปิดและปิด หรือวนผ่านปุ่มอื่นๆ ได้ การกดปุ่มค้างไว้สามารถเรียกใช้ปุ่มอื่นได้ คลิกปุ่มเพื่อแก้ไข ลากเพื่อจัดลำดับใหม่ แต่ละโปรไฟล์มีทางลัดของตัวเอง โทรศัพท์ส่งเพียง id ของปุ่มเท่านั้น คำสั่งจะไม่ออกไปจากคอมพิวเตอร์เครื่องนี้",
      "s.general.lead": "การตั้งค่าทั้งหมด ตั้งแต่ข้อมูลวิดเจ็ตและการเชื่อมต่อ ไปจนถึงโทรศัพท์ เอเจนต์ AI และระบบ เลือกรายการหนึ่งในรายการทางซ้ายเพื่อดูแยกเฉพาะรายการนั้น",
      "s.kiosk.lead": "ให้โทรศัพท์แสดงพาเนลไว้ตลอด ไม่มีตัวเลือกใดที่ต้องใช้ root",
      "s.wifi.lead": "จับคู่โทรศัพท์โดยเสียบสาย USB หนึ่งครั้งหลังจากเปิดตัวเลือกนี้ (และเริ่มใหม่) หรือไม่ต้องใช้สาย: <b>จับคู่โทรศัพท์ผ่าน Wi-Fi</b> จะแสดงรหัส QR ให้สแกนด้วยกล้องของโทรศัพท์ จากนั้นโทรศัพท์จะสื่อสารกับคอมพิวเตอร์เครื่องนี้ผ่าน HTTPS เชื่อถือเฉพาะใบรับรองของคอมพิวเตอร์เครื่องนี้ และต้องแสดงคีย์ลับ โทรศัพท์และคอมพิวเตอร์เครื่องนี้ต้องอยู่ในเครือข่ายเดียวกัน &mdash; หรือทั้งคู่อยู่บน <a href=\"https://tailscale.com\" target=\"_blank\" rel=\"noopener\">Tailscale</a> ซึ่งใช้งานได้จากที่อื่นหรือข้ามเครือข่าย Wi-Fi ที่แยกกันด้วย ไฟร์วอลล์ของคอมพิวเตอร์อาจถามหนึ่งครั้ง &mdash; ให้อนุญาต (บน Windows ให้เลือกประเภทเครือข่ายที่ Tailscale ใช้ด้วย)",
      "s.wifi.pair": "จับคู่โทรศัพท์ผ่าน Wi-Fi"
    }
  },
  "uk": {
    "strings": {
      "s.area.widgets": "Віджети",
      "s.area.apps": "Застосунки",
      "s.area.phone": "Телефон",
      "s.pages.lead": "Кожна сторінка — це сітка віджетів: 12 стовпців на 6 рядків на телефоні (на планшеті рядків більше). Виберіть сторінку ліворуч, розташуйте її віджети на телефоні нижче й задайте їхні параметри. Перетягуйте сторінки, щоб змінити порядок; перша — домашня, до неї панель повертається після бездіяльності. Кожен профіль має власні сторінки. На телефоні гортайте, скористайтеся клавішами гучності або торкніться крапки, щоб перейти на її сторінку (або проведіть пальцем по крапках, щоб вибрати сторінку); торкніться поточної крапки чи кнопки-сітки поруч із крапками або довго натисніть на порожнє місце сторінки, щоб побачити огляд усіх сторінок.",
      "s.shortcuts.lead": "Клавіші, які показують віджети «Ґратка скорочень» і «Велика кнопка». Клавіша може відкрити застосунок, виконати команду, натиснути клавіші, ввести текст, виконати кілька кроків поспіль (макрос), вмикатися й вимикатися або по черзі перемикатися між іншими клавішами; утримання клавіші може запустити іншу. Клацніть клавішу, щоб змінити її, перетягніть, щоб змінити порядок. Кожен профіль має власні скорочення. Телефон надсилає лише ідентифікатор клавіші; команди ніколи не залишають цей комп’ютер.",
      "s.general.lead": "Усі налаштування — від даних віджетів і з’єднань до телефона, ШІ-агентів і системи. Виберіть пункт у списку ліворуч, щоб побачити його окремо.",
      "s.kiosk.lead": "Тримайте панель на телефоні. Жоден із цих варіантів не потребує root.",
      "s.wifi.lead": "Спаруйте телефон, один раз підключивши його через USB після ввімкнення цього параметра (і перезапуску), або без кабелю: <b>Спарування телефону через Wi-Fi</b> показує QR-код, який треба відсканувати камерою телефона. Після цього телефон спілкується з цим комп’ютером через HTTPS, довіряє лише сертифікату цього комп’ютера й мусить надати секретний ключ. Телефон і цей комп’ютер мають бути в одній мережі &mdash; або обидва в <a href=\"https://tailscale.com\" target=\"_blank\" rel=\"noopener\">Tailscale</a>, який працює й з іншого місця, і між окремими мережами Wi-Fi. Брандмауер комп’ютера може один раз запитати &mdash; дозвольте (у Windows позначте також тип мережі, який використовує Tailscale).",
      "s.wifi.pair": "Спарування телефону через Wi-Fi"
    }
  },
  "hi": {
    "strings": {
      "s.area.widgets": "विजेट",
      "s.area.apps": "ऐप्स",
      "s.area.phone": "फ़ोन",
      "s.pages.lead": "हर पेज विजेट्स का एक ग्रिड है: फ़ोन पर 12 कॉलम × 6 पंक्तियाँ (टैबलेट पर पंक्तियाँ बढ़ जाती हैं). बाईं ओर कोई पेज चुनें, नीचे फ़ोन पर उसके विजेट्स व्यवस्थित करें और उनके विकल्प सेट करें. पेजों का क्रम बदलने के लिए उन्हें खींचें; पहला पेज होम पेज है, जिस पर पैनल निष्क्रिय होने पर लौट आता है. हर प्रोफ़ाइल के अपने पेज होते हैं. फ़ोन पर स्वाइप करें, वॉल्यूम कुंजियों का उपयोग करें, या किसी बिंदु पर टैप करके उसके पेज पर जाएँ (या बिंदुओं पर उँगली सरकाकर कोई पेज चुनें); सभी पेजों की झलक के लिए मौजूदा बिंदु या बिंदुओं के पास वाले ग्रिड बटन पर टैप करें, या किसी पेज की खाली जगह को देर तक दबाएँ.",
      "s.shortcuts.lead": "शॉर्टकट ग्रिड और बड़ा बटन विजेट द्वारा दिखाई गई कुंजियाँ. कोई कुंजी ऐप खोल सकती है, कमांड चला सकती है, कुंजियाँ दबा सकती है, टेक्स्ट टाइप कर सकती है, कई चरण एक के बाद एक चला सकती है (मैक्रो), चालू-बंद हो सकती है, या बारी-बारी से दूसरी कुंजियों पर जा सकती है; किसी कुंजी को दबाए रखने से कोई दूसरी कुंजी चल सकती है. संपादित करने के लिए कुंजी पर क्लिक करें, क्रम बदलने के लिए खींचें. हर प्रोफ़ाइल के अपने शॉर्टकट होते हैं. फ़ोन केवल कुंजी का id भेजता है; कमांड कभी इस कंप्यूटर से बाहर नहीं जाते.",
      "s.general.lead": "हर सेटिंग, विजेट डेटा और कनेक्शन से लेकर फ़ोन, AI एजेंट और सिस्टम तक. किसी एक को अलग से देखने के लिए बाईं ओर की सूची में से उसे चुनें.",
      "s.kiosk.lead": "फ़ोन पर पैनल बनाए रखें. इनमें से किसी के लिए भी रूट की ज़रूरत नहीं है.",
      "s.wifi.lead": "इसे चालू करने (और फिर से शुरू करने) के बाद फ़ोन को एक बार USB से जोड़कर पेयर करें, या बिना केबल के: <b>Wi-Fi पर फ़ोन पेयर करें</b> एक QR कोड दिखाता है, जिसे फ़ोन के कैमरे से स्कैन करना है. इसके बाद फ़ोन इस कंप्यूटर से HTTPS पर बात करता है, केवल इस कंप्यूटर के प्रमाणपत्र पर भरोसा करता है और उसे एक गुप्त कुंजी दिखानी होती है. फ़ोन और यह कंप्यूटर एक ही नेटवर्क पर होने चाहिए &mdash; या दोनों <a href=\"https://tailscale.com\" target=\"_blank\" rel=\"noopener\">Tailscale</a> पर, जो किसी दूसरी जगह से या अलग-अलग Wi-Fi नेटवर्क के बीच भी काम करता है. कंप्यूटर का फ़ायरवॉल एक बार पूछ सकता है &mdash; अनुमति दें (Windows पर, Tailscale जिस नेटवर्क प्रकार का उपयोग करता है उसे भी चुनें).",
      "s.wifi.pair": "Wi-Fi पर फ़ोन पेयर करें"
    }
  },
  "cs": {
    "strings": {
      "s.area.widgets": "Widgety",
      "s.area.apps": "Aplikace",
      "s.area.phone": "Telefon",
      "s.pages.lead": "Každá stránka je mřížka widgetů: na telefonu 12 sloupců × 6 řádků (tablet přidává řádky). Vyberte stránku vlevo, uspořádejte její widgety na telefonu níže a nastavte jejich možnosti. Přetažením stránek změníte jejich pořadí; první z nich je domovská stránka, na kterou se panel vrátí, když je nečinný. Každý profil má vlastní stránky. Na telefonu přejeďte prstem, použijte tlačítka hlasitosti nebo klepněte na tečku a přejděte na její stránku (nebo přejeďte prstem po tečkách a jednu vyberte); klepnutím na aktuální tečku nebo na tlačítko mřížky vedle teček, případně dlouhým stisknutím prázdného místa stránky, zobrazíte přehled všech stránek.",
      "s.shortcuts.lead": "Klávesy zobrazené ve widgetech Mřížka zkratek a Velké tlačítko. Klávesa může otevřít aplikaci, spustit příkaz, stisknout klávesy, napsat text, provést několik kroků po sobě (makro), zapínat a vypínat se nebo postupně přepínat mezi jinými klávesami; podržení klávesy může spustit jinou. Kliknutím na klávesu ji upravíte, přetažením změníte pořadí. Každý profil má vlastní zkratky. Telefon odešle pouze ID klávesy; příkazy nikdy neopustí tento počítač.",
      "s.general.lead": "Všechna nastavení, od dat widgetů a připojení po telefon, agenty AI a systém. Vyberte jedno v seznamu vlevo a zobrazí se samostatně.",
      "s.kiosk.lead": "Udržujte panel na telefonu. Žádná z těchto možností nevyžaduje root.",
      "s.wifi.lead": "Spárujte telefon tak, že ho po zapnutí této možnosti (a restartu) jednou připojíte přes USB, nebo bez kabelu: <b>Párování telefonu přes Wi-Fi</b> zobrazí QR kód, který naskenujete fotoaparátem telefonu. Telefon pak s tímto počítačem komunikuje přes HTTPS, důvěřuje pouze certifikátu tohoto počítače a musí předložit tajný klíč. Telefon a tento počítač musí být ve stejné síti &mdash; nebo oba v <a href=\"https://tailscale.com\" target=\"_blank\" rel=\"noopener\">Tailscale</a>, což funguje i z jiného místa nebo mezi oddělenými sítěmi Wi-Fi. Brána firewall počítače se může jednou zeptat &mdash; povolte to (ve Windows zaškrtněte také typ sítě, který používá Tailscale)."
    }
  },
  "ar": {
    "strings": {
      "s.area.widgets": "الأدوات",
      "s.area.apps": "التطبيقات",
      "s.area.phone": "الهاتف",
      "s.pages.lead": "كل صفحة شبكة من الأدوات: 12 عمودًا × 6 صفوف على الهاتف (ويضيف الجهاز اللوحي صفوفًا). اختر صفحة على اليسار، ورتّب أدواتها على الهاتف أدناه، واضبط خياراتها. اسحب الصفحات لإعادة ترتيبها؛ الأولى هي الصفحة الرئيسية التي تعود إليها اللوحة عند الخمول. لكل ملف تعريف صفحاته الخاصة. على الهاتف، اسحب، أو استخدم مفاتيح الصوت، أو انقر على نقطة للانتقال إلى صفحتها (أو مرّر إصبعك على النقاط لاختيار صفحة)؛ انقر على النقطة الحالية أو زر الشبكة بجانب النقاط، أو اضغط مطولًا على مكان فارغ في صفحة، لعرض نظرة عامة على جميع الصفحات.",
      "s.shortcuts.lead": "المفاتيح التي تعرضها أداتا شبكة الاختصارات والزر الكبير. يمكن للمفتاح أن يفتح تطبيقًا، أو يشغّل أمرًا، أو يضغط مفاتيح، أو يكتب نصًا، أو ينفّذ عدة خطوات متتالية (ماكرو)، أو يعمل كمفتاح تشغيل وإيقاف، أو يتنقّل بالتناوب بين مفاتيح أخرى؛ ويمكن للضغط المطوّل على مفتاح أن يشغّل مفتاحًا آخر. انقر على مفتاح لتحريره أو اسحبه لتغيير ترتيبه. لكل ملف تعريف اختصاراته الخاصة. يرسل الهاتف معرّف المفتاح فقط، ولا تغادر الأوامر هذا الكمبيوتر أبدًا.",
      "s.general.lead": "كل الإعدادات، من بيانات الأدوات والاتصالات إلى الهاتف ووكلاء الذكاء الاصطناعي والنظام. اختر إعدادًا من القائمة على اليسار لعرضه وحده.",
      "s.kiosk.lead": "أبقِ اللوحة معروضة على الهاتف. لا يتطلب أيّ من هذه الخيارات صلاحيات الجذر (root).",
      "s.wifi.lead": "بعد تفعيل هذا الخيار وإعادة تشغيل Nookpad، صِل الهاتف مرة واحدة عبر USB لإقرانه، أو دون كابل: يعرض <b>إقران هاتف عبر Wi-Fi</b> رمز QR لتمسحه بكاميرا الهاتف. بعد ذلك يتصل الهاتف بهذا الكمبيوتر عبر HTTPS، ولا يثق إلا بشهادة هذا الكمبيوتر، ويجب أن يقدّم مفتاحًا سريًا. يجب أن يكون الهاتف وهذا الكمبيوتر على الشبكة نفسها &mdash; أو أن يكون كلاهما على <a href=\"https://tailscale.com\" target=\"_blank\" rel=\"noopener\">Tailscale</a>، الذي يعمل أيضًا من مكان آخر أو بين شبكات Wi-Fi منفصلة. قد يطلب جدار الحماية في الكمبيوتر إذنًا مرة واحدة &mdash; اسمح بذلك (في Windows، حدّد أيضًا نوع الشبكة الذي يستخدمه Tailscale).",
      "s.wifi.pair": "إقران هاتف عبر Wi-Fi"
    }
  },
  "zh-Hant": {
    "strings": {
      "s.area.widgets": "小工具",
      "s.area.apps": "應用程式",
      "s.area.phone": "手機",
      "s.pages.lead": "每個頁面是一個小部件網格：在手機上為 12 欄 × 6 列（平板會增加列數）。在左側選擇一個頁面，在下方手機上排列其小部件並設定選項。拖動頁面可重新排序；第一頁是面板閒置時返回的主頁。每個設定檔都有自己的頁面。在手機上滑動、使用音量鍵，或點按某個圓點前往對應頁面（也可在圓點上滑動手指來選擇）；點按目前圓點或圓點旁的網格按鈕，或長按頁面的空白處，即可檢視所有頁面的概覽。",
      "s.shortcuts.lead": "「Shortcut grid」和「Big button」小部件顯示的按鍵。按鍵可以開啟應用程式、執行命令、按下按鍵、輸入文字、依序執行多個步驟（巨集）、切換開關，或在其他按鍵之間輪流切換；按住按鍵還可以執行另一個按鍵。點按按鍵進行編輯，拖動以重新排序。每個設定檔都有自己的捷徑。手機只傳送按鍵 ID；命令不會離開這台電腦。",
      "s.general.lead": "所有設定，從小部件資料和連線到手機、AI 代理程式與系統。在左側清單中選擇一項即可單獨檢視。",
      "s.kiosk.lead": "讓手機保持顯示面板。這些選項都不需要 root。",
      "s.wifi.lead": "開啟此選項（並重新啟動）後，用 USB 連接一次即可配對手機；也可以不用線材：<b>透過 Wi-Fi 配對手機</b>會顯示一個 QR 碼，用手機相機掃描即可。之後手機透過 HTTPS 與這台電腦通訊，只信任這台電腦的憑證，並且必須出示密鑰。手機和這台電腦必須在同一網路 &mdash; 或都連上 <a href=\"https://tailscale.com\" target=\"_blank\" rel=\"noopener\">Tailscale</a>，它也能在異地或跨不同 Wi-Fi 網路使用。電腦的防火牆可能會詢問一次 &mdash; 請允許（在 Windows 上，還要勾選 Tailscale 使用的網路類型）。"
    }
  }
}));
