// Nookpad interface translations for the settings index groups (Widgets, Apps, Phone). See docs/DEVELOPMENT.md for locale checks.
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
      "s.area.phone": "Telefon"
    }
  },
  "de": {
    "strings": {
      "s.area.widgets": "Widgets",
      "s.area.apps": "Apps",
      "s.area.phone": "Telefon"
    }
  },
  "fr": {
    "strings": {
      "s.area.widgets": "Widgets",
      "s.area.apps": "Applications",
      "s.area.phone": "Téléphone"
    }
  },
  "es": {
    "strings": {
      "s.area.widgets": "Widgets",
      "s.area.apps": "Aplicaciones",
      "s.area.phone": "Teléfono"
    }
  },
  "it": {
    "strings": {
      "s.area.widgets": "Widget",
      "s.area.apps": "App",
      "s.area.phone": "Telefono"
    }
  },
  "pt": {
    "strings": {
      "s.area.widgets": "Widgets",
      "s.area.apps": "Aplicações",
      "s.area.phone": "Telemóvel"
    }
  },
  "pt-BR": {
    "strings": {
      "s.area.widgets": "Widgets",
      "s.area.apps": "Apps",
      "s.area.phone": "Celular"
    }
  },
  "ro": {
    "strings": {
      "s.area.widgets": "Widgeturi",
      "s.area.apps": "Aplicații",
      "s.area.phone": "Telefon"
    }
  },
  "nl": {
    "strings": {
      "s.area.widgets": "Widgets",
      "s.area.apps": "Apps",
      "s.area.phone": "Telefoon"
    }
  },
  "pl": {
    "strings": {
      "s.area.widgets": "Widżety",
      "s.area.apps": "Aplikacje",
      "s.area.phone": "Telefon"
    }
  },
  "ru": {
    "strings": {
      "s.area.widgets": "Виджеты",
      "s.area.apps": "Приложения",
      "s.area.phone": "Телефон"
    }
  },
  "el": {
    "strings": {
      "s.area.widgets": "Γραφικά στοιχεία",
      "s.area.apps": "Εφαρμογές",
      "s.area.phone": "Τηλέφωνο"
    }
  },
  "vi": {
    "strings": {
      "s.area.widgets": "Tiện ích",
      "s.area.apps": "Ứng dụng",
      "s.area.phone": "Điện thoại"
    }
  },
  "zh": {
    "strings": {
      "s.area.widgets": "小组件",
      "s.area.apps": "应用",
      "s.area.phone": "手机"
    }
  },
  "ja": {
    "strings": {
      "s.area.widgets": "ウィジェット",
      "s.area.apps": "アプリ",
      "s.area.phone": "スマートフォン"
    }
  },
  "ko": {
    "strings": {
      "s.area.widgets": "위젯",
      "s.area.apps": "앱",
      "s.area.phone": "휴대폰"
    }
  },
  "id": {
    "strings": {
      "s.area.widgets": "Widget",
      "s.area.apps": "Aplikasi",
      "s.area.phone": "Ponsel"
    }
  },
  "th": {
    "strings": {
      "s.area.widgets": "วิดเจ็ต",
      "s.area.apps": "แอป",
      "s.area.phone": "โทรศัพท์"
    }
  },
  "uk": {
    "strings": {
      "s.area.widgets": "Віджети",
      "s.area.apps": "Застосунки",
      "s.area.phone": "Телефон"
    }
  },
  "hi": {
    "strings": {
      "s.area.widgets": "विजेट",
      "s.area.apps": "ऐप्स",
      "s.area.phone": "फ़ोन"
    }
  },
  "cs": {
    "strings": {
      "s.area.widgets": "Widgety",
      "s.area.apps": "Aplikace",
      "s.area.phone": "Telefon"
    }
  },
  "ar": {
    "strings": {
      "s.area.widgets": "الأدوات",
      "s.area.apps": "التطبيقات",
      "s.area.phone": "الهاتف"
    }
  },
  "zh-Hant": {
    "strings": {
      "s.area.widgets": "小工具",
      "s.area.apps": "應用程式",
      "s.area.phone": "手機"
    }
  }
}));
