(() => {
  "use strict";

  const presets = window.TaskbarPresets;
  const query = new URLSearchParams(location.search);
  const exporting = query.get("render") === "1";
  const sheet = query.get("render") === "panels";
  const initialScene = Object.hasOwn(presets, query.get("scene")) ? query.get("scene") : "game";
  const state = { scene: initialScene, ...presets[initialScene], running: true, rings: true, pinned: exporting && !query.has("tray") };
  const $ = selector => document.querySelector(selector);
  const icon = name => '<svg class="glyph" aria-hidden="true"><use href="#i-' + name + '"/></svg>';
  const desktop = $("#desktop");
  const panel = $("#panel");
  const card = $("#resource-card");
  const playback = $("#playback");
  const pin = $("#pinned");
  const ringsToggle = $("#rings");
  const fullscreen = $("#fullscreen");
  const frame = $("#preview");
  const gallery = $("#gallery");
  const themeButtons = document.querySelectorAll(".theme-option");
  let temporaryCard = false;
  let pointerInside = false;
  let closeTimer;
  const metricEditor = PanelMetrics.editor($("#metric-editor"), state.metrics, metrics => {
    state.metrics = metrics;
    draw();
  });

  if (exporting) document.documentElement.dataset.export = "";
  if (sheet) {
    document.documentElement.dataset.sheet = "";
    $("#renders-title").textContent = "Варианты панели задач";
  }

  function setCardVisibility() {
    if (panel.hidden) {
      temporaryCard = false;
      pointerInside = false;
      clearTimeout(closeTimer);
    }
    const open = !panel.hidden && (state.pinned || temporaryCard);
    card.hidden = !open;
    panel.setAttribute("aria-expanded", String(open));
    panel.title = state.pinned ? "Скрыть карточку" : "Закрепить карточку";
    pin.checked = !panel.hidden && state.pinned;
    pin.disabled = panel.hidden;
  }

  function draw() {
    const { scene, selected, running, metrics, rings, tick } = state;
    TaskbarWidget.draw(panel, card, { sample: Telemetry.sample(scene, tick), selected, running, metrics, rings });
    setCardVisibility();
    const preset = presets[scene];
    const minutes = preset.hour * 60 + preset.minute + Math.floor((tick - preset.tick) / 60);
    $(".tray-clock span").textContent = [Math.floor(minutes / 60) % 24, minutes % 60]
      .map(value => String(value).padStart(2, "0")).join(":");
  }

  function sync() {
    for (const button of document.querySelectorAll(".scenario-option")) {
      button.setAttribute("aria-pressed", String(button.dataset.scene === state.scene));
    }
    desktop.dataset.scenario = state.scene;
    frame.dataset.theme = state.theme;
    ringsToggle.checked = state.rings;
    for (const button of themeButtons) {
      button.setAttribute("aria-pressed", String(button.dataset.themeChoice === state.theme));
    }
    playback.querySelector("use").setAttribute("href", state.running ? "#i-pause" : "#i-play");
    playback.querySelector("span").textContent = state.running ? "Пауза" : "Продолжить";
    playback.setAttribute("aria-label", state.running ? "Приостановить обновление данных" : "Продолжить обновление данных");
    draw();
  }

  for (const button of themeButtons) {
    button.addEventListener("click", () => { state.theme = button.dataset.themeChoice; sync(); });
  }

  for (const [id, scenario] of Object.entries(Telemetry.scenarios)) {
    const button = document.createElement("button");
    button.type = "button";
    button.className = "scenario-option";
    button.dataset.scene = id;
    button.innerHTML = '<span class="scenario-icon">' + icon(presets[id].icon) + '</span>'
      + '<span class="scenario-text"><strong>' + scenario.label + '</strong><small>' + scenario.description
      + '</small></span><i class="selection-mark" aria-hidden="true"></i>';
    button.addEventListener("click", () => {
      state.scene = id;
      state.tick = presets[id].tick;
      sync();
    });
    $("#scenarios").append(button);
  }

  if (!exporting) {
    for (const [scene, preset] of Object.entries(presets)) {
      const item = document.createElement("div");
      item.className = "gallery-item";
      item.dataset.scene = scene;
      item.dataset.theme = preset.theme;
      const label = Telemetry.scenarios[scene].label;
      const variant = preset.theme === "light" ? "Светлая тема" : "Тёмная тема";
      const title = label + " · " + variant;
      item.innerHTML = '<button type="button" class="gallery-open" aria-label="Открыть пример — ' + title + '">'
        + '<span class="thumbnail" aria-hidden="true"><span class="mini-shell"></span></span>'
        + '<span class="tile-caption"><strong>' + label + '</strong><small>' + variant + '</small></span></button>'
        + '<a class="download" href="renders/' + scene + '.png" download="TaskbarMonitor-' + scene + '.png" '
        + 'title="Скачать PNG — ' + title + '" aria-label="Скачать PNG — ' + title + '">' + icon("download") + '</a>';
      TaskbarWidget.draw(item.querySelector(".mini-shell"), null, { sample: Telemetry.sample(scene, preset.tick), metrics: preset.metrics, rings: true });
      item.querySelector("button").addEventListener("click", () => {
        Object.assign(state, preset, { scene, pinned: false });
        metricEditor.set(state.metrics);
        temporaryCard = false;
        sync();
        location.hash = "studio";
        $("#studio").scrollIntoView();
        panel.focus({ preventScroll: true });
      });
      gallery.append(item);
    }
  }

  playback.addEventListener("click", () => { state.running = !state.running; sync(); });
  ringsToggle.addEventListener("change", () => {
    state.rings = ringsToggle.checked;
    draw();
  });
  pin.addEventListener("change", () => {
    state.pinned = pin.checked;
    temporaryCard = false;
    setCardVisibility();
  });
  panel.addEventListener("click", () => {
    state.pinned = !state.pinned;
    temporaryCard = false;
    setCardVisibility();
  });
  card.addEventListener("click", event => {
    const button = event.target.closest("button[data-sensor]");
    if (button) { state.selected = button.dataset.sensor; draw(); }
  });
  // The delay bridges the gap between the taskbar and the flyout.
  function openTemporary() {
    clearTimeout(closeTimer);
    temporaryCard = true;
    setCardVisibility();
  }
  function leaveTemporary() {
    clearTimeout(closeTimer);
    closeTimer = setTimeout(() => {
      if (pointerInside || card.querySelector(":focus-visible")) return;
      temporaryCard = false;
      setCardVisibility();
    }, 190);
  }
  for (const surface of [panel, card]) {
    surface.addEventListener("pointerenter", event => {
      if (event.pointerType !== "mouse") return;
      pointerInside = true;
      openTemporary();
    });
    surface.addEventListener("pointerleave", event => {
      if (event.pointerType !== "mouse") return;
      pointerInside = false;
      leaveTemporary();
    });
    surface.addEventListener("focusout", leaveTemporary);
  }
  panel.addEventListener("keydown", event => {
    if (event.key === "ArrowUp") {
      event.preventDefault();
      openTemporary();
      card.querySelector('[aria-pressed="true"]').focus();
    }
  });
  document.addEventListener("keydown", event => {
    if (event.key === "Escape" && (panel === document.activeElement || card.contains(document.activeElement))) {
      state.pinned = false;
      temporaryCard = false;
      panel.focus();
      setCardVisibility();
    }
    if (event.key === "Escape") {
      frame.classList.remove("expanded");
      updateFullscreen();
    }
  });

  function updateFullscreen() {
    const active = Boolean(document.fullscreenElement) || frame.classList.contains("expanded");
    fullscreen.title = active ? "Выйти из полноэкранного режима" : "На весь экран";
    fullscreen.setAttribute("aria-label", fullscreen.title);
    fullscreen.querySelector("use").setAttribute("href", active ? "#i-collapse" : "#i-expand");
  }
  fullscreen.addEventListener("click", async () => {
    if (document.fullscreenElement) await document.exitFullscreen();
    else if (frame.classList.contains("expanded")) frame.classList.remove("expanded");
    else {
      try { await frame.requestFullscreen(); }
      catch { frame.classList.add("expanded"); }
    }
    updateFullscreen();
  });
  document.addEventListener("fullscreenchange", updateFullscreen);
  function setNav() {
    const current = location.hash === "#renders" ? "#renders" : "#studio";
    for (const link of document.querySelectorAll("nav a")) {
      if (link.hash === current) link.setAttribute("aria-current", "location");
      else link.removeAttribute("aria-current");
    }
  }
  window.addEventListener("hashchange", setNav);
  setNav();
  sync();
  if (!exporting && !sheet) setInterval(() => {
    if (state.running && !document.hidden) { state.tick++; draw(); }
  }, 1000);
})();
