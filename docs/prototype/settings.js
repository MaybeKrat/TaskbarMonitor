(() => {
  "use strict";

  const root = document.getElementById("taskbar-settings");
  if (!root) return;
  const find = selector => root.querySelector(selector);
  const all = selector => Array.from(root.querySelectorAll(selector));
  const panel = find("#settings-panel");
  const preview = find("#settings-preview");
  const placement = find("#placement-demo");
  const indicator = find("#placement-indicator");
  const empty = find("#settings-empty");
  const rings = find("#settings-rings");
  const devices = all("input[data-device]");
  const boxes = all("input[data-metric][data-sensor]");
  const tabs = all("[data-tab]");
  const pages = all("[data-page]");
  const preset = TaskbarPresets.game;
  const query = new URLSearchParams(location.search);
  const exporting = query.get("render") === "1";
  const theme = query.get("theme") === "light" ? "light" : "dark";
  let tick = preset.tick;
  let metrics;

  for (const element of [document.documentElement, root, preview, placement, indicator]) element.dataset.theme = theme;
  for (const device of devices) device.checked = true;
  for (const box of boxes) box.checked = preset.metrics[box.dataset.sensor].includes(box.dataset.metric);
  rings.checked = true;

  function draw() {
    const options = { sample: Telemetry.sample("game", tick), metrics, rings: rings.checked };
    TaskbarWidget.draw(panel, null, options);
    if (!placement.closest("[hidden]")) TaskbarWidget.draw(indicator, null, options);
    empty.hidden = !panel.hidden;
  }

  function fit() {
    if (panel.hidden || !preview.clientWidth) return;
    const modules = panel.querySelectorAll(".tw-module:not([hidden])");
    const natural = Array.from(modules).reduce((width, module) => width + module.offsetWidth, 4);
    panel.style.zoom = String(Math.max(1, Math.min(2, (preview.clientWidth - 2) / natural)));
  }

  function syncDevices() {
    const visible = devices.filter(device => device.checked).length;
    metrics = {};
    for (const device of devices) {
      const sensor = device.dataset.device;
      device.disabled = visible === 1 && device.checked;
      device.title = device.disabled ? "Хотя бы один датчик должен оставаться включённым" : "";
      metrics[sensor] = [];
      for (const box of boxes.filter(box => box.dataset.sensor === sensor)) {
        box.disabled = !device.checked;
        if (box.checked && device.checked) metrics[sensor].push(box.dataset.metric);
      }
    }
    draw();
    fit();
  }

  const examples = {
    snapToTaskbar: [
      "У края экрана виджет остаётся отдельной карточкой.",
      "У края экрана виджет встраивается в панель задач."
    ],
    stayWhenTaskbarHides: [
      "При автоскрытии виджет исчезает вместе с панелью задач.",
      "При автоскрытии панели задач виджет остаётся на экране."
    ],
    onTop: [
      "Открытое окно перекрывает виджет на рабочем столе.",
      "Виджет на рабочем столе остаётся поверх открытого окна."
    ],
    hideInFullscreen: [
      "Виджет остаётся виден поверх полноэкранного приложения.",
      "Виджет скрывается, пока приложение занимает весь экран."
    ]
  };

  function showExample(input) {
    placement.dataset.example = input.dataset.setting;
    placement.dataset.enabled = String(input.checked);
    find("#settings-behavior").textContent = examples[input.dataset.setting][Number(input.checked)];
  }

  function selectTab(selected) {
    for (const tab of tabs) {
      tab.setAttribute("aria-selected", String(tab === selected));
      tab.tabIndex = tab === selected ? 0 : -1;
    }
    for (const page of pages) page.hidden = page.dataset.page !== selected.dataset.tab;
    draw();
    fit();
  }

  root.addEventListener("change", event => {
    const input = event.target;
    if (input.matches("input[data-setting]")) showExample(input);
    else if (input === rings || input.matches("input[data-device], input[data-metric]")) syncDevices();
  });
  root.addEventListener("click", event => {
    const tab = event.target.closest("[data-tab]");
    if (tab) selectTab(tab);
  });
  root.addEventListener("keydown", event => {
    const index = tabs.indexOf(event.target);
    if (index < 0) return;
    const next = {
      ArrowLeft: (index + tabs.length - 1) % tabs.length, ArrowRight: (index + 1) % tabs.length,
      Home: 0, End: tabs.length - 1
    }[event.key];
    if (next === undefined) return;
    event.preventDefault();
    tabs[next].focus();
    selectTab(tabs[next]);
  });

  syncDevices();
  selectTab(tabs[0]);
  showExample(find('[data-setting="snapToTaskbar"]'));
  new ResizeObserver(fit).observe(preview);
  if (!exporting) setInterval(() => {
    if (!document.hidden) { tick++; draw(); }
  }, 1000);
  document.fonts.ready.then(() => {
    fit();
    document.documentElement.dataset.ready = "true";
  });
})();
