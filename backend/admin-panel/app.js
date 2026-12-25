let accessToken = "";

async function api(path, options = {}) {
  const headers = { "Content-Type": "application/json", ...(options.headers || {}) };
  if (accessToken) headers.Authorization = `Bearer ${accessToken}`;
  const res = await fetch(path, { ...options, headers });
  const data = await res.json();
  if (!res.ok) throw new Error(data.message || "Request failed");
  return data;
}

document.getElementById("btnLogin").addEventListener("click", async () => {
  const errEl = document.getElementById("loginError");
  errEl.textContent = "";
  try {
    const data = await api("/api/v1/auth/login", {
      method: "POST",
      body: JSON.stringify({
        email: document.getElementById("email").value,
        password: document.getElementById("password").value,
        mfaCode: document.getElementById("mfaCode").value,
        deviceId: "admin-web"
      })
    });
    if (!["admin", "developer"].includes(data.user.role)) {
      throw new Error("Admin or Developer role required.");
    }
    accessToken = data.accessToken;
    document.getElementById("loginView").classList.add("hidden");
    document.getElementById("appView").classList.remove("hidden");
    await loadDashboard();
  } catch (err) {
    errEl.textContent = err.message;
  }
});

document.getElementById("btnLogout").addEventListener("click", () => {
  accessToken = "";
  document.getElementById("appView").classList.add("hidden");
  document.getElementById("loginView").classList.remove("hidden");
});

document.querySelectorAll(".nav-btn").forEach((btn) => {
  btn.addEventListener("click", async () => {
    document.querySelectorAll(".nav-btn").forEach((b) => b.classList.remove("active"));
    btn.classList.add("active");
    const tab = btn.dataset.tab;
    document.querySelectorAll(".tab-panel").forEach((p) => p.classList.add("hidden"));
    document.getElementById(`tab-${tab}`).classList.remove("hidden");
    if (tab === "dashboard") await loadDashboard();
    if (tab === "users") await loadUsers();
    if (tab === "licenses") await loadLicenses();
    if (tab === "audit") await loadAuditLogs();
  });
});

async function loadDashboard() {
  const d = await api("/api/v1/admin/dashboard");
  const items = [
    ["Total Users", d.totalUsers],
    ["Pro Users", d.proUsers],
    ["Free Users", d.freeUsers],
    ["Developers", d.developerUsers],
    ["Active Licenses", d.activeLicenses],
    ["Active Devices", d.activeDevices],
    ["Revenue (INR)", d.totalRevenueInr]
  ];
  document.getElementById("kpiGrid").innerHTML = items
    .map(([k, v]) => `<div class="kpi-card"><div class="muted small">${k}</div><div class="kpi-val">${v}</div></div>`)
    .join("");
}

async function loadUsers() {
  const q = encodeURIComponent(document.getElementById("userSearch").value || "");
  const data = await api(`/api/v1/admin/users?q=${q}`);
  document.querySelector("#usersTable tbody").innerHTML = data.users
    .map((u) => `<tr><td>${u.fullName}</td><td>${u.email}</td><td>${u.role}</td><td>${u.status}</td><td><button class="btn-subtle" onclick="toggleUser('${u._id}','${u.status === "active" ? "suspended" : "active"}')">${u.status === "active" ? "Suspend" : "Activate"}</button></td></tr>`)
    .join("");
}

window.toggleUser = async (id, status) => {
  await api(`/api/v1/admin/users/${id}`, { method: "PATCH", body: JSON.stringify({ status }) });
  await loadUsers();
};

document.getElementById("btnSearchUsers").addEventListener("click", loadUsers);

async function loadLicenses() {
  const data = await api("/api/v1/admin/licenses");
  document.querySelector("#licensesTable tbody").innerHTML = data.licenses
    .map((l) => `<tr><td>${l._id}</td><td>${l.licenseType}</td><td>${l.status}</td><td>${l.maxDevices}</td><td>${l.expiresAtUtc ? l.expiresAtUtc.slice(0, 10) : "Lifetime"}</td><td><button class="btn-subtle" onclick="revokeLic('${l._id}')">Revoke</button></td></tr>`)
    .join("");
}

window.revokeLic = async (id) => {
  await api(`/api/v1/admin/licenses/${id}`, { method: "PATCH", body: JSON.stringify({ status: "Revoked" }) });
  await loadLicenses();
};

document.getElementById("btnGenerateLicense").addEventListener("click", async () => {
  const licenseType = document.getElementById("newLicenseType").value;
  const maxDevices = Number(document.getElementById("newLicenseDevices").value || 1);
  const durationDays = licenseType === "ProMonthly" ? 30 : licenseType === "ProYearly" ? 365 : null;
  const res = await api("/api/v1/admin/licenses", {
    method: "POST",
    body: JSON.stringify({ licenseType, maxDevices, durationDays })
  });
  const box = document.getElementById("generatedKeyBox");
  box.textContent = `Generated License Key (save now, shown once): ${res.licenseKeyOnce}`;
  box.classList.remove("hidden");
  await loadLicenses();
});

async function loadAuditLogs() {
  const data = await api("/api/v1/admin/audit-logs");
  document.querySelector("#auditTable tbody").innerHTML = data.logs
    .map((l) => `<tr><td>${(l.createdAt || "").slice(0, 19)}</td><td>${l.action}</td><td>${l.deviceId}</td><td>${l.success}</td><td>${l.reason || ""}</td></tr>`)
    .join("");
}
