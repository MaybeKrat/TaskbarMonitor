window.TaskbarPresets = {
  idle:   { theme: "dark", selected: "cpu", tick: 37, hour: 9, minute: 12, icon: "desktop",
    metrics: { cpu: ["load"], ram: ["load"], gpu: ["load"] } },
  work:   { theme: "light", selected: "ram", tick: 103, hour: 11, minute: 45, icon: "work",
    metrics: { cpu: ["ghz"], ram: ["used", "free"], gpu: ["watts"] } },
  game:   { theme: "dark", selected: "gpu", tick: 52, hour: 14, minute: 32, icon: "game",
    metrics: { cpu: ["load", "ghz", "temp"], ram: ["load", "used"], gpu: ["load", "temp", "watts"] } },
  render: { theme: "light", selected: "cpu", tick: 79, hour: 18, minute: 21, icon: "render",
    metrics: { cpu: ["load", "temp", "watts"], ram: ["used", "free"], gpu: ["watts", "temp"] } }
};
