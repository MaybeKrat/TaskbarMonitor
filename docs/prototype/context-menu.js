(() => {
  "use strict";

  function bind({ panel, card, surface, flyout, state, openSettings, update }) {
    const menu = document.createElement("div");
    menu.className = "tw-context";
    menu.popover = "manual";
    menu.setAttribute("role", "menu");
    menu.setAttribute("aria-label", "TaskbarMonitor");
    const buttons = [];
    function item(action, label, glyph, fallback) {
      const button = document.createElement("button");
      button.type = "button";
      button.dataset.command = action;
      button.setAttribute("role", action === "autostart" ? "menuitemcheckbox" : "menuitem");
      const icon = document.createElement("i");
      icon.setAttribute("aria-hidden", "true");
      icon.dataset.fluent = glyph;
      icon.textContent = fallback;
      button.append(icon, label);
      menu.append(button);
      buttons.push(button);
      return button;
    }
    item("settings", "Настройки…", "\uE713", "⚙︎");
    item("taskmanager", "Диспетчер задач", "\uE9D9", "▥");
    menu.append(document.createElement("hr"));
    const autostart = item("autostart", "Автозапуск", "\uE768", "▷");
    menu.append(document.createElement("hr"));
    item("exit", "Выход", "\uE8BB", "×");

    const notice = document.createElement("div");
    notice.className = "tw-command-notice";
    notice.popover = "manual";
    notice.setAttribute("role", "status");
    surface.append(menu, notice);
    const restart = document.createElement("button");
    restart.type = "button";
    restart.className = "tw-restart";
    restart.textContent = "Запустить монитор";
    restart.hidden = true;
    panel.after(restart);
    document.fonts.load('16px "Taskbar Menu Icons"').then(fonts => {
      if (fonts.length) menu.classList.add("tw-fluent");
    }).catch(() => {});

    let anchor, offsetX, offsetY, noticeTimer;
    function place(element) {
      const region = surface.getBoundingClientRect();
      const detail = !card.hidden && card.getBoundingClientRect();
      const source = anchor.getBoundingClientRect();
      const x = source.left + offsetX, y = source.top + offsetY;
      const w = element.offsetWidth, h = element.offsetHeight;
      const right = document.documentElement.clientWidth - 4, bottom = window.innerHeight - 4;
      const left = Math.max(4, Math.min(region.left, detail ? detail.left : region.left));
      const top = Math.max(4, Math.min(region.top, detail ? detail.top : region.top));
      const r = Math.min(right, Math.max(region.right, detail ? detail.right : region.right));
      const b = Math.min(bottom, Math.max(region.bottom, detail ? detail.bottom : region.bottom));
      const minX = r - left >= w ? left : 4, maxX = r - left >= w ? r : right;
      const minY = b - top >= h ? top : 4, maxY = b - top >= h ? b : bottom;
      element.style.left = Math.max(minX, Math.min(maxX - w, x + w <= maxX ? x : x - w)) + "px";
      element.style.top = Math.max(minY, Math.min(maxY - h, y + h <= maxY ? y : y - h)) + "px";
    }
    function dismiss(restoreFocus = false) {
      if (!menu.matches(":popover-open")) return;
      menu.hidePopover();
      if (restoreFocus && !anchor.hidden) anchor.focus({ preventScroll: true });
      flyout.hold(false);
    }
    function open(event, keyboard) {
      event.preventDefault();
      anchor = event.currentTarget;
      const rect = anchor.getBoundingClientRect();
      offsetX = keyboard ? rect.width / 2 : event.clientX - rect.left;
      offsetY = keyboard ? rect.height / 2 : event.clientY - rect.top;
      notice.hidePopover();
      flyout.hold(true);
      autostart.setAttribute("aria-checked", String(state.autostart));
      menu.showPopover();
      place(menu);
      buttons[0].focus({ preventScroll: true });
    }
    for (const element of [panel, card]) {
      element.setAttribute("aria-keyshortcuts", "Shift+F10");
      element.addEventListener("contextmenu", event => open(event, false));
      element.addEventListener("keydown", event => {
        if (event.key === "ContextMenu" || (event.shiftKey && event.key === "F10")) open(event, true);
      });
    }
    function announce(text) {
      clearTimeout(noticeTimer);
      notice.textContent = text;
      notice.showPopover();
      place(notice);
      noticeTimer = setTimeout(() => notice.hidePopover(), 3200);
    }
    menu.addEventListener("click", event => {
      const command = event.target.closest("button")?.dataset.command;
      if (!command) return;
      dismiss(command !== "exit" && command !== "settings");
      if (command === "settings") openSettings();
      if (command === "taskmanager") announce("В Windows эта команда открывает Диспетчер задач.");
      if (command === "autostart") {
        state.autostart = !state.autostart;
        update();
        announce("Автозапуск в макете " + (state.autostart ? "включён." : "выключен."));
      }
      if (command === "exit") {
        state.stopped = true;
        flyout.pin(false);
        update();
        restart.focus({ preventScroll: true });
      }
    });
    restart.addEventListener("click", () => {
      state.stopped = false;
      update();
      panel.focus({ preventScroll: true });
    });
    menu.addEventListener("keydown", event => {
      if (event.key === "Escape" || event.key === "Tab") {
        event.stopPropagation();
        if (event.key === "Escape") event.preventDefault();
        dismiss(true);
        return;
      }
      const current = buttons.indexOf(document.activeElement);
      const indices = { ArrowDown: (current + 1) % buttons.length, ArrowUp: (current + buttons.length - 1) % buttons.length,
        Home: 0, End: buttons.length - 1 };
      if (Object.hasOwn(indices, event.key)) {
        event.preventDefault();
        buttons[indices[event.key]].focus({ preventScroll: true });
      }
    });
    document.addEventListener("pointerdown", event => {
      if (!menu.contains(event.target)) dismiss();
      if (notice.matches(":popover-open")) notice.hidePopover();
    }, true);
    window.addEventListener("blur", () => { dismiss(); notice.hidePopover(); });
    function reposition() {
      if (menu.matches(":popover-open")) place(menu);
      if (notice.matches(":popover-open")) place(notice);
    }
    window.addEventListener("resize", reposition);
    window.addEventListener("scroll", reposition, { capture: true, passive: true });
    return {
      sync() {
        restart.hidden = !state.stopped;
        if (panel.hidden) dismiss();
      }
    };
  }
  window.TaskbarMenu = { bind };
})();
