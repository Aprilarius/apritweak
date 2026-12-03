(() => {
  const SHA256_LATEST = '4E396DF22985392ED5A5FBE9D8A0C9D46088E9E835346C4911040DDEE4E16275';

  const i18n = {
    ru: {
      nav_features: 'Возможности',
      nav_presets: 'Пресеты',
      nav_safety: 'Безопасность',
      nav_cli: 'CLI и Portable',
      btn_download: 'Скачать',
      hero_badge_release: 'Релиз v4.0.1 · Windows 10 / 11 (x64)',
      hero_title: 'Полный контроль над Windows в эстетике <span class="text-gradient">Material Design 3</span>',
      hero_subtitle: '236+ обратимых твиков реестра, служб и политик, инспектор TCP/UDP портов, блокировщик Брандмауэра, менеджер драйверов, анализ BSOD, Portable-режим и экспорт готовых Deployment-скриптов — в одном автономном EXE без установки.',
      hero_download_btn: 'Скачать ApriTweaker.exe',
      hero_github_btn: 'Исходный код',
      meta_noads: 'Без телеметрии и рекламы',
      meta_selfcontained: 'Не требует установки .NET',
      mock_search: 'Быстрый поиск…',
      mock_tab_dash: 'Обзор',
      mock_tab_tweaks: 'Твики',
      mock_tab_net: 'Сеть',
      mock_tab_tools: 'Утилиты',
      mock_dash_title: 'Состояние системы',
      mock_kpi_priv: 'Приватность',
      mock_kpi_perf: 'Производительность',
      mock_kpi_sec: 'Безопасность',
      preset_safe_name: 'Clean & Safe',
      mock_p1_sub: '28 безопасных твиков',
      preset_game_name: 'Gaming Low-Latency',
      mock_p2_sub: 'GPU, IRQ, таймеры',
      preset_sys_name: 'Sysadmin Hardening',
      mock_p3_sub: 'SMB, NTLM, WinRM, RDP',
      mock_tweaks_title: 'Каталог твиков (интерактивно)',
      mt_1_t: 'Отключить телеметрию и диагностику Windows',
      mt_2_t: 'Классическое контекстное меню Windows 10',
      mt_3_t: 'Включить Windows Sudo и длинные пути NTFS',
      mt_4_t: 'Отключить Nagle Algorithm (TCPNoDelay)',
      mock_net_title: 'Порты TCP/UDP и Брандмауэр',
      mock_tools_title: 'Системные инспекторы v4.0',
      mock_t1: 'Поиск устаревших oem*.inf и экспорт бэкапа драйверов',
      mock_t2: 'Анализ Event Log (Kernel-Power 41) и дампов Minidump',
      mock_t3: 'Фильтр задач телеметрии с защитой системных служб',
      mock_t4: 'Единый скрипт: все активные твики + Winget-пакеты',
      stat_tweaks: 'Встроенных твиков (RU / EN)',
      stat_presets: 'Готовых профилей оптимизации',
      stat_reversible: 'Обратимость с JSON-бэкапами',
      stat_size: 'Автономный EXE (.NET 10)',
      feat_eyebrow: 'POWER SUITE v4.0',
      feat_title: 'Всё необходимое для тонкой настройки и диагностики Windows',
      feat_desc: 'Никаких разрозненных скриптов и неясных BAT-файлов — прозрачный движок с предпросмотром изменений, бэкапом и живой консолью.',
      f1_title: '236+ твиков в 8 категориях + Custom Tweak Studio',
      f1_desc: 'Приватность, AI и деблоат, Проводник и UI, производительность и игры, службы, сеть, безопасность/UAC и системные политики. Плюс встроенный визуальный конструктор своих JSON-твиков с валидацией типов реестра.',
      f2_title: 'Порты и Брандмауэр',
      f2_desc: 'Мониторинг активных TCP/UDP соединений с PID и путём к процессу, блокировка любого .exe в один клик (Outbound + Inbound), DNS-профили, Hosts-редактор, Ping/Tracert и сброс Winsock.',
      f3_title: 'Менеджер драйверов и BSOD',
      f3_desc: 'Инспектор Driver Store через PnPUtil с подсветкой устаревших дубликатов <code>oem*.inf</code> и экспортом бэкапа драйверов. Просмотр критических ошибок Event Log и дампов <code>Minidump</code> с выгрузкой отчёта.',
      f4_title: 'Unified Deployment Script',
      f4_desc: 'Экспортируйте все применённые твики вместе с выбранными Winget-приложениями в один переносимый PowerShell-скрипт (<code>.ps1</code>) для мгновенной настройки новых ПК.',
      f5_title: 'Command Palette (Ctrl+K)',
      f5_desc: 'Мгновенная навигация по всем 236 твикам, 6 пресетам и системным утилитам с клавиатуры. Полная поддержка тёмной/светлой темы Material 3 и динамического акцента Windows.',
      f6_title: 'Деблоат, SFC/DISM, очистка, Defender и Windows Update',
      f6_desc: 'Удаление UWP/Appx и предустановленного мусора, очистка временных файлов с защитой от symlink/reparse-атак, управление автозагрузкой, переменными PATH, паузой Windows Update и режимами Windows Defender.',
      pre_eyebrow: 'ГОТОВЫЕ ПРОФИЛИ',
      pre_title: '6 продуманных пресетов в один клик',
      pre_desc: 'Каждый пресет показывает полный предпросмотр операций и уровень риска до применения.',
      p1_t: 'Чистая и безопасная',
      p1_d: 'Отключение рекламы, рекомендаций, телеметрии и визуального мусора без риска для стабильности.',
      p2_t: 'Игры и минимум задержек',
      p2_d: 'Приоритет GPU/CPU для игр, оптимизация сетевого стека, отключение Game DVR и энергосбережения.',
      p3_t: 'Максимум приватности',
      p3_d: 'Отключение Copilot, Recall, телеметрии Office/Edge, рекламного ID и фоновых задач сбора данных.',
      p4_t: 'Минимализм и фокус',
      p4_d: 'Классическое контекстное меню, расширения файлов, чистая панель задач и быстрый Проводник.',
      p5_t: 'Ноутбук и автономность',
      p5_d: 'Снижение фоновой активности, индексации и лишних пробуждений для продления работы от батареи.',
      p6_t: 'Sysadmin Hardening',
      p6_d: '16 админских политик безопасности: отключение SMBv1, LLMNR, NetBIOS, WSH, усиление NTLM и аудит PowerShell.',
      safe_eyebrow: 'ИНЖЕНЕРНЫЙ ПОДХОД',
      safe_title: 'Стабильность и обратимость — на первом месте',
      safe_desc: 'Архитектура ApriTweaker построена по принципу «сначала резервная копия, потом действие».',
      s1_t: 'Атомарный откат при частичном сбое',
      s1_d: 'Если многошаговый твик прервался на середине, движок автоматически откатывает уже выполненные шаги.',
      s2_t: 'JSON-бэкапы и журнал аудита',
      s2_d: 'Предыдущее значение каждого ключа реестра, службы и задачи сохраняется локально с датой и возможностью отката в 1 клик.',
      s3_t: 'Защита критических системных компонентов',
      s3_d: 'SecurityGuard блокирует инъекции в PowerShell/netsh, проверяет валидность хостов, портов и не даёт случайно сломать системные службы.',
      s4_t: '84 автоматических теста и открытый код',
      s4_d: 'Чистая модульная архитектура (Core, Catalog, Engine, UI, Tests) на .NET 10, CsWin32 и CommunityToolkit.Mvvm.',
      arch_title: 'Модульная архитектура',
      cli_eyebrow: 'АВТОМАТИЗАЦИЯ И ФЛЕШКИ',
      cli_title: 'Portable-режим и запуск из командной строки',
      cli_desc: 'Носите ApriTweaker на USB-флешке: создайте рядом пустой файл <code>portable.flag</code> или передайте <code>--portable</code> — все бэкапы, настройки и кастомные твики будут храниться в папке <code>Data/</code> рядом с программой.',
      btn_copy: 'Копировать',
      cta_title: 'Готовы настроить Windows под себя?',
      cta_desc: 'Скачайте последний релиз ApriTweaker — один файл, без установщика, полностью открытый исходный код.',
      cta_releases: 'Все релизы на GitHub',
      footer_by: 'Разработано',
      toast_copied: 'Скопировано в буфер обмена',
      toast_sha: 'SHA-256 скопирован'
    },
    en: {
      nav_features: 'Features',
      nav_presets: 'Presets',
      nav_safety: 'Safety',
      nav_cli: 'CLI & Portable',
      btn_download: 'Download',
      hero_badge_release: 'Release v4.0.1 · Windows 10 / 11 (x64)',
      hero_title: 'Complete control over Windows in <span class="text-gradient">Material Design 3</span>',
      hero_subtitle: '236+ reversible registry, service, and policy tweaks, TCP/UDP port inspector, one-click Firewall app blocker, Driver Store backup, BSOD crash viewer, Portable mode, and Unified Deployment scripts — in a single standalone EXE.',
      hero_download_btn: 'Download ApriTweaker.exe',
      hero_github_btn: 'Source Code',
      meta_noads: 'Zero telemetry or ads',
      meta_selfcontained: 'No .NET install required',
      mock_search: 'Quick search…',
      mock_tab_dash: 'Overview',
      mock_tab_tweaks: 'Tweaks',
      mock_tab_net: 'Network',
      mock_tab_tools: 'Toolbox',
      mock_dash_title: 'System Status',
      mock_kpi_priv: 'Privacy',
      mock_kpi_perf: 'Performance',
      mock_kpi_sec: 'Security',
      preset_safe_name: 'Clean & Safe',
      mock_p1_sub: '28 safe tweaks',
      preset_game_name: 'Gaming Low-Latency',
      mock_p2_sub: 'GPU, IRQ, timers',
      preset_sys_name: 'Sysadmin Hardening',
      mock_p3_sub: 'SMB, NTLM, WinRM, RDP',
      mock_tweaks_title: 'Tweak Catalog (interactive)',
      mt_1_t: 'Disable Windows telemetry & diagnostics',
      mt_2_t: 'Restore classic Windows 10 context menu',
      mt_3_t: 'Enable Windows Sudo & NTFS long paths',
      mt_4_t: 'Disable Nagle Algorithm (TCPNoDelay)',
      mock_net_title: 'TCP/UDP Ports & Firewall',
      mock_tools_title: 'System Inspectors v4.0',
      mock_t1: 'Detect outdated oem*.inf duplicates & export driver backups',
      mock_t2: 'Inspect Event Log (Kernel-Power 41) & Minidump crash files',
      mock_t3: 'Filter telemetry tasks while protecting critical OS tasks',
      mock_t4: 'Single script: all applied tweaks + selected Winget packages',
      stat_tweaks: 'Built-in Tweaks (RU / EN)',
      stat_presets: 'Curated Optimization Presets',
      stat_reversible: 'Reversible with JSON Backups',
      stat_size: 'Standalone EXE (.NET 10)',
      feat_eyebrow: 'POWER SUITE v4.0',
      feat_title: 'Everything you need to tune and diagnose Windows',
      feat_desc: 'No sketchy batch scripts or opaque registry hacks — a transparent engine with operation previews, automatic backups, and a live console.',
      f1_title: '236+ Tweaks across 8 Categories + Custom Tweak Studio',
      f1_desc: 'Privacy, AI & Debloat, Explorer & UI, Gaming & Performance, Services, Network, Security/UAC, and System Policies — plus a built-in visual JSON tweak builder with registry type validation.',
      f2_title: 'Ports Inspector & Firewall Blocker',
      f2_desc: 'Live TCP/UDP connection monitor with PID and executable path, one-click Windows Firewall app blocking (Outbound + Inbound), DNS presets, Hosts editor, Ping/Tracert, and Winsock reset.',
      f3_title: 'Driver Store & BSOD Diagnostics',
      f3_desc: 'PnPUtil Driver Store inspector highlighting outdated <code>oem*.inf</code> duplicates with full driver backup export. View critical Event Log crashes and <code>Minidump</code> files with report export.',
      f4_title: 'Unified Deployment Script',
      f4_desc: 'Export all active tweaks together with detected Winget apps into a single portable PowerShell script (<code>.ps1</code>) to provision new machines in seconds.',
      f5_title: 'Command Palette (Ctrl+K)',
      f5_desc: 'Instant keyboard navigation across all 236 tweaks, 6 presets, and system utilities. Full Material Design 3 dark/light themes with Windows dynamic accent sync.',
      f6_title: 'Debloat, SFC/DISM, Cleaner, Defender & Windows Update',
      f6_desc: 'Remove UWP/Appx bloatware, clean temp files with symlink/reparse-point safety, manage startup items, PATH variables, Windows Update pause policies, and Defender modes.',
      pre_eyebrow: 'CURATED PROFILES',
      pre_title: '6 ready-to-use presets in one click',
      pre_desc: 'Every preset displays a complete operation preview and risk breakdown before applying.',
      p1_t: 'Clean & Safe',
      p1_d: 'Disable ads, recommendations, telemetry, and visual clutter with zero stability risk.',
      p2_t: 'Gaming & Low Latency',
      p2_d: 'Optimize GPU/CPU scheduling, network latency, disable Game DVR and power throttling.',
      p3_t: 'Maximum Privacy',
      p3_d: 'Disable Copilot, Recall, Office/Edge telemetry, advertising ID, and background data collection.',
      p4_t: 'Minimalist Focus',
      p4_d: 'Classic context menu, file extensions, clean taskbar, and snappier File Explorer.',
      p5_t: 'Laptop & Battery',
      p5_d: 'Reduce background activity, indexing, and unnecessary wakeups for longer battery life.',
      p6_t: 'Sysadmin Hardening',
      p6_d: '16 admin security policies: disable SMBv1, LLMNR, NetBIOS, WSH, harden NTLM and PowerShell auditing.',
      safe_eyebrow: 'SAFETY-FIRST ENGINEERING',
      safe_title: 'Stability and reversibility come first',
      safe_desc: 'ApriTweaker is engineered around a strict "backup first, apply second" architecture.',
      s1_t: 'Atomic partial-failure rollback',
      s1_d: 'If a multi-step tweak fails partway through, the engine automatically reverts already-executed operations.',
      s2_t: 'JSON backups & audit trail',
      s2_d: 'Previous registry values, service start modes, and task states are saved locally for one-click restore.',
      s3_t: 'Critical OS protection',
      s3_d: 'SecurityGuard blocks PowerShell/netsh injection, validates hosts/ports, and shields critical Windows services.',
      s4_t: '84 automated tests & open source',
      s4_d: 'Clean modular architecture (Core, Catalog, Engine, UI, Tests) built on .NET 10, CsWin32, and CommunityToolkit.Mvvm.',
      arch_title: 'Modular Architecture',
      cli_eyebrow: 'AUTOMATION & USB PORTABILITY',
      cli_title: 'Portable mode & headless CLI',
      cli_desc: 'Carry ApriTweaker on a USB drive: place an empty <code>portable.flag</code> next to the EXE or pass <code>--portable</code> to store all backups, profiles, and custom tweaks inside <code>Data/</code>.',
      btn_copy: 'Copy',
      cta_title: 'Ready to make Windows yours?',
      cta_desc: 'Download the latest ApriTweaker release — single executable, no installer, 100% open source.',
      cta_releases: 'All Releases on GitHub',
      footer_by: 'Built by',
      toast_copied: 'Copied to clipboard',
      toast_sha: 'SHA-256 copied'
    }
  };

  let currentLang = localStorage.getItem('apri_lang') || (navigator.language?.startsWith('ru') ? 'ru' : 'en');
  let currentTheme = localStorage.getItem('apri_theme') || 'dark';

  const html = document.documentElement;
  const langBtn = document.getElementById('lang-toggle');
  const themeBtn = document.getElementById('theme-toggle');
  const toastEl = document.getElementById('toast');
  let toastTimer = null;

  function showToast(text) {
    toastEl.textContent = text;
    toastEl.classList.add('show');
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => toastEl.classList.remove('show'), 2200);
  }

  function applyTheme(theme) {
    currentTheme = theme;
    html.setAttribute('data-theme', theme);
    localStorage.setItem('apri_theme', theme);
  }

  function applyLang(lang) {
    currentLang = lang;
    html.lang = lang;
    localStorage.setItem('apri_lang', lang);
    langBtn.textContent = lang === 'ru' ? 'EN' : 'RU';
    const dict = i18n[lang] || i18n.ru;
    document.querySelectorAll('[data-i18n]').forEach((el) => {
      const key = el.getAttribute('data-i18n');
      if (dict[key]) el.innerHTML = dict[key];
    });
  }

  langBtn.addEventListener('click', () => applyLang(currentLang === 'ru' ? 'en' : 'ru'));
  themeBtn.addEventListener('click', () => applyTheme(currentTheme === 'dark' ? 'light' : 'dark'));

  applyTheme(currentTheme);
  applyLang(currentLang);

  // Interactive Mockup Tabs
  const railButtons = document.querySelectorAll('.rail-item');
  const mockPanels = document.querySelectorAll('.mock-panel');

  function switchMockTab(tabName) {
    railButtons.forEach((b) => {
      const isActive = b.dataset.tab === tabName;
      b.classList.toggle('active', isActive);
      b.setAttribute('aria-selected', String(isActive));
    });
    mockPanels.forEach((p) => {
      p.classList.toggle('active', p.id === `panel-${tabName}`);
    });
  }

  railButtons.forEach((btn) => btn.addEventListener('click', () => switchMockTab(btn.dataset.tab)));

  // Interactive Mockup Tweak Counter
  const mockSwitches = document.querySelectorAll('.m3-switch');
  const appliedBadge = document.getElementById('mock-applied-badge');
  function updateMockCount() {
    const checked = document.querySelectorAll('.m3-switch:checked').length;
    if (appliedBadge) appliedBadge.textContent = `${39 + checked} / 236`;
  }
  mockSwitches.forEach((sw) => sw.addEventListener('change', updateMockCount));

  // Interactive Mockup Command Palette (Ctrl+K)
  const paletteOverlay = document.getElementById('mock-palette');
  const paletteInput = document.getElementById('mock-palette-input');
  const paletteResults = document.getElementById('mock-palette-results');
  const openPaletteBtn = document.getElementById('open-mock-palette');

  function openPalette() {
    paletteOverlay.hidden = false;
    paletteInput.value = '';
    filterPalette('');
    setTimeout(() => paletteInput.focus(), 20);
  }

  function closePalette() {
    paletteOverlay.hidden = true;
  }

  function filterPalette(q) {
    const query = q.trim().toLowerCase();
    paletteResults.querySelectorAll('button').forEach((btn) => {
      btn.style.display = !query || btn.textContent.toLowerCase().includes(query) ? 'flex' : 'none';
    });
  }

  openPaletteBtn?.addEventListener('click', openPalette);
  paletteOverlay?.addEventListener('click', (e) => {
    if (e.target === paletteOverlay) closePalette();
  });
  paletteInput?.addEventListener('input', (e) => filterPalette(e.target.value));
  paletteResults?.querySelectorAll('button').forEach((btn) => {
    btn.addEventListener('click', () => {
      switchMockTab(btn.dataset.jump);
      closePalette();
    });
  });

  document.addEventListener('keydown', (e) => {
    if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
      e.preventDefault();
      paletteOverlay.hidden ? openPalette() : closePalette();
    } else if (e.key === 'Escape' && !paletteOverlay.hidden) {
      closePalette();
    }
  });

  // Copy Buttons & SHA-256
  document.querySelectorAll('.copy-btn').forEach((btn) => {
    btn.addEventListener('click', async () => {
      const target = document.getElementById(btn.dataset.copy);
      if (!target) return;
      try {
        await navigator.clipboard.writeText(target.textContent);
        showToast(i18n[currentLang].toast_copied);
      } catch {
        // Clipboard unavailable
      }
    });
  });

  document.getElementById('copy-sha')?.addEventListener('click', async () => {
    try {
      await navigator.clipboard.writeText(SHA256_LATEST);
      showToast(i18n[currentLang].toast_sha);
    } catch {
      // Clipboard unavailable
    }
  });

  // Scroll Reveal
  const observer = new IntersectionObserver(
    (entries) => {
      entries.forEach((entry) => {
        if (entry.isIntersecting) {
          entry.target.classList.add('visible');
          observer.unobserve(entry.target);
        }
      });
    },
    { threshold: 0.12 }
  );
  document.querySelectorAll('.reveal').forEach((el) => observer.observe(el));

  // Fetch Latest GitHub Release metadata dynamically
  fetch('https://api.github.com/repos/Aprilarius/apritweak/releases/latest', {
    headers: { Accept: 'application/vnd.github+json' }
  })
    .then((r) => (r.ok ? r.json() : null))
    .then((data) => {
      if (!data || !data.tag_name) return;
      const tag = data.tag_name;
      const navVer = document.getElementById('nav-version');
      const mockVer = document.getElementById('mock-ver');
      if (navVer) navVer.textContent = tag;
      if (mockVer) mockVer.textContent = tag;

      const exeAsset = (data.assets || []).find((a) => a.name.toLowerCase().endsWith('.exe'));
      if (exeAsset) {
        const sizeMb = (exeAsset.size / (1024 * 1024)).toFixed(1) + ' MB';
        const sizeEl = document.getElementById('hero-size');
        if (sizeEl) sizeEl.textContent = sizeMb;
        ['nav-download', 'hero-download', 'footer-download'].forEach((id) => {
          const link = document.getElementById(id);
          if (link) link.href = exeAsset.browser_download_url;
        });
      }
    })
    .catch(() => {
      // Static fallback already rendered
    });
})();
