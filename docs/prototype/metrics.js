(() => {
  "use strict";

  // Full and compact display names, unit, decimal places.
  const fields = {
    load:  ["Загрузка", "Загр.", "%", 0],
    ghz:   ["Частота", "Част.", "ГГц", 2],
    temp:  ["Температура", "Темп.", "°C", 0],
    watts: ["Мощность", "Мощ.", "Вт", 0],
    used:  ["Занято", "Зан.", "ГБ", 1],
    free:  ["Свободно", "Своб.", "ГБ", 1],
    mhz:   ["Частота", "Част.", "МГц", 0],
    vram:  ["Видеопамять", "VRAM", "ГБ", 1],
    fan:   ["Вентиляторы", "Вент.", "%", 0]
  };
  const keys = {
    cpu: ["load", "temp", "ghz", "watts"],
    ram: ["load", "used", "free"],
    gpu: ["load", "temp", "mhz", "watts", "vram", "fan"]
  };
  const sensors = Object.keys(keys);
  const numbers = [0, 1, 2].map(digits => new Intl.NumberFormat("ru-RU", {
    useGrouping: false, minimumFractionDigits: digits, maximumFractionDigits: digits
  }));
  let editorCount = 0;

  function ordered(sensor, selected) {
    return keys[sensor].filter(key => selected.includes(key));
  }

  function format(sensor, key, data) {
    if (!keys[sensor]?.includes(key)) throw new RangeError("Неизвестный показатель " + sensor + "." + key);
    const [label, shortLabel, unit, digits] = fields[key];
    const n = (data?.[sensor] ?? data)?.[key];
    return { value: Number.isFinite(n) ? numbers[digits].format(n) : "—",
      unit: Number.isFinite(n) ? unit : "", shortLabel, label };
  }

  function editor(container, metrics, onChange) {
    const group = "metric-sensor-" + ++editorCount;
    const details = document.createElement("details");
    details.className = "metric-editor";
    details.innerHTML = `
      <summary><span>Показатели на панели</span><small></small></summary>
      <div class="metric-sensors" role="radiogroup" aria-label="Датчик">
        ${sensors.map(sensor => `<label><input type="radio" name="${group}" value="${sensor}"${sensor === "cpu" ? " checked" : ""}><span>${sensor.toUpperCase()}</span></label>`).join("")}
      </div>
      ${sensors.map(sensor => `
        <div class="metric-choices" data-sensor="${sensor}" role="group" aria-label="Показатели ${sensor.toUpperCase()}"${sensor === "cpu" ? "" : " hidden"}>
          ${keys[sensor].map(key => `<label><input type="checkbox" value="${key}"><span>${fields[key][0]}</span></label>`).join("")}
        </div>`).join("")}`;
    container.replaceChildren(details);
    const summary = details.querySelector("summary small");
    const panels = Array.from(details.querySelectorAll(".metric-choices"));
    const boxes = Object.fromEntries(panels.map(panel => [
      panel.dataset.sensor, Array.from(panel.querySelectorAll("input"))
    ]));

    let selected;

    function describe(selected) {
      summary.textContent = sensors.some(sensor => selected[sensor].length)
        ? sensors.map(sensor => sensor.toUpperCase() + " ×" + selected[sensor].length).join(" · ")
        : "Показания не выбраны";
    }

    function set(next) {
      selected = {};
      for (const sensor of sensors) {
        selected[sensor] = ordered(sensor, next?.[sensor] ?? []);
        for (const box of boxes[sensor]) box.checked = selected[sensor].includes(box.value);
      }
      describe(selected);
    }

    details.addEventListener("change", event => {
      const input = event.target;
      if (input.type === "radio") {
        for (const panel of panels) panel.hidden = panel.dataset.sensor !== input.value;
      } else if (input.type === "checkbox") {
        const sensor = input.closest(".metric-choices").dataset.sensor;
        selected = { ...selected, [sensor]: boxes[sensor].filter(box => box.checked).map(box => box.value) };
        describe(selected);
        onChange(selected);
      }
    });
    set(metrics);
    return { set };
  }

  window.PanelMetrics = { format, editor, ordered };
})();
