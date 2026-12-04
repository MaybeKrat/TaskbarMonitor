(() => {
  "use strict";

  const camera = document.querySelector("#desktop-camera");
  const stage = camera.querySelector(".desktop-stage");
  const desktop = camera.querySelector(".desktop");
  const panel = camera.querySelector("#panel");
  const tray = camera.querySelector(".system-tray");
  const card = camera.querySelector("#resource-card");
  const choices = document.querySelectorAll("[data-camera-choice]");
  const exporting = document.documentElement.hasAttribute("data-export");
  let view = exporting ? "full" : "tray";

  function layout() {
    const width = camera.clientWidth;
    const height = camera.clientHeight;
    if (!width || !height) return;
    const fullScale = Math.min(width / desktop.offsetWidth, height / desktop.offsetHeight);
    let scale = fullScale;
    let stageWidth = Math.round(desktop.offsetWidth * scale);
    let stageHeight = Math.round(desktop.offsetHeight * scale);
    if (view === "tray") {
      // Keep the entire flyout within the narrowest camera. Extra sensor columns
      // remain accessible by horizontally panning the same desktop.
      const cardWidth = parseFloat(getComputedStyle(card).width);
      const cardHeight = card.offsetHeight || 374;
      scale = Math.max(fullScale, Math.min(1.25, height / (cardHeight + 62), width / (cardWidth + 16)));
      const rightMargin = tray.offsetWidth;
      const panelWidth = panel.offsetWidth;
      const interestWidth = rightMargin + Math.max(panelWidth, (panelWidth + cardWidth) / 2) + 16;
      stageWidth = Math.max(width, Math.ceil(interestWidth * scale));
      stageHeight = height;
      stage.style.width = stageWidth + "px";
      camera.scrollLeft = stageWidth - (rightMargin + panelWidth / 2) * scale - width / 2;
    } else {
      stage.style.width = stageWidth + "px";
      camera.scrollLeft = 0;
    }
    stage.style.height = stageHeight + "px";
    desktop.style.setProperty("--desktop-scale", scale);
  }

  function selectView(next) {
    view = next;
    camera.dataset.view = view;
    for (const choice of choices) choice.setAttribute("aria-pressed", String(choice.dataset.cameraChoice === view));
    layout();
  }

  for (const choice of choices) choice.addEventListener("click", () => selectView(choice.dataset.cameraChoice));
  const observer = new ResizeObserver(layout);
  observer.observe(camera);
  observer.observe(panel);
  selectView(view);
})();
