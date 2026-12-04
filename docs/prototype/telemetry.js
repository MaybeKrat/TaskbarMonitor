(() => {
  "use strict";

  const scenarios = {
    idle: { label: "Простой", description: "Рабочий стол Windows" },
    work: { label: "Работа", description: "Браузер и редактор" },
    game: { label: "Игра", description: "Игра в 1440p" },
    render: { label: "Рендер", description: "3D-рендер на процессоре" }
  };

  // В каждом сценарии меняется только нагрузка. Компьютер и пределы датчиков одни и те же.
  const ramTotal = 32;
  const vramTotal = 12;
  const powerLimit = 200;
  const round1 = n => Math.round(n * 10) / 10;

  // Плавный переход между воспроизводимыми отсчётами. Знак tick не влияет на непрерывность.
  function noise(tick, period, seed) {
    const time = tick / period;
    const index = Math.floor(time);
    const phase = time - index;
    function at(i) {
      let n = Math.imul(i + seed, 0x45d9f3b);
      n = Math.imul(n ^ (n >>> 16), 0x45d9f3b);
      return ((n ^ (n >>> 16)) >>> 0) / 4294967295;
    }
    return at(index) + (at(index + 1) - at(index)) * phase * phase * (3 - 2 * phase);
  }

  function activity(tick, seed) {
    return 0.45 * noise(tick, 2.3, seed) + 0.35 * noise(tick, 7, seed + 3)
      + 0.2 * noise(tick, 19, seed + 1);
  }

  function loads(id, tick) {
    let c, g, used;
    switch (id) {
      case "idle":
        c = 1 + 4 * activity(tick, 31) + 10 * Math.pow(noise(tick, 4, 11), 6);
        g = 1 + 3 * noise(tick, 5, 43);
        used = 5.3 + 0.7 * noise(tick, 26, 57);
        break;
      case "work": {
        // Всплески при открытии вкладок. Память остаётся занятой после завершения загрузки.
        const opening = Math.pow(noise(tick, 5, 73), 4);
        c = 11 + 22 * activity(tick, 14) + 49 * opening;
        g = 5 + 16 * activity(tick, 82) + 8 * opening;
        used = 12.6 + 2.7 * noise(tick, 18, 19) + 0.6 * noise(tick, 6, 92);
        break;
      }
      case "game": {
        const sceneComplexity = noise(tick, 13, 61);
        c = 29 + 31 * activity(tick, 39) + 18 * sceneComplexity;
        g = 83 + 12 * activity(tick, 52) + 5 * sceneComplexity - 16 * Math.pow(noise(tick, 6, 62), 4);
        used = 18.5 + 2.9 * noise(tick, 41, 103) + 0.5 * noise(tick, 7, 74);
        break;
      }
      case "render": {
        // Буфер кадра постепенно заполняется и освобождается перед следующим кадром.
        const frame = (tick + 19) / 57;
        const phase = frame - Math.floor(frame);
        const buffer = Math.min(1, phase / 0.70, (1 - phase) / 0.18);
        c = 96 + 4 * activity(tick, 17) - 13 * Math.pow(1 - buffer, 3);
        g = 3 + 8 * noise(tick, 8, 27);
        used = 23.8 + 4.1 * buffer + 0.3 * noise(tick, 8, 65);
        break;
      }
      default:
        throw new RangeError("Неизвестный сценарий: " + id);
    }
    used = round1(used);
    return {
      cpu: Math.round(c), gpu: Math.round(g),
      ram: Math.round(100 * used / ramTotal), used
    };
  }

  const vramBase = { idle: 0.7, work: 1.5, game: 7.2, render: 1.2 };

  function sample(id, tick) {
    const load = loads(id, tick);
    const previous = loads(id, tick - 4);
    const cpuHeat = 0.72 * load.cpu + 0.28 * previous.cpu;
    const gpuHeat = 0.72 * load.gpu + 0.28 * previous.gpu;
    const cpuGhz = id === "idle" ? 1.3 + 0.1 * load.cpu : 4.65 + activity(tick, 12) * 0.55;
    return {
      cpu: {
        load: load.cpu, temp: Math.round(38 + 0.47 * cpuHeat),
        ghz: Math.round(cpuGhz * 100) / 100, watts: Math.round(15 + 0.73 * load.cpu)
      },
      ram: {
        load: load.ram, used: load.used, total: ramTotal, free: round1(ramTotal - load.used)
      },
      gpu: {
        load: load.gpu, temp: Math.round(32 + 0.41 * gpuHeat),
        mhz: id === "game" ? 15 * Math.round(162 + 10 * activity(tick, 67))
          : 15 * Math.round((210 + 32 * load.gpu) / 15),
        watts: Math.round(7 + 1.9 * load.gpu), limit: powerLimit,
        vram: round1(vramBase[id] + (id === "game" ? 1.9 : 0.4) * noise(tick, 16, 29)),
        totalVram: vramTotal, fan: id === "game" ? Math.round(16 + 0.49 * gpuHeat) : 0
      }
    };
  }

  window.Telemetry = { scenarios, sample };
})();
