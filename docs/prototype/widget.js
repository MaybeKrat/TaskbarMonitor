(() => {
  "use strict";

  const sensors = ["cpu", "ram", "gpu"];
  const devices = { cpu: "AMD Ryzen 7 7700", ram: "Оперативная память", gpu: "NVIDIA GeForce RTX 4070" };
  const panelCache = new WeakMap();
  const cardCache = new WeakMap();
  const numbers = [0, 1, 2].map(digits => new Intl.NumberFormat("ru-RU", {
    minimumFractionDigits: digits,
    maximumFractionDigits: digits,
    useGrouping: false
  }));

  function number(value, digits = 0) {
    return Number.isFinite(value) ? numbers[digits].format(value) : "—";
  }

  function metric(value, unit, digits = 0) {
    return Number.isFinite(value) ? number(value, digits) + " " + unit : "—";
  }

  const loadRing = `<svg class="tw-ring" viewBox="0 0 36 36" role="img">
    <circle class="tw-ring-track" cx="18" cy="18" r="16"/>
    <circle class="tw-ring-fill" cx="18" cy="18" r="16" pathLength="100" transform="rotate(-90 18 18)"/>
    <path class="tw-ring-missing" d="M14.5 18h7"/>
  </svg>`;
  const loadLabel = new Intl.NumberFormat("ru-RU", { maximumFractionDigits: 2 });

  function updateRing(ring, sensor, load, nativeTooltip) {
    const available = Number.isFinite(load);
    const percent = available ? Math.max(0, Math.min(100, load)) : 0;
    const label = "Загрузка " + sensor.toUpperCase() + " — " + (available ? loadLabel.format(percent) + " %" : "нет данных");
    ring.setAttribute("aria-label", label);
    if (nativeTooltip) {
      let title = ring.querySelector("title");
      if (!title) {
        title = document.createElementNS(ring.namespaceURI, "title");
        ring.prepend(title);
      }
      title.textContent = label;
    }
    ring.toggleAttribute("data-missing", !available);
    const fill = ring.querySelector(".tw-ring-fill");
    fill.style.visibility = percent === 0 ? "hidden" : "visible";
    fill.setAttribute("stroke-dasharray", percent === 100 ? "none" : percent + " 100");
  }

  function createPanel(container) {
    container.innerHTML = `<span class="tw-panel">${sensors.map(sensor => `
      <span class="tw-module tw-${sensor}" data-sensor="${sensor}">
        <span class="tw-dial">${loadRing}<span class="tw-dial-value" aria-hidden="true"></span></span>
        <span class="tw-primary-row">
          <span class="tw-module-name">${sensor.toUpperCase()}</span>
          <span class="tw-primary-values"></span>
        </span>
        <span class="tw-secondary-row"></span>
      </span>`).join("")}</span>`;
    const root = container.firstElementChild;
    const items = [...root.children].map(element => ({
      element, ring: element.querySelector(".tw-ring"),
      dialValue: element.querySelector(".tw-dial-value"),
      upper: element.querySelector(".tw-primary-values"), lower: element.querySelector(".tw-secondary-row")
    }));
    return { root, items };
  }

  // Reserve the largest reading in the same font so a live update cannot move the tray.
  const widestNumber = { load: "100", ghz: "8,88", temp: "100", watts: "888", used: "88,8", free: "88,8", mhz: "8888", vram: "88,8", fan: "100" };

  function createField(sensor, key) {
    const field = document.createElement("span");
    field.className = "tw-metric";
    field.dataset.metric = key;
    const { unit } = PanelMetrics.format(sensor, key, { [key]: 0 });
    const qualifier = { free: "своб.", fan: "вент." }[key];
    const suffix = qualifier ? `<span class="tw-qualifier">${qualifier}</span>` : "";
    field.innerHTML = `<span class="tw-amount"><b></b><small>${unit}</small>${suffix}</span>
      <span class="tw-measure" aria-hidden="true">${widestNumber[key]}<small>${unit}</small>${suffix}</span>`;
    return { field, value: field.querySelector("b") };
  }

  function showMetrics(item, sensor, keys, data, rings, nativeTooltip) {
    const dialLoad = rings && keys.includes("load");
    const signature = (dialLoad ? "dial/" : "") + keys.join("/");
    if (item.signature !== signature) {
      item.signature = signature;
      item.element.dataset.count = keys.length;
      item.element.toggleAttribute("data-dial-load", dialLoad);
      item.element.hidden = keys.length === 0;
      item.dialValue.replaceChildren();
      item.upper.replaceChildren();
      item.lower.replaceChildren();
      // With the load in the dial, keep up to two readings together below the device name.
      const topCount = dialLoad ? Math.max(0, Math.floor((keys.length - 2) / 2)) : Math.max(1, Math.floor(keys.length / 2));
      let textIndex = 0;
      item.fields = keys.map(key => {
        const reading = createField(sensor, key);
        if (dialLoad && key === "load") item.dialValue.append(reading.field);
        else (textIndex++ < topCount ? item.upper : item.lower).append(reading.field);
        return reading;
      });
    }
    keys.forEach((key, index) => {
      const { field, value } = item.fields[index];
      const reading = PanelMetrics.format(sensor, key, data);
      value.textContent = reading.value;
      field.toggleAttribute("data-missing", !reading.unit);
      if (key === "load") field.toggleAttribute("data-three-digits", reading.value.length === 3);
      const description = sensor.toUpperCase() + " · " + reading.label + " · " +
        (reading.unit ? reading.value + " " + reading.unit : "нет данных");
      field.setAttribute("aria-label", description);
      if (nativeTooltip) field.title = description;
    });
  }

  function drawPanel(container, { sample, metrics, rings = true, stopped = false }) {
    let panel = panelCache.get(container);
    if (!panel) {
      panel = createPanel(container);
      panelCache.set(container, panel);
    }
    panel.root.dataset.rings = String(rings);
    const nativeTooltip = !container.classList.contains("tw-has-details");
    sensors.forEach((sensor, i) => {
      const item = panel.items[i];
      showMetrics(item, sensor, PanelMetrics.ordered(sensor, metrics?.[sensor] ?? ["load"]), sample[sensor], rings, nativeTooltip);
      if (rings && !item.element.hidden) updateRing(item.ring, sensor, sample[sensor]?.load, nativeTooltip);
    });
    container.hidden = stopped || panel.items.every(item => item.element.hidden);
  }

  const cardFields = {
    cpu: [["Температура", "temp", "°C"], ["Частота", "ghz", "ГГц", 2], ["Потребление", "watts", "Вт"]],
    ram: [["Занято", "used", "ГБ", 1], ["Свободно", "free", "ГБ", 1], ["Всего", "total", "ГБ"]],
    gpu: [["Температура", "temp", "°C"], ["Частота", "mhz", "МГц"], ["Потребление", "watts", "Вт"],
      ["Видеопамять", "vram", "ГБ", 1], ["Вентиляторы", "fan", "%"], ["Лимит мощности", "limit", "Вт"]]
  };

  function createCard(container) {
    container.innerHTML = `<section class="tw-card" aria-label="Монитор ресурсов">
      <div class="tw-heading"><strong>Монитор ресурсов</strong>
        <span class="tw-state"><i></i><span></span></span>
      </div>
      <div class="tw-rows">${sensors.map(sensor => `
        <section class="tw-row tw-${sensor}" data-sensor="${sensor}" aria-label="${sensor.toUpperCase()}">
          <div class="tw-summary">
            <div class="tw-reading">
              <strong class="tw-name"><i></i>${sensor.toUpperCase()}</strong>
              <span class="tw-device">${devices[sensor]}</span>
            </div>
            <span class="tw-load">${loadRing}<span class="tw-card-percentage"><b></b><small>%</small></span></span>
          </div>
          <dl>${cardFields[sensor].map(([label, key]) => `<div data-metric="${key}"><dt>${label}</dt><dd></dd></div>`).join("")}</dl>
        </section>`).join("")}</div>
    </section>`;
    const root = container.firstElementChild;
    const rows = [...root.querySelectorAll(".tw-row")].map(row => ({
      ring: row.querySelector(".tw-ring"), load: row.querySelector(".tw-card-percentage"),
      number: row.querySelector(".tw-card-percentage b"), values: [...row.querySelectorAll("dd")]
    }));
    return { root, rows, status: root.querySelector(".tw-state span") };
  }

  function drawCard(container, { sample, running = true, rings = true }) {
    let card = cardCache.get(container);
    if (!card) {
      card = createCard(container);
      cardCache.set(container, card);
    }
    card.root.dataset.running = String(running);
    card.root.dataset.rings = String(rings);
    card.status.textContent = running ? "LIVE" : "ПАУЗА";
    sensors.forEach((sensor, i) => {
      const row = card.rows[i];
      const data = sample[sensor] ?? {};
      row.number.textContent = number(data.load);
      row.load.toggleAttribute("data-three-digits", row.number.textContent.length === 3);
      row.load.toggleAttribute("data-missing", !Number.isFinite(data.load));
      row.load.setAttribute("aria-hidden", String(rings));
      if (rings) updateRing(row.ring, sensor, data.load, false);
      cardFields[sensor].forEach(([, key, unit, digits], n) => {
        row.values[n].textContent = key === "vram" && Number.isFinite(data.totalVram)
          ? number(data.vram, digits) + " / " + metric(data.totalVram, unit)
          : metric(data[key], unit, digits);
      });
    });
  }

  // The same flyout opens on hover or keyboard focus and can be pinned with a click.
  function bindCard(panel, card, changed) {
    let pinned = false, temporary = false, pointerInside = false, held = false, timer;
    card.tabIndex = -1;
    panel.classList.add("tw-has-details");
    panel.removeAttribute("title");
    for (const field of panel.querySelectorAll(".tw-metric[title]")) field.removeAttribute("title");
    for (const title of panel.querySelectorAll(".tw-ring title")) title.remove();
    function sync() {
      if (panel.hidden) {
        pinned = temporary = pointerInside = false;
        clearTimeout(timer);
      }
      const open = pinned || temporary;
      card.hidden = !open;
      panel.setAttribute("aria-expanded", String(open));
      panel.setAttribute("aria-label", pinned ? "Закрыть монитор ресурсов" : "Закрепить монитор ресурсов");
      changed?.(open, pinned);
    }
    function pin(value) {
      pinned = value;
      temporary = false;
      clearTimeout(timer);
      sync();
    }
    function open() {
      temporary = true;
      clearTimeout(timer);
      sync();
    }
    function leave() {
      clearTimeout(timer);
      timer = setTimeout(() => {
        if (held || pointerInside || panel.matches(":focus-visible") || card.contains(document.activeElement)) return;
        temporary = false;
        sync();
      }, 190);
    }
    for (const surface of [panel, card]) {
      surface.addEventListener("pointerenter", event => {
        if (event.pointerType === "touch") return;
        pointerInside = true;
        open();
      });
      surface.addEventListener("pointerleave", event => {
        if (event.pointerType === "touch") return;
        pointerInside = false;
        leave();
      });
      surface.addEventListener("focusout", leave);
    }
    panel.addEventListener("focus", () => { if (panel.matches(":focus-visible")) open(); });
    panel.addEventListener("click", () => pin(!pinned));
    panel.addEventListener("keydown", event => {
      if (event.key !== "ArrowUp") return;
      event.preventDefault();
      open();
      card.focus({ preventScroll: true });
    });
    for (const surface of [panel, card]) surface.addEventListener("keydown", event => {
      if (event.key === "Escape" && !card.hidden) {
        panel.focus({ preventScroll: true });
        pin(false);
      }
    });
    return { pin, sync, hold(value) {
      held = value;
      if (value) clearTimeout(timer);
      else leave();
    } };
  }

  window.TaskbarWidget = {
    bindCard,
    draw(panelEl, cardEl, options) {
      if (panelEl) drawPanel(panelEl, options);
      if (cardEl) drawCard(cardEl, options);
    }
  };
})();
