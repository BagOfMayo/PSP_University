// Paprastas demonstracinis puslapis. Visa logika lieka API pusėje:
// puslapis tik siunčia užklausas ir parodo atsakymus.

let token = "";
let role = "";

// Siunčia užklausą į API ir grąžina { status, data }.
async function callApi(method, url, body) {
    const headers = {};
    if (token !== "") {
        headers["Authorization"] = "Bearer " + token;
    }
    const options = { method: method, headers: headers };
    if (body !== null) {
        headers["Content-Type"] = "application/json";
        options.body = JSON.stringify(body);
    }

    const response = await fetch(url, options);
    let data = null;
    const text = await response.text();
    if (text !== "") {
        data = JSON.parse(text);
    }
    return { status: response.status, data: data };
}

function showMessage(text, isError) {
    const box = document.getElementById("message");
    box.textContent = text;
    if (isError) {
        box.className = "message error";
    } else {
        box.className = "message ok";
    }
}

// Parodo API klaidą: kodą ir pranešimą iš ErrorResponse.
function showError(response) {
    if (response.status === 401) {
        showMessage("401: neprisijungta arba neteisingi duomenys" + errorText(response.data), true);
    } else if (response.status === 403) {
        showMessage("403: šiam veiksmui reikia administratoriaus rolės", true);
    } else {
        showMessage(response.status + errorText(response.data), true);
    }
}

function errorText(data) {
    if (data !== null && data.error !== undefined) {
        return " – " + data.error + ": " + data.message;
    }
    return "";
}

// Pinigų suma visada su dviem skaičiais po kablelio (635.1 -> 635.10).
function money(value) {
    return Number(value).toFixed(2);
}

// Apsauga nuo HTML įterpimo, kai rodome tekstą iš serverio.
function escapeHtml(value) {
    const div = document.createElement("div");
    div.textContent = String(value);
    return div.innerHTML;
}

// ---------- Prisijungimas ----------

async function login() {
    const body = {
        username: document.getElementById("username").value,
        password: document.getElementById("password").value
    };
    const response = await callApi("POST", "/api/auth/login", body);
    if (response.status !== 200) {
        showError(response);
        return;
    }

    token = response.data.accessToken;
    role = response.data.role;
    document.getElementById("userText").textContent =
        body.username + " (" + response.data.tenantId + ", " + role + ")";
    document.getElementById("userInfo").className = "";
    document.getElementById("loginSection").className = "hidden";
    document.getElementById("appSection").className = "";
    setSettingsEditable(role === "ADMIN");
    showMessage("Prisijungta", false);

    clearLines();
    if (response.data.tenantId === "studio-b") {
        document.getElementById("clientId").value = "client-b-01";
        addLine("DESIGN", "600");
    } else {
        document.getElementById("clientId").value = "client-a-01";
        addLine("DEV", "490");
        addLine("CONS", "120");
    }
    document.getElementById("result").innerHTML = "";
    await loadInvoices();
    await loadSettings();
}

function logout() {
    token = "";
    role = "";
    document.getElementById("userInfo").className = "hidden";
    document.getElementById("loginSection").className = "";
    document.getElementById("appSection").className = "hidden";
    showMessage("Atsijungta", false);
}

// ---------- Sąskaitos eilutės ----------

function clearLines() {
    document.getElementById("linesBody").innerHTML = "";
}

function addLine(serviceCode, minutes) {
    const row = document.createElement("tr");
    row.innerHTML =
        "<td><input class='serviceCode' value='" + escapeHtml(serviceCode) + "'></td>" +
        "<td><input class='minutes' type='number' value='" + escapeHtml(minutes) + "'></td>" +
        "<td><button onclick='removeLine(this)'>Šalinti</button></td>";
    document.getElementById("linesBody").appendChild(row);
}

// Pašalina eilutę, kurioje paspaustas mygtukas (mygtukas -> langelis -> eilutė).
function removeLine(button) {
    const row = button.parentNode.parentNode;
    row.parentNode.removeChild(row);
}

// Surenka formą į tokį pat JSON, kokį siunčia requests.http.
function buildRequest() {
    const lines = [];
    const codes = document.getElementsByClassName("serviceCode");
    const minutes = document.getElementsByClassName("minutes");
    for (let i = 0; i < codes.length; i++) {
        if (codes[i].value !== "") {
            lines.push({ serviceCode: codes[i].value, minutes: Number(minutes[i].value) });
        }
    }

    let promoCode = document.getElementById("promoCode").value;
    if (promoCode === "") {
        promoCode = null;
    }

    return {
        clientId: document.getElementById("clientId").value,
        invoiceDate: document.getElementById("invoiceDate").value,
        promoCode: promoCode,
        lines: lines
    };
}

async function quote() {
    const response = await callApi("POST", "/api/quotes", buildRequest());
    if (response.status !== 200) {
        showError(response);
        return;
    }
    showMessage("Apskaičiuota (neišsaugota)", false);
    showResult(response.data);
}

async function saveInvoice() {
    const response = await callApi("POST", "/api/invoices", buildRequest());
    if (response.status !== 201) {
        showError(response);
        return;
    }
    showMessage("Sąskaita išsaugota, ID " + response.data.id, false);
    showResult(response.data.result);
    await loadInvoices();
}

// Parodo kainodaros rezultatą: eilutes, nuolaidas ir sumas.
function showResult(result) {
    let html = "<h3>Rezultatas</h3><table><tr><th>Paslauga</th><th>Minutės</th>" +
        "<th>Apmokamos min.</th><th>Įkainis</th><th>Suma</th></tr>";
    for (let i = 0; i < result.lines.length; i++) {
        const line = result.lines[i];
        html += "<tr><td>" + escapeHtml(line.serviceCode) + "</td><td>" + line.minutes +
            "</td><td>" + line.billedMinutes + "</td><td>" + money(line.hourlyRate) +
            "</td><td>" + money(line.amount) + "</td></tr>";
    }
    html += "</table>";

    html += "<p>Apmokamos valandos: " + result.totalBilledHours + "<br>Tarpinė suma: " + money(result.subtotal) + "</p>";

    if (result.discounts.length > 0) {
        html += "<table><tr><th>Pritaikyta nuolaida</th><th>Prašyta</th><th>Suma</th><th>Pastaba</th></tr>";
        for (let i = 0; i < result.discounts.length; i++) {
            const d = result.discounts[i];
            html += "<tr><td>" + escapeHtml(d.rule) + "</td><td>" + money(d.requestedAmount) + "</td><td>-" +
                money(d.amount) + "</td><td>" + escapeHtml(d.note) + "</td></tr>";
        }
        html += "</table>";
    }

    if (result.notApplied.length > 0) {
        html += "<table><tr><th>Nepritaikyta</th><th>Priežastis</th></tr>";
        for (let i = 0; i < result.notApplied.length; i++) {
            const s = result.notApplied[i];
            html += "<tr><td>" + escapeHtml(s.rule) + "</td><td>" + escapeHtml(s.reason) + "</td></tr>";
        }
        html += "</table>";
    }

    html += "<p>Be PVM: " + money(result.net) + "<br>PVM: " + money(result.vat) + "</p>";
    html += "<p class='total'>Iš viso: " + money(result.total) + " €</p>";
    document.getElementById("result").innerHTML = html;
}

// ---------- Sąskaitų sąrašas ----------

async function loadInvoices() {
    const response = await callApi("GET", "/api/invoices", null);
    if (response.status !== 200) {
        showError(response);
        return;
    }

    let html = "";
    for (let i = 0; i < response.data.length; i++) {
        const invoice = response.data[i];
        let button = "";
        if (role === "ADMIN" && invoice.status === "ISSUED") {
            button = "<button onclick='voidInvoice(" + invoice.id + ")'>Anuliuoti</button>";
        }
        html += "<tr><td>" + invoice.id + "</td><td>" + escapeHtml(invoice.clientId) + "</td><td>" +
            escapeHtml(invoice.invoiceDate) + "</td><td>" + money(invoice.result.total) + "</td><td>" +
            escapeHtml(invoice.status) + "</td><td>" + button + "</td></tr>";
    }
    if (html === "") {
        html = "<tr><td colspan='6'>Sąskaitų nėra</td></tr>";
    }
    document.getElementById("invoicesBody").innerHTML = html;
}

async function voidInvoice(id) {
    const response = await callApi("POST", "/api/invoices/" + id + "/void", null);
    if (response.status !== 204) {
        showError(response);
        return;
    }
    showMessage("Sąskaita " + id + " anuliuota", false);
    await loadInvoices();
}

// ---------- Nustatymai ----------

// Ne administratoriui laukai tik skaitomi, o mygtukas paslėptas.
// Tai tik patogumas: tikra apsauga yra API pusėje ([Authorize(Roles = Roles.Admin)] -> 403).
function setSettingsEditable(isAdmin) {
    const ids = ["vatRate", "loyaltyRate", "maxDiscountRate", "firstOrderRate"];
    for (let i = 0; i < ids.length; i++) {
        document.getElementById(ids[i]).disabled = !isAdmin;
    }
    if (isAdmin) {
        document.getElementById("saveSettingsButton").className = "";
    } else {
        document.getElementById("saveSettingsButton").className = "hidden";
    }
}

async function loadSettings() {
    const response = await callApi("GET", "/api/settings", null);
    if (response.status !== 200) {
        showError(response);
        return;
    }
    document.getElementById("vatRate").value = response.data.vatRate;
    document.getElementById("loyaltyRate").value = response.data.loyaltyRate;
    document.getElementById("maxDiscountRate").value = response.data.maxDiscountRate;
    document.getElementById("firstOrderRate").value = response.data.firstOrderRate;
}

async function saveSettings() {
    const body = {
        vatRate: Number(document.getElementById("vatRate").value),
        loyaltyRate: Number(document.getElementById("loyaltyRate").value),
        maxDiscountRate: Number(document.getElementById("maxDiscountRate").value),
        firstOrderRate: Number(document.getElementById("firstOrderRate").value)
    };
    const response = await callApi("PUT", "/api/settings", body);
    if (response.status !== 200) {
        showError(response);
        return;
    }
    showMessage("Nustatymai išsaugoti", false);
    await loadSettings();
}
