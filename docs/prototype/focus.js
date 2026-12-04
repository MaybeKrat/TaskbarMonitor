(() => {
  "use strict";

  const root = document.getElementById("taskbar-focus");
  if (!root || root.focusControls) return;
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
  const state = { scene: "game", theme: "dark", metrics: presets.game.metrics, running: true, rings: true };
  let tick = presets.game.tick;
  let selected = presets.game.selected;

  const editor = PanelMetrics.editor(find(".focus-editor"), state.metrics, metrics => {
    state.metrics = metrics;
    draw();
    fit();
    notify();
  });
  const metricKeys = Object.fromEntries(sensors.map(sensor => [sensor, Array.from(
    root.querySelectorAll('.metric-choices[data-sensor="' + sensor + '"] input'), input => input.value
  )]));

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
    state.metrics = Object.fromEntries(sensors.map(sensor => {
      const keys = saved.metrics?.[sensor];
      return [sensor, Array.isArray(keys) ? [...new Set(keys)].filter(key => metricKeys[sensor].includes(key)) : [...preset.metrics[sensor]]];
    }));
    tick = preset.tick;
    selected = preset.selected;
    editor.set(state.metrics);
    sync();
  }

  function draw() {
    const { scene, running, metrics, rings } = state;
    const preset = presets[scene];
    TaskbarWidget.draw(panel, card.hidden ? null : card, {
      sample: Telemetry.sample(scene, tick), selected, running, metrics, rings
    });
    if (panel.hidden && !card.hidden) toggleCard(false);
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
    sceneElement.style.setProperty("--rail-height", rail.offsetHeight + "px");
    const right = Math.max(0, Math.min(available - 320,
      rail.getBoundingClientRect().right - panel.getBoundingClientRect().right));
    sceneElement.style.setProperty("--card-right", right + "px");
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

  function toggleCard(open) {
    card.hidden = !open;
    panel.setAttribute("aria-expanded", String(open));
    panel.setAttribute("aria-label", open ? "Закрыть монитор ресурсов" : "Открыть монитор ресурсов");
    if (open) { draw(); fit(); }
  }

  root.addEventListener("click", event => {
    const button = event.target.closest("button");
    if (!button) return;
    if (button === panel) { toggleCard(card.hidden); return; }
    if (card.contains(button)) { selected = button.dataset.sensor; draw(); return; }
    if (button.dataset.sceneChoice) {
      if (button.dataset.sceneChoice === state.scene) return;
      restore({ scene: button.dataset.sceneChoice, running: state.running, rings: state.rings });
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
  root.addEventListener("keydown", event => {
    if (event.key === "Escape" && !card.hidden) { toggleCard(false); panel.focus(); }
  });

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
