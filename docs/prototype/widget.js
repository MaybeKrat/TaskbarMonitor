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
    <title></title>
    <circle class="tw-ring-track" cx="18" cy="18" r="16"/>
    <circle class="tw-ring-fill" cx="18" cy="18" r="16" pathLength="100" transform="rotate(-90 18 18)"/>
    <path class="tw-ring-missing" d="M14.5 18h7"/>
  </svg>`;
  const loadLabel = new Intl.NumberFormat("ru-RU", { maximumFractionDigits: 2 });

  function updateRing(ring, sensor, load) {
    const available = Number.isFinite(load);
    const percent = available ? Math.max(0, Math.min(100, load)) : 0;
    const label = "Загрузка " + sensor.toUpperCase() + " — " + (available ? loadLabel.format(percent) + " %" : "нет данных");
    ring.setAttribute("aria-label", label);
    ring.firstElementChild.textContent = label;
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

  function showMetrics(item, sensor, keys, data, rings) {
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
      field.title = sensor.toUpperCase() + " · " + reading.label + " · " +
        (reading.unit ? reading.value + " " + reading.unit : "нет данных");
    });
  }

  function drawPanel(container, { sample, metrics, rings = true }) {
    let panel = panelCache.get(container);
    if (!panel) {
      panel = createPanel(container);
      panelCache.set(container, panel);
    }
    panel.root.dataset.rings = String(rings);
    sensors.forEach((sensor, i) => {
      const item = panel.items[i];
      showMetrics(item, sensor, metrics?.[sensor] ?? ["load"], sample[sensor], rings);
      if (rings && !item.element.hidden) updateRing(item.ring, sensor, sample[sensor]?.load);
    });
    container.hidden = panel.items.every(item => item.element.hidden);
  }

  function createCard(container) {
    container.innerHTML = `<section class="tw-card" aria-label="Монитор ресурсов">
      <div class="tw-heading"><strong>Монитор ресурсов</strong>
        <span class="tw-state"><i></i><span></span></span></div>
      <div class="tw-rows">${sensors.map(sensor => `
        <button class="tw-row tw-${sensor}" data-sensor="${sensor}" type="button">
          <span class="tw-reading">
            <span class="tw-name"><i></i>${sensor.toUpperCase()}</span>
            <span class="tw-secondary"></span>
          </span>
          <span class="tw-load" title="Загрузка">${loadRing}<span class="tw-card-percentage"><b></b><small>%</small></span></span>
        </button>`).join("")}</div>
      <div class="tw-details">
        <div class="tw-device"><i></i><strong></strong></div>
        <dl>${Array.from({ length: 3 }, () => "<div><dt></dt><dd></dd></div>").join("")}</dl>
      </div>
    </section>`;
    const root = container.firstElementChild;
    const rows = [...root.querySelectorAll(".tw-row")].map(button => ({
      button, ring: button.querySelector(".tw-ring"),
      load: button.querySelector("b"), secondary: button.querySelector(".tw-secondary")
    }));
    return {
      root, rows, status: root.querySelector(".tw-state span"),
      details: root.querySelector(".tw-details"), device: root.querySelector(".tw-device strong"),
      detailNames: root.querySelectorAll("dt"), detailValues: root.querySelectorAll("dd")
    };
  }

  function detailMetrics(sensor, data) {
    switch (sensor) {
      case "cpu": return [
        ["Частота", metric(data.ghz, "ГГц", 2)], ["Температура", metric(data.temp, "°C")],
        ["Мощность", metric(data.watts, "Вт")]
      ];
      case "ram": return [
        ["Занято", metric(data.used, "ГБ", 1)], ["Свободно", metric(data.free, "ГБ", 1)],
        ["Всего", metric(data.total, "ГБ")]
      ];
      case "gpu": return [
        ["Видеопамять", metric(data.vram, "ГБ", 1)], ["Частота", metric(data.mhz, "МГц")],
        ["Мощность", metric(data.watts, "Вт")]
      ];
    }
  }

  function drawCard(container, { sample, selected, running, rings = true }) {
    let card = cardCache.get(container);
    if (!card) {
      card = createCard(container);
      cardCache.set(container, card);
    }
    const secondary = [
      "Частота " + metric(sample.cpu?.ghz, "ГГц", 2), "Занято " + metric(sample.ram?.used, "ГБ", 1),
      "Температура " + metric(sample.gpu?.temp, "°C")
    ];
    card.root.dataset.running = String(running);
    card.root.dataset.rings = String(rings);
    card.status.textContent = running ? "LIVE" : "ПАУЗА";
    sensors.forEach((sensor, i) => {
      const row = card.rows[i];
      const load = sample[sensor]?.load;
      row.button.setAttribute("aria-pressed", String(sensor === selected));
      row.load.textContent = number(load);
      const percentage = row.load.parentElement;
      percentage.toggleAttribute("data-three-digits", row.load.textContent.length === 3);
      percentage.toggleAttribute("data-missing", !Number.isFinite(load));
      percentage.setAttribute("aria-hidden", String(rings));
      row.secondary.textContent = secondary[i];
      if (rings) updateRing(row.ring, sensor, load);
    });
    card.details.className = "tw-details tw-" + selected;
    card.device.textContent = devices[selected];
    detailMetrics(selected, sample[selected] ?? {}).forEach(([name, value], i) => {
      card.detailNames[i].textContent = name;
      card.detailValues[i].textContent = value;
    });
  }

  window.TaskbarWidget = {
    draw(panelEl, cardEl, options) {
      if (panelEl) drawPanel(panelEl, options);
      if (cardEl) drawCard(cardEl, options);
    }
  };
})();
