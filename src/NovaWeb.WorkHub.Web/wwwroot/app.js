const statusLabels = {
  Open: "Offen",
  InProgress: "In Arbeit",
  Done: "Erledigt"
};

const priorityLabels = {
  Low: "Niedrig",
  Medium: "Mittel",
  High: "Hoch"
};

async function loadSystemInfo() {
  const response = await fetch("/api/info");
  if (!response.ok) return;
  const info = await response.json();

  const badge = document.getElementById("env-badge");
  const envUpper = (info.environmentName || "DEV").toUpperCase();
  badge.textContent = envUpper;
  badge.className = "badge " + (
    envUpper.includes("PROD")
      ? "badge-prod"
      : envUpper.includes("STAG")
        ? "badge-staging"
        : "badge-dev"
  );

  document.getElementById("version-pill").textContent = `Version: ${info.version}`;
  document.getElementById("pod-pill").textContent = `Pod/Host: ${info.podOrHostName}`;
}

async function loadWorkItems() {
  const response = await fetch("/api/workitems");
  if (!response.ok) return;
  const data = await response.json();

  document.getElementById("kpi-total").textContent = data.summary.total;
  document.getElementById("kpi-open").textContent = data.summary.open;
  document.getElementById("kpi-progress").textContent = data.summary.inProgress;
  document.getElementById("kpi-rate").textContent = `${data.summary.completionRatePercent} %`;

  const container = document.getElementById("items-list");
  container.innerHTML = "";

  for (const item of data.items) {
    const row = document.createElement("div");
    row.className = "item-row";

    const infoDiv = document.createElement("div");
    const titleDiv = document.createElement("div");
    titleDiv.className = "item-title";
    titleDiv.textContent = item.title;

    const metaDiv = document.createElement("div");
    metaDiv.className = "item-meta";
    metaDiv.textContent = `Team: ${item.owner} · Status: ${statusLabels[item.status] || item.status}`;

    infoDiv.appendChild(titleDiv);
    infoDiv.appendChild(metaDiv);

    const actionsDiv = document.createElement("div");
    actionsDiv.className = "item-actions";

    const prioSpan = document.createElement("span");
    prioSpan.className = `prio prio-${item.priority}`;
    prioSpan.textContent = priorityLabels[item.priority] || item.priority;

    const statusSelect = document.createElement("select");
    for (const key of ["Open", "InProgress", "Done"]) {
      const opt = document.createElement("option");
      opt.value = key;
      opt.textContent = statusLabels[key];
      opt.selected = item.status === key;
      statusSelect.appendChild(opt);
    }

    statusSelect.addEventListener("change", async () => {
      await fetch(`/api/workitems/${item.id}/status`, {
        method: "PATCH",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ status: statusSelect.value })
      });
      await loadWorkItems();
    });

    actionsDiv.appendChild(prioSpan);
    actionsDiv.appendChild(statusSelect);

    row.appendChild(infoDiv);
    row.appendChild(actionsDiv);
    container.appendChild(row);
  }
}

document.getElementById("create-form").addEventListener("submit", async (event) => {
  event.preventDefault();
  const errorEl = document.getElementById("form-error");
  errorEl.hidden = true;

  const titleInput = document.getElementById("title-input");
  const ownerInput = document.getElementById("owner-input");
  const priorityInput = document.getElementById("priority-input");

  const response = await fetch("/api/workitems", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({
      title: titleInput.value,
      owner: ownerInput.value,
      priority: priorityInput.value
    })
  });

  if (!response.ok) {
    const payload = await response.json().catch(() => ({}));
    errorEl.textContent = payload.error || "Fehler beim Speichern der Aufgabe.";
    errorEl.hidden = false;
    return;
  }

  titleInput.value = "";
  ownerInput.value = "";
  await loadWorkItems();
});

document.getElementById("refresh-btn").addEventListener("click", async () => {
  await Promise.all([loadSystemInfo(), loadWorkItems()]);
});

Promise.all([loadSystemInfo(), loadWorkItems()]);
