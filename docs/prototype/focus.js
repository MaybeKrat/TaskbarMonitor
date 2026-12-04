(() => {
  "use strict";

  const root = document.getElementById("taskbar-focus");
  if (!root || root.focusControls) return;
  const embedded = window !== window.parent;
  root.toggleAttribute("data-embedded", embedded);
  const find = selector => root.querySelector(selector);
  const sceneElement = find(".focus-scene");
  const rail = find(".focus-rail");
  const line = find(".focus-line");
  const panel = find(".focus-panel");
  const tray = find(".focus-tray");
  const card = find("#focus-card");
  const playback = find(".focus-playback");
  const ringChoice = find(".focus-ring-choice input");
  const sensors = ["cpu", "ram", "gpu"];
  const presets = window.TaskbarPresets;
  const state = { scene: "game", theme: "dark", metrics: presets.game.metrics, running: true, rings: true, autostart: true, stopped: false };
  let tick = presets.game.tick;
  const flyout = TaskbarWidget.bindCard(panel, card, open => { if (open) placeCard(); });
  const menu = TaskbarMenu.bind({
    panel, card, surface: sceneElement, flyout, state,
    openSettings() {
      if (!embedded) { location.href = "settings.html?theme=" + state.theme; return; }
      const details = find(".metric-editor");
      details.open = true;
      const summary = details.querySelector("summary");
      summary.focus({ preventScroll: true });
      summary.scrollIntoView({ block: "nearest" });
    },
    update() { draw(); fit(); notify(); }
  });

  const editor = PanelMetrics.editor(find(".focus-editor"), state.metrics, metrics => {
    state.metrics = metrics;
    draw();
    fit();
    notify();
  });

  function getState() {
    return { ...state, metrics: Object.fromEntries(sensors.map(sensor => [sensor, [...state.metrics[sensor]]])) };
  }

  function notify() {
    root.dispatchEvent(new CustomEvent("focuschange", { bubbles: true, detail: getState() }));
  }

  function restore(saved) {
    if (!saved || typeof saved !== "object") return;
    const scene = saved.scene === "render" ? "render" : "game";
    const preset = presets[scene];
    state.scene = scene;
    state.theme = ["dark", "light"].includes(saved.theme) ? saved.theme : preset.theme;
    state.running = typeof saved.running === "boolean" ? saved.running : true;
    state.rings = saved.rings !== false;
    state.autostart = saved.autostart !== false;
    state.stopped = saved.stopped === true;
    state.metrics = Object.fromEntries(sensors.map(sensor => {
      const keys = saved.metrics?.[sensor];
      return [sensor, PanelMetrics.ordered(sensor, Array.isArray(keys) ? keys : preset.metrics[sensor])];
    }));
    tick = preset.tick;
    editor.set(state.metrics);
    sync();
  }

  function draw() {
    const { scene, running, metrics, rings } = state;
    const preset = presets[scene];
    TaskbarWidget.draw(panel, card, {
      sample: Telemetry.sample(scene, tick), running, metrics, rings, stopped: state.stopped
    });
    flyout.sync();
    menu.sync();
    const minutes = preset.hour * 60 + preset.minute + Math.floor((tick - preset.tick) / 60);
    find(".focus-clock span").textContent = [Math.floor(minutes / 60) % 24, minutes % 60]
      .map(value => String(value).padStart(2, "0")).join(":");
  }

  function fit() {
    const available = rail.clientWidth;
    if (!available) return;
    const modules = panel.querySelectorAll(".tw-module");
    const natural = Array.from(modules).reduce((sum, item) => sum + item.offsetWidth, 0) + tray.offsetWidth + 8;
    const zoom = Math.min(2, Math.max(1, (available - 2) / natural));
    line.style.zoom = String(zoom);
    if (!card.hidden) placeCard();
  }

  function placeCard() {
    const bounds = sceneElement.getBoundingClientRect();
    const anchor = panel.getBoundingClientRect();
    const width = Math.min(352, bounds.width);
    const left = Math.max(0, Math.min(bounds.width - width, (anchor.left + anchor.right - width) / 2 - bounds.left));
    card.style.left = left + "px";
    if (embedded) return;
    const natural = card.firstElementChild?.offsetHeight ?? 374;
    const above = Math.max(0, anchor.top - 14);
    const below = Math.max(0, window.innerHeight - anchor.bottom - 14);
    const over = above >= natural || above >= below;
    const height = Math.min(natural, over ? above : below);
    card.style.top = (over ? anchor.top - height - 6 : anchor.bottom + 6) - bounds.top + "px";
    card.style.maxHeight = height + "px";
  }

  function sync() {
    sceneElement.dataset.theme = state.theme;
    ringChoice.checked = state.rings;
    find(".focus-legend h2").textContent = Telemetry.scenarios[state.scene].label;
    find("[data-theme-caption]").textContent = state.theme === "light" ? "Светлая тема" : "Тёмная тема";
    for (const button of root.querySelectorAll("[data-scene-choice]"))
      button.setAttribute("aria-pressed", String(button.dataset.sceneChoice === state.scene));
    for (const button of root.querySelectorAll("[data-theme-choice]"))
      button.setAttribute("aria-pressed", String(button.dataset.themeChoice === state.theme));
    playback.querySelector("span").textContent = state.running ? "Пауза" : "Продолжить";
    playback.querySelector("path").setAttribute("d", state.running ? "M8.5 5.5v13m7-13v13" : "m7 4 13 8-13 8z");
    playback.setAttribute("aria-label", state.running ? "Приостановить обновление данных" : "Продолжить обновление данных");
    draw();
    fit();
  }

  root.addEventListener("click", event => {
    const button = event.target.closest("button");
    if (!button) return;
    if (button.dataset.sceneChoice) {
      if (button.dataset.sceneChoice === state.scene) return;
      restore({ ...state, scene: button.dataset.sceneChoice, theme: undefined, metrics: undefined });
    } else if (button.dataset.themeChoice) {
      if (state.theme === button.dataset.themeChoice) return;
      state.theme = button.dataset.themeChoice;
      sync();
    } else if (button === playback) {
      state.running = !state.running;
      sync();
    } else return;
    notify();
  });
  ringChoice.addEventListener("change", () => {
    state.rings = ringChoice.checked;
    draw();
    fit();
    notify();
  });
  window.addEventListener("resize", () => { if (!card.hidden) placeCard(); });
  window.addEventListener("scroll", () => { if (!card.hidden) placeCard(); }, { passive: true });

  root.focusControls = { getState, restore };
  sync();
  const observer = new ResizeObserver(fit);
  observer.observe(rail);
  const timer = setInterval(() => {
    if (!root.isConnected) { observer.disconnect(); clearInterval(timer); return; }
    if (state.running && !document.hidden) { tick++; draw(); }
  }, 1000);
  document.fonts.ready.then(() => {
    fit();
    root.dataset.ready = "true";
    if (document.body.lastElementChild === root) document.documentElement.dataset.ready = "true";
  });
})();
